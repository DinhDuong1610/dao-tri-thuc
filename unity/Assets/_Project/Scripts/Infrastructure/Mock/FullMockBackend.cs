#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Common;
using DaoTriThuc.Domain.Content;
using DaoTriThuc.Domain.Contest;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Island;
using DaoTriThuc.Domain.Learning;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class FullMockBackend : MockBackendBase, IBackendClient, ITelemetry
    {
        void ITelemetry.StartSession() { }
        void ITelemetry.EndSession() { }
        void ITelemetry.MissionComplete(Guid assignmentId) { }
        void ITelemetry.PracticeReturn(Guid assignmentId) { }
        void ITelemetry.ClientError(string clientVersion, string scene, string errorCode) { }
        Task ITelemetry.FlushAsync(CancellationToken ct) => Task.CompletedTask;

        private sealed class SystemClock : IClock
        {
            public long UtcNowUnixMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        // Freeze time for one transaction, including any simulation work inside it.
        private sealed class TransactionClock : IClock
        {
            public long UtcNowUnixMs { get; set; }
        }

        private readonly IClock _source;
        private readonly TransactionClock _clock = new TransactionClock();
        private readonly IRandom _random;
        private readonly MockIdempotencyKeyFactory _keys;
        private readonly QuestionSet _set;
        private readonly CombatConfig _combat;
        private readonly IslandRules _rules;
        private readonly RewardRules _rewards;
        private readonly ContestSession _contest;
        private readonly List<FirstClaim> _first = new List<FirstClaim>();
        private readonly List<PracticeClaim> _practice = new List<PracticeClaim>();
        private readonly List<WalletEntry> _ledger = new List<WalletEntry>();
        private readonly List<IslandBadge> _badges = new List<IslandBadge>();
        private readonly Dictionary<string, Attempt> _attempts = new Dictionary<string, Attempt>();
        private readonly Dictionary<string, string> _variants = new Dictionary<string, string>();
        private readonly string[] _blocked;
        private readonly int _minName, _maxName, _retryLimit, _poll, _feedLimit;
        private readonly List<RegionEvent> _events = new List<RegionEvent>();
        private string? _peerAttempt;
        private IslandBadge? _peerBadge;
        private readonly long _abandonMs;
        private readonly string[] _names = { "Lam Vân", "Mộc Sam", "Hạ Miên" };
        private readonly Dictionary<string, string> _ids = new Dictionary<string, string>();
        private IslandState _island;
        private string? _name;
        private int _balance;
        private bool _finalized;
        private const string _version = "0.1.0";
        private static string Student => Id(1);
        private static string Mission => Id(22);
        private static string Competition => Id(23);
        private static string Iso(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime
            .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        public string DemoOpensAt { get; } = "2031-01-01T07:00:00Z";
        private string Now => Iso(_clock.UtcNowUnixMs);
        private DateTime Day => DateTimeOffset.FromUnixTimeMilliseconds(_clock.UtcNowUnixMs).UtcDateTime.AddHours(7).Date;
        private string? Closing => _contest.ClosesAtUnixMs is long ms ? Iso(ms) : null;
        private string Status => AwaitingContestFinalization && _contest.Phase == ContestPhase.Finalized ? "closed" : _contest.Phase.ToString().ToLowerInvariant();
        private Attempt? Scored => _attempts.Values.SingleOrDefault(x => x.Mode == RewardMode.Contest);
        private Attempt? Active(string assignment) => _attempts.Values.SingleOrDefault(x =>
            x.Assignment == assignment && x.Status == AttemptStatuses.Active);

        public FullMockBackend(string contentRoot, IClock? clock = null, IRandom? random = null)
            : this(path => File.ReadAllText(Path.Combine(contentRoot, path)), clock, random) { }

        public FullMockBackend(Func<string, string> read, IClock? clock = null, IRandom? random = null)
        {
            _source = clock ?? new SystemClock();
            _random = random ?? new XorShift32Random(210);
            _keys = new MockIdempotencyKeyFactory(_random);
            _set = MockContent.LoadSet(read("examples/sets/demo-python-operators.json"));
            string combat = read("config/combat.json");
            string island = read("config/island.json");
            _combat = CombatConfig.Parse(combat);
            _rules = IslandRules.Parse(island, combat);
            _island = new IslandState(0, _rules.Starting.Buildings.Select((b, n) => b with { Id = Id(601 + n) }));
            _rewards = RewardRules.Parse(read("config/economy.json"));
            _contest = new ContestSession(Id(24), _set, new ContestRules(read("config/contest.json"), _combat), _rewards, _clock);
            _contest.Schedule();
            var learning = MockContent.Parse(read("config/learning.json"));
            _retryLimit = (int)learning.Element("equivalentRetryLimit")!;
            _abandonMs = (long)learning.Element("attemptAbandonHours")! * 3600000;
            var region = MockContent.Parse(read("config/region.json"));
            _poll = (int)region.Element("pollIntervalSeconds")!;
            _feedLimit = (int)region.Element("activityFeedLimit")!;
            var name = MockContent.Parse(island).Element("name")!;
            _minName = (int)name.Element("minLength")!;
            _maxName = (int)name.Element("maxLength")!;
            _blocked = read("config/name-blocklist.txt").Split('\n').Select(x => x.Trim())
                .Where(x => x.Length > 0 && !x.StartsWith("#", StringComparison.Ordinal)).Select(Clean).ToArray();
            int index = 1000;
            foreach (var r in _set.Requirements)
            {
                _ids.Add(r.Code, Id(index++));
                foreach (var q in r.Questions) _ids.Add(q.Code, Id(index++));
            }
        }

        public bool HideContest { get; set; }
        public bool AwaitingContestFinalization { get; set; }
        private bool _demoPeers;
        private bool MadeUp => _attempts.Values.Any(x => x.Mode == RewardMode.Makeup && x.Learning.Passed);

        public void OpenContest(bool includePeer = true, bool demoPeers = false)
        {
            lock (_gate)
            {
                _clock.UtcNowUnixMs = _source.UtcNowUnixMs;
                _contest.Open();
                if (includePeer)
                {
                    // A simulated classmate has answered the first group, without a wave checkpoint yet.
                    _peerAttempt = Id(25);
                    _contest.Start(Id(2), _names[1], _peerAttempt);
                    foreach (var r in _set.RequirementsInWave(1))
                        _contest.ConfirmRequirement(_peerAttempt, r.Code, RequirementState.FirstTry);
                    if (demoPeers)
                    {
                        _demoPeers = true;
                        _contest.Start(Id(3), _names[2], Id(26));
                        _contest.Start(Id(4), "Minh An", Id(27));
                        foreach (var r in _set.RequirementsInWave(1))
                        {
                            _contest.ConfirmRequirement(Id(26), r.Code, RequirementState.FirstTry);
                            _contest.ConfirmRequirement(Id(27), r.Code, RequirementState.AfterRetry);
                        }
                    }
                }
            }
        }

        public void CloseContest()
        {
            lock (_gate)
            {
                _contest.Close();
                BeforeCall();
            }
        }

        protected override void BeforeCall()
        {
            _clock.UtcNowUnixMs = _source.UtcNowUnixMs;
            _contest.CloseIfExpired();
            if (!_finalized && _contest.Phase == ContestPhase.Finalized)
            {
                var scored = Scored;
                if (scored?.Status == AttemptStatuses.Active) scored.End(AttemptStatuses.Locked);
                if (AwaitingContestFinalization) return;
                var award = _contest.PreviewRank(Student, Array.Empty<RankClaim>());
                if (award.Badge != null)
                {
                    _badges.Add(new IslandBadge(_contest.ContestId, award.Badge.Tier));
                    Post(award.Materials, WalletEntryKinds.ContestRank);
                    Activity(RegionEventKinds.BadgeAwarded, "tier", award.Badge.Tier);
                }
                var peerAward = _contest.PreviewRank(Id(2), Array.Empty<RankClaim>());
                if (peerAward.Badge != null) _peerBadge = new IslandBadge(_contest.ContestId, peerAward.Badge.Tier);
                _finalized = true;
            }

            foreach (var attempt in _attempts.Values)
                if (attempt.Status == AttemptStatuses.Active && _clock.UtcNowUnixMs - attempt.LastWrite >= _abandonMs)
                    attempt.End(AttemptStatuses.Abandoned);
        }

        private void Post(int delta, string kind)
        {
            _balance = checked(_balance + delta);
            _ledger.Add(new WalletEntry(delta, kind, _balance, Now));
        }

        private IReadOnlyList<GrantedReward> Grant(Attempt a)
        {
            var result = new List<GrantedReward>();
            var preview = _rewards.Preview(new RewardAttempt(Student, _set.RewardScopeId, a.Id, a.Mode,
                a.Learning.Passed, a.Outcome == CombatOutcomes.Won, Day), _first, _practice);
            void Add(int amount, string kind, string condition)
            {
                if (amount == 0) return;
                if (kind == RewardKinds.Practice)
                    _practice.Add(new PracticeClaim(Student, Day, preview.Slot!.Value, a.Id));
                else
                    _first.Add(new FirstClaim(Student, _set.RewardScopeId, condition, a.Id));
                Post(amount, kind);
                result.Add(new GrantedReward(kind, amount, _balance));
                a.Rewards.Add(new FinishedReward(kind, amount));
            }

            Add(preview.Learning, RewardKinds.LearningFirst, "learning");
            Add(preview.Combat, RewardKinds.CombatFirst, "combat");
            Add(preview.Practice, RewardKinds.Practice, "practice");
            return result.AsReadOnly();
        }

        public Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct) => Call(() =>
            new LoginResponse(new SessionTokens("mock-access-token", "mock-refresh-token", Iso(_clock.UtcNowUnixMs + 3600000)),
                new StudentProfile(Student, _names[0], Id(20), Id(21), Id(31)), _version, Now), ct);

        public Task<GetAppConfigResponse> GetAppConfigAsync(GetAppConfigRequest request, CancellationToken ct) =>
            Call(() => new GetAppConfigResponse(_version, _combat.ConfigVersion, Now, _poll), ct);

        public Task<GetWalletResponse> GetWalletAsync(GetWalletRequest request, CancellationToken ct) =>
            Call(() => new GetWalletResponse(_balance, _ledger.AsEnumerable().Reverse().Take(request.Limit).ToArray()), ct);

        public Task<GetMissionsResponse> GetMissionsAsync(GetMissionsRequest request, CancellationToken ct) => Call(() =>
        {
            bool learned = _first.Any(x => x.Condition == "learning");
            bool won = _first.Any(x => x.Condition == "combat");
            int left = _rewards.Preview(new RewardAttempt(Student, _set.RewardScopeId, "", RewardMode.Mission,
                false, false, Day), _first, _practice).RewardsLeftToday;
            var items = new List<MissionItem>
            {
                new MissionItem(Mission, AssignmentKinds.Mission, _set.Title, null, learned, won, Active(Mission)?.Id,
                    learned, left, null),
                new MissionItem(Competition, AssignmentKinds.Contest, _set.Title, null, learned, won, Active(Competition)?.Id,
                    false, left, new MissionContest(_contest.ContestId, Status, Closing, Scored != null,
                        !AwaitingContestFinalization && !MadeUp && _contest.CanMakeUp(Student)))
            };
            if (HideContest) items.RemoveAt(1);
            return new GetMissionsResponse(items);
        }, ct);

        public Task<GetContestBoardResponse> GetContestBoardAsync(GetContestBoardRequest request, CancellationToken ct) =>
            Call(() =>
            {
                if (HideContest || request.ContestId != _contest.ContestId) throw Error(BackendErrorCodes.NotFound);
                return new GetContestBoardResponse(Status, Board());
            }, ct);

        private IReadOnlyList<ContestRow> Board()
        {
            var rows = new List<ContestRow>();
            var a = Scored;
            if (a != null)
                rows.Add(new ContestRow(0, Student, _names[0], _name ?? "Đảo của " + _names[0],
                    _contest.Result(a.Id).Score, _badges.SingleOrDefault()?.Tier));
            if (_peerAttempt != null)
                rows.Add(new ContestRow(0, Id(2), _names[1], Island(2).Name, _contest.Result(_peerAttempt).Score, _peerBadge?.Tier));
            if (_demoPeers)
            {
                AddPeer(3, 26, _names[2], "Đảo Trăng");
                AddPeer(4, 27, "Minh An", "Đảo Gió");
            }
            void AddPeer(int id, int attempt, string name, string island)
            {
                var badge = _finalized ? _contest.PreviewRank(Id(id), Array.Empty<RankClaim>()).Badge?.Tier : null;
                rows.Add(new ContestRow(0, Id(id), name, island, _contest.Result(Id(attempt)).Score, badge));
            }
            if (_finalized)
                return _contest.Standings.Select(s =>
                {
                    var row = rows.Single(x => x.StudentId == s.StudentId);
                    return row with { Rank = s.Rank, Badge = AwaitingContestFinalization ? null : row.Badge };
                }).ToArray();
            return rows.OrderByDescending(x => x.Score).ThenBy(x => x.DisplayName, StringComparer.Ordinal)
                .ThenBy(x => x.StudentId, StringComparer.Ordinal)
                .Select(x => x with { Rank = 1 + rows.Count(other => other.Score > x.Score) }).ToArray();
        }
    }
}
#endif
