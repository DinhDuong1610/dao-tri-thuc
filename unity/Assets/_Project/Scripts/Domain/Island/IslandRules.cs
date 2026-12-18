using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Economy;

namespace DaoTriThuc.Domain.Island
{
    public sealed record BuildingType(string Type, string Category, int Width, int Height, int Max, bool Movable,
        bool Storable, bool EdgeOnly, IReadOnlyDictionary<int, int> Costs, int DamagePctPerLevel,
        int MinTownHallLevel = 1, string? RequiresAdjacentBuilding = null);

    public sealed partial class IslandRules
    {
        private readonly CombatConfig _combat;
        private readonly HashSet<GridCell> _blocked;
        private readonly IReadOnlyList<int> _thresholds;
        private readonly bool _capLevels;

        public string ConfigVersion { get; }
        public IReadOnlyDictionary<string, BuildingType> Catalog { get; }
        public IslandState Starting { get; }
        public CombatGrid Grid => _combat.StandardLayout.Grid;
        private static bool ShareEdge(StructurePlacement a, StructurePlacement b)
        {
            int overlapX = Math.Min(a.Cell.Column + a.Width, b.Cell.Column + b.Width) - Math.Max(a.Cell.Column, b.Cell.Column);
            int overlapY = Math.Min(a.Cell.Row + a.Height, b.Cell.Row + b.Height) - Math.Max(a.Cell.Row, b.Cell.Row);
            return (overlapX == 0 && overlapY > 0) || (overlapY == 0 && overlapX > 0);
        }

        public int IslandLevel(IslandState state) => _thresholds.Count(value => state.BuildScore >= value);

        public static IslandRules Parse(string islandJson, string combatJson) =>
            new IslandRules(CombatJsonValue.Parse(islandJson), combatJson);

        private IslandRules(CombatJsonValue root, string combatJson)
        {
            root.Get("schemaVersion").Int(1, 1);
            ConfigVersion = root.Get("configVersion").String();
            _combat = CombatConfig.Parse(combatJson);
            CombatJsonValue grid = root.Get("grid");
            grid.Get("cols").Int(Grid.Columns, Grid.Columns);
            grid.Get("rows").Int(Grid.Rows, Grid.Rows);
            grid.Get("cellMm").Int(Grid.CellMm, Grid.CellMm);
            _capLevels = root.Get("buildingLevelCappedByTownHall").Bool();
            _thresholds = root.Get("islandLevelThresholds").Array(value => value.Int());
            Catalog = new ReadOnlyDictionary<string, BuildingType>(root.Get("catalog").Array(ReadType)
                .ToDictionary(item => item.Type, StringComparer.Ordinal));
            Starting = new IslandState(0, root.Get("starting").Array(item =>
            {
                string type = item.Get("type").String();
                return new Building(type, type, item.Get("level").Int(1), Pair(item.Get("cell")),
                    item.Get("rotation").Int(0, 3), 0);
            }));
            CombatJsonValue standard = CombatJsonValue.Parse(combatJson).Get("layouts")
                .Array(item => item).Single(item => item.Get("id").String() == "standard");
            _blocked = ReadBlocked(standard);
        }

        private static GridCell Pair(CombatJsonValue value)
        {
            var pair = value.Array(item => item.Int());
            return pair.Count == 2 ? new GridCell(pair[0], pair[1]) : throw value.Error("expected a pair");
        }

        private static BuildingType ReadType(CombatJsonValue item)
        {
            GridCell size = Pair(item.Get("footprint"));
            var levels = item.Get("levels").Array(level => (Level: level.Get("level").Int(1), Cost: level.Get("cost").Int()));
            if (size.Column == 0 || size.Row == 0)
            {
                throw item.Error("empty footprint");
            }

            return new BuildingType(item.Get("type").String(), item.Get("category").String(), size.Column, size.Row,
                item.Get("max").Int(1), item.Get("movable").Bool(), item.Get("storable").Bool(),
                item.Optional("edgeOnly")?.Bool() ?? false,
                new ReadOnlyDictionary<int, int>(levels.ToDictionary(level => level.Level, level => level.Cost)),
                item.Optional("effect")?.Get("damagePctPerLevel").Int() ?? 0,
                item.Optional("minTownHallLevel")?.Int(1) ?? 1, item.Optional("requiresAdjacentBuilding")?.String());
        }

