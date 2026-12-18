using System;
using System.Linq;
using System.Text.Json;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Reinforcement;
using DaoTriThuc.Domain.Content;
using DaoTriThuc.Domain.Learning;
using NUnit.Framework;
using static DaoTriThuc.Tests.Learning.GradingTests;

namespace DaoTriThuc.Tests.Learning
{
    public class LearningAttemptTests
    {
        // Project the sample's actual identifiers, order, roles and group sizes. Grading is tested separately.
        private static QuestionSet Sample(int? threshold = null, int mandatory = -1)
        {
            JsonElement set = ReadContent("test-vectors/content-validation/valid/demo-python-operators.json");
            Requirement[] requirements = set.GetProperty("requirements").EnumerateArray().Select((r, i) =>
                new Requirement(r.GetProperty("code").GetString()!, "", r.GetProperty("waveGroup").GetInt32(),
                    r.GetProperty("order").GetInt32(), mandatory == i,
                    r.GetProperty("questions").EnumerateArray().Select(q =>
                        new Question(q.GetProperty("code").GetString()!,
                            Enum.Parse<QuestionRole>(q.GetProperty("role").GetString()!, true), "", null,
                            Array.Empty<ChoiceOption>(), new TrueFalseKey(true), "", null)).ToArray())).Reverse().ToArray();
            return new QuestionSet("set", "scope", "", "python", 7, 1,
                threshold ?? set.GetProperty("passThreshold").GetInt32(),
                set.GetProperty("waveGroupSizes").Deserialize<int[]>()!, requirements);
        }

        private static int Limit => ReadContent("config/learning.json").GetProperty("equivalentRetryLimit").GetInt32();

        private static GradeResult Submit(LearningAttempt attempt, bool correct)
        {
            string id = attempt.Question.Code;
            Assert.That(attempt.BeginSubmit(id), Is.Null);
            Assert.That(attempt.State, Is.EqualTo(RequirementState.SubmitPending));
            return attempt.Resolve(id, correct, "why", "6");
        }

        [Test]
        public void PendingLocksProgressAndDuplicateResponsesNeverReplaceEvidence()
        {
            var attempt = new LearningAttempt("a", Sample(), Limit);
            Assert.That(attempt.State, Is.EqualTo(RequirementState.Original));
            Assert.That(attempt.Question.Code, Is.EqualTo("q01"));
            Assert.Throws<InvalidOperationException>(() => attempt.Resolve("q01", true));
            Assert.Throws<InvalidOperationException>(() => attempt.BeginSubmit("q01v1"));
            attempt.BeginSubmit("q01");
            Assert.Throws<InvalidOperationException>(() => attempt.BeginSubmit("q01"));
            Assert.Throws<InvalidOperationException>(() => attempt.Advance());
            Assert.Throws<InvalidOperationException>(() => attempt.Advance(LearningStep.Review));
            Assert.Throws<InvalidOperationException>(() => attempt.AcknowledgeFeedback());
            Assert.Throws<InvalidOperationException>(() => attempt.Resolve("q01v1", true));
            GradeResult wrong = attempt.Resolve("q01", false, "why", "6");
            Assert.That(attempt.OutcomeOf(wrong.RequirementId), Is.Null);
            Assert.That((attempt.State, wrong.Explanation, wrong.CorrectAnswerDisplay),
                Is.EqualTo((RequirementState.Feedback, "why", "6")));
            Assert.That(wrong.EligibleForReinforcement, Is.False);
            Assert.Throws<InvalidOperationException>(() => attempt.Advance());
            attempt.AcknowledgeFeedback();
            Assert.That((attempt.State, attempt.Question.Code), Is.EqualTo((RequirementState.Variant, "q01v1")));
            attempt.BeginSubmit("q01v1");
            Assert.That(attempt.BeginSubmit("q01"), Is.SameAs(wrong));
            Assert.That(attempt.Resolve("q01", true), Is.SameAs(wrong));
            Assert.That(attempt.State, Is.EqualTo(RequirementState.SubmitPending));
            GradeResult retry = attempt.Resolve("q01v1", true);
            Assert.That(retry.State, Is.EqualTo(RequirementState.AfterRetry));
            Assert.That(retry.EligibleForReinforcement, Is.True);
            Assert.Throws<InvalidOperationException>(() => attempt.Advance(LearningStep.NextGroup));
            attempt.Advance();
            Assert.That(attempt.Resolve("q01v1", false), Is.SameAs(retry));
            Assert.That(attempt.OutcomeOf(wrong.RequirementId), Is.EqualTo(RequirementState.AfterRetry));
            Assert.That(attempt.MetCount, Is.EqualTo(1));
            Assert.That(attempt.Question.Code, Is.EqualTo("q02"));
        }

        [TestCase(0, false, 1)]
        [TestCase(1, false, 2)]
        [TestCase(9, false, 3)]
        [TestCase(9, true, 2)]
        public void WrongAnswersAlwaysShowFeedbackAndStopAtLimitOrExhaustion(int limit, bool practice, int count)
        {
            var attempt = new LearningAttempt("a", Sample(), limit, practice);
            string first = attempt.Current.Code;
            for (int i = 0; i < count; i++)
            {
                Assert.That(Submit(attempt, false).State, Is.EqualTo(RequirementState.Feedback));
                attempt.AcknowledgeFeedback();
            }

            Assert.That(attempt.State, Is.EqualTo(RequirementState.NotMet));
            Assert.That(attempt.MetCount, Is.Zero);
            attempt.Advance();
            Assert.That(attempt.OutcomeOf(first), Is.EqualTo(RequirementState.NotMet));
            Assert.That(attempt.Question.Code, Is.EqualTo(practice ? "q02v1" : "q02"));
        }

