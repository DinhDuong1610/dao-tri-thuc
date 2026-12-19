using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using NUnit.Framework;
using static DaoTriThuc.Tests.Combat.CombatFixture;

namespace DaoTriThuc.Tests.Combat
{
    public class CombatNavigationTests
    {
        [Test]
        public void RejectsInteriorSpawnAndUnbalancedAssignments()
        {
            var root = ReadConfig();
            var layout = CombatConfig.Parse(root.ToJsonString()).StandardLayout;
            foreach (var cell in layout.SpawnPoints.Select(p => p.Cell).Concat(layout.RallyPoints.Select(p => p.Cell)))
                Assert.Throws<ArgumentException>(() => layout.WithIslandStructures(new[]
                {
                    new StructurePlacement("h", "house", 1, cell, 1, 1),
                }));
            root["layouts"]![0]!["spawnPoints"]![1]!["cell"] = Pair(8, 1);
            Assert.Throws<FormatException>(() => CombatConfig.Parse(root.ToJsonString()));
            root = ReadConfig();
            var groups = root["waves"]![0]!["spawnGroups"]!;
            groups[0]!["count"] = 8;
            groups[1]!["count"] = 5;
            Assert.Throws<FormatException>(() => CombatConfig.Parse(root.ToJsonString()));
        }

