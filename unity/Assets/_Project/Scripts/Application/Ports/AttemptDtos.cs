using System.Collections.Generic;

namespace DaoTriThuc.Application.Ports
{
    public record StartAttemptRequest(string AssignmentId, bool Practice, string IdempotencyKey);
    public record QuestionOption(string Id, string Text);
    public record Question(string QuestionVersionId, string Kind, string Prompt, string? CodeBlock,
        IReadOnlyList<QuestionOption>? Options);
    public record AttemptRequirement(string RequirementId, string Title, Question Question);
    public record AttemptGroup(int Wave, IReadOnlyList<AttemptRequirement> Requirements);
    public record StartAttemptResponse(string AttemptId, bool Resumed, string Mode, long Seed, string ConfigVersion,
        string LayoutId, int WorkshopLevel, int BaseHp, int Reinforcement, int WaveCount, int PassThreshold,
        int RequirementCount, IReadOnlyList<string> MandatoryRequirementIds, IReadOnlyList<AttemptGroup> Groups,
        AttemptState State);

    public record GetAttemptStateRequest(string AttemptId);
    public record RequirementResult(string RequirementId, string Outcome);
    public record PendingQuestion(string RequirementId, string QuestionVersionId, string Role, string Kind, string Prompt,
        string? CodeBlock, IReadOnlyList<QuestionOption>? Options);
    public record DeployedUnit(int SlotId, string UnitType, int Level);
    public record LearningProgress(int Met, int Threshold, bool Passed, IReadOnlyList<string> MandatoryMissing);
    public record AttemptState(string AttemptId, string State, string Phase, int CurrentWave, int Reinforcement,
        int BaseHp, IReadOnlyList<RequirementResult> Results, PendingQuestion? PendingQuestion,
        IReadOnlyList<DeployedUnit> Units, LearningProgress Learning, string CombatOutcome, string? ContestClosesAt);

    // Populate only the field that matches the question kind.
    public record Answer(string? OptionId = null, bool? Value = null, string? Text = null);
    public record SubmitAnswerRequest(string AttemptId, string QuestionVersionId, Answer Answer, string IdempotencyKey);
    public record GrantedReward(string Kind, int Amount, int BalanceAfter);
    public record SubmitAnswerResponse(bool Correct, string RequirementId, string RequirementOutcome, string Explanation,
        string? CorrectAnswerDisplay, PendingQuestion? NextQuestion, int ReinforcementGranted, int Reinforcement,
        LearningProgress Learning, IReadOnlyList<GrantedReward> Rewards, string Phase);

    public record DeploymentCommand(int Seq, string Kind, int SlotId, string? UnitType = null);
    public record StartWaveRequest(string AttemptId, int Wave, IReadOnlyList<DeploymentCommand> Commands,
        string IdempotencyKey);
    public record StartWaveResponse(bool Accepted, int Reinforcement, IReadOnlyList<DeployedUnit> Units, string Phase);

    public record LeakedEnemies(int Normal, int Fast, int Tank);
    public record ReportWaveRequest(string AttemptId, int Wave, int BaseHpAfter, LeakedEnemies Leaked, int Ticks,
        string SimHash, string IdempotencyKey);
    public record ReportWaveResponse(bool Accepted, string Phase, int CurrentWave, int BaseHp, string CombatOutcome,
        IReadOnlyList<GrantedReward> Rewards, bool Flagged);

    public record FinishAttemptRequest(string AttemptId, string IdempotencyKey);
    public record FinishedRequirement(string RequirementId, string Title, string Outcome);
    public record FinishedLearning(int Met, int Threshold, bool Passed, IReadOnlyList<FinishedRequirement> Results);
    public record FinishedCombat(string Outcome, int BaseHp);
    public record FinishedReward(string Kind, int Amount);
    public record FinishedContest(int Score, int ProvisionalRank);
    public record FinishAttemptResponse(FinishedLearning Learning, FinishedCombat Combat,
        IReadOnlyList<FinishedReward> Rewards, int Balance, FinishedContest? Contest);
}
