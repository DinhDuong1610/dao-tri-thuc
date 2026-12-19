using System.IO;
using System.Linq;
using UnityEditor;
using System.Reflection;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Presentation.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DaoTriThuc.Tests.EditMode.Combat
{
    public sealed class CombatPlaygroundTests
    {
        private CombatConfig config;
        private string vectors;

        [OneTimeSetUp]
        public void Load()
        {
            string content = Path.Combine(UnityEngine.Application.dataPath, "../../content");
            vectors = File.ReadAllText(Path.Combine(content, "test-vectors/sim-v2.json"));
            // CombatHash includes the published version; replay with the vectors' version like sim tests.
            var root = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(content, "config/combat.json")));
            root["configVersion"] = Newtonsoft.Json.Linq.JObject.Parse(vectors)["configVersion"];
            config = CombatConfig.Parse(root.ToString());
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void BoatAndHudFollowActualSpawns(int wave)
        {
            var sim = CombatReplay.Create(config, vectors, wave, out var hash, out _);
            var timeline = new BattleTimeline(config.Waves.Single(w => w.Index == wave), config.TickMs);
            var seen = new System.Collections.Generic.HashSet<string>();
            Assert.That(timeline.Defeated(0, 0), Is.Zero);
            while (!sim.IsFinished)
            {
                sim.Tick();
                foreach (var enemy in sim.Enemies)
                    if (enemy.BoatGroupId != null && seen.Add(enemy.BoatGroupId))
                        Assert.That(timeline.Landings.Single(b => b.group == enemy.BoatGroupId).tick, Is.EqualTo(sim.TickCount));
            }
            var result = sim.GetResult();
            Assert.That(seen.Count, Is.GreaterThan(0));
            Assert.That(timeline.Defeated(sim.TickCount, sim.Enemies.Count), Is.EqualTo(result.EnemyKillsByType.Values.Sum()));
            Assert.That(result.SimHash, Is.EqualTo(hash));
        }

        [Test]
        public void HallUsesWholeFootprintAndGateEntriesMatchCompletedTicks()
        {
            Assert.That(Vector3.Distance(CombatView.HallCenter(config.StandardLayout),
                new Vector3(44, .06f, 14)), Is.LessThan(.0001f));
            foreach (var wave in config.Waves)
            {
                var timeline = new BattleTimeline(wave, config.TickMs);
                var sim = CombatReplay.Create(config, vectors, wave.Index, out _, out _);
                var seen = new System.Collections.Generic.HashSet<int>();
                int index = 0;
                while (!sim.IsFinished)
                {
                    sim.Tick();
                    foreach (var enemy in sim.Enemies)
                    {
                        if (enemy.BoatGroupId != null || !seen.Add(enemy.EntityId)) continue;
                        Assert.That(timeline.GateEntries[index++],
                            Is.EqualTo((enemy.SpawnPointId, enemy.Type.Code, sim.TickCount)));
                    }
                }
                Assert.That(index, Is.EqualTo(timeline.GateEntries.Count));
            }
        }

        [Test]
        public void PadsRequireEmptySlotOrUpgradeableTower()
        {
            Assert.That(BattleTimeline.CanUsePad(config, 0, 0, false), Is.False);
            Assert.That(BattleTimeline.CanUsePad(config, 1, 0, false), Is.True);
            Assert.That(BattleTimeline.CanUsePad(config, 1, 1, false), Is.False);
            Assert.That(BattleTimeline.CanUsePad(config, 1, 0, true), Is.False);
            Assert.That(BattleTimeline.CanUsePad(config, 1, 1, true), Is.True);
            Assert.That(BattleTimeline.CanUsePad(config, 1, config.Upgrade.MaxLevel, true), Is.False);
        }

        [TestCase("flyer", 2.5f)]
        [TestCase("normal", 1f)]
        public void AimUsesHeightAboveGround(string type, float height)
        {
            var ground = new Vector3(12, .06f, 7);
            Assert.That(CombatView.AimPoint(ground, type), Is.EqualTo(ground + Vector3.up * height));
        }

        [Test]
        public void RetainsRemainderAcrossSpeedChange()
        {
            var runner = new CombatRunner(CombatReplay.Create(config, vectors, 1, out _, out _));
            runner.Advance(.049);
            Assert.That(runner.State.TickCount, Is.Zero);
            runner.Advance(.101);
            Assert.That(runner.State.TickCount, Is.EqualTo(3));
            runner.DoubleSpeed = true;
            runner.Advance(.125);
            Assert.That(runner.State.TickCount, Is.EqualTo(8));
            Assert.That(runner.Alpha, Is.EqualTo(0).Within(.00001));
        }

        [Test]
        public void RenderingDeploymentPreservesStateWithoutGraphicsDevice()
        {
            var runner = new CombatRunner(CombatReplay.Create(config, vectors, 2, out _, out _));
            var state = runner.State;
            var host = new GameObject("Headless combat");
            try
            {
                var scene = host.AddComponent<CombatPlayground>();
                scene.ViewCamera = host.AddComponent<Camera>();
                scene.Prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Art/Prefabs" })
                    .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
                scene.Models = new CrowdModel[0];
                scene.Feet = state.Layout.Slots.Select(x => CombatView.Point(x.Position)).ToArray();
                string before = Hash(state);
                using var view = new CombatView(scene, runner);
                view.Render(false);
                Assert.That(Hash(state), Is.EqualTo(before));
            }
            finally { Object.DestroyImmediate(host); }
        }

        private static string Hash(CombatState state)
        {
            var compute = typeof(CombatState).Assembly.GetType("DaoTriThuc.Domain.Combat.Core.CombatHash")
                .GetMethod("Compute", BindingFlags.Static | BindingFlags.NonPublic);
            return (string)compute.Invoke(null, new object[] { state });
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ReplaysAtVariableFrameTimes(int wave)
        {
            var state = CombatReplay.Create(config, vectors, wave, out var expected, out var ticks);
            var runner = new CombatRunner(state);
            int contacts = 0;
            for (int frame = 0; frame < 5000 && !state.IsFinished; frame++)
            {
                runner.DoubleSpeed = frame % 3 == 0;
                runner.Advance(frame % 2 == 0 ? .017 : .119,
                    s => CombatContacts.Read(s, (_, _) => contacts++));
            }
            Assert.That(contacts, Is.Positive);
            Assert.That(state.TickCount, Is.EqualTo(ticks));
            Assert.That(state.GetResult().SimHash, Is.EqualTo(expected));
            runner.Advance(10);
            Assert.That(state.TickCount, Is.EqualTo(ticks));
        }

        [Test]
        public void RenderingInterpolatedFrameDoesNotChangeHash()
        {
            var state = CombatReplay.Create(config, vectors, 2, out _, out _);
            var runner = new CombatRunner(state);
            for (int i = 0; i < 600 && state.Enemies.Count == 0 && !state.IsFinished; i++) runner.Advance(0.05);
            runner.Advance(0.025);
            string before = Hash(state);
            Assert.That(state.Enemies, Is.Not.Empty);
            foreach (var enemy in state.Enemies) CombatView.Interpolate(runner, enemy);
            foreach (var team in state.Squads)
                foreach (var robot in team.Robots) CombatView.Interpolate(runner, robot);
            CombatContacts.Read(state, (_, _) => { });
            Assert.That(Hash(state), Is.EqualTo(before));
        }
    }
}
