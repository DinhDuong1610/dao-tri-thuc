#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using DaoTriThuc.Presentation.App;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DaoTriThuc.Tests.PlayMode
{
    public sealed class FullFlowTests
    {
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
            Assert.That(app.Recovered, Is.EqualTo(interrupt));
            Assert.That(app.Result.Learning.Met, Is.EqualTo(8));
            Assert.That(app.Result.Combat.Outcome, Is.EqualTo("lost"));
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
