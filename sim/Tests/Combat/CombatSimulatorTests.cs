using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Combat
{
    public class CombatSimulatorTests
    {
        private static string ConfigJson() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "combat.json"));

        private static DeployCommand[] Log() => new DeployCommand[]
        {
            new DeployCommand.PlaceTower(1, 2, "bolt_tower"),
            new DeployCommand.UpgradeTower(1, 2),
            new DeployCommand.BuySquad(1, 1, "guard_squad", 2),
            new DeployCommand.SetRallyPoint(1, 1, 3),
            new DeployCommand.UpgradeTower(2, 2),
        };

        [Test]
        public void ReadsRealSchemaTwoConfig()
        {
            CombatConfig config = CombatConfig.Parse(ConfigJson());
            CombatLayout layout = config.StandardLayout;

            Assert.That(config.SchemaVersion, Is.EqualTo(2));
            Assert.That(config.ConfigVersion, Is.EqualTo("1.0.0"));
            Assert.That(config.Waves.Select(wave => wave.Sequence.Length), Is.EqualTo(new[] { 20, 30, 40 }));
            Assert.That(config.Enemies.Single(enemy => enemy.Id == "flyer").Enabled, Is.False);
            Assert.That(config.Enemies.Single(enemy => enemy.Id == "breaker").StructureDamagePct, Is.EqualTo(300));
            Assert.That(config.Squads.MaxByBarracksLevel, Is.EqualTo(new[] { 2, 3, 4 }));
            Assert.That((config.Repair.DamagedPct, config.Repair.RuinedPct, config.Repair.MaxPerAttempt), Is.EqualTo((5, 15, 20)));
            Assert.That((layout.Grid.Columns, layout.Grid.Rows, layout.Grid.CellMm), Is.EqualTo((24, 14, 2000)));
            Assert.That(layout.Slots.Count, Is.EqualTo(5));
            Assert.That(layout.SpawnPoints.Count, Is.EqualTo(3));
            Assert.That(layout.RallyPoints.Count, Is.EqualTo(3));
            Assert.That(layout.Structures.Single(item => item.Type == "barracks").Level, Is.EqualTo(2));
            Assert.That((layout.Slots[0].Position.X, layout.Slots[0].Position.Y), Is.EqualTo((9000, 11000)));
            Assert.Throws<NotSupportedException>(() => ((IList<WaveConfig>)config.Waves).Clear());
        }

        [TestCase("flow", "$.flow")]
        [TestCase("tickMs", "$.tickMs")]
        public void ReportsMissingConfigKeyWithPath(string key, string path)
        {
            JsonObject root = JsonNode.Parse(ConfigJson())!.AsObject();
            Assert.That(root.Remove(key), Is.True);

            var error = Assert.Throws<FormatException>(() => CombatConfig.Parse(root.ToJsonString()));
            Assert.That(error!.Message, Does.Contain(path).And.Contain("Missing required"));
        }

        [Test]
        public void ReportsNestedConfigErrors()
        {
            JsonObject root = JsonNode.Parse(ConfigJson())!.AsObject();
            root["enemies"]![0]!["cooldownMs"] = 1001;

            var error = Assert.Throws<FormatException>(() => CombatConfig.Parse(root.ToJsonString()));
            Assert.That(error!.Message, Does.Contain("$.enemies[0].cooldownMs").And.Contain("multiple"));
        }

        [Test]
        public void EachReplayProducesTheSameHashForOneHundredRuns()
        {
            CombatConfig config = CombatConfig.Parse(ConfigJson());
            DeployCommand[] commands = Log();
            string expected = CombatSimulator.Run(config, config.StandardLayout, 123u, commands, 1).SimHash;

            Assert.That(expected, Does.Match("^[0-9a-f]{64}$"));
            for (int run = 0; run < 100; run++)
            {
                Assert.That(CombatSimulator.Run(config, config.StandardLayout, 123u, commands, 1).SimHash,
                    Is.EqualTo(expected), $"Replay {run + 1}");
            }
        }

        [Test]
        public void AChangeToOneCommandChangesHashEvenWithoutCombat()
        {
            CombatConfig config = CombatConfig.Parse(ConfigJson());
            DeployCommand[] commands = Log();
            CombatWaveResult original = CombatSimulator.Run(config, config.StandardLayout, 123u, commands, 1);
            commands[3] = new DeployCommand.SetRallyPoint(1, 1, 1);
            CombatWaveResult changed = CombatSimulator.Run(config, config.StandardLayout, 123u, commands, 1);

            Assert.That(changed.TownHallHpAfter, Is.EqualTo(original.TownHallHpAfter));
            Assert.That(changed.SimHash, Is.Not.EqualTo(original.SimHash));
        }

        [Test]
        public void HashIgnoresConfigCollectionOrderingAndCommandsForOtherWaves()
        {
            JsonObject root = JsonNode.Parse(ConfigJson())!.AsObject();
            CombatConfig original = CombatConfig.Parse(root.ToJsonString());
            Reverse(root["enemies"]!.AsArray());
            Reverse(root["layouts"]![0]!["structures"]!.AsArray());
            Reverse(root["layouts"]![0]!["wallCells"]!.AsArray());
            CombatConfig reordered = CombatConfig.Parse(root.ToJsonString());

            CombatWaveResult first = CombatSimulator.Run(original, original.StandardLayout, 123u, Log(), 1);
            CombatWaveResult second = CombatSimulator.Run(reordered, reordered.StandardLayout, 123u, Log().Take(4), 1);
            Assert.That(second.SimHash, Is.EqualTo(first.SimHash));
        }

        [Test]
        public void EnemiesArriveDealDamageAndDoNotCountAsKills()
        {
            CombatConfig config = CombatConfig.Parse(ConfigJson());
            CombatWaveResult result = CombatSimulator.Run(config, config.StandardLayout, 123u, Log(), 1);
            WaveConfig wave = config.Waves.Single(item => item.Index == result.WaveIndex);
            int damage = wave.Sequence.Sum(code => config.Enemies.Single(enemy => enemy.Code == code).Damage);

            Assert.That(result.TownHallHpAfter, Is.EqualTo(config.BaseHp - damage));
            Assert.That(result.EnemyKillsByType.Count, Is.EqualTo(config.Enemies.Count));
            Assert.That(result.EnemyKillsByType.Values, Is.All.Zero);
            Assert.That(result.LowestStructureHp["barracks"], Is.EqualTo(100));
            Assert.That(CombatSimulator.Run(config, config.StandardLayout, 123u, Log(), 3).TownHallHpAfter, Is.Zero);
        }

        [Test]
        public void TickSpawnsEachBoatTogetherAndAllocatesIncreasingIds()
        {
            CombatConfig config = CombatConfig.Parse(ConfigJson());
            var state = new CombatState(config, config.StandardLayout, 123u, Log(), 1);
            Assert.That(state.Enemies, Is.Empty);
            Assert.Throws<InvalidOperationException>(() => state.GetResult());
            state.Tick();
            Assert.That(state.TickCount, Is.EqualTo(1));
            Assert.That(state.Enemies.Single().EntityId, Is.GreaterThan(state.Structures.Max(item => item.EntityId)));

            while (state.Enemies.All(enemy => enemy.BoatGroupId is null))
            {
                state.Tick();
            }

            var firstBoat = state.Enemies.Where(enemy => enemy.BoatGroupId == "south_1").ToArray();
            Assert.That(firstBoat.Length, Is.EqualTo(6));
            Assert.That(firstBoat.Select(enemy => enemy.EntityId), Is.EqualTo(Enumerable.Range(firstBoat[0].EntityId, 6)));
        }

        [Test]
        public void StructureAtZeroHpDoesNotBlockItsFootprint()
        {
            CombatConfig config = CombatConfig.Parse(ConfigJson());
            var cell = new GridCell(20, 7);
            CombatLayout standing = config.StandardLayout.WithIslandStructures(
                new[] { new StructurePlacement("house", "house", 1, cell, 1, 2) });
            CombatLayout ruins = config.StandardLayout.WithIslandStructures(
                new[] { new StructurePlacement("house", "house", 1, cell, 1, 2, StartingHp: 0) });
            var commands = Array.Empty<DeployCommand>();
            var source = new GridCell(19, 7);
            var standingState = new CombatState(config, standing, 0, commands, 1);
            var ruinedState = new CombatState(config, ruins, 0, commands, 1);

            Assert.That(standingState.FlowDistanceAt(source), Is.EqualTo(4));
            Assert.That(ruinedState.FlowDistanceAt(source), Is.EqualTo(2));
            Assert.That(ruinedState.Structures.Single(item => item.Placement.Id == "house").LowestHp, Is.Zero);
        }

        [Test]
        public void IslandBuildingAtPerimeterTakesPriorityOverWallCells()
        {
            CombatConfig config = CombatConfig.Parse(ConfigJson());
            var cell = new GridCell(0, 0);
            CombatLayout layout = config.StandardLayout.WithIslandStructures(
                new[] { new StructurePlacement("actual-barracks", "barracks", 1, cell, 2, 2) });
            var state = new CombatState(config, layout, 123u, Log(), 1);

            Assert.That(state.Structures.Single(item => item.Placement.Cell == cell).Placement.Id, Is.EqualTo("actual-barracks"));
            Assert.That(state.Structures.Any(item => item.Placement.Id == "wall-0-2"), Is.True);
        }

        private static void Reverse(JsonArray items)
        {
            JsonNode?[] reversed = items.Reverse().ToArray();
            items.Clear();
            foreach (JsonNode? item in reversed)
            {
                items.Add(item);
            }
        }
    }
}
