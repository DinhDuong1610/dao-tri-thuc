using System;
using System.Linq;
using System.Text.Json;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Domain.Content;
using DaoTriThuc.Domain.Contest;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Learning;
using NUnit.Framework;
using static DaoTriThuc.Tests.Learning.GradingTests;

namespace DaoTriThuc.Tests.Contest
{
    public class ContestTests
    {
        private sealed class Clock : IClock
        {
            public long UtcNowUnixMs { get; set; }
        }

        private readonly Clock _clock = new Clock();
        private readonly JsonElement _data = ReadContent("test-vectors/contest.json");
        private readonly CombatConfig _combat = CombatConfig.Parse(ReadContent("config/combat.json").GetRawText());
        private readonly RewardRules _economy = RewardRules.Parse(ReadContent("config/economy.json").GetRawText());
        private readonly DateTime _day = new DateTime(2026, 12, 18);
        private ContestRules _rules = null!;
        private ContestSession _session = null!;

        [SetUp]
        public void Setup()
        {
            _clock.UtcNowUnixMs = 0;
            _rules = new ContestRules(ReadContent("config/contest.json").GetRawText(), _combat);
            _session = CreateSession("contest");
        }

        private ContestSession CreateSession(string id, bool duplicate = false)
        {
            string[] mandatory = _data.GetProperty("mandatory").Deserialize<string[]>()!;
            Requirement[] requirements = _data.GetProperty("requirements").Deserialize<string[]>()!.Select((code, i) =>
                new Requirement(code, "", i + 1, 1, mandatory.Contains(code), new[]
                {
                    new Question(code + "-q", QuestionRole.Original, "", null, Array.Empty<ChoiceOption>(),
                        new TrueFalseKey(true), "", null)
                })).ToArray();
            if (duplicate)
            {
                requirements[1] = requirements[0];
            }

            var set = new QuestionSet("set", "scope", "", "python", 7, 1, _data.GetProperty("passThreshold").GetInt32(),
                Enumerable.Repeat(1, requirements.Length).ToArray(), requirements);
            return new ContestSession(id, set, _rules, _economy, _clock);
        }

        [Test]
        public void SharedVectors()
        {
            Assert.That(_rules.ConfigVersion, Is.EqualTo(_data.GetProperty("configVersion").GetString()));
            var published = Combat.CombatFixture.ForVersion(_data.GetProperty("combatConfigVersion").GetString()!);
            Assert.That((_combat.BaseHp, _combat.Waves.Count), Is.EqualTo((published.BaseHp, published.Waves.Count)));
            Assert.That(_economy.ConfigVersion, Is.EqualTo(_data.GetProperty("economyConfigVersion").GetString()));
            Assert.That(_rules.BaseHp, Is.EqualTo(_data.GetProperty("baseHp").GetInt32()));
            Assert.That(_rules.WaveCount, Is.EqualTo(_data.GetProperty("waveCount").GetInt32()));
            foreach (JsonElement row in _data.GetProperty("cases").EnumerateArray())
            {
                string id = row.GetProperty("id").GetString()!;
                var session = CreateSession(id);
                session.Schedule(row.GetProperty("durationMinutes").GetInt32());
                _clock.UtcNowUnixMs = row.GetProperty("openedAtUnixMs").GetInt64();
                session.Open();
                JsonElement[] attempts = row.GetProperty("attempts").EnumerateArray().ToArray();
                foreach (JsonElement attempt in attempts)
                {
                    string student = attempt.GetProperty("studentId").GetString()!;
                    session.Start(student, attempt.GetProperty("name").GetString()!, student);
                    int index = 0;
                    foreach (JsonElement state in attempt.GetProperty("outcomes").EnumerateArray())
                    {
                        session.ConfirmRequirement(student, _data.GetProperty("requirements")[index++].GetString()!,
                            Enum.Parse<RequirementState>(state.GetString()!));
                    }

                    int wave = 0;
                    foreach (JsonElement hp in attempt.GetProperty("confirmedWaveHp").EnumerateArray())
                    {
                        session.ConfirmWave(student, ++wave, hp.GetInt32());
                    }
                }

                _clock.UtcNowUnixMs = row.GetProperty("closedAtUnixMs").GetInt64();
                session.CloseIfExpired();
                if (id == "manual")
                {
                    Assert.That(session.Phase, Is.EqualTo(ContestPhase.Open));
                    session.Close();
                }

                Assert.That(session.Phase, Is.EqualTo(ContestPhase.Finalized));
                foreach (JsonElement attempt in attempts)
                {
                    string student = attempt.GetProperty("studentId").GetString()!;
                    ContestResult result = session.Result(student);
                    Assert.That(result.Score, Is.EqualTo(attempt.GetProperty("expectedScore").GetInt32()), student);
                    Assert.That(result.Passed, Is.EqualTo(attempt.GetProperty("passed").GetBoolean()));
                    Assert.That(result.Won, Is.EqualTo(attempt.GetProperty("won").GetBoolean()));
                    Assert.That(result.NotMet, Is.EqualTo(3 - result.FirstTry - result.AfterRetry));
                    Assert.That(session.CanMakeUp(student), Is.False);
                }

                int position = 0;
                foreach (JsonElement expected in row.GetProperty("expected").EnumerateArray())
                {
                    string student = expected.GetProperty("studentId").GetString()!;
                    ContestStanding standing = session.Standings[position++];
                    Assert.That(standing.StudentId, Is.EqualTo(student));
                    Assert.That(standing.Score, Is.EqualTo(session.Result(student).Score));
                    Assert.That(standing.Rank, Is.EqualTo(expected.GetProperty("rank").GetInt32()));
                    string? tier = expected.GetProperty("tier").GetString();
                    Assert.That(session.PreviewRank(student, Array.Empty<RankClaim>()), Is.EqualTo(
                        new RankPreview(expected.GetProperty("materials").GetInt32(), tier == null ? null : new Badge(id, tier))));
                }

                Assert.That(session.Standings, Has.Count.EqualTo(position));
                foreach (string absent in row.GetProperty("absent").Deserialize<string[]>()!)
                {
                    Assert.That(session.CanMakeUp(absent), Is.True);
                    Assert.That(session.PreviewRank(absent, Array.Empty<RankClaim>()), Is.EqualTo(new RankPreview(0, null)));
                }
            }
        }

