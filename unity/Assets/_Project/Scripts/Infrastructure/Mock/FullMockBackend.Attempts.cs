#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Reinforcement;
using DaoTriThuc.Domain.Content;
using DaoTriThuc.Domain.Contest;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Domain.Island;
using DaoTriThuc.Domain.Learning;
using DaoTriThuc.Domain.Learning.Grading;
using Question = DaoTriThuc.Domain.Content.Question;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class FullMockBackend
    {
        private sealed class Attempt
        {
            public Attempt(FullMockBackend server, string assignment, RewardMode mode)
            {
                Assignment = assignment;
                Id = server._keys.NewKey();
                Mode = mode;
                Seed = server._random.NextUInt();
                Island = server._island;
                Battle = server._rules.ToBattle(Island, mode == RewardMode.Contest);
                Hp = Battle.Options.StartingTownHallHp ?? server._combat.BaseHp;
                Funds = new ReinforcementLedger(Id, server._combat.Reinforcement);
                Learning = new LearningAttempt(Id, server._set, server._retryLimit, mode == RewardMode.Practice, server._variants);
                LastWrite = server._clock.UtcNowUnixMs;
                Groups = Array.AsReadOnly(Enumerable.Range(1, server._set.WaveCount).Select(w =>
                    new AttemptGroup(w, Array.AsReadOnly(server._set.RequirementsInWave(w).Select(r =>
                    {
                        var q = r.Original;
                        if (mode == RewardMode.Practice)
                        {
                            server._variants.TryGetValue(r.Code, out string last);
                            int previous = r.Variants.ToList().FindIndex(x => x.Code == last);
                            q = r.Variants[(previous + 1) % r.Variants.Count];
                        }
                        return new AttemptRequirement(server._ids[r.Code], r.Title, server.PublicQuestion(q));
                    }).ToArray()))).ToArray());
            }

            public string Assignment { get; }
            public string Id { get; }
            public RewardMode Mode { get; }
            public uint Seed { get; }
            public IslandState Island { get; }
            public IslandBattle Battle { get; }
            public ReinforcementLedger Funds { get; }
            public LearningAttempt Learning { get; }
            public IReadOnlyList<AttemptGroup> Groups { get; }
            public List<ConfirmedWave> Waves { get; } = new List<ConfirmedWave>();
            public List<FinishedReward> Rewards { get; } = new List<FinishedReward>();
            public CombatState? Sim { get; set; }
            public long LastWrite { get; set; }
            public int Hp { get; set; }
            public int Seq { get; set; } = 1;
            public string Phase { get; set; } = AttemptPhases.Questions;
            public string Outcome { get; set; } = CombatOutcomes.Pending;
            public string Status { get; private set; } = AttemptStatuses.Active;

            public void End(string status)
            {
                Status = status;
                Phase = AttemptPhases.Result;
                Funds.Enter(ReinforcementPhase.Ended);
            }
        }

        public Task<StartAttemptResponse> StartAttemptAsync(StartAttemptRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () =>
            {
                var active = Active(request.AssignmentId);
                if (active != null) return Start(active, true);
                RewardMode mode;
                if (request.AssignmentId == Competition)
                {
                    if (HideContest) throw Error(BackendErrorCodes.NotFound);
                    if (Scored != null || MadeUp) throw Error(BackendErrorCodes.ContestAlreadyPlayed);
                    if (!AwaitingContestFinalization && _contest.CanMakeUp(Student)) mode = RewardMode.Makeup;
                    else if (_contest.Phase == ContestPhase.Open) mode = RewardMode.Contest;
                    else throw Error(BackendErrorCodes.ContestNotOpen);
                }
                else if (request.AssignmentId == Mission)
                    mode = request.Practice && _first.Any(x => x.Condition == "learning") ? RewardMode.Practice : RewardMode.Mission;
                else throw Error(BackendErrorCodes.AssignmentNotAvailable);

                var a = new Attempt(this, request.AssignmentId, mode);
                if (mode == RewardMode.Contest) _contest.Start(Student, _names[0], a.Id);
                _attempts.Add(a.Id, a);
                return Start(a, false);
            }), ct);

        private StartAttemptResponse Start(Attempt a, bool resumed)
        {
            bool contest = a.Mode == RewardMode.Contest;
            var buildings = contest ? a.Battle.Layout.Structures.Where(x => x.Type is not ("wall" or "gate"))
                .Select(x => new IslandBuilding(x.Id, x.Type, x.Level, Cell(x.Cell), 0, false)).ToArray()
                : a.Island.Buildings.Where(x => !x.Stored).Select(ToDto).ToArray();
            int workshop = contest ? 0 : buildings.SingleOrDefault(x => x.Type == "workshop" && x.Status != "ruined")?.Level ?? 0;
            return new StartAttemptResponse(a.Id, resumed, a.Mode.ToString().ToLowerInvariant(), a.Seed,
                _combat.ConfigVersion, a.Battle.Layout.Id, workshop, a.Battle.Options.StartingTownHallHp ?? _combat.BaseHp,
                _combat.Reinforcement.Initial, _set.WaveCount, _set.PassThreshold, _set.Requirements.Count,
                Array.AsReadOnly(_set.Requirements.Where(r => r.IsMandatory).Select(r => _ids[r.Code]).ToArray()),
                a.Groups, Snapshot(a), _combat.BaseHpDisplayMultiplier, a.Battle.Options.WorkshopPct, Array.AsReadOnly(buildings));
        }

        private Attempt Find(string id) => _attempts.TryGetValue(id, out var a) ? a : throw Error(BackendErrorCodes.NotFound);

        private Attempt Require(string id, params string[] phases)
        {
            var a = Find(id);
            if (a.Status == AttemptStatuses.Locked) throw Error(BackendErrorCodes.ContestClosed);
            if (a.Status != AttemptStatuses.Active) throw Error(BackendErrorCodes.AttemptNotActive);
            if (!phases.Contains(a.Phase)) throw Error(BackendErrorCodes.WrongPhase);
            return a;
        }

        public Task<AttemptState> GetAttemptStateAsync(GetAttemptStateRequest request, CancellationToken ct) =>
            Call(() => Snapshot(Find(request.AttemptId)), ct);

        private static string Outcome(RequirementState? state) => state switch
        {
            RequirementState.FirstTry => RequirementOutcomes.FirstTry,
            RequirementState.AfterRetry => RequirementOutcomes.AfterRetry,
            RequirementState.Variant => RequirementOutcomes.PendingRetry,
            _ => RequirementOutcomes.NotMet
        };

        private LearningProgress Progress(Attempt a) => new LearningProgress(a.Learning.MetCount, _set.PassThreshold,
            a.Learning.Passed, Array.AsReadOnly(_set.Requirements.Where(r => r.IsMandatory &&
                a.Learning.OutcomeOf(r.Code) is not (RequirementState.FirstTry or RequirementState.AfterRetry))
                .Select(r => _ids[r.Code]).ToArray()));

        private AttemptState Snapshot(Attempt a) => new AttemptState(a.Id, a.Status, a.Phase, a.Funds.Wave,
            a.Funds.Balance, a.Hp, Array.AsReadOnly(_set.Requirements.Where(r => a.Learning.OutcomeOf(r.Code) != null)
                .Select(r => new RequirementResult(_ids[r.Code], Outcome(a.Learning.OutcomeOf(r.Code)))).ToArray()),
            Pending(a), Array.AsReadOnly(a.Waves.ToArray()), a.Seq, Progress(a), a.Outcome,
            a.Mode == RewardMode.Contest ? Closing : null);

        private Application.Ports.Question PublicQuestion(Question q) => new Application.Ports.Question(_ids[q.Code],
            q.Kind switch
            {
                QuestionKind.SingleChoice => QuestionKinds.SingleChoice,
                QuestionKind.TrueFalse => QuestionKinds.TrueFalse,
                _ => QuestionKinds.ShortAnswer
            }, q.Prompt, q.CodeBlock, q.Options.Count == 0 ? null :
                Array.AsReadOnly(q.Options.Select(x => new QuestionOption(x.Id, x.Text)).ToArray()));

        private PendingQuestion? Pending(Attempt a)
        {
            if (a.Phase is not (AttemptPhases.Questions or AttemptPhases.Review) || a.Learning.Complete) return null;
            var source = a.Learning.Question;
            var q = PublicQuestion(source);
            return new PendingQuestion(_ids[a.Learning.Current.Code], q.QuestionVersionId,
                source.Role == QuestionRole.Original ? QuestionRoles.Original : QuestionRoles.Variant,
                q.Kind, q.Prompt, q.CodeBlock, q.Options);
        }

        public Task<SubmitAnswerResponse> SubmitAnswerAsync(SubmitAnswerRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () =>
            {
                var a = Require(request.AttemptId, AttemptPhases.Questions, AttemptPhases.Review);
                var learning = a.Learning;
                var q = learning.Question;
                if (_ids[q.Code] != request.QuestionVersionId) throw Error(BackendErrorCodes.QuestionNotExpected);
                var answer = request.Answer;
                string display = q.Key switch
                {
                    SingleChoiceKey key when answer is { OptionId: string, Text: null, Value: null } =>
                        q.Options.Single(x => x.Id == key.CorrectOptionId).Text,
                    TrueFalseKey key when answer is { OptionId: null, Text: null, Value: bool } =>
                        key.CorrectAnswer ? "Đúng" : "Sai",
                    ShortAnswerKey key when answer is { OptionId: null, Text: string, Value: null } => key.Accepted[0],
                    _ => throw Error(BackendErrorCodes.ValidationFailed)
                };
                bool correct = MockGrader.Grade(q.Key, answer.OptionId, answer.Value, answer.Text);
                bool wasPassed = learning.Passed;
                learning.BeginSubmit(q.Code);
                var grade = learning.Resolve(q.Code, correct, q.Explanation, q.AnswerDisplay ?? display);
                if (!wasPassed && learning.Passed && a.Mode != RewardMode.Practice)
                    Activity(a.Mode == RewardMode.Contest ? RegionEventKinds.ContestCompleted : RegionEventKinds.MissionCompleted,
                        "assignmentId", a.Assignment);
                if (q.Role == QuestionRole.Variant) _variants[grade.RequirementId] = q.Code;
                if (!correct) learning.AcknowledgeFeedback();
                string outcome = Outcome(learning.State);
                int granted = a.Funds.Credit(grade);
                if (learning.RequirementFinished)
                {
                    if (a.Mode == RewardMode.Contest) _contest.ConfirmRequirement(a.Id, grade.RequirementId, learning.State);
                    if (learning.GroupFinished && !learning.InReview)
                    {
                        a.Funds.Enter(ReinforcementPhase.Deploying);
                        a.Phase = AttemptPhases.Deploying;
                    }
                    else if (learning.Complete) a.Phase = AttemptPhases.Result;
                    else learning.Advance();
                }

                a.LastWrite = _clock.UtcNowUnixMs;
                return new SubmitAnswerResponse(correct, _ids[grade.RequirementId], outcome, q.Explanation,
                    grade.CorrectAnswerDisplay, Pending(a), granted, a.Funds.Balance, Progress(a), Grant(a), a.Phase);
            }), ct);
    }
}
#endif
