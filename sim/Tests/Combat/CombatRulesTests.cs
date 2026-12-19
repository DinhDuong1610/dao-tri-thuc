using System;
using System.Linq;
using System.Text.Json.Nodes;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using NUnit.Framework;
using static DaoTriThuc.Tests.Combat.CombatFixture;

namespace DaoTriThuc.Tests.Combat
{
    public class CombatRulesTests
    {
        private static readonly CombatAttemptOptions _funded = new CombatAttemptOptions(100);

        [TestCase("bolt_tower", true)]
        [TestCase("cannon_tower", false)]
        [TestCase("frost_tower", false)]
        [TestCase("guard_squad", false)]
        [TestCase("archer_squad", true)]
        [TestCase("cannon_squad", false)]
        [TestCase("frost_squad", false)]
        public void OnlyBoltsAndArchersCanKillFlyers(string type, bool canHit)
        {
            CombatConfig config = Arena("a", root => root["layouts"]![0]!["townHallCell"] = Pair(12, 7));
            DeployCommand command = type.EndsWith("_tower", StringComparison.Ordinal)
                ? new DeployCommand.PlaceTower(1, 1, type)
                : new DeployCommand.BuySquad(1, 1, type, 1);
            CombatWaveResult result = Finish(Start(config, command));
            Assert.That(result.Won, Is.EqualTo(canHit));
            Assert.That(result.EnemyKillsByType["flyer"], Is.EqualTo(canHit ? 1 : 0));
        }

        [Test]
        public void FlyerCrossesWallWatchtowerAndGuardsWithoutGroundContact()
        {
            CombatConfig config = Arena("a");
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("wall", "wall", 1, new GridCell(11, 7), 1, 1),
                new StructurePlacement("watch", "watchtower", 1, new GridCell(12, 7), 1, 1),
            });
            var state = new CombatState(config, layout, 1, new DeployCommand[]
            {
                new DeployCommand.BuySquad(1, 1, "guard_squad", 1),
                new DeployCommand.PlaceTower(1, 1, "frost_tower"),
            }, 1, _funded);

            while (state.TownHallHp == config.BaseHp && state.TickCount < 250)
            {
                state.Tick();
                CombatEnemy flyer = state.Enemies.Single();
                Assert.That((flyer.Position.X, flyer.Position.Y), Is.EqualTo((21_000 + 110 * (int)state.TickCount, 15_000)));
                Assert.That(flyer.Hp, Is.EqualTo(flyer.MaxHp));
            }

