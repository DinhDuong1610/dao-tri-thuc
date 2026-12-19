using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Island;
using DaoTriThuc.Tests.Ports;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Island
{
    public class IslandTests
    {
        private static string Read(string path) => File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot(), "content", path));
        private readonly IslandRules _rules = IslandRules.Parse(Read("config/island.json"), Read("config/combat.json"));
        private readonly Wallet _wallet = new Wallet(500);

        [Test]
        public void SharedCostSequence()
        {
            using var json = JsonDocument.Parse(Read("test-vectors/costs.json"));
            JsonElement data = json.RootElement;
            Assert.That(_rules.ConfigVersion, Is.EqualTo(data.GetProperty("configVersion").GetString()));
            var published = CombatConfig.Parse(Read("config/combat.json"));
            Assert.That(_rules.Grid, Is.EqualTo(published.StandardLayout.Grid).UsingPropertiesComparer());
            var wallet = new Wallet(data.GetProperty("initial").GetProperty("balance").GetInt32());
            IslandState state = _rules.Starting;
            foreach (JsonElement step in data.GetProperty("steps").EnumerateArray())
            {
                JsonElement command = step.GetProperty("command");
                string kind = command.GetProperty("kind").GetString()!;
                string Id() => command.GetProperty("buildingId").GetString()!;
                IslandPreview result;
                if (kind == "damage")
                {
                    var hp = command.GetProperty("lowestHp").Deserialize<Dictionary<string, int>>()!;
                    result = new IslandPreview(_rules.PreviewDamage(state, hp), wallet, 0);
                }
                else
                {
                    // The SQL cost fixture predates D-33. Move its landing dock and attached extension inland together.
                    GridCell PlacementCell()
                    {
                        var cell = command.GetProperty("cell");
                        int x = cell[0].GetInt32(), y = cell[1].GetInt32();
                        string id = kind == "build" ? command.GetProperty("id").GetString()! : Id();
                        if ((id == "dock" && x == 8 && y == 0) || (id == "dock_grand" && y == 2)) y++;
                        return new GridCell(x, y);
                    }

                    IslandCommand action = kind switch
                    {
                        "build" => new Build(command.GetProperty("id").GetString()!, command.GetProperty("type").GetString()!,
                            PlacementCell(),
                            command.GetProperty("rotation").GetInt32()),
                        "upgrade" => new Upgrade(Id()),
                        "repair" => new Repair(Id()),
                        "place_stored" => new PlaceStored(new Placement(Id(),
                            PlacementCell(),
                            command.GetProperty("rotation").GetInt32())),
                        "store" => new Store(Id()),
                        _ => throw new FormatException(kind)
                    };
                    result = _rules.Preview(state, wallet, step.GetProperty("expectedVersion").GetInt32(), action);
                }

                JsonElement expected = step.GetProperty("expected");
                Assert.That(result.Error, Is.EqualTo(expected.GetProperty("error").GetString()), step.ToString());
                Assert.That(result.Reason, Is.EqualTo(expected.GetProperty("reason").GetString()), step.ToString());
                Assert.That(result.Cost, Is.EqualTo(expected.GetProperty("cost").GetInt32()), step.ToString());
                if (!result.Valid)
                {
                    Assert.That(result.Island, Is.SameAs(state));
                    Assert.That(result.Wallet, Is.SameAs(wallet));
                }

                state = result.Island;
                wallet = result.Wallet;
                Assert.That(state.Version, Is.EqualTo(expected.GetProperty("version").GetInt32()));
                Assert.That(state.BuildScore, Is.EqualTo(expected.GetProperty("score").GetInt32()));
                Assert.That(wallet.Materials, Is.EqualTo(expected.GetProperty("balance").GetInt32()));
            }
        }

        private IslandPreview Run(IslandState state, IslandCommand action) => _rules.Preview(state, _wallet, state.Version, action);

        [Test]
        public void EntrancesAndRalliesAreReserved()
        {
            var layout = CombatConfig.Parse(Read("config/combat.json")).StandardLayout;
            foreach (var cell in layout.SpawnPoints.Select(p => p.Cell).Concat(layout.RallyPoints.Select(p => p.Cell)))
                Assert.That(Run(_rules.Starting, new Build("tree", "tree", cell)).Reason, Is.EqualTo("blocked_cell"));
        }

        [TestCase("library", 70, 60, 100)]
        [TestCase("forge", 60, 50, 90)]
        public void PrestigeLevelsFollowHallAndStorageHealth(string type, int build, int second, int third)
        {
            var command = new Build(type, type, new GridCell(12, 3));
            var lowHall = new IslandState(0, _rules.Starting.Buildings.Select(item =>
                item.Type == "town_hall" ? item with { Level = 1 } : item));
            Assert.That(Run(lowHall, command).Error, Is.EqualTo("LEVEL_CAP"));
            var state = Run(_rules.Starting, command).Island;
            Assert.That(state.BuildScore, Is.EqualTo(build));
            state = Run(state, new Upgrade(type)).Island;
            Assert.That(state.BuildScore, Is.EqualTo(build + second));
            Assert.That(Run(state, new Upgrade(type)).Error, Is.EqualTo("LEVEL_CAP"));
            state = Run(state, new Upgrade("town_hall")).Island;
            var result = Run(state, new Upgrade(type));
            Assert.That(result.Cost, Is.EqualTo(third));
            var battle = _rules.ToBattle(result.Island);
            Assert.That(battle.Options.WorkshopPct, Is.Zero);
            Assert.That(battle.Layout.Structures.Single(item => item.Type == type).StartingHp, Is.EqualTo(115));
        }

        [Test]
        public void GrandDockNeedsAnEdgeSharedWithAPlacedDock()
        {
            var state = _rules.Starting;
            IslandPreview Apply(IslandCommand command) => _rules.Preview(state, _wallet, state.Version, command);
            var grand = new Build("grand", "dock_grand", new GridCell(8, 3));
            Assert.That(Apply(grand).Error, Is.EqualTo("MISSING_PREREQUISITE"));
            state = Apply(new Build("dock", "dock", new GridCell(8, 1), 1)).Island;
            state = Apply(grand).Island;
            Assert.That(state.BuildScore, Is.EqualTo(170));
            Assert.That(Apply(new Store("dock")).Error, Is.EqualTo("MISSING_PREREQUISITE"));
            var layout = state.Buildings.Select(item => new Placement(item.Id,
                item.Id == "grand" ? new GridCell(9, 3) : item.Cell!.Value, item.Rotation)).ToArray();
            Assert.That(Apply(new SaveLayout(layout)).Error, Is.EqualTo("MISSING_PREREQUISITE"));
            state = Apply(new Store("grand")).Island;
            Assert.That(Apply(new PlaceStored(new Placement("grand", new GridCell(9, 3), 1))).Reason, Is.EqualTo("dock"));
            Assert.That(Apply(new PlaceStored(new Placement("grand", new GridCell(8, 3), 1))).Valid, Is.True);
            state = Apply(new Store("dock")).Island;
            Assert.That(Apply(new PlaceStored(new Placement("grand", new GridCell(8, 3), 0))).Reason, Is.EqualTo("dock"));
        }

        [Test]
        public void StoreKeepsInvestmentLevelAndLimit()
        {
            var start = _rules.Starting;
            Assert.That(start.BuildScore, Is.Zero);
            Assert.That(_rules.Catalog.Count, Is.EqualTo(20));
            var built = Run(start, new Build("w", "workshop", new GridCell(12, 3))).Island;
            var upgraded = Run(built, new Upgrade("w")).Island;
            var stored = Run(upgraded, new Store("w"));
            Assert.That(stored.Wallet.Materials, Is.EqualTo(500));
            Assert.That(stored.Island.BuildScore, Is.EqualTo(90));
            Assert.That(_rules.ToBattle(stored.Island).Options.WorkshopPct, Is.Zero);
            Assert.That(Run(stored.Island, new Build("new", "workshop", new GridCell(12, 3))).Error, Is.EqualTo("LIMIT_REACHED"));
            Assert.That(Run(stored.Island, new PlaceStored(new Placement("w", new GridCell(2, 7), 0))).Reason, Is.EqualTo("overlap"));
            var restored = Run(stored.Island, new PlaceStored(new Placement("w", new GridCell(12, 3), 3)));
            Assert.That(restored.Cost, Is.Zero);
            Assert.That(_rules.ToBattle(restored.Island).Options.WorkshopPct, Is.EqualTo(30));
            Assert.That(_rules.ToBattle(restored.Island, true).Options.WorkshopPct, Is.Zero);
            Assert.That(start.Buildings.Count, Is.EqualTo(3));
        }

        [Test]
        public void LayoutValidatesFinalFootprintsAtomically()
        {
            var state = Run(_rules.Starting, new Build("w", "workshop", new GridCell(12, 3))).Island;
            var draft = state.Buildings.Select(item => new Placement(item.Id, item.Cell!.Value, item.Rotation)).ToArray();
            IslandPreview Save() => Run(state, new SaveLayout(draft));
            Assert.That(Run(state, new SaveLayout(draft.Skip(1).ToArray())).Error, Is.EqualTo("INVALID_LAYOUT"));
            draft[0] = draft[0] with { Rotation = 1 };
            Assert.That(Save().Error, Is.EqualTo("NOT_MOVABLE"));
            draft[0] = draft[0] with { Rotation = 0 };
            draft[2] = draft[2] with { Cell = new GridCell(12, 3), Rotation = 1 };
            Assert.That(Save().Reason, Is.EqualTo("overlap"));
            draft[3] = draft[3] with { Cell = new GridCell(2, 7) };
            var saved = Save();
            Assert.That(saved.Valid, Is.True);
            Assert.That(saved.Cost, Is.Zero);
            var storage = _rules.ToStructures(saved.Island).Single(item => item.Type == "storage");
            Assert.That((storage.Width, storage.Height), Is.EqualTo((1, 2)));
            draft[2] = draft[2] with { Cell = new GridCell(4, 4) };
            Assert.That(Save().Reason, Is.EqualTo("blocked_cell"));
            draft[2] = draft[2] with { Cell = new GridCell(5, 13) };
            Assert.That(Save().Reason, Is.EqualTo("out_of_bounds"));
            draft[2] = draft[2] with { Rotation = 4 };
            Assert.That(Save().Reason, Is.EqualTo("rotation"));
            draft[2] = draft[1];
            Assert.That(Save().Error, Is.EqualTo("INVALID_LAYOUT"));
        }

        [Test]
        public void DamageSnapshotUsesSimHpAndPreservesInvestment()
        {
            var state = Run(_rules.Starting, new Build("w", "workshop", new GridCell(12, 3))).Island;
            var hp = new Dictionary<string, int> { ["town_hall"] = 30, ["barracks"] = 0, ["storage"] = 65, ["w"] = 0 };
            Assert.That(_rules.PreviewDamage(state, hp, contest: true), Is.SameAs(state));
            Assert.That(_rules.PreviewDamage(state, hp, expired: true), Is.SameAs(state));
            Assert.That(_rules.PreviewDamage(state, hp, waveStarted: false), Is.SameAs(state));
            var damaged = _rules.PreviewDamage(state, hp);
            var battle = _rules.ToBattle(damaged);
            Assert.That(damaged.BuildScore, Is.EqualTo(60));
            Assert.That(battle.Options.StartingTownHallHp, Is.EqualTo(30));
            Assert.That(battle.Options.WorkshopPct, Is.Zero);
            Assert.That(battle.Layout.Structures.Any(item => item.Type == "town_hall"), Is.False);
            var workshop = battle.Layout.Structures.Single(item => item.Id == "w");
            Assert.That(workshop.StartingHp, Is.EqualTo(17));
            Assert.That(workshop.RuinedAtAttemptStart, Is.True);
            var sim = new CombatState(CombatConfig.Parse(Read("config/combat.json")), battle.Layout, 1,
                Array.Empty<DeployCommand>(), 1, battle.Options);
            Assert.That(sim.TownHallHp, Is.EqualTo(30));
            Assert.That(sim.Structures.Single(item => item.Placement.Id == "w").Hp, Is.EqualTo(17));
            hp["w"] = 17;
            Assert.That(_rules.ToBattle(_rules.PreviewDamage(damaged, hp)).Options.WorkshopPct, Is.Zero);
            Assert.That(damaged.Buildings.Sum(item => item.RepairCost), Is.EqualTo(20));
            var repaired = Run(damaged, new Repair("w")).Island;
            Assert.That(_rules.ToBattle(repaired).Options.WorkshopPct, Is.EqualTo(15));
            Assert.That(repaired.BuildScore, Is.EqualTo(60));
            Assert.That(Run(repaired, new Repair("w")).Error, Is.EqualTo("NOT_DAMAGED"));
        }

        [TestCase(0, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 2)]
        [TestCase(250, 3)]
        [TestCase(450, 4)]
        [TestCase(700, 5)]
        [TestCase(1000, 6)]
        [TestCase(1210, 6)]
        public void LevelThresholds(int invested, int expected)
        {
            var island = new IslandState(0, new[] { new Building("w", "workshop", 2, null, 0, invested) });
            Assert.That(_rules.IslandLevel(island), Is.EqualTo(expected));
        }
    }
}
