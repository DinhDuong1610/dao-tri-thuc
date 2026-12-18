using System.IO;
using System.Linq;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Island;
using DaoTriThuc.Presentation;
using DaoTriThuc.Presentation.App;
using NUnit.Framework;
using UnityEngine;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class IslandPlacementTests
    {
        IslandRules rules;

        [OneTimeSetUp]
        public void Load()
        {
            string Config(string name) => File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "../../content/config", name + ".json"));
            rules = IslandRules.Parse(Config("island"), Config("combat"));
        }

        IslandPlacement Move() => new(rules, rules.Starting, 500, "storage", "storage");

        [TestCase(0)]
        [TestCase(90)]
        [TestCase(180)]
        [TestCase(270)]
        public void PerspectiveRigSnapsOffCenterAtBothZoomLevels(int yaw)
        {
            var camera = new GameObject("Snap camera").AddComponent<Camera>();
            try
            {
                camera.pixelRect = new Rect(0, 0, 1280, 720);
                var move = Move();
                var rig = CameraRig.Attach(camera);
                rig.Focus(new Bounds(move.Center + new Vector3(2, 0, 1), new Vector3(40, 0, 30)));
                foreach (float zoom in new[] { 1f, .4f })
                {
                    rig.SetView(rig.Center, rig.Overview * zoom, yaw);
                    var pixel = camera.WorldToScreenPoint(move.Center);
                    Assert.IsTrue(IslandPlacement.Ground(camera.ScreenPointToRay(pixel), out var point));
                    Assert.AreEqual(new GridCell(2, 7), move.Snap(point));
                }
            }
            finally { Object.DestroyImmediate(camera.gameObject); }
        }

        [Test]
        public void GroundRaySnapsToSameCellAroundIsland()
        {
            var move = Move();
            for (int yaw = 0; yaw < 360; yaw += 5)
            foreach (int pitch in new[] { 35, 55, 80 })
            {
                var dir = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
                Assert.IsTrue(IslandPlacement.Ground(new Ray(move.Center - dir * 52, dir), out var point));
                Assert.AreEqual(new GridCell(2, 7), move.Snap(point));
            }
            Assert.IsFalse(IslandPlacement.Ground(new Ray(Vector3.up, Vector3.forward), out _));
        }

        [Test]
        public void InvalidPlacementCannotSendAndEscapeRestoresSource()
        {
            var move = Move();
            move.Preview(new GridCell(-1, 6), 1);
            Assert.AreEqual("out_of_bounds", move.Result.Reason);
            move.Preview(new GridCell(21, 6), 1);
            Assert.AreEqual("overlap", move.Result.Reason);
            Assert.IsNull(move.Drop());
            move.Preview(new GridCell(9, 6), 0);
            Assert.IsTrue(move.Result.Valid);
            move.Cancel();
            Assert.AreEqual(new GridCell(2, 7), move.Cell);
            Assert.AreEqual(0, move.Rotation);
            Assert.IsNull(move.Drop());
        }

        [Test]
        public void ReleaseCommitsLayoutExactlyOnce()
        {
            var move = Move();
            move.Preview(new GridCell(9, 6), 1);
            var command = move.Drop();
            Assert.AreEqual("save_layout", command.Kind);
            var item = command.Placements.Single(p => p.BuildingId == "storage");
            CollectionAssert.AreEqual(new[] { 9, 6 }, item.Cell);
            Assert.AreEqual(1, item.Rotation);
            Assert.IsNull(move.Drop());
        }

        [Test]
        public void BuildChecksBalanceAndCommitsOnce()
        {
            var build = new IslandPlacement(rules, rules.Starting, 500, "workshop");
            build.Preview(new GridCell(10, 5), 0);
            Assert.IsTrue(build.Result.Valid, build.Result.Reason);
            Assert.AreEqual("build", build.Drop().Kind);
            Assert.IsNull(build.Drop());
            var poor = new IslandPlacement(rules, rules.Starting, 0, "workshop");
            poor.Preview(new GridCell(10, 5), 0);
            Assert.AreEqual("INSUFFICIENT_MATERIALS", poor.Result.Error);
            Assert.IsNull(poor.Drop());
        }
    }
}