        public IslandPreview Preview(IslandState state, Wallet wallet, int expectedVersion, IslandCommand command)
        {
            int cost = 0;
            IslandPreview Reject(string error, string? reason = null) => new IslandPreview(state, wallet, cost, error, reason);
            if (state.Version != expectedVersion)
            {
                return Reject("VERSION_CONFLICT");
            }

            var next = state.Buildings.ToList();
            if (command is Build build)
            {
                if (!Catalog.TryGetValue(build.Type, out BuildingType? type) || next.Any(item => item.Id == build.Id) ||
                    string.IsNullOrWhiteSpace(build.Id))
                {
                    return Reject("INVALID_BUILDING");
                }

                if (next.Count(item => item.Type == build.Type) >= type.Max || !type.Costs.TryGetValue(1, out cost))
                {
                    return Reject("LIMIT_REACHED");
                }

                if (type.MinTownHallLevel > 1 && next.Single(item => item.Type == "town_hall").Level < type.MinTownHallLevel)
                {
                    return Reject("LEVEL_CAP");
                }

                next.Add(new Building(build.Id, build.Type, 1, build.Cell, build.Rotation, cost));
            }
            else if (command is SaveLayout layout)
            {
                if (layout.Placements.Count != next.Count(item => !item.Stored) ||
                    layout.Placements.Select(item => item.Id).Distinct().Count() != layout.Placements.Count)
                {
                    return Reject("INVALID_LAYOUT");
                }

                foreach (Placement place in layout.Placements)
                {
                    int index = next.FindIndex(item => item.Id == place.Id && !item.Stored);
                    if (index < 0)
                    {
                        return Reject("INVALID_LAYOUT");
                    }

                    Building old = next[index];
                    next[index] = old with { Cell = place.Cell, Rotation = place.Rotation };
                    if (!Catalog[old.Type].Movable && old != next[index])
                    {
                        return Reject("NOT_MOVABLE");
                    }
                }
            }
            else
            {
                string id = command switch
                {
                    Upgrade upgrade => upgrade.Id,
                    Store store => store.Id,
                    PlaceStored place => place.Placement.Id,
                    Repair repair => repair.Id,
                    _ => throw new ArgumentOutOfRangeException(nameof(command)),
                };
                int index = next.FindIndex(item => item.Id == id);
                if (index < 0)
                {
                    return Reject("INVALID_BUILDING");
                }

                Building old = next[index];
                BuildingType type = Catalog[old.Type];
                switch (command)
                {
                    case Upgrade:
                        if (old.Status != StructureRepairStatus.Intact)
                        {
                            return Reject("REPAIR_REQUIRED");
                        }

                        if (!type.Costs.TryGetValue(old.Level + 1, out cost))
                        {
                            return Reject("MAX_LEVEL");
                        }

                        if (_capLevels && old.Type != "town_hall" && old.Level >= next.Single(item => item.Type == "town_hall").Level)
                        {
                            return Reject("LEVEL_CAP");
                        }

                        next[index] = old with { Level = old.Level + 1, Invested = checked(old.Invested + cost) };
                        break;
                    case Store:
                        if (!type.Storable || old.Stored)
                        {
                            return Reject("NOT_STORABLE");
                        }

                        next[index] = old with { Cell = null };
                        break;
                    case PlaceStored restore:
                        if (!old.Stored)
                        {
                            return Reject("NOT_STORED");
                        }

                        next[index] = old with { Cell = restore.Placement.Cell, Rotation = restore.Placement.Rotation };
                        break;
                    case Repair:
                        if (old.Status == StructureRepairStatus.Intact)
                        {
                            return Reject("NOT_DAMAGED");
                        }

                        cost = old.RepairCost;
                        next[index] = old with { Status = StructureRepairStatus.Intact, RepairCost = 0 };
                        break;
                }
            }

            if (command is Build or PlaceStored or SaveLayout && PlacementError(state, next) is string reason)
            {
                return Reject("INVALID_PLACEMENT", reason);
            }

            if (command is Build or PlaceStored or SaveLayout or Store)
            {
                foreach (Building item in next.Where(item => !item.Stored))
                {
                    string? required = Catalog[item.Type].RequiresAdjacentBuilding;
                    if (required != null && !next.Any(other => !other.Stored && other.Type == required &&
                        ShareEdge(Footprint(item), Footprint(other))))
                    {
                        return Reject("MISSING_PREREQUISITE", required);
                    }
                }
            }

            return cost > wallet.Materials ? Reject("INSUFFICIENT_MATERIALS") :
                new IslandPreview(new IslandState(checked(state.Version + 1), next), wallet.PreviewDelta(-cost), cost);
        }
    }
}
