using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Domain.Content;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Learning;

namespace DaoTriThuc.Domain.Contest
{
    public enum ContestPhase { Draft, Scheduled, Open, Closed, Finalized }
    public sealed record ContestStanding(string StudentId, string Name, int Score, int Rank);
    public sealed record ContestResult(int FirstTry, int AfterRetry, int NotMet, bool Passed, int TownHallHp, bool Won, int Score);
    public sealed record RankClaim(string StudentId, string ContestId, string Condition = "rank");

    /// <summary>In-memory preview. Only feed server-confirmed requirement outcomes and wave checkpoints.</summary>
    public sealed class ContestSession
    {
        private sealed class Entry
        {
            public Entry(string studentId, string name, int hp)
            {
                StudentId = studentId;
                Name = name;
                Hp = hp;
            }

            public string StudentId { get; }
            public string Name { get; }
            public Dictionary<string, RequirementState> Outcomes { get; } = new Dictionary<string, RequirementState>();
            public int Wave { get; set; }
            public int Hp { get; set; }
        }

        private readonly IClock _clock;
        private readonly ContestRules _rules;
        private readonly RewardRules _rewards;
        private readonly QuestionSet _set;
        private readonly HashSet<string> _requirementIds;
        private readonly Dictionary<string, Entry> _attempts = new Dictionary<string, Entry>();
        private readonly HashSet<string> _started = new HashSet<string>();
        private readonly List<string> _attemptIds = new List<string>();
        private int _minutes;

        public ContestSession(string contestId, QuestionSet set, ContestRules rules, RewardRules rewards, IClock clock)
        {
            _requirementIds = new HashSet<string>(set.Requirements.Select(r => r.Code), StringComparer.Ordinal);
            if (_requirementIds.Count != set.Requirements.Count)
            {
                throw new ArgumentException("Duplicate requirement ID.", nameof(set));
            }

            ContestId = contestId;
            _set = set;
            _rules = rules;
            _rewards = rewards;
            _clock = clock;
        }

        public string ContestId { get; }
        public ContestPhase Phase { get; private set; }
        public long? OpenedAtUnixMs { get; private set; }
        public long? ClosesAtUnixMs { get; private set; }
        public IReadOnlyList<ContestStanding> Standings { get; private set; } = Array.Empty<ContestStanding>();

        public void Schedule(int? minutes = null)
        {
            Require(ContestPhase.Draft);
            int duration = minutes ?? _rules.DefaultMinutes;
            if (duration < _rules.MinMinutes || duration > _rules.MaxMinutes)
            {
                throw new ArgumentOutOfRangeException(nameof(minutes));
            }

            _minutes = duration;
            Phase = ContestPhase.Scheduled;
        }

        public void Open()
        {
            Require(ContestPhase.Scheduled);
            long now = _clock.UtcNowUnixMs;
            ClosesAtUnixMs = checked(now + _minutes * 60000L);
            OpenedAtUnixMs = now;
            Phase = ContestPhase.Open;
        }

        // Call from the server timer even when no students are online.
        public void CloseIfExpired()
        {
            if (Phase == ContestPhase.Open && _clock.UtcNowUnixMs >= ClosesAtUnixMs)
            {
                Close();
            }
        }

        public void Close()
        {
            if (Phase == ContestPhase.Finalized)
            {
                return;
            }

            Require(ContestPhase.Open);
            Phase = ContestPhase.Closed;
            var rows = new List<ContestStanding>();
            foreach (string id in _attemptIds)
            {
                Entry entry = _attempts[id];
                rows.Add(new ContestStanding(entry.StudentId, entry.Name, Result(id).Score, 0));
            }

            // UTF-16 ordinal for both tie breakers. Neither affects competition rank.
            var sorted = rows.OrderByDescending(x => x.Score).ThenBy(x => x.Name, StringComparer.Ordinal)
                .ThenBy(x => x.StudentId, StringComparer.Ordinal).ToArray();
            for (int i = 0; i < sorted.Length; i++)
            {
                int rank = i > 0 && sorted[i].Score == sorted[i - 1].Score ? sorted[i - 1].Rank : i + 1;
                sorted[i] = sorted[i] with { Rank = rank };
            }

            Standings = Array.AsReadOnly(sorted);
            Phase = ContestPhase.Finalized;
        }

