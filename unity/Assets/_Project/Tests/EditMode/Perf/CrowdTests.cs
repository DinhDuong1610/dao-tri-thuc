using System;
using System.Linq;
using DaoTriThuc.Sandbox.Perf;
using NUnit.Framework;
using UnityEngine;

namespace DaoTriThuc.Tests.EditMode.Perf
{
    public sealed class CrowdTests
    {
        [Test]
        public void FlowRoutesAroundWallAndNeverWrapsAtGridEdges()
        {
            // Opening at (1, 2), goal at (2, 0), start at (0, 0).
            var field = new CrowdFlowField(3, 3, 2f, new float[9],
                new[] { true, false, true, true, false, true, true, true, true }, 2);

            Assert.That(field.Cell(new Vector3(6f, 0f, 1f)), Is.EqualTo(-1));
            Assert.That(field.Cell(new Vector3(-0.01f, 0f, 3f)), Is.EqualTo(-1));
            Assert.That(field.Distance(0), Is.EqualTo(6));
            Assert.That(field.Downhill(0, 0), Is.EqualTo(3));
            int cell = 0;
            for (int remaining = 6; remaining > 0; remaining--)
            {
                cell = field.Downhill(cell, remaining);
                Assert.That(field.Distance(cell), Is.EqualTo(remaining - 1));
            }
            Assert.That(cell, Is.EqualTo(field.Goal));
        }

        [Test]
        public void SpawnSnapIgnoresDisconnectedGroundAndCanExcludeOtherGate()
        {
            var field = new CrowdFlowField(4, 1, 2f, new float[4],
                new[] { true, false, true, true }, 3);
            Assert.That(field.Distance(0), Is.EqualTo(-1));
            Assert.That(field.ClosestReachable(Vector3.zero), Is.EqualTo(2));
            Assert.That(field.ClosestReachable(Vector3.zero, 2), Is.EqualTo(3));
        }

        [Test]
        public void HeightInterpolationStaysOnGroundAtBlockedEdges()
        {
            var field = new CrowdFlowField(3, 1, 2f, new[] { 0f, 2f, -50f },
                new[] { true, true, false }, 0);
            Assert.That(field.ConformHeight(new Vector3(2f, 0f, 1f), 1).y, Is.EqualTo(1f).Within(0.001f));
            Assert.That(field.ConformHeight(new Vector3(3.9f, 0f, 1f), 1).y, Is.EqualTo(2f).Within(0.001f));
        }

        [Test]
        public void RejectsBlockedGoal()
        {
            Assert.Throws<ArgumentException>(() =>
                new CrowdFlowField(2, 1, 2f, new float[2], new[] { true, false }, 1));
        }

        [TestCase(20)]
        [TestCase(30)]
        [TestCase(40)]
        [TestCase(60)]
        [TestCase(80)]
        public void MonsterMixFollowsSixThreeOne(int count)
        {
            var groups = Enumerable.Range(0, count).GroupBy(CrowdBattle.MonsterFamily)
                .OrderBy(group => group.Key).Select(group => group.Count());
            Assert.That(groups, Is.EqualTo(new[] { count * 6 / 10, count * 3 / 10, count / 10 }));
        }

        [Test]
        public void BakedLoopWrapsAndOneShotClampsWithinItsOwnFrames()
        {
            var clip = new CrowdClip { FirstFrame = 17, FrameCount = 8, Duration = 2f, Loop = true };
            Assert.That(clip.FrameAt(1.99f), Is.EqualTo(24));
            Assert.That(clip.FrameAt(2f), Is.EqualTo(17));
            Assert.That(clip.FrameAt(2.5f), Is.EqualTo(19));
            clip.Loop = false;
            Assert.That(clip.FrameAt(0f), Is.EqualTo(17));
            Assert.That(clip.FrameAt(30f), Is.EqualTo(24));
        }
    }
}
