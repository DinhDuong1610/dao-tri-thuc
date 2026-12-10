using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

[assembly: InternalsVisibleTo("DaoTriThuc.Tests.EditMode.Perf")]

namespace DaoTriThuc.Sandbox.Perf.Editor
{
    internal static class PerfShoreDistance
    {
        private const string TexturePath = "Assets/_Project/Art/Shaders/Water/T_Sea_ShoreDistance.asset";
        internal const int Resolution = 256;
        // Keep in sync with the shader's decode. The outer texels must saturate to deep water.
        private const float InlandRange = 4f;
        private const float SeaRange = 20f;
        private const float Padding = 24f;

        public static void Bake(LODGroup lodGroup, float seaLevel, Material material)
        {
            var pixels = GeneratePixels(lodGroup, seaLevel, out var mapping);
            var texture = WriteTexture(pixels);
            if (material.GetTexture("_ShoreDistance") != texture || !material.GetVector("_ShoreMapping").Equals(mapping))
            {
                material.SetTexture("_ShoreDistance", texture);
                material.SetVector("_ShoreMapping", mapping);
                EditorUtility.SetDirty(material);
            }
        }

        internal static byte[] GeneratePixels(LODGroup lodGroup, float seaLevel, out Vector4 mapping)
        {
            var shoreline = new List<Segment>();
            var landFaces = new List<(Vector3 A, Vector3 B, Vector3 C)>();
            foreach (var renderer in lodGroup.GetLODs()[0].renderers)
            {
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                    Slice(filter, seaLevel, shoreline, landFaces);
            }
            if (shoreline.Count == 0)
                throw new InvalidOperationException($"No LOD0 shoreline at y={seaLevel} m on {lodGroup.name}.");

            var min = shoreline[0].Start;
            var max = min;
            foreach (var segment in shoreline)
            {
                min = Vector2.Min(min, Vector2.Min(segment.Start, segment.End));
                max = Vector2.Max(max, Vector2.Max(segment.Start, segment.End));
            }

            var origin = new Vector2(Mathf.Floor(min.x - Padding), Mathf.Floor(min.y - Padding));
            var size = new Vector2(Mathf.Ceil(max.x + Padding), Mathf.Ceil(max.y + Padding)) - origin;
            var step = size / Resolution;
            var land = RasterizeLand(landFaces, seaLevel, origin, step);
            mapping = new Vector4(origin.x, origin.y, 1f / size.x, 1f / size.y);
            return Rasterize(shoreline, land, origin, step);
        }

