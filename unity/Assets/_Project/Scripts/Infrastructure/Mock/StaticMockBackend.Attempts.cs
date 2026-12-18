using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DaoTriThuc.Application.Ports;

namespace DaoTriThuc.Infrastructure.Mock
{
    public sealed partial class StaticMockBackend
    {
        private const int _initialReinforcement = 6;
        private const int _reinforcementPerRequirement = 2;
        private const int _initialBaseHp = 10;
        private const int _passThreshold = 6;
        private const int _waveCount = 3;
        private const int _requirementCount = 8;

        public Task<StartAttemptResponse> StartAttemptAsync(StartAttemptRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () =>
            {
                if (request.AssignmentId != Id(22))
                {
                    throw Error(BackendErrorCodes.AssignmentNotAvailable);
                }

                bool resumed = _activeAttempt != null;
                if (_activeAttempt == null)
                {
                    var attempt = new MockAttempt(_keys.NewKey(), request.Practice ? AttemptModes.Practice : AttemptModes.Mission);
                    _attempts.Add(attempt.Id, attempt);
                    _activeAttempt = attempt;
                }

                return _activeAttempt.StartResponse(resumed);
            }), ct);

        public Task<AttemptState> GetAttemptStateAsync(GetAttemptStateRequest request, CancellationToken ct) =>
            Call(() => GetAttempt(request.AttemptId).Snapshot(), ct);

