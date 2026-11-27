using DaoTriThuc.Domain.Common;
using NUnit.Framework;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class DomainReferenceTests
    {
        [Test]
        public void SeedOneProducesKnownSequence()
        {
            var random = new XorShift32Random(1u);
            Assert.That(random.NextUInt(), Is.EqualTo(270369u));
            Assert.That(random.NextUInt(), Is.EqualTo(67634689u));
            Assert.That(random.NextUInt(), Is.EqualTo(2647435461u));
        }
    }
}
