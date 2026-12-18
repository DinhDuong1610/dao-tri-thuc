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
        public const string InvalidSlot = "INVALID_SLOT";
        public const string SlotOccupied = "SLOT_OCCUPIED";
        public const string NoUnitInSlot = "NO_UNIT_IN_SLOT";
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
