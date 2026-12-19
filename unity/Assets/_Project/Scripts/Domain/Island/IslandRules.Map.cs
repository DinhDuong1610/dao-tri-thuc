using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Island
{
    public sealed partial class IslandRules
    {
        private HashSet<GridCell> ReadBlocked(CombatJsonValue standard)
        {
            CombatLayout layout = _combat.StandardLayout;
            var blocked = new HashSet<GridCell>(layout.Structures.Where(item => item.Type is "wall" or "gate")
                .SelectMany(StructureCells.For));
            blocked.UnionWith(layout.SpawnPoints.Select(point => point.Cell));
            blocked.UnionWith(layout.RallyPoints.Select(point => point.Cell));
            foreach (TowerSlot slot in layout.Slots)
            {
                Grid.TryGetCell(slot.Position, out GridCell cell);
                blocked.Add(cell);
            }

            var path = standard.Get("pathWaypointsMm").Array(Pair);
            int width = standard.Get("pathCorridorMm").Int(1);
            for (int y = 0; y < Grid.Rows; y++)
            {
                for (int x = 0; x < Grid.Columns; x++)
                {
                    var cell = new GridCell(x, y);
                    PositionMm center = Grid.Center(cell);
                    for (int i = 1; i < path.Count; i++)
                    {
                        if (InCorridor(center, path[i - 1], path[i], width))
                        {
                            blocked.Add(cell);
                            break;
                        }
                    }
                }
            }

            return blocked;
        }

        // Compare squared distance from the cell center to the nearest point on the segment.
        private static bool InCorridor(PositionMm point, GridCell a, GridCell b, long width)
        {
            long dx = b.Column - a.Column, dy = b.Row - a.Row;
            long x = point.X - a.Column, y = point.Y - a.Row;
            long lengthSquared = dx * dx + dy * dy;
            long projection = x * dx + y * dy;
            if (projection <= 0)
            {
                return 4 * (x * x + y * y) <= width * width;
            }

            if (projection >= lengthSquared)
            {
                x -= dx;
                y -= dy;
                return 4 * (x * x + y * y) <= width * width;
            }

            long cross = x * dy - y * dx;
            return 4 * cross * cross <= width * width * lengthSquared;
        }

        private string? PlacementError(IslandState original, IEnumerable<Building> buildings)
        {
            var occupied = new HashSet<GridCell>();
            foreach (Building item in buildings.Where(item => !item.Stored))
            {
                if (item.Rotation is < 0 or > 3)
                {
                    return "rotation";
                }

                StructurePlacement footprint = Footprint(item);
                if (!StructureCells.Fits(Grid, footprint))
                {
                    return "out_of_bounds";
                }

                GridCell cell = footprint.Cell;
                if (Catalog[item.Type].EdgeOnly && cell.Column != 0 && cell.Row != 0 &&
                    cell.Column + footprint.Width != Grid.Columns && cell.Row + footprint.Height != Grid.Rows &&
                    !StructureCells.For(footprint).Any(tile => _combat.StandardLayout.SpawnPoints.Any(point =>
                        point.IsLanding && System.Math.Abs(tile.Column - point.Cell.Column) +
                        System.Math.Abs(tile.Row - point.Cell.Row) == 1)))
                {
                    return "not_edge";
                }

                // The configured starting barracks overlaps perimeter walls. Preserve unchanged placements only.
                bool unchanged = original.Buildings.Contains(item) && Starting.Buildings.Any(start =>
                    start.Type == item.Type && start.Cell == item.Cell && start.Rotation == item.Rotation);
                foreach (GridCell tile in StructureCells.For(footprint))
                {
                    if (!unchanged && _blocked.Contains(tile))
                    {
                        return "blocked_cell";
                    }

                    if (!occupied.Add(tile))
                    {
                        return "overlap";
                    }
                }
            }

            return null;
        }

        private StructurePlacement Footprint(Building item)
        {
            BuildingType type = Catalog[item.Type];
            bool swap = item.Rotation % 2 != 0;
            return new StructurePlacement(item.Id, item.Type, item.Level, item.Cell!.Value,
                swap ? type.Height : type.Width, swap ? type.Width : type.Height,
                PaidValue: item.Invested == 0 ? null : item.Invested);
        }
    }
}
