namespace DaoTriThuc.Application.Ports
{
    public static class BackendErrorCodes
    {
        public const string Unauthenticated = "UNAUTHENTICATED";
        public const string Forbidden = "FORBIDDEN";
        public const string NotFound = "NOT_FOUND";
        public const string ValidationFailed = "VALIDATION_FAILED";
        public const string IdempotencyMismatch = "IDEMPOTENCY_MISMATCH";
        public const string VersionConflict = "VERSION_CONFLICT";
        public const string ClientOutdated = "CLIENT_OUTDATED";
        public const string RateLimited = "RATE_LIMITED";
        public const string Internal = "INTERNAL";
        public const string InvalidCredentials = "INVALID_CREDENTIALS";
        public const string AccountLocked = "ACCOUNT_LOCKED";
        public const string AssignmentNotAvailable = "ASSIGNMENT_NOT_AVAILABLE";
        public const string ContestNotOpen = "CONTEST_NOT_OPEN";
        public const string ContestAlreadyPlayed = "CONTEST_ALREADY_PLAYED";
        public const string ConfigMismatch = "CONFIG_MISMATCH";
        public const string AttemptNotActive = "ATTEMPT_NOT_ACTIVE";
        public const string QuestionNotExpected = "QUESTION_NOT_EXPECTED";
        public const string ContestClosed = "CONTEST_CLOSED";
        public const string WrongPhase = "WRONG_PHASE";
        public const string InsufficientReinforcement = "INSUFFICIENT_REINFORCEMENT";
        public const string UnknownSlot = "UNKNOWN_SLOT";
        public const string OccupiedSlot = "OCCUPIED_SLOT";
        public const string MissingTower = "MISSING_TOWER";
        public const string UnknownTowerType = "UNKNOWN_TOWER_TYPE";
        public const string TowerLevelLimit = "TOWER_LEVEL_LIMIT";
        public const string InvalidSquadId = "INVALID_SQUAD_ID";
        public const string UnknownSquadType = "UNKNOWN_SQUAD_TYPE";
        public const string UnknownSquad = "UNKNOWN_SQUAD";
        public const string UnknownRallyPoint = "UNKNOWN_RALLY_POINT";
        public const string SquadLimit = "SQUAD_LIMIT";
        public const string UnknownCommand = "UNKNOWN_COMMAND";
        public const string RepairRequired = "REPAIR_REQUIRED";
        public const string InvalidBuilding = "INVALID_BUILDING";
        public const string InvalidLayout = "INVALID_LAYOUT";
        public const string NotMovable = "NOT_MOVABLE";
        public const string NotStored = "NOT_STORED";
        public const string NotDamaged = "NOT_DAMAGED";
        public const string MaxLevel = "MAX_LEVEL";
        public const string SeqGap = "SEQ_GAP";
        public const string ImplausibleResult = "IMPLAUSIBLE_RESULT";
        public const string InsufficientMaterials = "INSUFFICIENT_MATERIALS";
        public const string InvalidPlacement = "INVALID_PLACEMENT";
        public const string LimitReached = "LIMIT_REACHED";
        public const string LevelCap = "LEVEL_CAP";
        public const string NotStorable = "NOT_STORABLE";
        public const string NameRejected = "NAME_REJECTED";
        public const string NameAlreadySet = "NAME_ALREADY_SET";
    }
}
