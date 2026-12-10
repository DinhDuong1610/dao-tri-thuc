using System;
using UnityEngine;

namespace DaoTriThuc.Sandbox.Perf
{
    public sealed class PerfPath
    {
        private readonly Vector3[] _points;
        private readonly float[] _distances;
        public float Length => _distances[_distances.Length - 1];

        public PerfPath(Vector3[] points)
        {
            if (points.Length < 2)
                throw new ArgumentException("The path needs at least two points.", nameof(points));

            _points = (Vector3[])points.Clone();
            _distances = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
            {
                float length = Vector3.Distance(points[i - 1], points[i]);
                if (length <= 0f)
                    throw new ArgumentException("Consecutive waypoints must differ.", nameof(points));
                _distances[i] = _distances[i - 1] + length;
            }
        }

        public Vector3 AtDistance(float distance, out Vector3 forward)
        {
            distance = Mathf.Clamp(distance, 0f, Length);
            int index = Array.BinarySearch(_distances, distance);
            int end = Mathf.Clamp(index >= 0 ? index + 1 : ~index, 1, _points.Length - 1);
            forward = (_points[end] - _points[end - 1]).normalized;
            float t = Mathf.InverseLerp(_distances[end - 1], _distances[end], distance);
            return Vector3.LerpUnclamped(_points[end - 1], _points[end], t);
        }

        public Vector3 Nearest(Vector3 position)
        {
            Vector3 nearest = _points[0];
            float best = float.PositiveInfinity;
            for (int i = 1; i < _points.Length; i++)
            {
                Vector3 start = _points[i - 1];
                Vector3 delta = _points[i] - start;
                float t = Mathf.Clamp01(Vector3.Dot(position - start, delta) / delta.sqrMagnitude);
                Vector3 point = start + delta * t;
                float distance = (position - point).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = point;
                }
            }

            return nearest;
        }
    }
}
