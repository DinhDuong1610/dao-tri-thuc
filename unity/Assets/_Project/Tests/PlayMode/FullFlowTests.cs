#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using DaoTriThuc.Presentation.App;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using DaoTriThuc.Application.Ports;

namespace DaoTriThuc.Tests.PlayMode
{
    public sealed class FullFlowTests
    {
        [Test]
        public void TiedScoresHideMedalsAndKeepOtherServerRanks()
        {
            var row = new VisualElement();
            foreach (string id in new[] { "lbl-name", "lbl-island", "lbl-rank", "lbl-score", "img-online" })
                row.Add(new Label { name = id });
            foreach (var (slot, score, rank) in new[] { (1, 50, 1), (2, 50, 1), (3, 10, 3) })
            {
                GameApp.BindRank(row, new RegionIsland(slot.ToString(), slot, "An", "Đảo " + slot,
                    1, score, rank, 0, 0, System.Array.Empty<string>(), false), tied: score == 50);
                Assert.That(row.Q<Label>("lbl-rank").text, Is.EqualTo(score == 50 ? "—" : "Hạng " + rank));
                Assert.That(row.Q<Label>("lbl-score").text, Is.EqualTo(score + " điểm"));
                Assert.That(row.Q<Label>("lbl-island").text, Is.EqualTo("Đảo " + slot));
                Assert.That(row.Q<Label>("lbl-rank").ClassListContains("c-medal--gold"), Is.False);
            }
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator BootThroughRepair() => Play(false);

        [UnityTest, Timeout(90000)]
        public IEnumerator RestoreRunningWaveAndFinishOnce() => Play(true);

        static IEnumerator Play(bool interrupt)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Boot.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            var app = Object.FindFirstObjectByType<GameApp>();
            Assert.That(app, Is.Not.Null);
            yield return app.PlayThrough(interrupt);
            Assert.That(app.TutorialVerified, Is.True);
            Assert.That(app.VisitVerified, Is.True);
            Assert.That(app.BuildCatalogVerified, Is.True);
            Assert.That(app.Recovered, Is.EqualTo(interrupt));
            Assert.That(app.Result.Learning.Met, Is.EqualTo(8));
            Assert.That(app.State.Waves.Count, Is.GreaterThanOrEqualTo(2));
            var commands = app.State.Waves.Take(2).SelectMany(w => w.Commands).ToArray();
            Assert.That(commands.Count(c => c.Kind == "placeTower"), Is.EqualTo(3));
            Assert.That(commands.Any(c => c.TowerType == "bolt_tower"), Is.True);
            Assert.That(commands.Count(c => c.Kind == "buySquad"), Is.EqualTo(2));
            Assert.That(commands.Where(c => c.Kind == "setRally").Select(c => c.SquadId),
                Is.EquivalentTo(new[] { 1, 2 }));
            Assert.That(app.Home.Buildings.Select(b => b.Type),
                Is.SupersetOf(new[] { "town_hall", "barracks", "storage" }));
            Assert.That(app.BeforeRepair, Is.EqualTo(app.Result.Balance));
            Assert.That(app.Result.Repair.Single(x => x.BuildingId == app.RepairedId).Cost, Is.EqualTo(app.RepairFee));
            Assert.That(app.RepairFee, Is.Positive);
            Assert.That(app.Home.Balance, Is.EqualTo(app.Result.Balance - app.RepairFee));
            Assert.That(app.Home.Buildings.Single(b => b.Id == app.RepairedId).Status, Is.EqualTo("intact"));
            Assert.That(app.ScreenId, Is.EqualTo("SCR-ISLAND"));
        }
    }
}
#endif
