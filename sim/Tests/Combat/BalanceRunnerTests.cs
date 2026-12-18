using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using DaoTriThuc.BalanceRunner;
using DaoTriThuc.Domain.Combat.Core;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Combat
{
    public class BalanceRunnerTests
    {
        private static string Log(string name) => Path.Combine(AppContext.BaseDirectory, "audit", name + ".json");

        [Test]
        public void ReducedMatrixCoversBothBarracksAndWorkshopExtremes()
        {
            var config = CombatConfig.Parse(CombatFixture.ReadConfig().ToJsonString());
            var rows = Matrix.Generate(config, new uint[] { 42 }, new[] { 0, 3, 6, 8 });
            Assert.That(rows.Length, Is.EqualTo(112));
            Assert.That(rows.Select(r => r.Workshop).Distinct(), Is.EquivalentTo(new[] { 0, 45 }));
            Assert.That(rows.Select(r => r.Level).Distinct(), Is.EquivalentTo(new[] { 1, 2 }));
            var output = new StringWriter();
            Assert.That(Matrix.Check(config, rows, output), Is.True, output.ToString());
            rows[0] = rows[0] with { Ticks = new long[] { 899 } };
            Assert.That(Matrix.Check(config, rows, output), Is.False);
            Assert.That(output.ToString(), Does.Contain("FAIL Duration"));
        }

        [TestCase("matched", 0, "Wave 2: MATCH")]
        [TestCase("tampered", 1, "Wave 2: MISMATCH townHallHpAfter")]
        public void AuditContinuesFromSimulatedState(string name, int code, string expected)
        {
            var output = new StringWriter();
            Assert.That(Program.Run(new[] { "--audit", Log(name) }, output), Is.EqualTo(code));
            Assert.That(output.ToString(), Does.Contain("Wave 1: MATCH").And.Contain(expected).And.Contain("Wave 3: MATCH"));
        }

        [TestCase("enemyKillsByType")]
        [TestCase("robotsAliveBySquad")]
        [TestCase("lowestStructureHp")]
        [TestCase("simHash")]
        [TestCase("won")]
        public void DetectsEachChangedField(string field)
        {
            var log = JsonNode.Parse(File.ReadAllText(Log("matched")))!;
            log["waves"]![0]!["reported"]![field] = null;
            var output = new StringWriter();
            Assert.That(Audit.Replay(log.ToJsonString(), output), Is.False);
            Assert.That(output.ToString(), Does.Contain("Wave 1: MISMATCH " + field));
        }

        [Test]
        public void RejectsTruncatedWin()
        {
            var log = JsonNode.Parse(File.ReadAllText(Log("matched")))!;
            log["waves"]!.AsArray().RemoveAt(2);
            Assert.Throws<InvalidDataException>(() => Audit.Replay(log.ToJsonString(), TextWriter.Null));
        }
    }
}
