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
        private const int _initialBaseHp = 60;
        private const int _passThreshold = 6;
        private const int _waveCount = 3;
        private const int _requirementCount = 8;

        public Task<StartAttemptResponse> StartAttemptAsync(StartAttemptRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () =>
            {
                bool contest = request.AssignmentId == Id(23);
                if (!contest && request.AssignmentId != Id(22))
                    throw Error(BackendErrorCodes.AssignmentNotAvailable);

                var active = Active(request.AssignmentId);
                if (active != null) return active.StartResponse(true);
                if (contest && _attempts.Values.Any(a => a.Assignment == request.AssignmentId))
                    throw Error(BackendErrorCodes.ContestAlreadyPlayed);

                var mode = contest ? AttemptModes.Contest : request.Practice ? AttemptModes.Practice : AttemptModes.Mission;
                var attempt = new MockAttempt(_keys.NewKey(), request.AssignmentId, mode, _islands[0].Buildings);
                _attempts.Add(attempt.Id, attempt);
                return attempt.StartResponse(false);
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
            Call(() => WriteReport(request, snapshot => ActiveAttempt(snapshot.AttemptId).ReportWave(snapshot)), ct);

        public Task<FinishAttemptResponse> FinishAttemptAsync(FinishAttemptRequest request, CancellationToken ct) =>
            Call(() => Write(request.IdempotencyKey, request, () =>
            {
                var response = ActiveAttempt(request.AttemptId).Finish(_balance);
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
            private readonly List<ConfirmedWave> _waves = new List<ConfirmedWave>();
            private readonly Dictionary<int, int> _levels = new Dictionary<int, int>();
            private int _granted;
            private int _questionIndex;
            private bool _variant;
            private int _nextSeq = 1;
            private string _phase = AttemptPhases.Questions;
            private string _combatOutcome = CombatOutcomes.Pending;
            private int _wave = 1;
            private int _reinforcement = _initialReinforcement;
            private int _baseHp;
            private readonly int _startingHp;
            private readonly int _workshop;
            private readonly IReadOnlyList<IslandBuilding> _buildings;
            public string Assignment { get; }

            public MockAttempt(string id, string assignment, string mode, IReadOnlyList<IslandBuilding> buildings)
            {
                Id = id;
                _mode = mode;
                Assignment = assignment;
                _buildings = Array.AsReadOnly(buildings.Where(b => !b.Stored).ToArray());
                _workshop = _buildings.FirstOrDefault(b => b.Type == "workshop" && b.Status != "ruined")?.Level ?? 0;
                _baseHp = _startingHp = _initialBaseHp / (_buildings.Single(b => b.Type == "town_hall").Status switch
                {
                    "damaged" => 2,
                    "ruined" => 4,
                    _ => 1
                });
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
                2918273, "1.1.0", "standard", _workshop, _startingHp, _initialReinforcement, _waveCount, _passThreshold, _requirementCount,
                Array.Empty<string>(), _groups, Snapshot(), 10, _workshop * 15, _buildings);

            public AttemptState Snapshot() => new AttemptState(Id,
                Completed ? AttemptStatuses.Completed : AttemptStatuses.Active, _phase, _wave, _reinforcement, _baseHp,
                Array.AsReadOnly(_results.ToArray()), CurrentQuestion(), Array.AsReadOnly(_waves.ToArray()), _nextSeq, Learning, _combatOutcome, null);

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
                    _granted += granted;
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
                var levels = new Dictionary<int, int>(_levels);
                int remaining = _reinforcement;
                int seq = _nextSeq;
                foreach (var command in request.Commands)
                {
                    if (command.Seq != seq++) throw Error(BackendErrorCodes.SeqGap);
                    int slot = command.SlotId ?? 0;
                    if (slot < 1 || slot > 5) throw Error(BackendErrorCodes.UnknownSlot);
                    if (command.Kind == DeploymentKinds.PlaceTower)
                    {
                        if (levels.ContainsKey(slot)) throw Error(BackendErrorCodes.OccupiedSlot);
                        levels.Add(slot, 1);
                        remaining -= command.TowerType switch
                        {
                            "bolt_tower" or "frost_tower" => 3,
                            "cannon_tower" => 4,
                            _ => throw Error(BackendErrorCodes.UnknownTowerType)
                        };
                    }
                    else if (command.Kind == DeploymentKinds.UpgradeTower)
                    {
                        if (!levels.ContainsKey(slot)) throw Error(BackendErrorCodes.MissingTower);
                        if (++levels[slot] > 3) throw Error(BackendErrorCodes.TowerLevelLimit);
                        remaining -= 3;
                    }
                    else throw Error(BackendErrorCodes.UnknownCommand);
                    if (remaining < 0) throw Error(BackendErrorCodes.InsufficientReinforcement);
                }

                foreach (var item in levels) _levels[item.Key] = item.Value;
                var deployment = new ConfirmedWave(_wave, _wave == 1 ? _reinforcement : _granted,
                    Array.AsReadOnly(request.Commands.ToArray()));
                _waves.Add(deployment);
                _granted = 0;
                _nextSeq = seq;
                _reinforcement = remaining;
                _phase = AttemptPhases.WaveRunning;
                return new StartWaveResponse(true, remaining, deployment, _phase);
            }

            public ReportWaveResponse ReportWave(ReportWaveRequest request)
            {
                RequireWave(AttemptPhases.WaveRunning, request.Wave);
                if (request.TownHallHpAfter < 0 || request.TownHallHpAfter > _initialBaseHp || request.Ticks < 0 ||
                    request.EnemyKillsByType.Values.Any(n => n < 0) ||
                    string.IsNullOrWhiteSpace(request.SimHash))
                {
                    throw Error(BackendErrorCodes.ValidationFailed);
                }

                _baseHp = request.TownHallHpAfter;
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
                    Array.Empty<GrantedReward>(), _combatOutcome == CombatOutcomes.Won && _levels.Count == 0);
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
                    Array.Empty<FinishedReward>(), balance, null, Array.Empty<RepairQuote>());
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