        [Test]
        public void PracticeRotatesIncludingRetryAndWrapsToFirstVariant()
        {
            QuestionSet set = Sample();
            var first = new LearningAttempt("a", set, Limit);
            Submit(first, false);
            first.AcknowledgeFeedback();
            Submit(first, true);
            var practice = new LearningAttempt("b", set, Limit, true, first.VariantHistory());
            Assert.That(practice.Question.Code, Is.EqualTo("q01v2"));
            Submit(practice, false);
            practice.AcknowledgeFeedback();
            Assert.That(practice.Question.Code, Is.EqualTo("q01v1"));
            Assert.That(Submit(practice, true).State, Is.EqualTo(RequirementState.AfterRetry));
            practice.Advance();
            Assert.That(practice.Question.Code, Is.EqualTo("q02v1"));
            Assert.That(Submit(practice, true).State, Is.EqualTo(RequirementState.FirstTry));
            var next = new LearningAttempt("c", set, Limit, true, practice.VariantHistory());
            Assert.That(next.Question.Code, Is.EqualTo("q01v2"));
        }

        [Test]
        public void SamplePassesOnSixthResultBeforeLastGroup()
        {
            var attempt = new LearningAttempt("a", Sample(), Limit);
            for (int i = 1; i <= 8; i++)
            {
                Assert.That(attempt.Current.WaveGroup, Is.EqualTo(1 + (i - 1) / 3));
                GradeResult result = Submit(attempt, true);
                Assert.That(result.State, Is.EqualTo(RequirementState.FirstTry));
                Assert.That(result.CorrectAnswerDisplay, Is.Null);
                Assert.That(result.Passed, Is.EqualTo(i >= 6));
                Assert.That(attempt.GroupFinished, Is.EqualTo(i == 3 || i == 6 || i == 8));
                if (i < 8)
                {
                    if (attempt.GroupFinished)
                    {
                        Assert.Throws<InvalidOperationException>(() => attempt.Advance());
                    }

                    attempt.Advance(attempt.GroupFinished ? LearningStep.NextGroup : LearningStep.NextRequirement);
                }
            }

            Assert.That(attempt.Complete, Is.True);
            Assert.Throws<InvalidOperationException>(() => attempt.Advance(LearningStep.Review));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MandatoryRequirementControlsPassEvenAboveThreshold(bool met)
        {
            var attempt = new LearningAttempt("a", Sample(1, 1), Limit);
            Assert.That(Submit(attempt, true).Passed, Is.False);
            attempt.Advance();
            Submit(attempt, false);
            attempt.AcknowledgeFeedback();
            Assert.That(Submit(attempt, met).Passed, Is.EqualTo(met));
            if (!met)
            {
                attempt.AcknowledgeFeedback();
            }

            attempt.Advance();
            Assert.That(Submit(attempt, true).Passed, Is.EqualTo(met));
        }

        [Test]
        public void RemainingGroupsInReviewCanPassWithoutGrants()
        {
            var attempt = new LearningAttempt("a", Sample(), Limit);
            var ledger = new ReinforcementLedger("a", new ReinforcementConfig(6, 2));
            for (int i = 1; i <= 8; i++)
            {
                if (i == 4)
                {
                    ledger.Enter(ReinforcementPhase.Deploying);
                    ledger.Enter(ReinforcementPhase.WaveRunning);
                    ledger.Enter(ReinforcementPhase.Review);
                    attempt.Advance(LearningStep.Review);
                    Submit(attempt, false);
                    attempt.AcknowledgeFeedback();
                }
                else if (i > 1)
                {
                    attempt.Advance();
                }

                GradeResult grade = Submit(attempt, true);
                Assert.That(grade.InReview, Is.EqualTo(i > 3));
                Assert.That(grade.EligibleForReinforcement, Is.EqualTo(i <= 3));
                Assert.That(ledger.Credit(grade), Is.EqualTo(i <= 3 ? 2 : 0));
                Assert.That(grade.Passed, Is.EqualTo(i >= 6));
            }

            Assert.That(attempt.Complete, Is.True);
            Assert.That(ledger.Balance, Is.EqualTo(12));
        }

        [Test]
        public void InvalidSetCannotDoubleCountOrSkipRequirements()
        {
            QuestionSet sample = Sample();
            Assert.Throws<ArgumentException>(() => new LearningAttempt("", sample, Limit));
            Requirement first = sample.RequirementsInWave(1)[0];
            QuestionSet Set(params Requirement[] requirements) =>
                new QuestionSet("s", "s", "", "", 7, 1, 1, new[] { requirements.Length }, requirements);
            Assert.Throws<ArgumentOutOfRangeException>(() => new LearningAttempt("a", sample, -1));
            Assert.Throws<ArgumentException>(() => new LearningAttempt("a", Set(first, first), Limit));
            Assert.Throws<ArgumentException>(() => new LearningAttempt("a", Set(sample.RequirementsInWave(2)[0]), Limit));
            var outside = new QuestionSet("s", "s", "", "", 7, 1, 1, new[] { 1 },
                new[] { first, sample.RequirementsInWave(2)[0] });
            Assert.Throws<ArgumentException>(() => new LearningAttempt("a", outside, Limit));
            var duplicate = new Requirement("other", "", 1, 2, false, first.Questions);
            Assert.Throws<ArgumentException>(() => new LearningAttempt("a", Set(first, duplicate), Limit));
            var noVariants = new Requirement("only", "", 1, 1, false, new[] { first.Original });
            Assert.Throws<ArgumentException>(() => new LearningAttempt("a", Set(noVariants), Limit, true));
        }
    }
}