            Assert.That(state.TownHallHp, Is.LessThan(config.BaseHp));
            Assert.That(state.Structures.All(item => item.Hp == item.MaxHp), Is.True);
            Assert.That(state.Squads.Single().Robots.All(robot => robot.Hp == robot.MaxHp), Is.True);
            Assert.That(state.Towers.Single().Hp, Is.EqualTo(state.Towers.Single().MaxHp));
        }

        [Test]
        public void CannonSkipsFlyerAndSplashOnlyHitsGround()
        {
            var state = Start(Arena("an"), new DeployCommand.PlaceTower(1, 1, "cannon_tower"));
            state.Tick();
            state.Tick();
            CombatEnemy flyer = state.Enemies.Single(enemy => enemy.Type.Id == "flyer");
            CombatEnemy normal = state.Enemies.Single(enemy => enemy.Type.Id == "normal");
            Assert.That(flyer.Hp, Is.EqualTo(flyer.MaxHp));
            Assert.That(normal.Hp, Is.LessThan(normal.MaxHp));
        }

        [Test]
        public void PlacesAndUpgradesTowerWithLevelBonusAndCooldown()
        {
            CombatConfig config = Arena("t");
            CombatState state = Start(config, new DeployCommand.PlaceTower(1, 1, "bolt_tower"),
                new DeployCommand.UpgradeTower(1, 1), new DeployCommand.UpgradeTower(1, 1));

            Assert.That((state.Towers.Single().Level, state.Towers.Single().Hp, state.ReinforcementRemaining), Is.EqualTo((3, 70, 91)));
            state.Tick();
            Assert.That(state.Enemies.Single().Hp, Is.EqualTo(34)); // 10 * 2 - 4 armor
            for (int i = 1; i < 16; i++)
            {
                state.Tick();
            }

            Assert.That(state.Enemies.Single().Hp, Is.EqualTo(34));
            state.Tick();
            Assert.That(state.Enemies.Single().Hp, Is.EqualTo(18));
            Assert.That(Finish(state).EnemyKillsByType["tank"], Is.EqualTo(1));
        }

        [Test]
        public void WorkshopBonusUsesAttemptSnapshotAndContestUsesZero()
        {
            CombatConfig config = Arena("t");
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("workshop", "workshop", 1, new GridCell(1, 1), 1, 1),
            });
            var commands = new DeployCommand[] { new DeployCommand.PlaceTower(1, 1, "bolt_tower"), new DeployCommand.UpgradeTower(1, 1) };
            var normal = new CombatState(config, layout, 1, commands, 1, new CombatAttemptOptions(6, WorkshopPct: 25));
            var contest = new CombatState(config, layout, 1, commands, 1, new CombatAttemptOptions(6, WorkshopPct: 25, IsContest: true));
            normal.Tick();
            contest.Tick();

            Assert.That(normal.Enemies.Single().Hp, Is.EqualTo(36)); // floor(10 * 1.25 * 1.5) - 4
            Assert.That(contest.Enemies.Single().Hp, Is.EqualTo(39));
            Assert.That(contest.Layout, Is.SameAs(config.StandardLayout));
        }

        [Test]
        public void RuinedWorkshopAtAttemptStartDisablesBonusButDestructionDuringWaveKeepsIt()
        {
            CombatConfig config = Arena("b", root =>
            {
                root["enemies"]![3]!["rangeMm"] = 1200;
                root["layouts"]![0]!["slots"]![0]!["posMm"] = Pair(25_000, 15_000);
                root["towers"]![0]!["attack"]!["damage"] = 30;
            });
            var damaged = new StructurePlacement("workshop", "workshop", 1, new GridCell(10, 6), 1, 1, StartingHp: 9);
            var ruined = damaged with { StartingHp = null, RuinedAtAttemptStart = true };
            var command = new DeployCommand.PlaceTower(1, 1, "bolt_tower");
            var options = new CombatAttemptOptions(3, WorkshopPct: 25);
            var running = new CombatState(config, config.StandardLayout.WithIslandStructures(new[] { damaged }),
                1, new[] { command }, 1, options);
            Assert.That(Finish(running).LowestStructureHp["workshop"], Is.Zero);
            CombatState next = running.StartNextWave(Array.Empty<DeployCommand>());
            Assert.That(next.WorkshopPct, Is.EqualTo(25));

            var newAttempt = new CombatState(config, config.StandardLayout.WithIslandStructures(new[] { ruined }),
                1, new[] { command }, 1, options);
            Assert.That(newAttempt.Structures[0].Hp, Is.EqualTo(17));
            Assert.That(newAttempt.WorkshopPct, Is.Zero);
        }

        [Test]
        public void ArmorReducesSingleShotToOneAndCannonPiercesAllSplashVictims()
        {
            CombatConfig config = Arena("tttt", root =>
            {
                root["enemies"]![2]!["armor"] = 40;
                root["layouts"]![0]!["spawnPoints"]![1]!["cell"] = Pair(10, 7);
                root["layouts"]![0]!["spawnPoints"]![1]!["spreadMm"] = 0;
                root["waves"]![0]!["spawnGroups"] = Boat();
            });
            CombatState bolt = Start(config, new DeployCommand.PlaceTower(1, 1, "bolt_tower"));
            CombatState cannon = Start(config, new DeployCommand.PlaceTower(1, 1, "cannon_tower"));
            bolt.Tick();
            cannon.Tick();

            Assert.That(bolt.Enemies.Select(enemy => enemy.Hp), Is.EquivalentTo(new[] { 49, 50, 50, 50 }));
            Assert.That(cannon.Enemies.Select(enemy => enemy.Hp), Is.All.EqualTo(38));
        }

        [Test]
        public void SlowRefreshesWithoutStackingAndExpires()
        {
            CombatConfig config = Arena("t", root =>
            {
                root["towers"]![2]!["attack"]!["slowDurationMs"] = 150;
                root["towers"]![2]!["attack"]!["cooldownMs"] = 100;
                root["towers"]![2]!["attack"]!["rangeMm"] = 1120;
                root["enemies"]![2]!["buildingAggroMm"] = 0;
                root["enemies"]![2]!["speedMmPerS"] = 1000;
                root["layouts"]![0]!["slots"]![0]!["posMm"] = Pair(19_990, 15_010);
                root["layouts"]![0]!["slots"]![1]!["posMm"] = Pair(19_990, 15_010);
            });
            CombatState state = Start(config, new DeployCommand.PlaceTower(1, 1, "frost_tower"),
                new DeployCommand.PlaceTower(1, 2, "frost_tower"));
            state.Tick();
            CombatEnemy enemy = state.Enemies.Single();
            Assert.That((enemy.SlowPct, enemy.SlowUntilTick, enemy.Hp), Is.EqualTo((50, 4L, 48)));
            int before = enemy.Position.X;

            state.Tick();
            Assert.That(enemy.Position.X - before, Is.EqualTo(25));
            state.Tick();
            Assert.That((enemy.SlowPct, enemy.SlowUntilTick), Is.EqualTo((50, 6L)));
            Until(state, () => enemy.SlowPct == 0);
            before = enemy.Position.X;
            state.Tick();
            Assert.That(enemy.Position.X - before, Is.EqualTo(50));
        }

        [Test]
        public void TowerPrefersFlowBeforeDistanceAndDistanceBeforeSpawnId()
        {
            CombatConfig config = Arena("ntttt", root =>
            {
                root["towers"]![0]!["attack"]!["cooldownMs"] = 50;
                root["layouts"]![0]!["spawnPoints"]![1]!["cell"] = Pair(11, 7);
                root["layouts"]![0]!["spawnPoints"]![1]!["spreadMm"] = 900;
                root["waves"]![0]!["spawnGroups"] = new JsonArray(
                    new JsonObject { ["spawnPointId"] = "monster_gate", ["count"] = 1 }, Boat()[0]!.DeepClone());
            });
            CombatState state = Start(config, new DeployCommand.PlaceTower(1, 1, "bolt_tower"));
            state.Tick();
            state.Tick();

            CombatEnemy normal = state.Enemies.Single(enemy => enemy.Type.Id == "normal");
            CombatEnemy[] tanks = state.Enemies.Where(enemy => enemy.Type.Id == "tank").ToArray();
            CombatEnemy nearest = tanks.OrderBy(enemy => SquaredDistance(enemy.Position, state.Towers[0].Slot.Position))
                .ThenBy(enemy => enemy.EntityId).First();
            Assert.That(normal.Hp, Is.EqualTo(8));
            Assert.That(nearest.Hp, Is.EqualTo(44));
            Assert.That(tanks.Count(enemy => enemy.Hp == 50), Is.EqualTo(3));
        }

        [Test]
        public void TowerBreaksEqualFlowAndDistanceByLowestSpawnId()
        {
            CombatConfig config = Arena("tttt", root =>
            {
                root["layouts"]![0]!["spawnPoints"]![1]!["cell"] = Pair(10, 7);
                root["layouts"]![0]!["spawnPoints"]![1]!["spreadMm"] = 0;
                root["layouts"]![0]!["slots"]![0]!["posMm"] = Pair(21_012, 15_012);
                root["waves"]![0]!["spawnGroups"] = Boat();
                root["enemies"]![2]!["speedMmPerS"] = 1;
            });
            CombatState state = Start(config, new DeployCommand.PlaceTower(1, 1, "bolt_tower"));
            state.Tick();
            CombatEnemy[] ordered = state.Enemies.OrderBy(enemy => SquaredDistance(enemy.Position, state.Towers[0].Slot.Position))
                .ThenBy(enemy => enemy.EntityId).ToArray();
            Assert.That(SquaredDistance(ordered[0].Position, state.Towers[0].Slot.Position),
                Is.EqualTo(SquaredDistance(ordered[1].Position, state.Towers[0].Slot.Position)));
            Assert.That(ordered.Select(enemy => enemy.Hp), Is.EqualTo(new[] { 44, 50, 50, 50 }));
        }

        [Test]
        public void ValidatesReinforcementSlotRallyAndLevelWithExplicitErrors()
        {
            CombatConfig config = Arena();
            var bolt = new DeployCommand.PlaceTower(1, 1, "bolt_tower");
            var upgrade = new DeployCommand.UpgradeTower(1, 1);
            Check("insufficient_reinforcement", null, bolt, new DeployCommand.BuySquad(1, 1, "guard_squad", 1));
            Check("occupied_slot", _funded, bolt, bolt);
            Check("unknown_slot", _funded, bolt with { SlotId = 99 });
            Check("unknown_tower_type", _funded, bolt with { TowerId = "other" });
            Check("missing_tower", _funded, upgrade);
            Check("tower_level_limit", _funded, bolt, upgrade, upgrade, upgrade);
            Check("unknown_squad", _funded, new DeployCommand.SetRallyPoint(1, 3, 1));
            Check("unknown_rally_point", _funded, new DeployCommand.BuySquad(1, 1, "guard_squad", 4));
            Check("invalid_squad_id", _funded, new DeployCommand.BuySquad(1, 1, "guard_squad", 1),
                new DeployCommand.BuySquad(1, 1, "guard_squad", 1));

            void Check(string code, CombatAttemptOptions? options, params DeployCommand[] commands)
            {
                var error = Assert.Throws<CombatDeploymentException>(() => new CombatState(config, config.StandardLayout, 1, commands, 1, options));
                Assert.That(error!.Code, Is.EqualTo(code));
                Assert.That(error.Command, Is.EqualTo(commands.Last()));
            }
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(3, 4)]
        public void SquadCapUsesBarracksLevel(int level, int limit)
        {
            CombatConfig config = Arena();
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("barracks", "barracks", level, new GridCell(9, 7), 1, 1),
            });
            DeployCommand[] log = Enumerable.Range(1, limit + 1)
                .Select(id => (DeployCommand)new DeployCommand.BuySquad(1, id, "guard_squad", 1)).ToArray();
            var state = new CombatState(config, layout, 1, log.Take(limit), 1, _funded);
            Assert.That(state.Squads.Count, Is.EqualTo(limit));
            var error = Assert.Throws<CombatDeploymentException>(() => new CombatState(config, layout, 1, log, 1, _funded));
            Assert.That(error!.Code, Is.EqualTo("squad_limit"));
        }

        [TestCase(false, 75, 19_000, 13_000)]
        [TestCase(true, 18, 43_000, 11_000)]
        public void SquadSpawnsAtDoorOrHallAndMovesToUpdatedRally(bool ruined, int hp, int x, int y)
        {
            CombatConfig config = Arena();
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("barracks", "barracks", 1, new GridCell(9, 7), 1, 1, RuinedAtAttemptStart: ruined),
            });
            var commands = new DeployCommand[]
            {
                new DeployCommand.BuySquad(1, 1, "guard_squad", 1), new DeployCommand.SetRallyPoint(1, 1, 3),
            };
            var state = new CombatState(config, layout, 1, commands, 1, _funded);
            CombatSquad squad = state.Squads.Single();
            PositionMm rally = layout.Grid.Center(squad.RallyPoint.Cell);
            Assert.That(squad.RallyPoint.Id, Is.EqualTo(3));
            Assert.That(squad.Robots.Count, Is.EqualTo(4));
            Assert.That(state.Structures.Single().Hp, Is.EqualTo(hp));
            Assert.That(squad.Robots.Select(robot => (robot.Position.X, robot.Position.Y)), Is.All.EqualTo((x, y)));
            state.Tick();
            Assert.That(squad.Robots.Select(robot => SquaredDistance(robot.Position, rally)),
                Is.All.LessThan(SquaredDistance(new PositionMm(x, y), rally)));
            Assert.That(squad.Robots.All(robot => robot.Position.X == x || robot.Position.Y == y), Is.True);
        }

        [TestCase("guard_squad")]
        [TestCase("archer_squad")]
        [TestCase("cannon_squad")]
        [TestCase("frost_squad")]
        public void RobotsAttackInRangeWithinLeashAndReturnAfterLastTarget(string type)
        {
            CombatConfig config = Arena("nn", root =>
            {
                root["waves"]![0]!["spawnIntervalMs"] = 20_000;
                root["squads"]!["leashMm"] = 1000;
                root["enemies"]![0]!["hp"] = 1;
                root["layouts"]![0]!["spawnPoints"]![0]!["cell"] = Pair(12, 7);
                root["layouts"]![0]!["rallyPoints"]![0]!["cell"] = Pair(13, 7);
                root["layouts"]![0]!["townHallCell"] = Pair(14, 7);
            });
            CombatState state = Start(config, new DeployCommand.BuySquad(1, 1, type, 1));
            state.Tick();
            Assert.That(state.Enemies.Single().Hp, Is.EqualTo(1));
            CombatRobot robot = state.Squads.Single().Robots[0];
            PositionMm rally = state.Layout.Grid.Center(state.Squads[0].RallyPoint.Cell);
            Until(state, () => state.Enemies.Count == 0);
            long distance = SquaredDistance(robot.Position, rally);
            for (int i = 0; i < 10; i++)
            {
                state.Tick();
            }

            Assert.That(SquaredDistance(robot.Position, rally), Is.LessThanOrEqualTo(distance));
            Until(state, () => SquaredDistance(robot.Position, rally) == 0);
        }

        [TestCase("archer_squad", 6, 1, 0)]
        [TestCase("cannon_squad", 18, 4, 0)]
        [TestCase("frost_squad", 2, 1, 40)]
        [TestCase("guard_squad", 8, 1, 0)]
        public void SquadAttackAppliesWorkshopArmorSplashAndSlow(string type, int damage, int victims, int slow)
        {
            CombatConfig config = Arena("tttt", root =>
            {
                root["layouts"]![0]!["spawnPoints"]![1]!["cell"] = Pair(10, 7);
                root["layouts"]![0]!["spawnPoints"]![1]!["spreadMm"] = 0;
                root["waves"]![0]!["spawnGroups"] = Boat();
                foreach (JsonNode? squad in root["squads"]!["types"]!.AsArray())
                {
                    squad!["robotCount"] = 1;
                }
            });
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("b", "barracks", 1, new GridCell(10, 8), 1, 1),
                new StructurePlacement("w", "workshop", 1, new GridCell(5, 5), 1, 1),
            });
            var state = new CombatState(config, layout, 42, new[] { new DeployCommand.BuySquad(1, 1, type, 1) },
                1, new CombatAttemptOptions(5, WorkshopPct: 100));
            state.Tick();
            CombatEnemy[] hit = state.Enemies.Where(enemy => enemy.Hp < enemy.MaxHp).ToArray();
            Assert.That(hit.Length, Is.EqualTo(victims));
            Assert.That(hit.Select(enemy => enemy.MaxHp - enemy.Hp), Is.All.EqualTo(damage));
            Assert.That(hit.Select(enemy => enemy.SlowPct), Is.All.EqualTo(slow));
        }

        [Test]
        public void RobotTargetTakesPriorityOverNextCellBlockerAndNearbyTower()
        {
            CombatConfig config = Arena("b", root =>
            {
                root["layouts"]![0]!["townHallCell"] = Pair(12, 7);
                root["layouts"]![0]!["slots"]![0]!["posMm"] = Pair(19_000, 15_000);
                root["towers"]![0]!["attack"]!["damage"] = 1;
                root["flow"]!["wallCellCost"] = 2;
                root["flow"]!["hallGuardRadiusMm"] = 500;
                root["enemies"]![3]!["aggroMm"] = 5000;
            });
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("wall", "wall", 1, new GridCell(11, 7), 1, 1),
            });
            var state = new CombatState(config, layout, 1, new DeployCommand[]
            {
                new DeployCommand.BuySquad(1, 1, "guard_squad", 1), new DeployCommand.PlaceTower(1, 1, "bolt_tower"),
            }, 1, _funded);

            Until(state, () => state.Squads[0].Robots.Any(robot => robot.Hp < robot.MaxHp));
            Assert.That(state.Towers[0].Hp, Is.EqualTo(state.Towers[0].MaxHp));
            Assert.That(state.Structures[0].Hp, Is.EqualTo(45));
        }

        [Test]
        public void RobotChoosesNearestEnemyInsteadOfEnemyClosestToTownHall()
        {
            CombatConfig config = Arena("ntttt", root =>
            {
                root["squads"]!["types"]![1]!["robotCount"] = 1;
                root["squads"]!["types"]![1]!["attack"]!["cooldownMs"] = 50;
                root["layouts"]![0]!["spawnPoints"]![1]!["cell"] = Pair(11, 7);
                root["waves"]![0]!["spawnGroups"] = new JsonArray(
                    new JsonObject { ["spawnPointId"] = "monster_gate", ["count"] = 1 }, Boat()[0]!.DeepClone());
            });
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("barracks", "barracks", 1, new GridCell(10, 8), 1, 1),
            });
            var state = new CombatState(config, layout, 1, new[] { new DeployCommand.BuySquad(1, 1, "archer_squad", 1) },
                1, _funded);
            state.Tick();
            state.Tick();
            Assert.That(state.Enemies.Single(enemy => enemy.Type.Id == "normal").Hp, Is.EqualTo(8));
            Assert.That(state.Enemies.Where(enemy => enemy.Type.Id == "tank").Select(enemy => enemy.Hp), Is.All.EqualTo(50));
        }

        [Test]
        public void BreakerHitsNextCellBeforeCloserBuildingAndRuinsUnblockFlow()
        {
            CombatConfig config = Arena("b", root =>
            {
                root["layouts"]![0]!["townHallCell"] = Pair(12, 7);
                root["flow"]!["wallCellCost"] = 2;
                root["flow"]!["hallGuardRadiusMm"] = 500;
            });
            var wall = new StructurePlacement("wall", "wall", 1, new GridCell(11, 7), 1, 1, StartingHp: 9);
            var house = new StructurePlacement("house", "house", 1, new GridCell(10, 6), 1, 1);
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[] { wall, house });
            var state = new CombatState(config, layout, 1, Array.Empty<DeployCommand>(), 1);
            var spawn = new GridCell(10, 7);
            Assert.That(state.FlowDistanceAt(spawn), Is.EqualTo(2));
            state.Tick();

            Assert.That(state.Structures.Single(item => item.Placement.Id == "wall").Hp, Is.Zero);
            Assert.That(state.Structures.Single(item => item.Placement.Id == "house").Hp, Is.EqualTo(40));
            Assert.That(state.FlowDistanceAt(spawn), Is.EqualTo(1));
            Assert.That(Finish(state).LowestStructureHp["wall"], Is.Zero);
        }

        [TestCase("n", 0, 40)]
        [TestCase("n", 3200, 38)]
        [TestCase("b", 0, 31)]
        public void OnlyBreakerCanSeekBuildingsOutsideConfiguredBuildingAggro(string sequence, int aggro, int expectedHp)
        {
            CombatConfig config = Arena(sequence, root =>
            {
                root["enemies"]![0]!["buildingAggroMm"] = aggro;
                root["enemies"]![3]!["buildingAggroMm"] = aggro;
            });
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("house", "house", 1, new GridCell(10, 6), 1, 1),
            });
            var state = new CombatState(config, layout, 1, Array.Empty<DeployCommand>(), 1);
            state.Tick();
            Assert.That(state.Structures[0].Hp, Is.EqualTo(expectedHp));
        }

        [TestCase(StructureRepairStatus.Intact, 135, false)]
        [TestCase(StructureRepairStatus.Damaged, 67, false)]
        [TestCase(StructureRepairStatus.Ruined, 33, true)]
        public void IslandStatusSetsInitialHpByLevelAndPreservesPaidValue(StructureRepairStatus status, int hp, bool ruined)
        {
            CombatConfig config = Arena();
            var original = new StructurePlacement("b", "barracks", 3, new GridCell(5, 5), 2, 2, PaidValue: 200);
            StructurePlacement snapshot = original.WithRepairStatus(config, status);
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[] { snapshot });
            var state = new CombatState(config, layout, 1, Array.Empty<DeployCommand>(), 1);
            CombatStructure structure = state.Structures.Single();
            Assert.That((structure.Hp, structure.LowestHp, structure.MaxHp), Is.EqualTo((hp, hp, 135)));
            Assert.That(snapshot.RuinedAtAttemptStart, Is.EqualTo(ruined));
            Assert.That(snapshot.PaidValue, Is.EqualTo(200));
            Assert.That(original.StartingHp, Is.Null);
        }

        [Test]
        public void NearbyBuildingIsStillTargetedOneCellBeforeHall()
        {
            CombatConfig config = Arena("n", root =>
            {
                root["layouts"]![0]!["townHallCell"] = Pair(11, 7);
                root["enemies"]![0]!["buildingAggroMm"] = 1000;
            });
            CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
            {
                new StructurePlacement("house", "house", 1, new GridCell(10, 8), 1, 1, StartingHp: 2),
            });
            var state = new CombatState(config, layout, 1, Array.Empty<DeployCommand>(), 1);
            state.Tick();
            Assert.That(state.Structures.Single().Hp, Is.Zero);
            Assert.That(state.TownHallHp, Is.EqualTo(config.BaseHp));
            Assert.That(Finish(state).Lost, Is.True);
        }

        [Test]
        public void EnemiesKeepAttackingTownHallUntilDefeat()
        {
            CombatConfig config = Arena("b", root => root["layouts"]![0]!["townHallCell"] = Pair(11, 7));
            CombatState state = Start(config);
            Until(state, () => state.TownHallHp < config.BaseHp);
            int enemyId = state.Enemies.Single().EntityId;
            Assert.That(state.TownHallHp, Is.EqualTo(51));
            Assert.That(state.IsFinished, Is.False);

            CombatWaveResult result = Finish(state);
            Assert.That(state.Enemies.Single().EntityId, Is.EqualTo(enemyId));
            Assert.That(result.TownHallHpAfter, Is.Zero);
            Assert.That(result.Lost, Is.True);
            Assert.That(result.EnemyKillsByType.Values, Is.All.Zero);
            Assert.Throws<InvalidOperationException>(() => state.StartNextWave(Array.Empty<DeployCommand>()));
        }

        [Test]
        public void WatchtowerUsesShortRangeAndRuinedSnapshotDisablesIt()
        {
            CombatConfig config = Arena("t", root =>
            {
                root["enemies"]![2]!["buildingAggroMm"] = 0;
            });
            Check(9, false, 44);
            Check(8, false, 50);
            Check(9, true, 50);

            void Check(int column, bool ruined, int enemyHp)
            {
                CombatLayout layout = config.StandardLayout.WithIslandStructures(new[]
                {
                    new StructurePlacement("watchtower", "watchtower", 1, new GridCell(column, 7), 1, 1, RuinedAtAttemptStart: ruined),
                });
                var state = new CombatState(config, layout, 1, Array.Empty<DeployCommand>(), 1);
                state.Tick();
                Assert.That(state.Enemies.Single().Hp, Is.EqualTo(enemyHp));
            }
        }

        [Test]
        public void BothSidesCanDealLethalDamageInTheSameTickAndTownHallLossWinsTie()
        {
            CombatConfig config = Arena("n", root =>
            {
                root["baseHp"] = 1;
                root["flow"]!["hallGuardRadiusMm"] = 500;
                root["enemies"]![0]!["hp"] = 1;
                root["enemies"]![0]!["rangeMm"] = 2500;
                root["enemies"]![0]!["buildingAggroMm"] = 0;
                root["layouts"]![0]!["townHallCell"] = Pair(11, 7);
                root["layouts"]![0]!["slots"]![0]!["posMm"] = Pair(19_000, 15_000);
            });
            CombatWaveResult result = Finish(Start(config, new DeployCommand.PlaceTower(1, 1, "bolt_tower")));
            Assert.That(result.Lost, Is.True);
            Assert.That(result.EnemyKillsByType["normal"], Is.EqualTo(1));
        }

        private static CombatState Start(CombatConfig config, params DeployCommand[] commands) =>
            new CombatState(config, config.StandardLayout, 1, commands, 1, _funded);

        private static JsonArray Boat() => new JsonArray(new JsonObject
        {
            ["spawnPointId"] = "south_landing",
            ["count"] = 4,
            ["boatGroupId"] = "boat",
        });

        private static long SquaredDistance(PositionMm first, PositionMm second) =>
            (long)(first.X - second.X) * (first.X - second.X) + (long)(first.Y - second.Y) * (first.Y - second.Y);
    }
}
