using System;
using System.Text.Json;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Reinforcement;
using DaoTriThuc.Domain.Learning;
using DaoTriThuc.Tests.Learning;
using NUnit.Framework;
using static DaoTriThuc.Tests.Combat.CombatFixture;

namespace DaoTriThuc.Tests.Combat
{
    public class ReinforcementTests
    {
        private static GradeResult Met(string attempt, string requirement, int wave) =>
            new GradeResult(attempt, requirement, "q", wave, true, false, RequirementState.FirstTry, false, null, null);

        [Test]
        public void ReplayLedgerContract()
        {
            ReinforcementConfig config = Arena().Reinforcement;
            JsonElement attempts = GradingTests.ReadContent("test-vectors/reinforcement.json").GetProperty("attempts");
            Assert.That(attempts.GetArrayLength(), Is.GreaterThanOrEqualTo(2));
            foreach (JsonElement attempt in attempts.EnumerateArray())
            {
                string id = attempt.GetProperty("attemptId").GetString()!;
                var ledger = new ReinforcementLedger(id, config);
                Assert.That(ledger.Balance, Is.EqualTo(attempt.GetProperty("initial").GetInt32()));
                Assert.That(config.PerRequirementMet, Is.EqualTo(attempt.GetProperty("perRequirementMet").GetInt32()));
                foreach (JsonElement step in attempt.GetProperty("steps").EnumerateArray())
                {
                    JsonElement input = step.GetProperty("input");
                    JsonElement expected = step.GetProperty("result");
                    switch (step.GetProperty("action").GetString())
                    {
                        case "met":
                            Assert.That(ledger.Credit(Met(id, input.GetString()!, ledger.Wave)), Is.EqualTo(expected.GetInt32()));
                            break;
                        case "spend":
                            Assert.That(ledger.TrySpend(input.GetInt32()), Is.EqualTo(expected.GetBoolean()));
                            break;
                        case "enter":
                            ledger.Enter(Enum.Parse<ReinforcementPhase>(input.GetString()!));
                            Assert.That(expected.GetBoolean(), Is.True);
                            break;
                        default:
                            Assert.Fail(step.ToString());
                            break;
                    }

                    Assert.That(ledger.Balance, Is.EqualTo(step.GetProperty("balance").GetInt32()), step.ToString());
                    Assert.That(ledger.GrantedThisWave, Is.EqualTo(step.GetProperty("grantedThisWave").GetInt32()));
                }
            }
        }

        [Test]
        public void RejectsInvalidConfigAndIgnoresIneligibleReceiptsEvenDuringQuestions()
        {
            var config = new ReinforcementConfig(1, 4);
            Assert.Throws<ArgumentException>(() => new ReinforcementLedger("", config));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ReinforcementLedger("a", new ReinforcementConfig(-1, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ReinforcementLedger("a", new ReinforcementConfig(0, -1)));
            var ledger = new ReinforcementLedger("a", config);
            GradeResult result = Met("a", "r1", 1);
            Assert.That(ledger.Credit(result with { InReview = true }), Is.Zero);
            Assert.That(ledger.Credit(result with { Correct = false, State = RequirementState.Feedback }), Is.Zero);
            Assert.That(ledger.Credit(result with { RequirementId = "" }), Is.Zero);
            Assert.That(ledger.Credit(result with { State = RequirementState.AfterRetry }), Is.EqualTo(4));
            Assert.That(ledger.Balance, Is.EqualTo(5));
        }

        [Test]
        public void DeployUsesFullBalanceThenOnlyNewGrantsAndRollsBackOnInvalidCommand()
        {
            CombatConfig config = Arena();
            var ledger = new ReinforcementLedger("a", config.Reinforcement);
            var commands = new DeployCommand[] { new DeployCommand.PlaceTower(1, 1, "bolt_tower") };
            Assert.Throws<InvalidOperationException>(() => ledger.DeployFirst(config, config.StandardLayout, 1, commands));
            Assert.That(ledger.Credit(Met("other", "r", 1)), Is.Zero);
            Assert.That(ledger.Credit(Met("a", "r", 2)), Is.Zero);
            Assert.That(ledger.Credit(Met("a", "r", 1)), Is.EqualTo(2));
            ledger.Enter(ReinforcementPhase.Deploying);
            Assert.Throws<CombatDeploymentException>(() => ledger.DeployFirst(config, config.StandardLayout, 1,
                new[] { commands[0], commands[0] }));
            Assert.That(ledger.Balance, Is.EqualTo(8));
            CombatState first = ledger.DeployFirst(config, config.StandardLayout, 1, commands);
            Assert.That(first.ReinforcementRemaining, Is.EqualTo(5));
            Assert.That(ledger.Balance, Is.EqualTo(5));
            Assert.That(Finish(first).Won, Is.True);
            ledger.Enter(ReinforcementPhase.Questions);
            ledger.Credit(Met("a", "r2", 2));
            ledger.Enter(ReinforcementPhase.Deploying);
            var unrelated = new CombatState(config, config.StandardLayout, 1, Array.Empty<DeployCommand>(), 1);
            Assert.Throws<InvalidOperationException>(() => ledger.DeployNext(unrelated, Array.Empty<DeployCommand>()));
            CombatState second = ledger.DeployNext(first, new[] { new DeployCommand.UpgradeTower(2, 1) });
            Assert.That(second.ReinforcementRemaining, Is.EqualTo(4));
            Assert.That(ledger.Balance, Is.EqualTo(4));
            Assert.That(ledger.Phase, Is.EqualTo(ReinforcementPhase.WaveRunning));
            Assert.Throws<InvalidOperationException>(() => ledger.DeployNext(first, commands));
            ledger.Enter(ReinforcementPhase.Review);
            Assert.Throws<InvalidOperationException>(() => ledger.Enter(ReinforcementPhase.Questions));
            ledger.Enter(ReinforcementPhase.Ended);
            Assert.Throws<InvalidOperationException>(() => ledger.Enter(ReinforcementPhase.Deploying));
        }
    }
}
