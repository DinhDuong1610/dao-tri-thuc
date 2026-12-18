using DaoTriThuc.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class CameraRigTests
    {
        Camera camera;
        CameraRig rig;

        [SetUp]
        public void SetUp()
        {
            camera = new GameObject("Camera test").AddComponent<Camera>();
            camera.pixelRect = new Rect(0, 0, 1280, 720);
            rig = CameraRig.Attach(camera);
            rig.Focus(new Bounds(Vector3.zero, new Vector3(40, 0, 30)));
            rig.ReducedMotion = true;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(camera.gameObject);

        [Test]
        public void LeftDragBelongsToModelOrGroundAtPress()
        {
            var bounds = new Bounds(Vector3.zero, Vector3.one * 2);
            rig.OverModel = ray => bounds.IntersectRay(ray);
            var model = camera.pixelRect.center;
            var ground = model + Vector2.right * 120;
            rig.BeginDrag(model, 0);
            rig.DragTo(ground);
            rig.Step(1);
            Assert.IsFalse(rig.IsDragging);
            Assert.AreEqual(Vector3.zero, rig.Center);

            rig.BeginDrag(ground, 0);
            rig.DragTo(model);
            rig.Step(1);
            Assert.IsTrue(rig.IsDragging);
            Assert.AreNotEqual(Vector3.zero, rig.Center);
        }

        [TestCase(1f)]
        [TestCase(120f)]
        public void FiveTicksReachMiddleFromMaximumDistance(float delta)
        {
            rig.SetView(Vector3.zero, rig.Overview * 1.35f, 0);
            float far = rig.Distance;
            for (int i = 1; i <= 5; i++)
            {
                rig.Scroll(camera.pixelRect.center, delta);
                rig.Step(.016f);
                Assert.That(rig.Distance, Is.EqualTo(far * Mathf.Pow(.87f, i)).Within(.001f));
            }
            Assert.That(rig.Distance / rig.Overview, Is.InRange(.65f, .8f));
        }

        [TestCase(.25f, .25f)]
        [TestCase(-120f, -1f)]
        [TestCase(20f, 20f / 120f)]
        [TestCase(960f, 4f)]
        public void ScrollPreservesFractionalTicksAndCapsBursts(float delta, float ticks)
        {
            rig.Scroll(camera.pixelRect.center, delta);
            rig.Step(.016f);
            Assert.That(rig.Distance / rig.Overview, Is.EqualTo(Mathf.Pow(.87f, ticks)).Within(.001f));
        }

        [Test]
        public void LimitsDistanceAndPan()
        {
            rig.Zoom(camera.pixelRect.center, .001f);
            rig.Step(1);
            Assert.That(rig.Distance, Is.EqualTo(.16f * rig.Overview).Within(.001f));
            rig.Zoom(camera.pixelRect.center, 1000);
            rig.Pan(new Vector3(500, 0, -500), false);
            rig.Step(1);
            Assert.That(rig.Distance, Is.EqualTo(1.35f * rig.Overview).Within(.001f));
            Assert.That(rig.Center, Is.EqualTo(new Vector3(20, 0, -15)));
        }

        [Test]
        public void ZoomKeepsGroundPointUnderCursorDuringDamping()
        {
            var point = new Vector3(7, 0, 4);
            rig.ReducedMotion = false;
            var before = camera.WorldToScreenPoint(point);
            rig.Zoom(before, .5f);
            rig.Step(.04f);
            Assert.Less(Vector2.Distance(before, camera.WorldToScreenPoint(point)), .01f);
            Assert.Greater(rig.Distance, rig.Overview * .5f);
        }

        [Test]
        public void RotationKeepsFocusWithSidePanel()
        {
            rig.Focus(new Bounds(Vector3.zero, new Vector3(40, 0, 30)), .37f);
            rig.Rotate(112);
            rig.Step(1);
            var p = camera.WorldToViewportPoint(Vector3.zero);
            Assert.That(p.x, Is.EqualTo(.315f).Within(.001f));
            Assert.That(p.y, Is.EqualTo(.5f).Within(.001f));
        }

        [Test]
        public void PointerOverUiPreventsPan()
        {
            rig.Pan(Vector3.right, true);
            rig.Step(1);
            Assert.That(rig.Center, Is.EqualTo(Vector3.zero));
            rig.Pan(Vector3.right, false);
            rig.Step(1);
            Assert.That(rig.Center, Is.EqualTo(Vector3.right));
        }
    }
}