        [Test]
        public void LifecycleAndUnattendedExpiry()
        {
            _session.CloseIfExpired();
            Assert.That(_session.Phase, Is.EqualTo(ContestPhase.Draft));
            Assert.Throws<InvalidOperationException>(_session.Open);
            Assert.Throws<InvalidOperationException>(_session.Close);
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Schedule(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => _session.Schedule(46));
            _session.Schedule();
            Assert.That(_session.Phase, Is.EqualTo(ContestPhase.Scheduled));
            Assert.Throws<InvalidOperationException>(() => _session.Schedule());
            Assert.Throws<InvalidOperationException>(() => _session.Start("s", "", "a"));
            _clock.UtcNowUnixMs = 77;
            _session.Open();
            Assert.That(_session.OpenedAtUnixMs, Is.EqualTo(77));
            Assert.That(_session.ClosesAtUnixMs, Is.EqualTo(1200077));
            Assert.Throws<InvalidOperationException>(_session.Open);
            _clock.UtcNowUnixMs = 1200078;
            _session.CloseIfExpired();
            Assert.That(_session.Phase, Is.EqualTo(ContestPhase.Finalized));
            Assert.That(_session.Standings, Is.Empty);
            Assert.Throws<InvalidOperationException>(_session.Open);
            Assert.Throws<InvalidOperationException>(() => _session.Schedule());
        }

        private void Start()
        {
            _session.Schedule(5);
            _session.Open();
            _session.Start("s", "An", "a");
        }

        [Test]
        public void ScoredAttemptUsesStandardCombat()
        {
            _session.Schedule();
            _session.Open();
            var options = _session.Start("s", "An", "a");
            var layout = _combat.StandardLayout.WithIslandStructures(Array.Empty<StructurePlacement>());
            var state = new CombatState(_combat, layout, 1, Array.Empty<DeployCommand>(), 1, options);
            Assert.That(state.Layout, Is.SameAs(_combat.StandardLayout));
            Assert.That(state.TownHallHp, Is.EqualTo(_combat.BaseHp));
            Assert.That(state.WorkshopPct, Is.Zero);
        }

        [Test]
        public void OnlyConfirmedProgressBeforeDeadlineCounts()
        {
            Start();
            Assert.That(_rules.CombatOptions, Is.EqualTo(new CombatAttemptOptions(IsContest: true, StartingTownHallHp: 60)));
            Assert.Throws<InvalidOperationException>(() => _session.Start("s", "", "b"));
            Assert.Throws<InvalidOperationException>(() => _session.Start("t", "", "a"));
            Assert.Throws<ArgumentException>(() => _session.ConfirmRequirement("a", "unknown", RequirementState.FirstTry));
            Assert.Throws<ArgumentException>(() => _session.ConfirmRequirement("a", "r1", RequirementState.SubmitPending));
            Assert.Throws<ArgumentException>(() => _session.ConfirmWave("a", 2, 20));
            Assert.Throws<ArgumentException>(() => _session.ConfirmWave("a", 1, 61));
            Assert.Throws<ArgumentException>(() => _session.ConfirmWave("a", 1, -1));
            _clock.UtcNowUnixMs = 299999;
            for (int i = 0; i < 2; i++)
            {
                _session.ConfirmRequirement("a", "r1", RequirementState.AfterRetry);
                _session.ConfirmWave("a", 1, 29);
            }

            Assert.Throws<ArgumentException>(() => _session.ConfirmRequirement("a", "r1", RequirementState.FirstTry));
            Assert.Throws<ArgumentException>(() => _session.ConfirmWave("a", 2, 30));
            _clock.UtcNowUnixMs++;
            Assert.Throws<InvalidOperationException>(() => _session.ConfirmWave("a", 2, 0));
            Assert.Throws<InvalidOperationException>(() => _session.ConfirmRequirement("a", "r2", RequirementState.FirstTry));
            Assert.Throws<InvalidOperationException>(() => _session.Start("t", "", "b"));
            Assert.That(_session.Result("a"), Is.EqualTo(new ContestResult(0, 1, 2, false, 29, false, 10)));
            var board = _session.Standings;
            _session.Close();
            _session.CloseIfExpired();
            Assert.That(_session.Standings, Is.SameAs(board));
        }

