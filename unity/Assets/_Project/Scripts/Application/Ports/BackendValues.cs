namespace DaoTriThuc.Application.Ports
{
    public static class RequirementOutcomes
    {
        public const string FirstTry = "first_try";
        public const string AfterRetry = "after_retry";
        public const string NotMet = "not_met";
        public const string PendingRetry = "pending_retry";
    }

    public static class AttemptPhases
    {
        public const string Questions = "questions";
        public const string Deploying = "deploying";
        public const string WaveRunning = "wave_running";
        public const string Review = "review";
        public const string Result = "result";
    }

    public static class AttemptStatuses
    {
        public const string Active = "active";
        public const string Completed = "completed";
        public const string Abandoned = "abandoned";
        public const string Locked = "locked";
    }

    public static class AttemptModes
    {
        public const string Mission = "mission";
        public const string Practice = "practice";
        public const string Contest = "contest";
        public const string Makeup = "makeup";
    }

    public static class CombatOutcomes
    {
        public const string Pending = "pending";
        public const string Won = "won";
        public const string Lost = "lost";
        public const string None = "none";
    }

    public static class QuestionRoles
    {
        public const string Original = "original";
        public const string Variant = "variant";
    }

    public static class QuestionKinds
    {
        public const string SingleChoice = "singleChoice";
        public const string TrueFalse = "trueFalse";
        public const string ShortAnswer = "shortAnswer";
    }

    public static class DeploymentKinds
    {
        public const string Place = "place";
        public const string Upgrade = "upgrade";
    }

    public static class DeploymentUnitTypes
    {
        public const string Archer = "archer";
        public const string Cannon = "cannon";
        public const string Frost = "frost";
    }

    public static class IslandCommandKinds
    {
        public const string Build = "build";
        public const string Upgrade = "upgrade";
        public const string SaveLayout = "save_layout";
        public const string Store = "store";
        public const string PlaceStored = "place_stored";
        public const string Rename = "rename";
    }

    public static class RewardKinds
    {
        public const string LearningFirst = "learning_first";
        public const string Practice = "practice";
        public const string CombatFirst = "combat_first";
    }

    public static class ContestStates
    {
        public const string Draft = "draft";
        public const string Scheduled = "scheduled";
        public const string Open = "open";
        public const string Closed = "closed";
        public const string Finalized = "finalized";
    }

    public static class ContestAttemptStates
    {
        public const string None = "none";
        public const string Active = "active";
        public const string Completed = "completed";
    }

    public static class AssignmentKinds
    {
        public const string Mission = "mission";
        public const string Contest = "contest";
    }

    public static class BadgeTiers
    {
        public const string Gold = "gold";
        public const string Silver = "silver";
        public const string Bronze = "bronze";
    }

    public static class RegionEventKinds
    {
        public const string MissionCompleted = "mission_completed";
        public const string ContestCompleted = "contest_completed";
        public const string BuildingBuilt = "building_built";
        public const string BuildingUpgraded = "building_upgraded";
        public const string BadgeAwarded = "badge_awarded";
        public const string RankUp = "rank_up";
    }

    public static class WalletEntryKinds
    {
        public const string LearningFirst = RewardKinds.LearningFirst;
        public const string CombatFirst = RewardKinds.CombatFirst;
        public const string Practice = RewardKinds.Practice;
        public const string ContestRank = "contest_rank";
        public const string RegradeBonus = "regrade_bonus";
        public const string Build = IslandCommandKinds.Build;
        public const string Upgrade = IslandCommandKinds.Upgrade;
        public const string Adjustment = "adjustment";
    }
}
