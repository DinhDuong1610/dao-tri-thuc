using System.Collections.Generic;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    internal static class StructureCells
    {
        internal static bool Fits(CombatGrid grid, StructurePlacement placement) =>
            grid.Contains(placement.Cell) && placement.Width > 0 && placement.Height > 0 &&
            placement.Width <= grid.Columns - placement.Cell.Column && placement.Height <= grid.Rows - placement.Cell.Row;

        internal static IEnumerable<GridCell> For(StructurePlacement placement)
        {
            for (int row = 0; row < placement.Height; row++)
            {
                for (int col = 0; col < placement.Width; col++)
                {
                    yield return new GridCell(placement.Cell.Column + col, placement.Cell.Row + row);
                }
            }
        }
    }
}