        public Task<SubmitAnswerResponse> SubmitAnswerAsync(SubmitAnswerRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () => ActiveAttempt(request.AttemptId).Answer(request)), ct);

        public Task<StartWaveResponse> StartWaveAsync(StartWaveRequest request, CancellationToken ct) => Call(() =>
        {
            var snapshot = request with { Commands = request.Commands.ToArray() };
            return Write(request.IdempotencyKey, snapshot, () => ActiveAttempt(request.AttemptId).StartWave(snapshot),
                previous => previous is StartWaveRequest wave &&
                    (wave with { Commands = snapshot.Commands }) == snapshot &&
                    wave.Commands.SequenceEqual(snapshot.Commands));
        }, ct);

        public Task<ReportWaveResponse> ReportWaveAsync(ReportWaveRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () => ActiveAttempt(request.AttemptId).ReportWave(request)), ct);

        public Task<FinishAttemptResponse> FinishAttemptAsync(FinishAttemptRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () =>
            {
                var response = ActiveAttempt(request.AttemptId).Finish(_balance);
                _activeAttempt = null;
                return response;
            }), ct);

        private MockAttempt GetAttempt(string id) => _attempts.TryGetValue(id, out var attempt)
            ? attempt : throw Error(BackendErrorCodes.NotFound);

        private MockAttempt ActiveAttempt(string id)
        {
            var attempt = GetAttempt(id);
            if (attempt.Completed)
            {
                throw Error(BackendErrorCodes.AttemptNotActive);
            }

            return attempt;
        }

        private sealed class MockAttempt
        {
            private readonly string _mode;
            private readonly IReadOnlyList<AttemptGroup> _groups;
            private readonly List<RequirementResult> _results = new List<RequirementResult>();
            private IReadOnlyList<DeployedUnit> _units = Array.Empty<DeployedUnit>();
            private int _questionIndex;
            private bool _variant;
            private int _nextSeq = 1;
            private string _phase = AttemptPhases.Questions;
            private string _combatOutcome = CombatOutcomes.Pending;
            private int _wave = 1;
            private int _reinforcement = _initialReinforcement;
            private int _baseHp = _initialBaseHp;

            public MockAttempt(string id, string mode)
            {
                Id = id;
                _mode = mode;
                _groups = Array.AsReadOnly(Enumerable.Range(1, _waveCount).Select(wave =>
                    new AttemptGroup(wave, Array.AsReadOnly(Enumerable.Range((wave - 1) * 3,
                        wave == _waveCount ? 2 : 3).Select(index => new AttemptRequirement(
                            StaticMockBackend.Id(100 + index), Title(index), MakeQuestion(index, false))).ToArray())))
                    .ToArray());
            }

            public string Id { get; }
            public bool Completed { get; private set; }

            private LearningProgress Learning
            {
                get
                {
                    int met = _results.Count(result => result.Outcome == RequirementOutcomes.FirstTry
                        || result.Outcome == RequirementOutcomes.AfterRetry);
                    return new LearningProgress(met, _passThreshold, met >= _passThreshold, Array.Empty<string>());
                }
            }

            public StartAttemptResponse StartResponse(bool resumed) => new StartAttemptResponse(Id, resumed, _mode,
                2918273, _version, "standard", 1, _baseHp, _reinforcement, _waveCount, _passThreshold, _requirementCount,
                Array.Empty<string>(), _groups, Snapshot());

            public AttemptState Snapshot() => new AttemptState(Id,
                Completed ? AttemptStatuses.Completed : AttemptStatuses.Active, _phase, _wave, _reinforcement, _baseHp,
                Array.AsReadOnly(_results.ToArray()), CurrentQuestion(), _units, Learning, _combatOutcome, null);

            public SubmitAnswerResponse Answer(SubmitAnswerRequest request)
            {
                var question = CurrentQuestion() ?? throw Error(BackendErrorCodes.WrongPhase);
                if (question.QuestionVersionId != request.QuestionVersionId)
                {
                    throw Error(BackendErrorCodes.QuestionNotExpected);
                }

                var answer = request.Answer;
                string expected = ExpectedAnswer(question);
                bool correct = question.Kind switch
                {
                    QuestionKinds.SingleChoice when answer.OptionId != null && answer.Value == null && answer.Text == null
                        => answer.OptionId == question.Options![0].Id,
                    QuestionKinds.TrueFalse when answer.OptionId == null && answer.Value.HasValue && answer.Text == null
                        => answer.Value.Value,
                    QuestionKinds.ShortAnswer when answer.OptionId == null && answer.Value == null && answer.Text != null
                        => answer.Text.Trim() == expected,
                    _ => throw Error(BackendErrorCodes.ValidationFailed)
                };
                int granted = correct && _phase == AttemptPhases.Questions ? _reinforcementPerRequirement : 0;
                string outcome;
                if (!correct && !_variant)
                {
                    _variant = true;
                    outcome = RequirementOutcomes.PendingRetry;
                }
                else
                {
                    outcome = correct ? (_variant ? RequirementOutcomes.AfterRetry : RequirementOutcomes.FirstTry)
                        : RequirementOutcomes.NotMet;
                    _results.Add(new RequirementResult(question.RequirementId, outcome));
                    _reinforcement += granted;
                    _variant = false;
                    _questionIndex++;
                    if (_phase == AttemptPhases.Review && _questionIndex == _requirementCount)
                    {
                        _phase = AttemptPhases.Result;
                    }
                    else if (_phase == AttemptPhases.Questions &&
                        _questionIndex == Math.Min(_wave * 3, _requirementCount))
                    {
                        _phase = AttemptPhases.Deploying;
                    }
                }

                return new SubmitAnswerResponse(correct, question.RequirementId, outcome, $"Đáp án là {expected}.",
                    correct ? null : expected, CurrentQuestion(), granted, _reinforcement, Learning,
                    Array.Empty<GrantedReward>(), _phase);
            }

            public StartWaveResponse StartWave(StartWaveRequest request)
            {
                RequireWave(AttemptPhases.Deploying, request.Wave);
                var units = _units.ToDictionary(unit => unit.SlotId);
                int remaining = _reinforcement;
                int expectedSeq = _nextSeq;
                foreach (var command in request.Commands)
                {
                    if (command.Seq != expectedSeq)
                    {
                        throw Error(BackendErrorCodes.SeqGap, $"{{\"expectedSeq\":{expectedSeq}}}");
                    }

                    if (command.SlotId < 1 || command.SlotId > 5)
                    {
                        throw Error(BackendErrorCodes.InvalidSlot);
                    }

                    units.TryGetValue(command.SlotId, out var unit);
                    int cost;
                    switch (command.Kind)
                    {
                        case DeploymentKinds.Place:
                            if (unit != null)
                            {
                                throw Error(BackendErrorCodes.SlotOccupied);
                            }

                            cost = command.UnitType switch
                            {
                                DeploymentUnitTypes.Archer or DeploymentUnitTypes.Frost => 3,
                                DeploymentUnitTypes.Cannon => 4,
                                _ => throw Error(BackendErrorCodes.ValidationFailed)
                            };
                            units.Add(command.SlotId, new DeployedUnit(command.SlotId, command.UnitType!, 1));
                            break;
                        case DeploymentKinds.Upgrade:
                            if (unit == null)
                            {
                                throw Error(BackendErrorCodes.NoUnitInSlot);
                            }

                            if (unit.Level >= 3)
                            {
                                throw Error(BackendErrorCodes.MaxLevel);
                            }

                            cost = 3;
                            units[command.SlotId] = unit with { Level = unit.Level + 1 };
                            break;
                        default:
                            throw Error(BackendErrorCodes.ValidationFailed);
                    }

                    if (remaining < cost)
                    {
                        throw Error(BackendErrorCodes.InsufficientReinforcement);
                    }

                    remaining -= cost;
                    expectedSeq++;
                }

                _units = Array.AsReadOnly(units.Values.OrderBy(unit => unit.SlotId).ToArray());
                _reinforcement = remaining;
                _nextSeq = expectedSeq;
                _phase = AttemptPhases.WaveRunning;
                return new StartWaveResponse(true, _reinforcement, _units, _phase);
            }

            public ReportWaveResponse ReportWave(ReportWaveRequest request)
            {
                RequireWave(AttemptPhases.WaveRunning, request.Wave);
                if (request.BaseHpAfter < 0 || request.BaseHpAfter > _initialBaseHp || request.Ticks < 0 ||
                    request.Leaked.Normal < 0 || request.Leaked.Fast < 0 || request.Leaked.Tank < 0 ||
                    string.IsNullOrWhiteSpace(request.SimHash))
                {
                    throw Error(BackendErrorCodes.ValidationFailed);
                }

                _baseHp = request.BaseHpAfter;
                if (_baseHp == 0 || _wave == _waveCount)
                {
                    _combatOutcome = _baseHp == 0 ? CombatOutcomes.Lost : CombatOutcomes.Won;
                    _phase = _baseHp == 0 || _questionIndex < _requirementCount ? AttemptPhases.Review : AttemptPhases.Result;
                }
                else
                {
                    _wave++;
                    _phase = AttemptPhases.Questions;
                }

                return new ReportWaveResponse(true, _phase, _wave, _baseHp, _combatOutcome,
                    Array.Empty<GrantedReward>(), _combatOutcome == CombatOutcomes.Won && _units.Count == 0);
            }

            public FinishAttemptResponse Finish(int balance)
            {
                if (_phase != AttemptPhases.Result && _phase != AttemptPhases.Review)
                {
                    throw Error(BackendErrorCodes.WrongPhase);
                }

                var learning = Learning;
                var results = _groups.SelectMany(group => group.Requirements).Select(requirement =>
                    new FinishedRequirement(requirement.RequirementId, requirement.Title,
                        _results.Find(result => result.RequirementId == requirement.RequirementId)?.Outcome
                            ?? RequirementOutcomes.NotMet)).ToArray();
                _phase = AttemptPhases.Result;
                Completed = true;
                return new FinishAttemptResponse(new FinishedLearning(learning.Met, learning.Threshold, learning.Passed,
                    Array.AsReadOnly(results)), new FinishedCombat(_combatOutcome, _baseHp),
                    Array.Empty<FinishedReward>(), balance, null);
            }

            private void RequireWave(string phase, int wave)
            {
                if (_phase != phase)
                {
                    throw Error(BackendErrorCodes.WrongPhase);
                }

                if (_wave != wave)
                {
                    throw Error(BackendErrorCodes.ValidationFailed);
                }
            }

            private PendingQuestion? CurrentQuestion()
            {
                if ((_phase != AttemptPhases.Questions && _phase != AttemptPhases.Review) ||
                    _questionIndex == _requirementCount)
                {
                    return null;
                }

                var question = MakeQuestion(_questionIndex, _variant);
                return new PendingQuestion(StaticMockBackend.Id(100 + _questionIndex), question.QuestionVersionId,
                    _variant ? QuestionRoles.Variant : QuestionRoles.Original, question.Kind, question.Prompt,
                    question.CodeBlock, question.Options);
            }

            private string ExpectedAnswer(PendingQuestion question) => question.Kind switch
            {
                QuestionKinds.SingleChoice => question.Options![0].Text,
                QuestionKinds.TrueFalse => "Đúng",
                _ => ((2 + _questionIndex + (_variant ? 1 : 0)) * 2).ToString(CultureInfo.InvariantCulture)
            };

            private static string Title(int index) => index switch
            {
                1 => "Phép cộng",
                2 => "So sánh",
                _ => "Phép nhân"
            };

            private static Question MakeQuestion(int index, bool variant)
            {
                string id = StaticMockBackend.Id(200 + index * 2 + (variant ? 1 : 0));
                if (index == 1)
                {
                    int left = variant ? 5 : 4;
                    var options = Array.AsReadOnly(new[]
                    {
                        new QuestionOption("a", (left + 3).ToString(CultureInfo.InvariantCulture)),
                        new QuestionOption("b", (left + 4).ToString(CultureInfo.InvariantCulture))
                    });
                    return new Question(id, QuestionKinds.SingleChoice, $"Kết quả của {left} + 3 là gì?",
                        $"print({left} + 3)", options);
                }

                if (index == 2)
                {
                    int left = variant ? 6 : 5;
                    return new Question(id, QuestionKinds.TrueFalse, $"Biểu thức {left} > 3 có đúng không?",
                        $"print({left} > 3)", null);
                }

                int factor = 2 + index + (variant ? 1 : 0);
                return new Question(id, QuestionKinds.ShortAnswer, "Chương trình in ra giá trị nào?",
                    $"print({factor} * 2)", null);
            }
        }
    }
}
