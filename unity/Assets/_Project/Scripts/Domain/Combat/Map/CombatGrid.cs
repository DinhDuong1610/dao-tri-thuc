using System;

namespace DaoTriThuc.Domain.Combat.Map
{
    public sealed class CombatGrid
    {
        public CombatGrid(int columns, int rows, int cellMm)
        {
            if (columns <= 0 || rows <= 0 || cellMm <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), "Grid dimensions and cell size must be positive.");
            }

            Columns = columns;
            Rows = rows;
            CellMm = cellMm;
            WidthMm = checked(columns * cellMm);
            HeightMm = checked(rows * cellMm);
            CellCount = checked(columns * rows);
        }

        public int Columns { get; }
        public int Rows { get; }
        public int CellMm { get; }
        public int WidthMm { get; }
        public int HeightMm { get; }
        internal int CellCount { get; }

        public bool Contains(GridCell cell) =>
            (uint)cell.Column < (uint)Columns && (uint)cell.Row < (uint)Rows;

        public bool TryGetCell(PositionMm position, out GridCell cell)
        {
            if ((uint)position.X >= (uint)WidthMm || (uint)position.Y >= (uint)HeightMm)
            {
                cell = default;
                return false;
            }

            cell = new GridCell(position.X / CellMm, position.Y / CellMm);
            return true;
        }

        public PositionMm Center(GridCell cell)
        {
            IndexOf(cell);
            return new PositionMm(cell.Column * CellMm + CellMm / 2, cell.Row * CellMm + CellMm / 2);
        }

        internal int IndexOf(GridCell cell)
        {
            if (!Contains(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), "Cell is outside the combat grid.");
            }

            return cell.Row * Columns + cell.Column;
        }

        internal GridCell CellAt(int index) => new GridCell(index % Columns, index / Columns);
    }
}
