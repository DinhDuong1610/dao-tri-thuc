using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DaoTriThuc.EditorTools.Beauty
{
    public static partial class BeautySceneBuilder
    {
        // Two merlons of one straight south wall bay, west of the central bastion.
        internal static readonly Vector3 V2BreachCenter = new Vector3(16.3f, 0f, -2.8f);
        internal const float V2BreachWidth = 3.1f;

        private static string V2TerrainPath(int lod) => $"{EditorFolder}/BeautyV2Terrain_LOD{lod}.asset";

        private static bool HasV2TerrainMeshes() =>
            Enumerable.Range(0, 2).All(lod => AssetDatabase.LoadAssetAtPath<Mesh>(V2TerrainPath(lod)) != null);

        private static void ApplyV2WallBreach(GameObject terrain)
        {
            var lods = terrain.GetComponentInChildren<LODGroup>().GetLODs();
            for (int lod = 0; lod < lods.Length; lod++)
            {
                var filter = lods[lod].renderers.Single().GetComponent<MeshFilter>();
                var cut = CutV2WallBay(filter);
                string path = V2TerrainPath(lod);
                var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (asset == null)
                {
                    asset = cut;
                    AssetDatabase.CreateAsset(asset, path);
                }
                else
                {
                    EditorUtility.CopySerialized(cut, asset);
                    EditorUtility.SetDirty(asset);
                    Object.DestroyImmediate(cut);
                    AssetDatabase.SaveAssetIfDirty(asset);
                }
                filter.sharedMesh = asset;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }
        }

        internal static bool InV2WallBay(Vector3 a, Vector3 b, Vector3 c)
        {
            // The original masonry, sand and grass share one material and one mesh.
            return AlongSouthWall(a) && AlongSouthWall(b) && AlongSouthWall(c)
                && Mathf.Max(a.y, b.y, c.y) >= 0.49f
                && Mathf.Min(a.x, b.x, c.x) < V2BreachCenter.x + V2BreachWidth * 0.5f - 0.001f
                && Mathf.Max(a.x, b.x, c.x) > V2BreachCenter.x - V2BreachWidth * 0.5f + 0.001f;

            static bool AlongSouthWall(Vector3 p) => p.z >= -3.9f && p.z <= -1.7f && p.y >= -0.36f;
        }

        private static Mesh CutV2WallBay(MeshFilter filter)
        {
            var source = filter.sharedMesh;
            var positions = new List<Vector3>(source.vertices);
            var normals = new List<Vector3>(source.normals);
            var tangents = new List<Vector4>(source.tangents);
            var uv = new List<Vector2>(source.uv);
            bool hasTangents = tangents.Count == positions.Count;
            var world = positions.Select(filter.transform.TransformPoint).ToArray();
            var triangles = new List<int>[source.subMeshCount];
            var polygon = new List<int>(4);
            int cutFaces = 0;
            for (int submesh = 0; submesh < source.subMeshCount; submesh++)
            {
                var indices = source.GetTriangles(submesh);
                var retained = triangles[submesh] = new List<int>(indices.Length);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i];
                    int b = indices[i + 1];
                    int c = indices[i + 2];
                    if (InV2WallBay(world[a], world[b], world[c]))
                    {
                        cutFaces++;
                        RetainSide(a, b, c, V2BreachCenter.x - V2BreachWidth * 0.5f, -1f, retained);
                        RetainSide(a, b, c, V2BreachCenter.x + V2BreachWidth * 0.5f, 1f, retained);
                    }
                    else
                    {
                        retained.Add(a);
                        retained.Add(b);
                        retained.Add(c);
                    }
                }
            }

            if (cutFaces == 0)
                throw new InvalidOperationException($"Missing authored south wall bay in {source.name}.");

            var result = new Mesh
            {
                name = source.name + "_BeautyV2",
                indexFormat = positions.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
                subMeshCount = triangles.Length
            };
            result.SetVertices(positions);
            result.SetNormals(normals);
            result.SetUVs(0, uv);
            if (hasTangents)
                result.SetTangents(tangents);
            for (int submesh = 0; submesh < triangles.Length; submesh++)
                result.SetTriangles(triangles[submesh], submesh, calculateBounds: false);
            result.bounds = source.bounds;
            return result;

            void RetainSide(int a, int b, int c, float cutX, float side, List<int> retained)
            {
                polygon.Clear();
                Edge(c, a);
                Edge(a, b);
                Edge(b, c);
                for (int i = 1; i + 1 < polygon.Count; i++)
                {
                    retained.Add(polygon[0]);
                    retained.Add(polygon[i]);
                    retained.Add(polygon[i + 1]);
                }

                void Edge(int from, int to)
                {
                    float fromDistance = (world[from].x - cutX) * side;
                    float toDistance = (world[to].x - cutX) * side;
                    if ((fromDistance > 0f && toDistance < 0f) || (fromDistance < 0f && toDistance > 0f))
                    {
                        float t = fromDistance / (fromDistance - toDistance);
                        polygon.Add(positions.Count);
                        positions.Add(Vector3.Lerp(positions[from], positions[to], t));
                        normals.Add(Vector3.Lerp(normals[from], normals[to], t).normalized);
                        uv.Add(Vector2.Lerp(uv[from], uv[to], t));
                        if (hasTangents)
                            tangents.Add(Vector4.Lerp(tangents[from], tangents[to], t));
                    }
                    if (toDistance >= 0f)
                        polygon.Add(to);
                }
            }
        }
    }
}