        public void Start(string studentId, string name, string attemptId, int? startingTownHallHp = null)
        {
            RequireOpen();
            int hp = startingTownHallHp ?? _rules.BaseHp;
            if (hp <= 0 || hp > _rules.BaseHp)
            {
                throw new ArgumentOutOfRangeException(nameof(startingTownHallHp));
            }

            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(attemptId) ||
                _attempts.ContainsKey(attemptId) || !_started.Add(studentId))
            {
                throw new InvalidOperationException("Invalid or duplicate contest attempt.");
            }

            _attemptIds.Add(attemptId);
            _attempts.Add(attemptId, new Entry(studentId, name, hp));
        }

        public void ConfirmRequirement(string attemptId, string requirementId, RequirementState outcome)
        {
            RequireOpen();
            Entry entry = _attempts[attemptId];
            if (outcome is not (RequirementState.FirstTry or RequirementState.AfterRetry or RequirementState.NotMet) ||
                !_requirementIds.Contains(requirementId) ||
                (entry.Outcomes.TryGetValue(requirementId, out var previous) && previous != outcome))
            {
                throw new ArgumentException("Invalid or conflicting requirement outcome.");
            }

            entry.Outcomes[requirementId] = outcome;
        }

        public void ConfirmWave(string attemptId, int wave, int townHallHp)
        {
            RequireOpen();
            Entry entry = _attempts[attemptId];
            if (wave > 0 && wave == entry.Wave && townHallHp == entry.Hp)
            {
                return;
            }

            if (wave != entry.Wave + 1 || wave > _rules.WaveCount || entry.Hp == 0 ||
                townHallHp < 0 || townHallHp > entry.Hp)
            {
                throw new ArgumentException("Invalid wave checkpoint.");
            }

            entry.Wave = wave;
            entry.Hp = townHallHp;
        }

        public ContestResult Result(string attemptId)
        {
            Entry entry = _attempts[attemptId];
            int first = 0;
            int retry = 0;
            bool mandatoryMet = true;
            foreach (Requirement requirement in _set.Requirements)
            {
                entry.Outcomes.TryGetValue(requirement.Code, out var outcome);
                if (outcome == RequirementState.FirstTry)
                {
                    first++;
                }
                else if (outcome == RequirementState.AfterRetry)
                {
                    retry++;
                }
                else if (requirement.IsMandatory)
                {
                    mandatoryMet = false;
                }
            }

            bool won = entry.Wave == _rules.WaveCount && entry.Hp > 0;
            return new ContestResult(first, retry, _set.Requirements.Count - first - retry,
                mandatoryMet && first + retry >= _set.PassThreshold, entry.Hp, won,
                _rules.Score(first, retry, entry.Hp, won));
        }

        public RewardPreview PreviewCompletion(string attemptId, DateTime serviceDay,
            IEnumerable<FirstClaim> first, IEnumerable<PracticeClaim> practice)
        {
            ContestResult result = Result(attemptId);
            return _rewards.Preview(new RewardAttempt(_attempts[attemptId].StudentId, _set.RewardScopeId,
                attemptId, RewardMode.Contest, result.Passed, result.Won, serviceDay), first, practice);
        }

        public RankPreview PreviewRank(string studentId, IEnumerable<RankClaim> claims)
        {
            CloseIfExpired();
            ContestStanding? row = Standings.SingleOrDefault(x => x.StudentId == studentId);
            return _rewards.PreviewRank(ContestId, row?.Rank ?? 0, row?.Score ?? 0,
                Phase == ContestPhase.Finalized, claims.Contains(new RankClaim(studentId, ContestId)));
        }

        public bool CanMakeUp(string studentId)
        {
            CloseIfExpired();
            return Phase == ContestPhase.Finalized && !_started.Contains(studentId);
        }

        /// <summary>Use the regular island battle for makeup. It never enters the contest standings.</summary>
        public RewardPreview PreviewMakeup(RewardAttempt attempt, IEnumerable<FirstClaim> first, IEnumerable<PracticeClaim> practice)
        {
            if (!CanMakeUp(attempt.StudentId) || attempt.RewardScopeId != _set.RewardScopeId || attempt.Mode != RewardMode.Makeup)
            {
                throw new InvalidOperationException("Not eligible for this makeup mission.");
            }

            return _rewards.Preview(attempt, first, practice);
        }

        private void RequireOpen()
        {
            CloseIfExpired();
            Require(ContestPhase.Open);
        }

        private void Require(ContestPhase phase)
        {
            if (Phase != phase)
            {
                throw new InvalidOperationException("Invalid contest phase.");
            }
        }
    }
}
