using System.Collections.Generic;

namespace DaoTriThuc.Application.Ports
{
    public record GetRegionSnapshotRequest(long SinceEventId);
    public record RegionInfo(string Id, string Name);
    public record RegionMember(string StudentId, int Rank, int BuildScore, int Balance);
    public record RegionIsland(string StudentId, int Slot, string DisplayName, string? IslandName, int IslandLevel,
        int BuildScore, int Rank, int MissionsCompleted, int ContestsCompleted, IReadOnlyList<string> Badges, bool Online);
    public record ActiveContest(string ContestId, string AssignmentId, string Title, string State, string? ClosesAt,
        string MyAttemptState);
    public record RegionEvent(long Id, string Kind, string StudentId, string DisplayName,
        IReadOnlyDictionary<string, object?> Payload, string At);
    public record GetRegionSnapshotResponse(RegionInfo Region, RegionMember Me, IReadOnlyList<RegionIsland> Islands,
        ActiveContest? ActiveContest, IReadOnlyList<RegionEvent> Events, string ServerTime);

    public record GetIslandRequest(string StudentId);
    public record IslandBuilding(string Id, string Type, int Level, IReadOnlyList<int>? Cell, int Rotation, bool Stored,
        string Status = "intact", int RepairCost = 0);
    public record IslandBadge(string ContestId, string Tier);
    public record GetIslandResponse(string IslandId, string StudentId, string? Name, int LayoutVersion, int IslandLevel,
        int BuildScore, IReadOnlyList<IslandBuilding> Buildings, IReadOnlyList<IslandBadge> Badges, int? Balance = null);

    public record GetMissionsRequest();
    public record MissionContest(string ContestId, string State, string? ClosesAt, bool Scored, bool MakeupAvailable);
    public record MissionItem(string AssignmentId, string Kind, string Title, string? DueAt, bool LearningRewardClaimed,
        bool CombatRewardClaimed, string? ActiveAttemptId, bool PracticeAvailable, int PracticeRewardsLeftToday,
        MissionContest? Contest);
    public record GetMissionsResponse(IReadOnlyList<MissionItem> Items);

    public record GetWalletRequest(int Limit);
    public record WalletEntry(int Delta, string Kind, int BalanceAfter, string At);
    public record GetWalletResponse(int Balance, IReadOnlyList<WalletEntry> Entries);

    public record GetContestBoardRequest(string ContestId);
    public record ContestRow(int Rank, string StudentId, string DisplayName, string? IslandName, int Score, string? Badge);
    public record GetContestBoardResponse(string State, IReadOnlyList<ContestRow> Rows);
}
