using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Common;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class StaticMockBackend : MockBackendBase, IBackendClient
    {
        private const string _version = "0.1.0";
        private const string _serverTime = "2026-11-28T08:00:00Z";
        private const string _missionTitle = "Toán tử Python";
        private const int _startingBalance = 35;
        private readonly IIdempotencyKeyFactory _keys;
        private readonly Dictionary<string, MockAttempt> _attempts = new Dictionary<string, MockAttempt>();
        private readonly List<WalletEntry> _ledger = new List<WalletEntry>();
        private readonly GetIslandResponse[] _islands;
        private MockAttempt? Active(string assignment) =>
            _attempts.Values.SingleOrDefault(a => a.Assignment == assignment && !a.Completed);
        private int _balance = _startingBalance;

        public StaticMockBackend() : this(new XorShift32Random(211))
        {
        }

        public StaticMockBackend(IRandom random)
        {
            _keys = new MockIdempotencyKeyFactory(random);
            _islands = Enumerable.Range(1, _islandNames.Length).Select(CreateIsland).ToArray();
        }

        public Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct) => Call(() =>
            new LoginResponse(new SessionTokens("mock-access-token", "mock-refresh-token", "2099-01-01T00:00:00Z"),
                new StudentProfile(Id(1), _studentNames[0], Id(20), Id(21), _islands[0].IslandId), _version, _serverTime), ct);

        public Task<GetAppConfigResponse> GetAppConfigAsync(GetAppConfigRequest request, CancellationToken ct) =>
            Call(() => new GetAppConfigResponse(_version, "1.1.0", _serverTime, 4), ct);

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
                new MissionItem(Id(22), AssignmentKinds.Mission, _missionTitle, null, false, false, Active(Id(22))?.Id,
                    true, 3, null),
                new MissionItem(Id(23), AssignmentKinds.Contest, _missionTitle, null, false, false, Active(Id(23))?.Id,
                    false, 0, new MissionContest(Id(24), ContestStates.Open, "2026-11-28T08:30:00Z",
                        _attempts.Values.Any(a => a.Assignment == Id(23)), false))
            })), ct);

        public Task<GetWalletResponse> GetWalletAsync(GetWalletRequest request, CancellationToken ct) =>
            Call(() => new GetWalletResponse(_balance, Array.AsReadOnly(
                _ledger.AsEnumerable().Reverse().Take(request.Limit).ToArray())), ct);

        public Task<GetContestBoardResponse> GetContestBoardAsync(GetContestBoardRequest request, CancellationToken ct) =>
            Call(() => new GetContestBoardResponse(ContestStates.Open, Array.Empty<ContestRow>()), ct);

    }
}
