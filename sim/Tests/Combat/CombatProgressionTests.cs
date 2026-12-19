using System;
using System.Diagnostics;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using NUnit.Framework;
using static DaoTriThuc.Tests.Combat.CombatFixture;

namespace DaoTriThuc.Tests.Combat
{
    public class CombatProgressionTests
    {
        [Test]
        public void DestroyedTowerStaysOffUntilNextWaveThenHealsWithItsLevel()
        {
            CombatConfig config = Arena("nn", root =>
            {
                root["towers"]![0]!["hp"] = 2;
                root["enemies"]![0]!["buildingAggroMm"] = 1500;
                root["enemies"]![0]!["hp"] = 10;
                root["waves"]![0]!["spawnIntervalMs"] = 100;
            });
            var state = new CombatState(config, config.StandardLayout, 1, new DeployCommand[]
            {
                new DeployCommand.PlaceTower(1, 1, "bolt_tower"), new DeployCommand.UpgradeTower(1, 1),
                new DeployCommand.PlaceTower(1, 2, "cannon_tower"),
            }, 1, new CombatAttemptOptions(12));
            state.Tick();
            Assert.That(state.Towers[0].Hp, Is.Zero);
            Assert.That(state.IsFinished, Is.False);
            CombatWaveResult result = Finish(state);
            Assert.That(result.Won, Is.True);
            Assert.That(state.Towers[0].Hp, Is.Zero);
            Assert.That(result.EnemyKillsByType["normal"], Is.EqualTo(2));

            CombatState next = state.StartNextWave(Array.Empty<DeployCommand>(), reinforcementGranted: 3);
            Assert.That((next.Towers[0].Hp, next.Towers[0].Level, next.Towers[0].EntityId, next.ReinforcementRemaining),
                Is.EqualTo((2, 2, state.Towers[0].EntityId, 5)));
            Assert.That(state.Towers[0].Hp, Is.Zero);
        }

        [Test]
        public void SurvivorsRefillAndFallenRobotsDoNotRespawnAfterRallyChange()
        {
            CombatConfig config = Arena("bn", root =>
            {
                root["layouts"]![0]!["townHallCell"] = Pair(11, 7);
                root["enemies"]![0]!["rangeMm"] = 3000;
                root["enemies"]![3]!["rangeMm"] = 3000;
                root["enemies"]![3]!["damage"] = 20;
                root["towers"]![0]!["attack"]!["damage"] = 100;
                root["towers"]![0]!["attack"]!["cooldownMs"] = 50;
            });
            var state = new CombatState(config, config.StandardLayout, 1, new DeployCommand[]
            {
                new DeployCommand.PlaceTower(1, 1, "bolt_tower"), new DeployCommand.BuySquad(1, 7, "archer_squad", 1),
            }, 1, new CombatAttemptOptions(7));

            CombatWaveResult result = Finish(state);
            Assert.That(result.Won, Is.True);
            Assert.That(result.RobotsAliveBySquad[7], Is.EqualTo(2));
            Assert.That(state.Squads[0].Robots.Select(robot => robot.Hp), Is.EquivalentTo(new[] { 0, 16, 18 }));

            CombatState next = state.StartNextWave(new[] { new DeployCommand.SetRallyPoint(2, 7, 3) });
            Assert.That(next.Squads[0].RallyPoint.Id, Is.EqualTo(3));
            Assert.That(next.Squads[0].Robots.Select(robot => robot.Hp), Is.EquivalentTo(new[] { 0, 18, 18 }));
            Assert.That(next.Squads[0].Robots.Select(robot => robot.EntityId),
                Is.EqualTo(state.Squads[0].Robots.Select(robot => robot.EntityId)));
            Assert.That(next.ReinforcementRemaining, Is.Zero);
        }