        [Test]
        public void GuardLeavesRallyToChaseAndReturnsBeforeNextSpawn()
        {
            var config = Arena("nn", root =>
            {
                root["waves"]![0]!["spawnIntervalMs"] = 30000;
                root["layouts"]![0]!["rallyPoints"]![0]!["cell"] = Pair(13, 7);
                root["enemies"]![0]!["speedMmPerS"] = 1;
            });
            var layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("b", "barracks", 1, new GridCell(13, 8), 1, 1),
            });
            var state = new CombatState(config, layout, 42, new[] { new DeployCommand.BuySquad(1, 1, "guard_squad", 1) }, 1);
            var robot = state.Squads[0].Robots[0];
            var rally = layout.Grid.Center(state.Squads[0].RallyPoint.Cell);
            Assert.That(robot.Position, Is.EqualTo(rally));
            state.Tick();
            Assert.That(robot.Position.X, Is.LessThan(rally.X));
            Until(state, () => state.Enemies.Count == 0 && robot.Position.Equals(rally), 599);
        }

        [TestCase("standard")]
        [TestCase("starter")]
        [TestCase("typical")]
        [TestCase("entrances")]
        public void AllWavesRespectFootprintsAndGuardPriority(string map)
        {
            var root = ReadConfig();
            Run(CombatConfig.Parse(root.ToJsonString()), false);
            // Flyers deliberately ignore the guard. Replay without them to isolate every ground hit.
            foreach (var wave in root["waves"]!.AsArray())
                wave!["sequence"] = wave["sequence"]!.GetValue<string>().Replace('a', 'n');
            Run(CombatConfig.Parse(root.ToJsonString()), true);

            void Run(CombatConfig config, bool groundOnly)
            {
                var standard = config.StandardLayout;
                var layout = map switch
                {
                    "standard" => standard,
                    "starter" => standard.WithIslandStructures(new[]
                    {
                        new StructurePlacement("b", "barracks", 1, new GridCell(0, 0), 2, 2),
                        new StructurePlacement("s", "storage", 1, new GridCell(2, 7), 2, 1),
                    }),
                    "entrances" => standard.WithIslandStructures(new[]
                    {
                        new StructurePlacement("dock", "dock", 1, new GridCell(8, 1), 1, 2),
                        new StructurePlacement("h", "house", 1, new GridCell(19, 12), 1, 1),
                        new StructurePlacement("w", "workshop", 1, new GridCell(1, 3), 2, 2),
                    }),
                    _ => standard.WithIslandStructures(new[]
                    {
                        new StructurePlacement("b", "barracks", 2, new GridCell(3, 9), 2, 2),
                        new StructurePlacement("s", "storage", 1, new GridCell(2, 7), 2, 1),
                        new StructurePlacement("w", "workshop", 1, new GridCell(12, 3), 2, 2),
                        new StructurePlacement("l", "library", 1, new GridCell(18, 9), 2, 2),
                        new StructurePlacement("h", "house", 1, new GridCell(16, 6), 1, 1),
                        new StructurePlacement("t", "watchtower", 1, new GridCell(19, 6), 1, 1),
                    }),
                };
                foreach (var wave in config.Waves)
                {
                    var counts = wave.SpawnGroups.GroupBy(g => g.SpawnPointId).Select(g => g.Sum(x => x.Count)).ToArray();
                    Assert.That(counts.Length, Is.EqualTo(3));
                    Assert.That(counts.Max() - counts.Min(), Is.LessThanOrEqualTo(1));
                    Assert.That(counts.Max() * 5, Is.LessThanOrEqualTo(wave.Sequence.Length * 2));
                    var state = new CombatState(config, layout, 42, new DeployCommand[]
                    {
                        new DeployCommand.BuySquad(wave.Index, 1, "guard_squad", 3),
                        new DeployCommand.PlaceTower(wave.Index, 5, "bolt_tower"),
                    }, wave.Index, new CombatAttemptOptions(10));
                    CheckTicks(state, groundOnly || wave.Index == 1);
                }
            }
        }

        private static void CheckTicks(CombatState state, bool checkHall)
        {
            var layout = state.Layout;
            var grid = layout.Grid;
            var history = new Dictionary<int, PositionMm>();
            var solid = new HashSet<GridCell>(StructureCells.For(layout.Hall));
            foreach (var slot in layout.Slots) solid.Add(Cell(slot.Position));
            var buildings = state.Structures.Where(s => s.Placement.Type != "gate")
                .SelectMany(s => StructureCells.For(s.Placement).Select(c => (Cell: c, Structure: s)))
                .ToDictionary(x => x.Cell, x => x.Structure);
            var hall = new CombatStructure(0, layout.Hall, state.Config.BaseHp, grid);
            var guards = state.Structures.Where(s => s.Placement.Type is not ("wall" or "gate") &&
                Near(s.NearestPoint(hall.Position))).ToArray();
            var towers = state.Towers.Where(t => Near(t.NearestPoint(hall.Position))).ToArray();
            foreach (var robot in state.Squads[0].Robots) Check(robot);
            while (!state.IsFinished && state.TickCount < 15000)
            {
                int hp = state.TownHallHp;
                bool guarded = guards.Any(s => s.Hp > 0) || towers.Any(t => t.Hp > 0);
                state.Tick();
                if (checkHall && guarded && state.TownHallHp != hp) Assert.Fail($"Guard bypassed at {state.TickCount}");
                foreach (var enemy in state.Enemies)
                {
                    if (!history.ContainsKey(enemy.EntityId))
                    {
                        var cell = Cell(enemy.Position);
                        if (cell != layout.SpawnPoints.Single(p => p.Id == enemy.SpawnPointId).Cell ||
                            (cell.Column != 0 && cell.Row != 0 && cell.Column != grid.Columns - 1 && cell.Row != grid.Rows - 1))
                            Assert.Fail($"Invalid spawn at {state.TickCount}");
                    }
                    if (enemy.Type.Id != "flyer") Check(enemy);
                    else history[enemy.EntityId] = enemy.Position;
                }
                foreach (var robot in state.Squads[0].Robots) Check(robot);
            }
            Assert.That(state.IsFinished, Is.True, $"Stalled wave {state.WaveIndex}");

            GridCell Cell(PositionMm point)
            {
                if (!grid.TryGetCell(point, out var cell)) Assert.Fail("Outside grid");
                return cell;
            }

            bool Near(PositionMm point)
            {
                var edge = hall.NearestPoint(point);
                long x = edge.X - point.X, y = edge.Y - point.Y, radius = state.Config.HallGuardRadiusMm;
                return x * x + y * y <= radius * radius;
            }

            void Check(CombatUnit unit)
            {
                var pos = unit.Position;
                var cell = Cell(pos);
                if (solid.Contains(cell) || (buildings.TryGetValue(cell, out var structure) && structure.Hp > 0))
                    Assert.Fail($"Blocked cell at tick {state.TickCount}, unit {unit.EntityId}");
                if (history.TryGetValue(unit.EntityId, out var old) && old.X != pos.X && old.Y != pos.Y)
                    Assert.Fail($"Diagonal at tick {state.TickCount}, unit {unit.EntityId}");
                history[unit.EntityId] = pos;
            }
        }
    }
}
