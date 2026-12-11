using System;
using UnityEngine;

namespace DaoTriThuc.Sandbox.Perf
{
    public sealed class CrowdFlowField
    {
        private readonly int _columns;
        private readonly int _rows;
        private readonly float _cellSize;
        private readonly float[] _heights;
        private readonly int[] _distances;

        public int Goal { get; }

        public CrowdFlowField(int columns, int rows, float cellSize, float[] heights, bool[] walkable, int goal)
        {
            int count = columns * rows;
            if (columns <= 0 || rows <= 0 || cellSize <= 0 || heights.Length != count ||
                walkable.Length != count || (uint)goal >= (uint)count || !walkable[goal])
                throw new ArgumentException("Invalid crowd grid or blocked goal.");

            _columns = columns;
            _rows = rows;
            _cellSize = cellSize;
            _heights = heights;
            _distances = new int[count];
            Array.Fill(_distances, -1);
            Goal = goal;

            var queue = new int[count];
            queue[0] = goal;
            _distances[goal] = 0;
            int tail = 1;
            for (int head = 0; head < tail; head++)
            {
                int current = queue[head];
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = Neighbor(current, direction);
                    if (next < 0 || !walkable[next] || _distances[next] >= 0)
                        continue;
                    _distances[next] = _distances[current] + 1;
                    queue[tail++] = next;
                }
            }
        }

        public int Distance(int cell) => cell < 0 ? -1 : _distances[cell];

        public int Cell(Vector3 point)
        {
            int x = Mathf.FloorToInt(point.x / _cellSize);
            int z = Mathf.FloorToInt(point.z / _cellSize);
            return (uint)x < (uint)_columns && (uint)z < (uint)_rows ? x + z * _columns : -1;
        }

        public Vector3 Center(int cell) =>
            new Vector3((cell % _columns + 0.5f) * _cellSize, _heights[cell], (cell / _columns + 0.5f) * _cellSize);

        public int Downhill(int cell, int preference)
        {
            if (Distance(cell) <= 0)
                return cell;
            for (int i = 0; i < 4; i++)
            {
                int next = Neighbor(cell, (i + preference) & 3);
                if (Distance(next) == _distances[cell] - 1)
                    return next;
            }
            return cell;
        }

        public int ClosestReachable(Vector3 position, int exclude = -1)
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            position.y = 0f;
            for (int cell = 0; cell < _distances.Length; cell++)
            {
                if (_distances[cell] < 0 || cell == exclude)
                    continue;
                Vector3 point = Center(cell);
                point.y = 0f;
                float distance = (position - point).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = cell;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public Vector3 ConformHeight(Vector3 position, int cell)
        {
            // Interpolate between cell centers on the rasterized ground.
            float x = Mathf.Clamp(position.x / _cellSize - 0.5f, 0f, _columns - 1);
            float z = Mathf.Clamp(position.z / _cellSize - 0.5f, 0f, _rows - 1);
            int x0 = Mathf.FloorToInt(x), z0 = Mathf.FloorToInt(z);
            int x1 = Mathf.Min(x0 + 1, _columns - 1), z1 = Mathf.Min(z0 + 1, _rows - 1);
            float Height(int column, int row)
            {
                int sample = column + row * _columns;
                return Distance(sample) >= 0 ? _heights[sample] : _heights[cell];
            }
            position.y = Mathf.Lerp(
                Mathf.Lerp(Height(x0, z0), Height(x1, z0), x - x0),
                Mathf.Lerp(Height(x0, z1), Height(x1, z1), x - x0), z - z0);
            return position;
        }

        private int Neighbor(int cell, int direction)
        {
            int x = cell % _columns, z = cell / _columns;
            return direction switch
            {
                0 when x + 1 < _columns => cell + 1,
                1 when z + 1 < _rows => cell + _columns,
                2 when x > 0 => cell - 1,
                3 when z > 0 => cell - _columns,
                _ => -1
            };
        }
    }
}