        [Test]
        public void BarracksDestroyedInOneWaveStaysRuinedAndNewSquadSpawnsAtHall()
        {
            CombatConfig config = Arena("b", root =>
            {
                root["enemies"]![3]!["rangeMm"] = 1200;
                root["layouts"]![0]!["slots"]![0]!["posMm"] = Pair(25_000, 15_000);
                root["towers"]![0]!["attack"]!["damage"] = 100;
            });
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("barracks", "barracks", 2, new GridCell(10, 6), 1, 1, StartingHp: 9),
            });
            var state = new CombatState(config, layout, 1, new[] { new DeployCommand.PlaceTower(1, 1, "bolt_tower") },
                1, new CombatAttemptOptions(3, StartingTownHallHp: 50));

            CombatWaveResult result = Finish(state);
            Assert.That(result.Won, Is.True);
            Assert.That(result.LowestStructureHp["barracks"], Is.Zero);
            var buy = new DeployCommand.BuySquad(2, 1, "guard_squad", 1);
            var rejection = Assert.Throws<CombatDeploymentException>(() => state.StartNextWave(new[] { buy }));
            Assert.That(rejection!.Code, Is.EqualTo("insufficient_reinforcement"));

            CombatState next = state.StartNextWave(new[] { buy }, reinforcementGranted: 4);
            PositionMm hall = layout.Grid.Center(new GridCell(21, 5));
            Assert.That(next.Squads[0].Robots.Select(robot => (robot.Position.X, robot.Position.Y)), Is.All.EqualTo((hall.X, hall.Y)));
            Assert.That(next.Structures[0].Hp, Is.Zero);
            Assert.That(next.TownHallHp, Is.EqualTo(50));
        }

        [Test]
        public void FortyEnemiesWithTwentyRobotsReplayOneHundredTimes()
        {
            var (config, layout, commands) = CrowdScenario();
            var state = new CombatState(config, layout, 846u, commands, 3, new CombatAttemptOptions(16));
            state.Tick();
            Assert.That(state.Squads.SelectMany(squad => squad.Robots).Select(robot => robot.EntityId).Distinct().Count(),
                Is.EqualTo(20));
            Until(state, () => state.Enemies.Count == 40, maxTicks: 40);
            Assert.That(state.Squads.Sum(squad => squad.Robots.Count(robot => robot.Hp > 0)), Is.EqualTo(20));
            Assert.That(state.Enemies.Count(enemy => enemy.Type.Id == "flyer"), Is.EqualTo(4));
            string expected = Finish(state).SimHash;
            Assert.That(expected, Does.Match("^[0-9a-f]{64}$"));

            var durations = new double[100];
            for (int run = 0; run < durations.Length; run++)
            {
                var timer = Stopwatch.StartNew();
                CombatWaveResult result = CombatSimulator.Run(config, layout, 846u, commands, 3, new CombatAttemptOptions(16));
                timer.Stop();
                durations[run] = timer.Elapsed.TotalMilliseconds;
                Assert.That(result.SimHash, Is.EqualTo(expected), $"Replay {run + 1}");
            }

            Array.Sort(durations);
            TestContext.Out.WriteLine($"40 enemies / 20 robots, 100/100: min {durations[0]:F2} ms, median {durations[50]:F2} ms, max {durations[99]:F2} ms.");
#if !DEBUG
            Assert.That(durations[50], Is.LessThan(200));
#endif
        }

        private static (CombatConfig Config, CombatLayout Layout, DeployCommand[] Commands) CrowdScenario()
        {
            var root = ReadConfig();
            root["squads"]!["types"]![0]!["robotCount"] = 5;
            root["waves"]![2]!["spawnIntervalMs"] = 50;
            CombatConfig config = CombatConfig.Parse(root.ToJsonString());
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("barracks", "barracks", 3, new GridCell(20, 9), 1, 1),
            });
            DeployCommand[] commands = Enumerable.Range(1, 4).Select(id => (DeployCommand)new DeployCommand.BuySquad(3, id, "guard_squad", 3)).ToArray();
            return (config, layout, commands);
        }
    }
}
