using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatLayout
    {
        internal CombatLayout(string id, CombatGrid grid, GridCell townHallCell,
            IReadOnlyList<TowerSlot> slots, IReadOnlyList<SpawnPoint> spawnPoints,
            IReadOnlyList<RallyPoint> rallyPoints, IEnumerable<StructurePlacement> structures)
        {
            Id = id;
            Grid = grid;
            TownHallCell = townHallCell;
            Slots = slots;
            SpawnPoints = spawnPoints;
            RallyPoints = rallyPoints;
            Structures = Array.AsReadOnly(structures.OrderBy(structure => structure.Id, StringComparer.Ordinal).ToArray());
        }

        public string Id { get; }
        public CombatGrid Grid { get; }
        public GridCell TownHallCell { get; }
        internal StructurePlacement Hall => new StructurePlacement("town_hall", "town_hall", 1, TownHallCell, 2, 2);
        public IReadOnlyList<TowerSlot> Slots { get; }
        public IReadOnlyList<SpawnPoint> SpawnPoints { get; }
        public IReadOnlyList<RallyPoint> RallyPoints { get; }
        public IReadOnlyList<StructurePlacement> Structures { get; }

        /// <summary>Replaces contest buildings with an island snapshot. Island footprints take priority at the perimeter.</summary>
        public CombatLayout WithIslandStructures(IEnumerable<StructurePlacement> structures)
        {
            if (structures is null)
            {
                throw new ArgumentNullException(nameof(structures));
            }

            StructurePlacement[] buildings = structures.ToArray();
            if (buildings.Any(building => !StructureCells.Fits(Grid, building)))
            {
                throw new ArgumentException("Island structures must fit inside the combat grid.", nameof(structures));
            }

            var occupied = new HashSet<GridCell>(buildings.SelectMany(StructureCells.For));
            if (SpawnPoints.Any(p => occupied.Contains(p.Cell)) || RallyPoints.Any(p => occupied.Contains(p.Cell)))
            {
                throw new ArgumentException("Island structures cannot cover entrances or rally points.", nameof(structures));
            }

            var perimeter = Structures.Where(structure => (structure.Type == "wall" || structure.Type == "gate") &&
                !StructureCells.For(structure).Any(occupied.Contains));
            return new CombatLayout(Id, Grid, TownHallCell, Slots, SpawnPoints, RallyPoints, perimeter.Concat(buildings));
        }
    }

    public sealed record TowerSlot(int Id, PositionMm Position);
    public sealed record SpawnPoint(string Id, GridCell Cell, int SpreadMm, bool IsLanding);
    public sealed record RallyPoint(int Id, GridCell Cell);
    public sealed record StructurePlacement(string Id, string Type, int Level, GridCell Cell, int Width, int Height,
        int? StartingHp = null, bool RuinedAtAttemptStart = false, int? PaidValue = null)
    {
        /// <summary>Converts persistent island damage into a fresh attempt snapshot.</summary>
        public StructurePlacement WithRepairStatus(CombatConfig config, StructureRepairStatus status)
        {
            int maxHp = config.Structures.Single(item => item.Id == Type).GetHp(Level);
            int hp = status switch
            {
                StructureRepairStatus.Intact => maxHp,
                StructureRepairStatus.Damaged => Math.Max(1, maxHp / 2),
                StructureRepairStatus.Ruined => Math.Max(1, maxHp / 4),
                _ => throw new ArgumentOutOfRangeException(nameof(status)),
            };
            return this with { StartingHp = hp, RuinedAtAttemptStart = status == StructureRepairStatus.Ruined };
        }
    }
}
