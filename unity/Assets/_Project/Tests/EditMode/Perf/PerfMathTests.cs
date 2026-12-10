using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace DaoTriThuc.Tests.EditMode.Perf
{
    using DaoTriThuc.Sandbox.Perf;

    public sealed class PerfMathTests
    {
        [Test]
        public void CellCenterOffsetsFromTheGridCorner()
        {
            Assert.That(PerfMath.CellCenter(0, 0, 2f), Is.EqualTo(new Vector3(1f, 0f, 1f)));
            Assert.That(PerfMath.CellCenter(21, 6, 2f, 2, 2), Is.EqualTo(new Vector3(44f, 0f, 14f)));
            Assert.That(PerfMath.CellCenter(2, 7, 2f, 2, 1), Is.EqualTo(new Vector3(6f, 0f, 15f)));
        }

        [TestCase(315f)]
        [TestCase(0f)]
        [TestCase(90f)]
        public void FrameFitKeepsThePlayingRectangleInsideThePaddedFrustum(float yaw)
        {
            var focus = new Vector3(24f, 0f, 14f);
            var corners = new[]
            {
                focus + new Vector3(-30f, 0f, -20f), focus + new Vector3(30f, 0f, -20f),
                focus + new Vector3(30f, 0f, 20f), focus + new Vector3(-30f, 0f, 20f)
            };
            const float aspect = 16f / 9f;
            const float fill = 0.90f;
            var rotation = Quaternion.Euler(PerfStage.Pitch, yaw, 0f);
            var offset = PerfMath.FitFrame(corners, focus, rotation, PerfStage.Fov, aspect, fill);
            float vertical = Mathf.Tan(PerfStage.Fov * 0.5f * Mathf.Deg2Rad);
            var inverse = Quaternion.Inverse(rotation);
            float maxExtent = 0f;
            foreach (var corner in corners)
            {
                Vector3 local = inverse * (corner - focus) - offset;
                Assert.That(local.z, Is.Positive);
                float x = Mathf.Abs(local.x / (local.z * vertical * aspect));
                float y = Mathf.Abs(local.y / (local.z * vertical));
                maxExtent = Mathf.Max(maxExtent, Mathf.Max(x, y));
            }

            Assert.That(maxExtent, Is.EqualTo(fill).Within(0.0001f));
        }

        [Test]
        public void BattleFitUsesThirtyMetersWhenItsSubjectsFit()
        {
            var rotation = Quaternion.Euler(PerfStage.Pitch, PerfStage.InitialYaw, 0f);
            var bounds = new Bounds(Vector3.zero, new Vector3(4f, 3f, 4f));
            Vector3 offset = PerfMath.FitBattleFrame(new[] { bounds }, Vector3.zero, rotation);
            Assert.That(PerfMath.FrameWidth(-offset.z), Is.EqualTo(30f).Within(0.0001f));
        }

        [Test]
        public void BattleFitKeepsSeparatedSubjectsVisibleAndCoversTheirGroundWithShadows()
        {
            var rotation = Quaternion.Euler(PerfStage.Pitch, PerfStage.InitialYaw, 0f);
            var subjects = new[]
            {
                new Bounds(new Vector3(-14f, 1f, 8f), new Vector3(2f, 2f, 2f)),
                new Bounds(new Vector3(20f, 2.5f, -4f), new Vector3(4f, 5f, 4f))
            };
            Vector3 offset = PerfMath.FitBattleFrame(subjects, Vector3.zero, rotation);
            Vector3 camera = rotation * offset;
            var inverse = Quaternion.Inverse(rotation);
            float shadow = PerfMath.GroundShadowDistance(camera, rotation, -3f);
            float halfHeightPerMeter = Mathf.Tan(PerfStage.Fov * 0.5f * Mathf.Deg2Rad);
            const float fill = 0.92f;
            Assert.That(PerfMath.FrameWidth(-offset.z), Is.GreaterThan(30f));

            foreach (var bounds in subjects)
            {
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                    Vector3 local = inverse * (corner - camera);
                    Assert.That(local.z, Is.Positive);
                    float halfHeight = local.z * halfHeightPerMeter * fill;
                    Assert.That(Mathf.Abs(local.y), Is.LessThanOrEqualTo(halfHeight + 0.0001f));
                    Assert.That(Mathf.Abs(local.x), Is.LessThanOrEqualTo(halfHeight * PerfStage.FrameAspect + 0.0001f));
                    Assert.That(Vector3.Distance(camera, corner), Is.LessThan(shadow));
                }
            }
        }

        [Test]
        public void PolylineUsesSegmentLengthsAndFacesTheNextSegmentAtTheCorner()
        {
            var path = new PerfPath(new[] { Vector3.zero, new Vector3(3f, 0f, 0f), new Vector3(3f, 0f, 4f) });
            Assert.That(path.Length, Is.EqualTo(7f));
            Assert.That(path.AtDistance(1.5f, out Vector3 forward), Is.EqualTo(new Vector3(1.5f, 0f, 0f)));
            Assert.That(forward, Is.EqualTo(Vector3.right));
            Assert.That(path.AtDistance(3f, out forward), Is.EqualTo(new Vector3(3f, 0f, 0f)));
            Assert.That(forward, Is.EqualTo(Vector3.forward));
            Assert.That(path.AtDistance(5f, out _), Is.EqualTo(new Vector3(3f, 0f, 2f)));
            Assert.That(path.AtDistance(-1f, out _), Is.EqualTo(Vector3.zero));
            Assert.That(path.AtDistance(9f, out _), Is.EqualTo(new Vector3(3f, 0f, 4f)));
        }

        [Test]
        public void FrameStatsAverageAndInterpolateUnsortedSamples()
        {
            var stats = PerfMath.FrameStats(new List<double> { 40d, 10d, 30d, 20d });
            Assert.That(stats.Average, Is.EqualTo(25d));
            Assert.That(stats.P50, Is.EqualTo(25d));
            Assert.That(stats.P95, Is.EqualTo(38.5d).Within(1e-9));
            Assert.That(stats.P99, Is.EqualTo(39.7d).Within(1e-9));
        }

        [Test]
        public void FrameStatsHandleOneSampleAndRejectAnEmptyWindow()
        {
            Assert.That(PerfMath.FrameStats(new List<double> { 16d }), Is.EqualTo((16d, 16d, 16d, 16d)));
            Assert.Throws<ArgumentException>(() => PerfMath.FrameStats(new List<double>()));
        }
    }
}
