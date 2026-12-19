using System;
using System.Collections.Generic;

namespace DaoTriThuc.Domain.Combat.Map
{
    /// <summary>Reverse Dijkstra for breaching and cached reverse BFS for walking.</summary>
    public sealed class FlowField
    {
        private readonly CombatGrid _grid;
        private readonly int _blockedCellCost;
        private readonly int[] _cost;
        private readonly int[][] _neighbors;
        private readonly long[] _distance;
        private readonly bool[] _visited;
        private readonly int[] _queue;
        private readonly Dictionary<int, int[]> _walk = new Dictionary<int, int[]>();
        private readonly List<int> _sources = new List<int>();
        private bool _dirty = true;

        public FlowField(CombatGrid grid, GridCell target, int blockedCellCost)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (blockedCellCost <= 1)
            {
                throw new ArgumentOutOfRangeException(nameof(blockedCellCost));
            }

            _blockedCellCost = blockedCellCost;
            _cost = new int[grid.CellCount];
            Array.Fill(_cost, 1);
            _distance = new long[grid.CellCount];
            _visited = new bool[grid.CellCount];
            _queue = new int[grid.CellCount];
            _neighbors = new int[grid.CellCount][];
            for (int i = 0; i < grid.CellCount; i++)
            {
                GridCell cell = grid.CellAt(i);
                var adjacent = new List<int>(4);
                if (cell.Row > 0) adjacent.Add(i - grid.Columns);
                if (cell.Column > 0) adjacent.Add(i - 1);
                if (cell.Column + 1 < grid.Columns) adjacent.Add(i + 1);
                if (cell.Row + 1 < grid.Rows) adjacent.Add(i + grid.Columns);
                _neighbors[i] = adjacent.ToArray();
            }

            _sources.Add(grid.IndexOf(target));
        }

        internal int[] Neighbors(int index) => _neighbors[index];
        public bool IsBlocked(GridCell cell) => _cost[_grid.IndexOf(cell)] != 1;
        public void SetBlocked(GridCell cell, bool blocked) => SetCost(cell, blocked ? _blockedCellCost : 1);

        // Zero denotes a permanent obstacle, never a candidate for breaching.
        internal void SetCost(GridCell cell, int cost)
        {
            int index = _grid.IndexOf(cell);
            // A legacy footprint may cover a pedestal. Destroying it must never open the pedestal.
            if (_cost[index] != 0 && _cost[index] != cost)
            {
                _cost[index] = cost;
                _dirty = true;
                _walk.Clear();
            }
        }

        internal void ResetSources()
        {
            _sources.Clear();
            _dirty = true;
        }

        internal void AddSource(int index)
        {
            if (_cost[index] != 0) _sources.Add(index);
        }

        public long DistanceAt(GridCell cell)
        {
            Refresh();
            return _distance[_grid.IndexOf(cell)];
        }

        public bool TryGetNextCell(PositionMm position, out GridCell nextCell, int rotation = 0)
        {
            nextCell = default;
            if (!_grid.TryGetCell(position, out GridCell cell)) return false;
            Refresh();
            int index = _grid.IndexOf(cell);
            int[] adjacent = _neighbors[index];
            for (int i = 0; i < adjacent.Length; i++)
            {
                int next = adjacent[(i + rotation) % adjacent.Length];
                if (_cost[next] != 0 && _distance[next] != long.MaxValue &&
                    _distance[next] + _cost[next] == _distance[index])
                {
                    nextCell = _grid.CellAt(next);
                    return true;
                }
            }

            return false;
        }

        public void Refresh()
        {
            if (!_dirty) return;
            Array.Fill(_distance, long.MaxValue);
            Array.Clear(_visited, 0, _visited.Length);
            foreach (int source in _sources) _distance[source] = 0;
            while (true)
            {
                int current = -1;
                long minimum = long.MaxValue;
                for (int i = 0; i < _distance.Length; i++)
                {
                    if (!_visited[i] && _distance[i] < minimum)
                    {
                        current = i;
                        minimum = _distance[i];
                    }
                }

                if (current < 0) break;
                _visited[current] = true;
                long candidate = minimum + _cost[current];
                foreach (int neighbor in _neighbors[current])
                {
                    if (_cost[neighbor] != 0 && candidate < _distance[neighbor]) _distance[neighbor] = candidate;
                }
            }

            _dirty = false;
        }

        // A blocked destination is a terminal only. Walkers stop in the adjacent cell.
        internal int[] StepsTo(int destination)
        {
            if (_walk.TryGetValue(destination, out int[] steps)) return steps;
            steps = new int[_grid.CellCount];
            Array.Fill(steps, int.MaxValue);
            steps[destination] = 0;
            _queue[0] = destination;
            int end = 1;
            for (int i = 0; i < end; i++)
            {
                int current = _queue[i];
                foreach (int next in _neighbors[current])
                {
                    if (_cost[next] == 1 && steps[next] == int.MaxValue)
                    {
                        steps[next] = steps[current] + 1;
                        _queue[end++] = next;
                    }
                }
            }

            _walk.Add(destination, steps);
            return steps;
        }
    }
}
