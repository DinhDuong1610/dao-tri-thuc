using System;
using DaoTriThuc.Domain.Common;
using NUnit.Framework;

namespace DaoTriThuc.Tests
{
    public class HarnessTests
    {
        [TestCase(0u)]
        [TestCase(1u)]
        [TestCase(uint.MaxValue)]
        public void SameSeedProducesSameSequence(uint seed)
        {
            var first = new XorShift32Random(seed);
            var second = new XorShift32Random(seed);
            for (int i = 0; i < 1000; i++)
            {
                Assert.That(first.NextUInt(), Is.EqualTo(second.NextUInt()));
            }
        }

        [Test]
        public void KnownSequenceMatchesXorShift32()
        {
            var random = new XorShift32Random(1);
            Assert.That(new[] { random.NextUInt(), random.NextUInt(), random.NextUInt() },
                Is.EqualTo(new uint[] { 270369, 67634689, 2647435461 }));
        }

        [TestCase(0, 1)]
        [TestCase(-100, 100)]
        [TestCase(int.MinValue, int.MaxValue)]
        [TestCase(int.MaxValue - 1, int.MaxValue)]
        public void NextStaysWithinHalfOpenInterval(int minInclusive, int maxExclusive)
        {
            var random = new XorShift32Random(42);
            for (int i = 0; i < 1000; i++)
            {
                Assert.That(random.Next(minInclusive, maxExclusive),
                    Is.GreaterThanOrEqualTo(minInclusive).And.LessThan(maxExclusive));
            }
        }

        [TestCase(1, 1)]
        [TestCase(2, 1)]
        public void NextRejectsEmptyOrReversedInterval(int minInclusive, int maxExclusive)
        {
            var random = new XorShift32Random(42);
            Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(minInclusive, maxExclusive));
        }

        [Test]
        public void CSharp9RecordSupportsConstructionAndWithExpression()
        {
            var original = new SampleRecord(3);
            var changed = original with { Value = 4 };
            Assert.That(original, Is.EqualTo(new SampleRecord(3)));
            Assert.That(changed.Value, Is.EqualTo(4));
            Assert.That(original.Value, Is.EqualTo(3));
        }

        private sealed record SampleRecord(int Value);
    }
}
