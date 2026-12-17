using System;

namespace DaoTriThuc.Domain.Combat.Map
{
    /// <summary>Four-neighbor routes, charging for entry into the next cell.</summary>
    public sealed class FlowField
    {
        private readonly CombatGrid _grid;
        private readonly int _target;
        private readonly int _blockedCellCost;
        private readonly bool[] _blocked;
        private readonly long[] _distance;
        private readonly int[] _next;
        private readonly bool[] _visited;
        private bool _dirty = true;

        public FlowField(CombatGrid grid, GridCell target, int blockedCellCost)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _target = grid.IndexOf(target);
            if (blockedCellCost <= 1)
            {
                throw new ArgumentOutOfRangeException(nameof(blockedCellCost), "Blocked cells must cost more than empty cells.");
            }

            _blockedCellCost = blockedCellCost;
            _blocked = new bool[grid.CellCount];
            _distance = new long[grid.CellCount];
            _next = new int[grid.CellCount];
            _visited = new bool[grid.CellCount];
        }

        public bool IsBlocked(GridCell cell) => _blocked[_grid.IndexOf(cell)];

        public void SetBlocked(GridCell cell, bool blocked)
        {
            int index = _grid.IndexOf(cell);
            if (_blocked[index] != blocked)
            {
                _blocked[index] = blocked;
                _dirty = true;
            }
        }

        public long DistanceAt(GridCell cell)
        {
            int index = _grid.IndexOf(cell);
            Refresh();
            return _distance[index];
        }

        /// <summary>Returns the next cell, including when it is occupied. At the target or outside the grid, returns false.</summary>
        public bool TryGetNextCell(PositionMm position, out GridCell nextCell)
        {
            nextCell = default;
            if (!_grid.TryGetCell(position, out GridCell cell))
            {
                return false;
            }

            Refresh();
            int next = _next[_grid.IndexOf(cell)];
            if (next < 0)
            {
                return false;
            }

            nextCell = _grid.CellAt(next);
            return true;
        }

        public void Refresh()
        {
            if (!_dirty)
            {
                return;
            }

            Array.Fill(_distance, long.MaxValue);
            Array.Fill(_next, -1);
            Array.Clear(_visited, 0, _visited.Length);
            _distance[_target] = 0;

            // The standard board has 336 cells. A linear minimum scan keeps tie order explicit.
            for (int count = 0; count < _grid.CellCount; count++)
            {
                int current = -1;
                long minimum = long.MaxValue;
                for (int index = 0; index < _distance.Length; index++)
                {
                    if (!_visited[index] && _distance[index] < minimum)
                    {
                        current = index;
                        minimum = _distance[index];
                    }
                }

                _visited[current] = true;
                GridCell cell = _grid.CellAt(current);
                long candidate = minimum + (_blocked[current] ? _blockedCellCost : 1);
                Relax(new GridCell(cell.Column - 1, cell.Row), current, candidate);
                Relax(new GridCell(cell.Column + 1, cell.Row), current, candidate);
                Relax(new GridCell(cell.Column, cell.Row - 1), current, candidate);
                Relax(new GridCell(cell.Column, cell.Row + 1), current, candidate);
            }

            _dirty = false;
        }

        private void Relax(GridCell neighbor, int via, long candidate)
        {
            if (!_grid.Contains(neighbor))
            {
                return;
            }

            int index = _grid.IndexOf(neighbor);
            // Equal routes prefer the lower row, then the lower column.
            if (candidate < _distance[index] || (candidate == _distance[index] && via < _next[index]))
            {
                _distance[index] = candidate;
                _next[index] = via;
            }
        }
    }
}
