using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class StaticMockBackend : IBackendClient
    {
        private const string _version = "0.1.0";
        private const string _serverTime = "2026-11-28T08:00:00Z";
        private const string _missionTitle = "Toán tử Python";
        private const int _startingBalance = 35;
        private readonly object _gate = new object();
        private readonly IIdempotencyKeyFactory _keys;
        private readonly Dictionary<string, (object Request, object Response)> _commands =
            new Dictionary<string, (object Request, object Response)>();
        private readonly Dictionary<string, MockAttempt> _attempts = new Dictionary<string, MockAttempt>();
        private readonly List<WalletEntry> _ledger = new List<WalletEntry>();
        private readonly GetIslandResponse[] _islands;
        private MockAttempt? _activeAttempt;
        private int _balance = _startingBalance;
        private string? _nextError;

        public StaticMockBackend() : this(new XorShift32Random(211))
        {
        }

        public StaticMockBackend(IRandom random)
        {
            _keys = new MockIdempotencyKeyFactory(random);
            _islands = Enumerable.Range(1, _islandNames.Length).Select(CreateIsland).ToArray();
        }

        public int SimulatedLatencyMs { get; set; }

        public void FailNextCall(string code)
        {
            lock (_gate)
            {
                _nextError = code ?? throw new ArgumentNullException(nameof(code));
            }
        }

        public Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct) => Call(() =>
            new LoginResponse(new SessionTokens("mock-access-token", "mock-refresh-token", "2099-01-01T00:00:00Z"),
                new StudentProfile(Id(1), _studentNames[0], Id(20), Id(21), _islands[0].IslandId), _version, _serverTime), ct);

        public Task<GetAppConfigResponse> GetAppConfigAsync(GetAppConfigRequest request, CancellationToken ct) =>
            Call(() => new GetAppConfigResponse(_version, _version, _serverTime, 4), ct);

        public Task<GetRegionSnapshotResponse> GetRegionSnapshotAsync(GetRegionSnapshotRequest request,
            CancellationToken ct) => Call(() =>
        {
            var ranked = _islands.OrderByDescending(island => island.BuildScore).ToArray();
            var islands = _islands.Select((island, index) =>
                new RegionIsland(island.StudentId, index + 1, _studentNames[index], island.Name, island.IslandLevel,
                    island.BuildScore, Array.FindIndex(ranked, entry => entry.BuildScore == island.BuildScore) + 1,
                    index == 0 ? _attempts.Values.Count(attempt => attempt.Completed) : index,
                    0, Array.Empty<string>(), index % 2 == 0)).ToArray();
            return new GetRegionSnapshotResponse(new RegionInfo(Id(21), "Lớp 7A"),
                new RegionMember(islands[0].StudentId, islands[0].Rank, islands[0].BuildScore, _balance),
                Array.AsReadOnly(islands), null, Array.Empty<RegionEvent>(), _serverTime);
        }, ct);

        public Task<GetIslandResponse> GetIslandAsync(GetIslandRequest request, CancellationToken ct) => Call(() =>
        {
            var island = _islands.FirstOrDefault(item => item.StudentId == request.StudentId)
                ?? throw Error(BackendErrorCodes.NotFound);
            return island.StudentId == Id(1) ? island with { Balance = _balance } : island;
        }, ct);

        public Task<GetMissionsResponse> GetMissionsAsync(GetMissionsRequest request, CancellationToken ct) =>
            Call(() => new GetMissionsResponse(Array.AsReadOnly(new[]
            {
                new MissionItem(Id(22), AssignmentKinds.Mission, _missionTitle, null, false, false, _activeAttempt?.Id,
                    true, 3, null)
            })), ct);

        public Task<GetWalletResponse> GetWalletAsync(GetWalletRequest request, CancellationToken ct) =>
            Call(() => new GetWalletResponse(_balance, Array.AsReadOnly(
                _ledger.AsEnumerable().Reverse().Take(request.Limit).ToArray())), ct);

        public Task<GetContestBoardResponse> GetContestBoardAsync(GetContestBoardRequest request, CancellationToken ct) =>
            Call(() => new GetContestBoardResponse(ContestStates.Open, Array.Empty<ContestRow>()), ct);

        public Task<LogClientErrorResponse> LogClientErrorAsync(LogClientErrorRequest request, CancellationToken ct) =>
            Call(() => new LogClientErrorResponse(), ct);

        public Task<LogPilotEventResponse> LogPilotEventAsync(LogPilotEventRequest request, CancellationToken ct) =>
            Call(() => new LogPilotEventResponse(), ct);

        private async Task<T> Call<T>(Func<T> action, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            int latency = SimulatedLatencyMs;
            if (latency > 0)
            {
                await Task.Delay(latency, ct).ConfigureAwait(false);
            }

            lock (_gate)
            {
                ct.ThrowIfCancellationRequested();
                if (_nextError != null)
                {
                    string code = _nextError;
                    _nextError = null;
                    throw Error(code);
                }

                return action();
            }
        }

        private T Write<T>(string key, object request, Func<T> action, Func<object, bool>? matches = null)
        {
            if (_commands.TryGetValue(key, out var previous))
            {
                if (!(matches?.Invoke(previous.Request) ?? Equals(request, previous.Request)) ||
                    previous.Response is not T response)
                {
                    throw Error(BackendErrorCodes.IdempotencyMismatch);
                }

                return response;
            }

            T result = action();
            _commands.Add(key, (request, result!));
            return result;
        }

        private static string Id(int value) => $"00000000-0000-4000-8000-{value:D12}";

        private static BackendException Error(string code, string? details = null)
        {
            int httpStatus = code switch
            {
                BackendErrorCodes.Unauthenticated or BackendErrorCodes.InvalidCredentials => 401,
                BackendErrorCodes.Forbidden => 403,
                BackendErrorCodes.NotFound => 404,
                BackendErrorCodes.IdempotencyMismatch or BackendErrorCodes.VersionConflict
                    or BackendErrorCodes.ConfigMismatch => 409,
                BackendErrorCodes.AccountLocked => 423,
                BackendErrorCodes.ClientOutdated => 426,
                BackendErrorCodes.RateLimited => 429,
                BackendErrorCodes.Internal => 500,
                _ => 400
            };
            return new BackendException(code, httpStatus, details);
        }
    }
}
