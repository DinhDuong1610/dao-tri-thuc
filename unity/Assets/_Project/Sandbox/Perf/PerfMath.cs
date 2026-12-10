using System;
using System.Collections.Generic;
using UnityEngine;

namespace DaoTriThuc.Sandbox.Perf
{
    public static class PerfMath
    {
        public static Vector3 CellCenter(int column, int row, float cellSize, int width = 1, int depth = 1)
        {
            return new Vector3((column + width * 0.5f) * cellSize, 0f, (row + depth * 0.5f) * cellSize);
        }

        public static Vector3 FitFrame(IReadOnlyList<Vector3> corners, Vector3 focus, Quaternion rotation,
            float fov, float aspect, float fill)
        {
            float vertical = fill * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var slope = new Vector2(vertical * aspect, vertical);
            var inverse = Quaternion.Inverse(rotation);
            var lower = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var upper = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            foreach (var corner in corners)
            {
                Vector3 local = inverse * (corner - focus);
                var position = new Vector2(local.x, local.y);
                lower = Vector2.Max(lower, position - slope * local.z);
                upper = Vector2.Min(upper, position + slope * local.z);
            }

            // Minimum distance that keeps all four corners inside the padded frustum.
            float distance = Mathf.Max((lower.x - upper.x) / (2f * slope.x),
                (lower.y - upper.y) / (2f * slope.y));
            Vector2 center = (lower + upper) * 0.5f;
            return new Vector3(center.x, center.y, -distance);
        }

        public static float FrameWidth(float depth) =>
            2f * depth * Mathf.Tan(PerfStage.Fov * 0.5f * Mathf.Deg2Rad) * PerfStage.FrameAspect;

        public static Vector3 FitBattleFrame(IReadOnlyList<Bounds> subjects, Vector3 focus, Quaternion rotation)
        {
            const float desiredWidth = 30f;
            const float fill = 0.92f; // Leave 4% of the viewport at each edge.
            var corners = new List<Vector3>(8 * subjects.Count);
            foreach (var bounds in subjects)
            {
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    corners.Add(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
            }
            var offset = FitFrame(corners, focus, rotation, PerfStage.Fov, PerfStage.FrameAspect, fill);
            offset.z = Mathf.Min(offset.z, -desiredWidth / FrameWidth(1f));
            return offset;
        }

        public static float GroundShadowDistance(Vector3 position, Quaternion rotation, float groundHeight)
        {
            float slope = Mathf.Tan(PerfStage.Fov * 0.5f * Mathf.Deg2Rad);
            float farthest = 0f;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            {
                Vector3 ray = rotation * new Vector3(x * slope * PerfStage.FrameAspect, y * slope, 1f);
                float depth = (groundHeight - position.y) / ray.y;
                farthest = Mathf.Max(farthest, depth * ray.magnitude);
            }
            return farthest * 1.1f;
        }

        public static double Percentile(IReadOnlyList<double> sorted, double fraction)
        {
            double index = (sorted.Count - 1) * fraction;
            int lower = (int)index;
            int upper = Math.Min(lower + 1, sorted.Count - 1);
            return sorted[lower] + (sorted[upper] - sorted[lower]) * (index - lower);
        }

        public static (double Average, double P50, double P95, double P99) FrameStats(List<double> samples)
        {
            if (samples.Count == 0)
                throw new ArgumentException("At least one frame is required.", nameof(samples));

            double total = 0;
            foreach (double sample in samples)
                total += sample;

            samples.Sort();
            return (total / samples.Count, Percentile(samples, 0.50), Percentile(samples, 0.95),
                Percentile(samples, 0.99));
        }
    }
}
