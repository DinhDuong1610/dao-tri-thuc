using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    internal static class CombatConfigReader
    {
        internal static CombatConfig Read(string json, bool validateMap = true)
        {
            CombatJsonValue root = CombatJsonValue.Parse(json);
            int schema = root.Get("schemaVersion").Int(2, 2);
            int tick = root.Get("tickMs").Int(1);
            CombatJsonValue reinforcement = root.Get("reinforcement");
            CombatJsonValue upgrade = root.Get("upgrade");
            CombatJsonValue squads = root.Get("squads");
            CombatJsonValue repair = root.Get("repair");
            var towers = root.Get("towers").Array(item => new TowerConfig(
                item.Get("id").String(), item.Get("cost").Int(1), item.Get("hp").Int(1), ReadAttack(item.Get("attack"), tick)));
            var squadTypes = squads.Get("types").Array(item => new SquadTypeConfig(
                item.Get("id").String(), item.Get("cost").Int(1), item.Get("robotCount").Int(1), item.Get("hp").Int(1),
                item.Get("speedMmPerS").Int(1), ReadAttack(item.Get("attack"), tick)));
            var squadLimits = squads.Get("maxByBarracksLevel").Array(item => item.Int(1));
            var enemies = root.Get("enemies").Array(item => ReadEnemy(item, tick));
            var waves = root.Get("waves").Array(item => ReadWave(item, tick));
            var structures = root.Get("structures").Array(item => new StructureConfig(
                item.Get("id").String(), item.Get("hpByLevel").Array(level => level.Int(1))));
            var layouts = root.Get("layouts").Array(ReadLayout);
            var baseValue = repair.Get("baseValue").Properties().ToDictionary(item => item.Name, item => item.Int(), StringComparer.Ordinal);

            ValidateRoster(root, "towers", towers.Select(item => item.Id), "bolt_tower", "cannon_tower", "frost_tower");
            ValidateRoster(squads, "types", squadTypes.Select(item => item.Id), "guard_squad", "archer_squad", "cannon_squad", "frost_squad");
            ValidateRoster(root, "enemies", enemies.Select(item => item.Id), "normal", "fast", "tank", "breaker", "flyer");
            ValidateRoster(root, "layouts", layouts.Select(item => item.Id), "standard");
            ValidateRoster(root, "structures", structures.Select(item => item.Id), "wall", "gate");
            if (squadLimits.Count != 3 || structures.Any(item => item.HpByLevel.Count == 0 || !baseValue.ContainsKey(item.Id)))
            {
                throw root.Error("requires three squad limits, at least one HP level per structure and repair.baseValue for every structure type");
            }

            if (enemies.Select(item => item.Code).Distinct().Count() != enemies.Count ||
                enemies.Any(item => !item.Enabled && item.Id != "flyer"))
            {
                throw root.Get("enemies").Error("requires unique codes and enabled ground enemies");
            }

            if (towers.Any(item => item.Attack.CanHitFlyer != (item.Id == "bolt_tower")) ||
                squadTypes.Any(item => item.Attack.CanHitFlyer != (item.Id == "archer_squad")))
            {
                throw root.Error("only bolt_tower and archer_squad must have canHitFlyer");
            }

            if (validateMap)
            {
                ValidateWaves(root.Get("waves"), waves, enemies, layouts);
                ValidateLayouts(root.Get("layouts"), layouts, structures);
            }

            CombatJsonValue flow = root.Get("flow");

            return new CombatConfig(schema, root.Get("configVersion").String(), root.Get("status").String(), tick,
                root.Get("baseHp").Int(1), root.Get("baseHpDisplayMultiplier").Int(1),
                new ReinforcementConfig(reinforcement.Get("initial").Int(), reinforcement.Get("perRequirementMet").Int()),
                new UpgradeConfig(upgrade.Get("cost").Int(1), upgrade.Get("damagePctPerLevel").Int(), upgrade.Get("maxLevel").Int(1, 3)),
                towers, new SquadConfig(squads.Get("aggroMm").Int(1), squads.Get("leashMm").Int(1), squadLimits, squadTypes), enemies, waves, structures,
                flow.Get("wallCellCost").Int(2), flow.Get("buildingCellCost").Int(2),
                flow.Get("hallGuardRadiusMm").Int(1), new RepairConfig(repair.Get("damagedPct").Int(0, 100),
                    repair.Get("ruinedPct").Int(0, 100), repair.Get("maxPerAttempt").Int(1),
                    new ReadOnlyDictionary<string, int>(baseValue)), layouts, root.Optional("watchtowerRangeMm")?.Int(1));
        }

        private static AttackConfig ReadAttack(CombatJsonValue item, int tick) => new AttackConfig(
            item.Get("damage").Int(1), item.Get("rangeMm").Int(1), ReadTime(item.Get("cooldownMs"), tick),
            item.Optional("splashRadiusMm")?.Int(1) ?? 0, item.Optional("armorPiercing")?.Bool() ?? false,
            item.Optional("canHitFlyer")?.Bool() ?? false, item.Optional("slowPct")?.Int(1, 100) ?? 0,
            item.Optional("slowDurationMs") is CombatJsonValue duration ? ReadTime(duration, tick) : 0);

        private static EnemyConfig ReadEnemy(CombatJsonValue item, int tick)
        {
            CombatJsonValue code = item.Get("code");
            string value = code.String();
            if (value.Length != 1)
            {
                throw code.Error("must be a single character");
            }

            return new EnemyConfig(item.Get("id").String(), value[0], item.Get("enabled").Bool(), item.Get("hp").Int(1),
                item.Get("armor").Int(), item.Get("speedMmPerS").Int(1), item.Get("damage").Int(1), item.Get("rangeMm").Int(1),
                ReadTime(item.Get("cooldownMs"), tick), item.Get("aggroMm").Int(), item.Get("buildingAggroMm").Int(),
                item.Get("structureDamagePct").Int(1));
        }

        private static WaveConfig ReadWave(CombatJsonValue item, int tick) => new WaveConfig(item.Get("index").Int(1),
            ReadTime(item.Get("spawnIntervalMs"), tick), item.Get("sequence").String(),
            item.Get("spawnGroups").Array(group => new SpawnGroup(group.Get("spawnPointId").String(), group.Get("count").Int(1),
                group.Optional("boatGroupId")?.String())));

        private static CombatLayout ReadLayout(CombatJsonValue item)
        {
            CombatJsonValue grid = item.Get("grid");
            var board = new CombatGrid(grid.Get("cols").Int(24, 24), grid.Get("rows").Int(14, 14), grid.Get("cellMm").Int(2000, 2000));
            var slots = item.Get("slots").Array(slot =>
            {
                GridCell point = ReadPair(slot.Get("posMm"));
                var position = new PositionMm(point.Column, point.Row);
                if (!board.TryGetCell(position, out _))
                {
                    throw slot.Get("posMm").Error("lies outside the grid");
                }

                return new TowerSlot(slot.Get("id").Int(1), position);
            });
            var spawns = item.Get("spawnPoints").Array(spawn =>
            {
                string kind = spawn.Get("kind").String();
                if (kind != "landing" && kind != "gate")
                {
                    throw spawn.Get("kind").Error("must be gate or landing");
                }

                return new SpawnPoint(spawn.Get("id").String(), ReadCell(spawn.Get("cell"), board),
                    spawn.Get("spreadMm").Int(0, (board.CellMm - 1) / 2), kind == "landing");
            });
            var rallies = item.Get("rallyPoints").Array(rally =>
                new RallyPoint(rally.Get("id").Int(1), ReadCell(rally.Get("cell"), board)));
            var walls = item.Get("wallCells").Array(wall =>
            {
                GridCell cell = ReadCell(wall, board);
                string id = FormattableString.Invariant($"wall-{cell.Column}-{cell.Row}");
                return new StructurePlacement(id, "wall", 1, cell, 1, 1);
            });
            var buildings = item.Get("structures").Array(building =>
            {
                GridCell size = ReadPair(building.Get("footprint"));
                return new StructurePlacement(building.Get("id").String(), building.Get("type").String(),
                    building.Get("level").Int(1), ReadCell(building.Get("cell"), board), size.Column, size.Row);
            });

            if (slots.Count != 5 || slots.Select(slot => slot.Id).Distinct().Count() != slots.Count ||
                rallies.Count != 3 || rallies.Select(rally => rally.Id).Distinct().Count() != rallies.Count ||
                spawns.Count != 3 || spawns.Count(point => point.IsLanding) != 2 || spawns.Select(spawn => spawn.Id).Distinct(StringComparer.Ordinal).Count() != spawns.Count)
            {
                throw item.Error("requires five unique slots, three unique rally points and three unique spawn points");
            }

            return new CombatLayout(item.Get("id").String(), board, ReadCell(item.Get("townHallCell"), board),
                slots, spawns, rallies, walls.Concat(buildings));
        }

        private static GridCell ReadPair(CombatJsonValue item)
        {
            var values = item.Array(value => value.Int());
            if (values.Count != 2)
            {
                throw item.Error("must contain two integers");
            }

            return new GridCell(values[0], values[1]);
        }

        private static GridCell ReadCell(CombatJsonValue item, CombatGrid board)
        {
            GridCell cell = ReadPair(item);
            return board.Contains(cell) ? cell : throw item.Error("lies outside the grid");
        }

        private static int ReadTime(CombatJsonValue item, int tick)
        {
            int value = item.Int(1);
            return value % tick == 0 ? value : throw item.Error($"must be a multiple of tickMs ({tick})");
        }

        private static void ValidateRoster(CombatJsonValue parent, string key, IEnumerable<string> ids, params string[] required)
        {
            var roster = new HashSet<string>(StringComparer.Ordinal);
            if (ids.Any(id => !roster.Add(id)) || required.Any(id => !roster.Contains(id)))
            {
                throw parent.Get(key).Error("requires unique IDs and all of " + string.Join(", ", required));
            }
        }

        private static void ValidateWaves(CombatJsonValue source, IReadOnlyList<WaveConfig> waves,
            IReadOnlyList<EnemyConfig> enemies, IReadOnlyList<CombatLayout> layouts)
        {
            if (!waves.Select(wave => wave.Index).OrderBy(index => index).SequenceEqual(new[] { 1, 2, 3 }))
            {
                throw source.Error("requires waves numbered 1 through 3");
            }

            foreach (WaveConfig wave in waves)
            {
                if (wave.SpawnGroups.Sum(group => (long)group.Count) != wave.Sequence.Length ||
                    wave.Sequence.Any(code => !enemies.Any(enemy => enemy.Code == code && enemy.Enabled)))
                {
                    throw source.Error($"wave {wave.Index} requires one spawn assignment per enabled enemy in its sequence");
                }

                var counts = wave.SpawnGroups.GroupBy(group => group.SpawnPointId)
                    .Select(group => group.Sum(item => item.Count)).ToArray();
                if (counts.Length != 3 || counts.Max() - counts.Min() > 1 || counts.Max() * 5L > wave.Sequence.Length * 2L)
                {
                    throw source.Error($"wave {wave.Index} must balance all three entrances (at most 40% each)");
                }

                var boatIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (SpawnGroup group in wave.SpawnGroups)
                {
                    if (group.BoatGroupId is string boat && (!boatIds.Add(boat) || group.Count < 4 || group.Count > 6))
                    {
                        throw source.Error($"wave {wave.Index} boat groups require unique IDs and 4–6 enemies");
                    }

                    foreach (CombatLayout layout in layouts)
                    {
                        SpawnPoint? point = layout.SpawnPoints.SingleOrDefault(spawn => spawn.Id == group.SpawnPointId);
                        if (point is null || point.IsLanding != (group.BoatGroupId != null))
                        {
                            throw source.Error($"wave {wave.Index} has an invalid spawn point/group '{group.SpawnPointId}' in layout '{layout.Id}'");
                        }
                    }
                }
            }
        }

        private static void ValidateLayouts(CombatJsonValue source, IReadOnlyList<CombatLayout> layouts,
            IReadOnlyList<StructureConfig> structures)
        {
            var byType = structures.ToDictionary(item => item.Id, StringComparer.Ordinal);
            foreach (CombatLayout layout in layouts)
            {
                var occupied = new HashSet<GridCell>(StructureCells.For(layout.Hall));
                if (!StructureCells.Fits(layout.Grid, layout.Hall) ||
                    layout.Slots.Any(slot => !layout.Grid.TryGetCell(slot.Position, out GridCell cell) || !occupied.Add(cell)))
                {
                    throw source.Error("invalid hall or tower footprints");
                }
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (StructurePlacement placement in layout.Structures)
                {
                    if (!ids.Add(placement.Id) || !byType.TryGetValue(placement.Type, out StructureConfig? definition) ||
                        placement.Level > definition.HpByLevel.Count || !StructureCells.Fits(layout.Grid, placement) ||
                        StructureCells.For(placement).Any(cell => !occupied.Add(cell)))
                    {
                        throw source.Error($"layout '{layout.Id}' has an invalid or overlapping structure '{placement.Id}'");
                    }
                }

                var gates = layout.Structures.Where(item => item.Type == "gate").ToArray();
                if (gates.Length != 1 || gates[0].Width != 1 || gates[0].Height != 1 ||
                    layout.SpawnPoints.Any(point =>
                        (point.Cell.Column != 0 && point.Cell.Row != 0 && point.Cell.Column != layout.Grid.Columns - 1 &&
                            point.Cell.Row != layout.Grid.Rows - 1) ||
                        (point.IsLanding ? !occupied.Add(point.Cell) : gates[0].Cell != point.Cell)) ||
                    layout.RallyPoints.Any(point => !occupied.Add(point.Cell)))
                {
                    throw source.Error($"layout '{layout.Id}' has a spawn or rally point on a structure");
                }
            }
        }
    }
}
