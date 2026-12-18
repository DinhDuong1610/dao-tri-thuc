using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Infrastructure.Mock;
using DaoTriThuc.Presentation.App;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class IslandParityTests
    {
        static VisualElement Screen(string id) => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
            $"Assets/_Project/UI/UXML/{id}.uxml").Instantiate();

        static FullMockBackend Backend() => new(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../content"));

        [Test]
        public void GoalUsesCheapestUnownedTypeAndSkipsStoredItems()
        {
            string Config(string name) => System.IO.File.ReadAllText("../content/config/" + name + ".json");
            var rules = DaoTriThuc.Domain.Island.IslandRules.Parse(Config("island"), Config("combat"));
            var first = GameApp.NextGoal(rules, rules.Starting);
            Assert.That(first, Is.EqualTo(("crate", 5, 1)));
            var stored = new DaoTriThuc.Domain.Island.Building("stored", first.type, 1, null, 0, first.cost);
            var next = new DaoTriThuc.Domain.Island.IslandState(1, rules.Starting.Buildings.Append(stored));
            Assert.That(GameApp.NextGoal(rules, next), Is.EqualTo(("fence_long", 5, 1)));
        }

        [Test]
        public void BadgeCountsUnfinishedMissionsIncludingActiveAttempts()
        {
            var item = new MissionItem("a", "mission", "Python", null, false, false, null, false, 0, null);
            Assert.That(GameApp.PendingMissions(Array.Empty<MissionItem>()), Is.Zero);
            Assert.That(GameApp.PendingMissions(new[] { item, item with { ActiveAttemptId = "active" },
                item with { LearningRewardClaimed = true }, item with { Kind = "contest" } }), Is.EqualTo(2));
        }

        [TestCase(null)]
        [TestCase(99)]
        public async Task HudUsesCommandBalanceEvenWhenNestedBalanceIsMissingOrStale(int? nested)
        {
            var api = Backend();
            var region = await api.GetRegionSnapshotAsync(new(0), default);
            var island = await api.GetIslandAsync(new(region.Me.StudentId), default);
            var response = new IslandCommandResponse(island with { Balance = nested }, 37, null);
            var home = GameApp.HomeAfterCommand(response);
            var page = Screen("SCR-ISLAND");
            GameApp.BindMaterials(page, home.Balance.Value);
            Assert.That(GameApp.Need<Label>(page, "lbl-material").text, Is.EqualTo("37 vật liệu"));
        }

        [Test]
        public async Task VisitBindsPublicIslandWithoutWallet()
        {
            var api = Backend();
            var region = await api.GetRegionSnapshotAsync(new(0), default);
            var peer = region.Islands.First(i => i.StudentId != region.Me.StudentId);
            var island = await api.GetIslandAsync(new(peer.StudentId), default);
            Assert.That(island.Balance, Is.Null);
            Assert.That(island.Name, Is.EqualTo("Đảo của " + peer.DisplayName));
            var page = Screen("SCR-VISIT");
            var json = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Assets/_Project/Data/Localization/vi.json");
            GameApp.BindVisit(page, peer, island, JsonConvert.DeserializeObject<Dictionary<string, string>>(json.text));
            Assert.That(GameApp.Need<Label>(page, "lbl-owner-name").text, Does.Contain(island.Name));
            Assert.That(page.Q<Label>("lbl-material"), Is.Null);
        }

        [Test]
        public async Task UnnamedOwnerGetsPromptAndPublicContestNameUntilRename()
        {
            var api = Backend();
            api.OpenContest();
            var region = await api.GetRegionSnapshotAsync(new(0), default);
            var owner = region.Islands.Single(i => i.StudentId == region.Me.StudentId);
            var island = await api.GetIslandAsync(new(owner.StudentId), default);
            Assert.That(island.Balance, Is.EqualTo(region.Me.Balance));
            Assert.That(island.Name, Is.Null);
            var prompt = GameApp.OpenNamePrompt(island, Screen);
            Assert.That(GameApp.Need<TextField>(prompt, "txt-island-name").value, Is.Empty);

            var contest = region.ActiveContest;
            await api.StartAttemptAsync(new(contest.AssignmentId, false, Guid.NewGuid().ToString()), default);
            var board = await api.GetContestBoardAsync(new(contest.ContestId), default);
            foreach (var row in board.Rows)
                Assert.That(row.IslandName, Is.EqualTo("Đảo của " + row.DisplayName));

            var result = await api.IslandCommandAsync(new(Guid.NewGuid().ToString(), island.LayoutVersion,
                new("rename", Name: "Đảo Sao")), default);
            Assert.That(result.Island.Balance, Is.EqualTo(result.Balance));
            Assert.That(result.Island.Name, Is.EqualTo("Đảo Sao"));
            Assert.That(GameApp.OpenNamePrompt(result.Island, Screen), Is.Null);
            board = await api.GetContestBoardAsync(new(contest.ContestId), default);
            Assert.That(board.Rows.Single(r => r.StudentId == owner.StudentId).IslandName, Is.EqualTo("Đảo Sao"));
        }
    }
}
