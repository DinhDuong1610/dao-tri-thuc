using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Presentation.Combat;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DaoTriThuc.EditorTools.Combat
{
    internal static class CrowdVatBaker
    {
        private const int SampleRate = 24;
        private const int AtlasWidth = 1024;
        private const int MaxAtlasHeight = 4096;

        public static CrowdModel Bake(GameObject prefab, string source, bool monster, float walkRate, float speed, Shader shader)
        {
            var states = monster ? new[] { "Walk", "Hit", "Die" } : new[] { "Idle", "Attack", "Die" };
            string family = monster ? "Monster" : "Robot";
            var clips = AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>().ToArray();
            var samples = states.Select(state => clips.Single(clip =>
                clip.name.Substring(clip.name.LastIndexOf('|') + 1) == $"A_{family}_{state}")).ToArray();
            int frames = 0;
            var spans = new CrowdClip[states.Length];
            for (int i = 0; i < spans.Length; i++)
            {
                float duration = samples[i].length / (i == 0 ? walkRate : 1f);
                if (duration <= 0f)
                    throw new InvalidOperationException($"Empty clip {samples[i].name}.");
                int count = Mathf.Max(2, Mathf.CeilToInt(duration * SampleRate) + (i == 0 ? 0 : 1));
                spans[i] = new CrowdClip
                {
                    StateHash = Animator.StringToHash("Base Layer." + states[i]),
                    FirstFrame = frames, FrameCount = count, Duration = duration, Loop = i == 0
                };
                frames += count;
            }

            var instance = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            var snapshot = new Mesh();
            try
            {
                var animator = instance.GetComponentInChildren<Animator>();
                animator.enabled = false;
                var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
                if (skins.Length == 0)
                    throw new InvalidOperationException($"No skinned surfaces in {prefab.name}.");
                var model = new CrowdModel
                {
                    Prefab = prefab, Speed = speed, Clips = spans, Surfaces = new CrowdSurface[skins.Length]
                };
                for (int i = 0; i < skins.Length; i++)
                {
                    string stem = $"{CombatBuilder.Generated}/{prefab.name}_{i}";
                    model.Surfaces[i] = BakeSurface(instance.transform, animator.transform, skins[i], snapshot,
                        samples, spans, frames, stem, shader, out float maxHeight);
                    model.Height = Mathf.Max(model.Height, maxHeight);
                }
                return model;
            }
            finally
            {
                Object.DestroyImmediate(snapshot);
                Object.DestroyImmediate(instance);
            }
        }

        private static CrowdSurface BakeSurface(Transform root, Transform rig, SkinnedMeshRenderer skin, Mesh snapshot,
            AnimationClip[] samples, CrowdClip[] spans, int frameCount, string stem, Shader shader, out float maxHeight)
        {
            Mesh source = skin.sharedMesh;
            int vertexCount = source.vertexCount;
            int width = Mathf.Min(AtlasWidth, vertexCount);
            int rowsPerFrame = (vertexCount + width - 1) / width;
            int height = rowsPerFrame * frameCount;
            if (height > MaxAtlasHeight || source.subMeshCount != skin.sharedMaterials.Length)
                throw new InvalidOperationException($"Unsupported surface {skin.name}: {vertexCount} vertices, {height} rows.");

            var positions = new ushort[width * height * 4];
            var normals = new ushort[positions.Length];
            var vertices = new List<Vector3>(vertexCount);
            var directions = new List<Vector3>(vertexCount);
            Vector3 minimum = Vector3.one * float.PositiveInfinity;
            Vector3 maximum = Vector3.one * float.NegativeInfinity;
            Vector3 rigPosition = rig.localPosition, rigScale = rig.localScale;
            Quaternion rigRotation = rig.localRotation;
            Mesh mesh = null;
            for (int clip = 0; clip < samples.Length; clip++)
            {
                CrowdClip span = spans[clip];
                for (int frame = 0; frame < span.FrameCount; frame++)
                {
                    float time = samples[clip].length * frame / (span.Loop ? span.FrameCount : span.FrameCount - 1);
                    samples[clip].SampleAnimation(rig.gameObject, time);
                    // Keep the T-134 facing correction and leave motion to CrowdBattle.
                    rig.SetLocalPositionAndRotation(rigPosition, rigRotation);
                    rig.localScale = rigScale;
                    skin.BakeMesh(snapshot, false);
                    snapshot.GetVertices(vertices);
                    snapshot.GetNormals(directions);
                    if (vertices.Count != vertexCount || directions.Count != vertexCount)
                        throw new InvalidOperationException($"Unexpected BakeMesh vertex layout on {skin.name}.");

                    Matrix4x4 toRoot = root.worldToLocalMatrix * skin.localToWorldMatrix;
                    Matrix4x4 normalToRoot = toRoot.inverse.transpose;
                    int offset = (span.FirstFrame + frame) * rowsPerFrame * width * 4;
                    for (int vertex = 0; vertex < vertexCount; vertex++)
                    {
                        Vector3 position = toRoot.MultiplyPoint3x4(vertices[vertex]);
                        Vector3 normal = normalToRoot.MultiplyVector(directions[vertex]).normalized;
                        minimum = Vector3.Min(minimum, position);
                        maximum = Vector3.Max(maximum, position);
                        Pack(positions, offset + vertex * 4, position);
                        Pack(normals, offset + vertex * 4, normal);
                        vertices[vertex] = position;
                    }
                    if (mesh == null)
                        mesh = CreateMesh(source, vertices, width, PathName(stem));
                }
            }

            var bounds = new Bounds();
            bounds.SetMinMax(minimum, maximum);
            bounds.Expand(0.02f);
            mesh.bounds = bounds;
            maxHeight = bounds.max.y;
            var positionAtlas = SaveAtlas(PathName(stem) + "_positions", stem + "_positions.asset", positions, width, height);
            var normalAtlas = SaveAtlas(PathName(stem) + "_normals", stem + "_normals.asset", normals, width, height);

            var materials = skin.sharedMaterials.Select((original, submesh) =>
            {
                if (original == null || original.GetTexture("_BaseMap") == null)
                    throw new InvalidOperationException($"Missing palette material on {skin.name}.");
                var material = new Material(shader) { name = PathName(stem) + "_" + submesh, enableInstancing = true };
                material.SetTexture("_BaseMap", original.GetTexture("_BaseMap"));
                material.SetTextureScale("_BaseMap", original.GetTextureScale("_BaseMap"));
                material.SetTextureOffset("_BaseMap", original.GetTextureOffset("_BaseMap"));
                material.SetColor("_BaseColor", original.GetColor("_BaseColor"));
                material.SetFloat("_Metallic", original.GetFloat("_Metallic"));
                material.SetFloat("_Smoothness", original.GetFloat("_Smoothness"));
                if (original.IsKeywordEnabled("_EMISSION"))
                {
                    material.SetTexture("_EmissionMap", original.GetTexture("_EmissionMap"));
                    material.SetColor("_EmissionColor", original.GetColor("_EmissionColor"));
                }
                material.SetTexture("_CrowdPositions", positionAtlas);
                material.SetTexture("_CrowdNormals", normalAtlas);
                material.SetFloat("_RowsPerFrame", rowsPerFrame);
                return CombatBuilder.SaveAsset(material, $"{stem}_{submesh}.mat");
            }).ToArray();

            Debug.Log($"PERF_CROWD_VAT {PathName(stem)} vertices={vertexCount} frames={frameCount} " +
                $"tris={Enumerable.Range(0, mesh.subMeshCount).Sum(index => (long)mesh.GetIndexCount(index)) / 3} " +
                $"atlasBytes={positions.LongLength * sizeof(ushort) * 2}");
            return new CrowdSurface { Mesh = CombatBuilder.SaveAsset(mesh, stem + "_mesh.asset"), Materials = materials };
        }

        private static Mesh CreateMesh(Mesh source, List<Vector3> vertices, int width, string name)
        {
            using var sourceData = MeshUtility.AcquireReadOnlyMeshData(source);
            var geometry = sourceData[0];
            if (!geometry.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                throw new InvalidOperationException($"Missing palette UVs on {source.name}.");
            using var uv = new NativeArray<Vector2>(vertices.Count, Allocator.Temp);
            geometry.GetUVs(0, uv);

            var lookup = new Vector2[vertices.Count];
            for (int vertex = 0; vertex < lookup.Length; vertex++)
                lookup[vertex] = new Vector2(vertex % width, vertex / width);
            var mesh = new Mesh { name = name, indexFormat = source.indexFormat };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, lookup);
            mesh.subMeshCount = source.subMeshCount;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                var descriptor = geometry.GetSubMesh(submesh);
                using var indices = new NativeArray<int>(descriptor.indexCount, Allocator.Temp);
                geometry.GetIndices(indices, submesh);
                mesh.SetIndices(indices, descriptor.topology, submesh, false);
            }
            return mesh;
        }

        private static Texture2D SaveAtlas(string name, string path, ushort[] pixels, int width, int height)
        {
            var atlas = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            atlas.SetPixelData(pixels, 0);
            atlas.Apply(false, false);
            return CombatBuilder.SaveAsset(atlas, path);
        }

        private static string PathName(string stem) => System.IO.Path.GetFileName(stem);

        private static void Pack(ushort[] buffer, int offset, Vector3 value)
        {
            buffer[offset] = Mathf.FloatToHalf(value.x);
            buffer[offset + 1] = Mathf.FloatToHalf(value.y);
            buffer[offset + 2] = Mathf.FloatToHalf(value.z);
        }
    }
}