        [Test]
        public void CompletionAndRankUseIndependentKeys()
        {
            Start();
            var empty = Array.Empty<FirstClaim>();
            var history = Array.Empty<PracticeClaim>();
            _session.ConfirmRequirement("a", "r1", RequirementState.FirstTry);
            _session.ConfirmRequirement("a", "r2", RequirementState.AfterRetry);
            Assert.That(_session.PreviewCompletion("a", _day, empty, history).Total, Is.EqualTo(80));
            for (int wave = 1; wave <= 3; wave++)
            {
                _session.ConfirmWave("a", wave, 6);
            }

            Assert.Throws<ArgumentException>(() => _session.ConfirmWave("a", 4, 6));
            Assert.That(_session.PreviewCompletion("a", _day, empty, history).Total, Is.EqualTo(100));
            var learned = new[] { new FirstClaim("s", "scope", "learning", "a") };
            Assert.That(_session.PreviewCompletion("a", _day, learned, history).Total, Is.EqualTo(20));
            learned[0] = learned[0] with { AttemptId = "old" };
            Assert.That(_session.PreviewCompletion("a", _day, learned, history).Total, Is.EqualTo(10));
            var full = Enumerable.Range(1, 3).Select(i => new PracticeClaim("s", _day, i, "p" + i));
            Assert.That(_session.PreviewCompletion("a", _day, learned, full).Total, Is.Zero);
            var claims = new[] { new RankClaim("s", "other") };
            Assert.That(_session.PreviewRank("s", claims).Materials, Is.Zero);
            _session.Close();
            Assert.That(_session.PreviewRank("s", claims).Materials, Is.EqualTo(30));
            claims[0] = new RankClaim("s", "contest");
            Assert.That(_session.PreviewRank("s", claims), Is.EqualTo(new RankPreview(0, null)));
        }

        [Test]
        public void LossAllowsReviewAndOnlyAbsentStudentsGetMakeup()
        {
            Start();
            var makeup = new RewardAttempt("t", "scope", "b", RewardMode.Makeup, true, true, _day);
            RewardPreview Preview(RewardAttempt attempt) =>
                _session.PreviewMakeup(attempt, Array.Empty<FirstClaim>(), Array.Empty<PracticeClaim>());
            Assert.Throws<InvalidOperationException>(() => Preview(makeup));
            _session.ConfirmWave("a", 1, 0);
            Assert.Throws<ArgumentException>(() => _session.ConfirmWave("a", 2, 0));
            _session.ConfirmRequirement("a", "r1", RequirementState.FirstTry);
            _session.ConfirmRequirement("a", "r2", RequirementState.AfterRetry);
            _session.Close();
            Assert.That(_session.Result("a").Passed, Is.True);
            Assert.That(Preview(makeup).Total, Is.EqualTo(100));
            Assert.Throws<InvalidOperationException>(() => Preview(makeup with { StudentId = "s" }));
            Assert.Throws<InvalidOperationException>(() => Preview(makeup with { RewardScopeId = "other" }));
            Assert.Throws<InvalidOperationException>(() => Preview(makeup with { Mode = RewardMode.Contest }));
            Assert.That(_session.Standings.Single().StudentId, Is.EqualTo("s"));
        }

        [Test]
        public void RejectUnsupportedPolicyAndInvalidScores()
        {
            Assert.Throws<ArgumentException>(() => CreateSession("bad", duplicate: true));
            string json = ReadContent("config/contest.json").GetRawText().Replace("standardCompetition", "dense");
            Assert.Throws<FormatException>(() => new ContestRules(json, _combat));
            Assert.Throws<ArgumentException>(() => _rules.Score(0, 0, 0, true));
            Assert.Throws<ArgumentException>(() => _rules.Score(-1, 0, 60, false));
            Assert.Throws<ArgumentException>(() => _rules.Score(1, -1, 60, false));
            Assert.Throws<ArgumentException>(() => _rules.Score(0, 0, 61, false));
            Assert.Throws<ArgumentException>(() => _rules.Score(0, 0, -1, false));
        }
    }
}