        private static void Slice(MeshFilter filter, float seaLevel, List<Segment> shoreline,
            List<(Vector3 A, Vector3 B, Vector3 C)> landFaces)
        {
            // Mesh data is readable in the Editor even when Read/Write is disabled for the player.
            var vertices = filter.sharedMesh.vertices;
            var triangles = filter.sharedMesh.triangles;
            var localToWorld = filter.transform.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = localToWorld.MultiplyPoint3x4(vertices[i]);

            var crossings = new Vector2[2];
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int count = 0;
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > seaLevel)
                    landFaces.Add((a, b, c));
                Intersect(a, b, seaLevel, crossings, ref count);
                Intersect(b, c, seaLevel, crossings, ref count);
                Intersect(c, a, seaLevel, crossings, ref count);
                if (count == 2 && (crossings[1] - crossings[0]).sqrMagnitude > 1e-10f)
                    shoreline.Add(new Segment(crossings[0], crossings[1]));
            }
        }

        private static void Intersect(Vector3 a, Vector3 b, float seaLevel, Vector2[] crossings, ref int count)
        {
            if ((a.y < seaLevel) == (b.y < seaLevel))
                return;

            // Interpolate shared edges in the same direction on both triangles.
            if (a.y > b.y)
                (a, b) = (b, a);
            var point = Vector3.LerpUnclamped(a, b, (seaLevel - a.y) / (b.y - a.y));
            crossings[count++] = new Vector2(point.x, point.z);
        }

        private static bool[] RasterizeLand(List<(Vector3 A, Vector3 B, Vector3 C)> faces,
            float seaLevel, Vector2 origin, Vector2 step)
        {
            var land = new bool[Resolution * Resolution];
            foreach (var (a, b, c) in faces)
            {
                // A vertical ray hits land if any triangle covers the texel above sea level.
                // Using the union of projected faces makes overlap and winding irrelevant.
                var ab = new Vector2(b.x - a.x, b.z - a.z);
                var ac = new Vector2(c.x - a.x, c.z - a.z);
                float area = Cross(ab, ac);
                if (area == 0f)
                    continue;

                var projectedA = new Vector2(a.x, a.z);
                var projectedB = new Vector2(b.x, b.z);
                var projectedC = new Vector2(c.x, c.z);
                var min = Vector2.Min(projectedA, Vector2.Min(projectedB, projectedC)) - origin;
                var max = Vector2.Max(projectedA, Vector2.Max(projectedB, projectedC)) - origin;
                int minX = Mathf.Max(0, Mathf.CeilToInt(min.x / step.x - 0.5f));
                int maxX = Mathf.Min(Resolution - 1, Mathf.FloorToInt(max.x / step.x - 0.5f));
                int minY = Mathf.Max(0, Mathf.CeilToInt(min.y / step.y - 0.5f));
                int maxY = Mathf.Min(Resolution - 1, Mathf.FloorToInt(max.y / step.y - 0.5f));
                for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    int index = y * Resolution + x;
                    if (land[index])
                        continue;

                    var offset = origin + new Vector2((x + 0.5f) * step.x, (y + 0.5f) * step.y) - projectedA;
                    float u = Cross(offset, ac) / area;
                    float v = Cross(ab, offset) / area;
                    const float tolerance = 1e-6f;
                    if (u >= -tolerance && v >= -tolerance && u + v <= 1f + tolerance &&
                        a.y + u * (b.y - a.y) + v * (c.y - a.y) > seaLevel)
                        land[index] = true;
                }
            }

            return land;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static byte[] Rasterize(List<Segment> shoreline, bool[] land, Vector2 origin, Vector2 step)
        {
            var pixels = new byte[Resolution * Resolution];
            for (int y = 0; y < Resolution; y++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    var point = origin + new Vector2((x + 0.5f) * step.x, (y + 0.5f) * step.y);
                    float nearestSquared = SeaRange * SeaRange;
                    foreach (var segment in shoreline)
                    {
                        var offset = point - segment.Start;
                        float t = Mathf.Clamp01(Vector2.Dot(offset, segment.Delta) * segment.InvLengthSquared);
                        nearestSquared = Mathf.Min(nearestSquared, (offset - t * segment.Delta).sqrMagnitude);
                    }

                    float distance = Mathf.Sqrt(nearestSquared);
                    int index = y * Resolution + x;
                    if (land[index])
                        distance = -distance;
                    float encoded = Mathf.Clamp01((distance + InlandRange) / (SeaRange + InlandRange));
                    pixels[index] = (byte)Mathf.RoundToInt(encoded * 255f);
                }
            }

            return pixels;
        }

        private static Texture2D WriteTexture(byte[] pixels)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (existing != null && existing.width == Resolution && existing.height == Resolution &&
                existing.format == TextureFormat.R8 && existing.mipmapCount == 1 && existing.isReadable &&
                !existing.isDataSRGB && existing.wrapMode == TextureWrapMode.Clamp &&
                existing.filterMode == FilterMode.Bilinear && existing.GetPixelData<byte>(0).SequenceEqual(pixels))
                return existing;

            var baked = new Texture2D(Resolution, Resolution, TextureFormat.R8, mipChain: false, linear: true)
            {
                name = "T_Sea_ShoreDistance",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            baked.SetPixelData(pixels, 0);
            baked.Apply(false);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(baked, TexturePath);
                return baked;
            }

            EditorUtility.CopySerialized(baked, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(baked);
            return existing;
        }

        private readonly struct Segment
        {
            public readonly Vector2 Start;
            public readonly Vector2 End;
            public readonly Vector2 Delta;
            public readonly float InvLengthSquared;

            public Segment(Vector2 start, Vector2 end)
            {
                Start = start;
                End = end;
                Delta = end - start;
                InvLengthSquared = 1f / Delta.sqrMagnitude;
            }
        }
    }
}
