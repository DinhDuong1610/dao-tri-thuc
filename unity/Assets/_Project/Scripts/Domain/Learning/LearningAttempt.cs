using System;
using System.Collections.Generic;
using DaoTriThuc.Domain.Content;

namespace DaoTriThuc.Domain.Learning
{
    public enum RequirementState
    {
        Original,
        SubmitPending,
        Feedback,
        Variant,
        FirstTry,
        AfterRetry,
        NotMet,
    }

    public enum LearningStep
    {
        NextRequirement,
        NextGroup,
        Review,
    }

    public sealed record GradeResult(string AttemptId, string RequirementId, string QuestionId, int Wave,
        bool Correct, bool InReview, RequirementState State, bool Passed, string? Explanation, string? CorrectAnswerDisplay)
    {
        public bool EligibleForReinforcement => Correct && !InReview;
    }

    /// <summary>One validated set version. Codes identify requirements and question versions within it.</summary>
    public sealed class LearningAttempt
    {
        private readonly List<Requirement> _ordered = new List<Requirement>();
        private readonly Dictionary<string, GradeResult> _grades = new Dictionary<string, GradeResult>();
        private readonly Dictionary<string, RequirementState> _outcomes = new Dictionary<string, RequirementState>();
        private readonly Dictionary<string, string> _lastVariant = new Dictionary<string, string>();
        private readonly int _retryLimit;
        private readonly int _threshold;
        private readonly bool _practice;
        private int _mandatoryRemaining;
        private int _index;
        private int _retries;

        // History is scoped to one student and set version, including variants used for retries.
        public LearningAttempt(string attemptId, QuestionSet set, int equivalentRetryLimit,
            bool practice = false, IReadOnlyDictionary<string, string>? lastVariantByRequirement = null)
        {
            if (string.IsNullOrWhiteSpace(attemptId))
            {
                throw new ArgumentException("Missing attempt ID.", nameof(attemptId));
            }

            if (equivalentRetryLimit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(equivalentRetryLimit));
            }

            AttemptId = attemptId;
            _threshold = set.PassThreshold;
            _retryLimit = equivalentRetryLimit;
            _practice = practice;
            var ids = new HashSet<string>();
            var questions = new HashSet<string>();
            for (int wave = 1; wave <= set.WaveCount; wave++)
            {
                IReadOnlyList<Requirement> group = set.RequirementsInWave(wave);
                if (group.Count == 0 || group.Count != set.WaveGroupSizes[wave - 1])
                {
                    throw new ArgumentException("Inconsistent wave sizes.", nameof(set));
                }

                foreach (Requirement requirement in group)
                {
                    if (!ids.Add(requirement.Code) || (practice && requirement.Variants.Count < 2))
                    {
                        throw new ArgumentException("Duplicate requirement or insufficient practice variants.", nameof(set));
                    }

                    foreach (Question question in requirement.Questions)
                    {
                        if (!questions.Add(question.Code))
                        {
                            throw new ArgumentException("Duplicate question code.", nameof(set));
                        }
                    }

                    if (requirement.IsMandatory)
                    {
                        _mandatoryRemaining++;
                    }

                    if (practice && lastVariantByRequirement != null && lastVariantByRequirement.TryGetValue(requirement.Code, out string last))
                    {
                        _lastVariant.Add(requirement.Code, last);
                    }

                    _ordered.Add(requirement);
                }
            }

            if (_ordered.Count != set.Requirements.Count)
            {
                throw new ArgumentException("Requirement outside wave groups.", nameof(set));
            }

            StartRequirement();
        }

        public string AttemptId { get; }
        public Requirement Current => _ordered[_index];
        public Question Question { get; private set; } = null!;
        public RequirementState State { get; private set; }
        public bool InReview { get; private set; }
        public int MetCount { get; private set; }
        public bool Passed { get; private set; }
        public bool RequirementFinished => State is RequirementState.FirstTry or RequirementState.AfterRetry or RequirementState.NotMet;
        public bool Complete => RequirementFinished && _index == _ordered.Count - 1;
        public bool GroupFinished => RequirementFinished && (Complete || _ordered[_index + 1].WaveGroup != Current.WaveGroup);

        public IReadOnlyDictionary<string, string> VariantHistory() => new Dictionary<string, string>(_lastVariant);

        public RequirementState? OutcomeOf(string requirementId) =>
            _outcomes.TryGetValue(requirementId, out RequirementState outcome) ? outcome : null;

        public GradeResult? BeginSubmit(string questionId)
        {
            if (_grades.TryGetValue(questionId, out GradeResult old))
            {
                return old;
            }

            if (questionId != Question.Code || State is not (RequirementState.Original or RequirementState.Variant))
            {
                throw new InvalidOperationException("Question is not available for submission.");
            }

            State = RequirementState.SubmitPending;
            return null;
        }

        public GradeResult Resolve(string questionId, bool correct, string? explanation = null, string? correctAnswerDisplay = null)
        {
            if (_grades.TryGetValue(questionId, out GradeResult old))
            {
                return old;
            }

            if (State != RequirementState.SubmitPending || questionId != Question.Code)
            {
                throw new InvalidOperationException("No matching pending submission.");
            }

            if (Question.Role == QuestionRole.Variant)
            {
                _lastVariant[Current.Code] = questionId;
            }

            if (correct)
            {
                State = _retries == 0 ? RequirementState.FirstTry : RequirementState.AfterRetry;
                _outcomes.Add(Current.Code, State);
                MetCount++;
                if (Current.IsMandatory)
                {
                    _mandatoryRemaining--;
                }

                Passed = MetCount >= _threshold && _mandatoryRemaining == 0;
            }
            else
            {
                State = RequirementState.Feedback;
            }

            var result = new GradeResult(AttemptId, Current.Code, questionId, Current.WaveGroup, correct, InReview, State,
                Passed, explanation, correct ? null : correctAnswerDisplay);
            _grades.Add(questionId, result);
            return result;
        }

        public void AcknowledgeFeedback()
        {
            if (State != RequirementState.Feedback)
            {
                throw new InvalidOperationException("No feedback to acknowledge.");
            }

            Question? next = _retries < _retryLimit ? NextVariant() : null;
            if (next == null)
            {
                State = RequirementState.NotMet;
                _outcomes.Add(Current.Code, State);
                return;
            }

            _retries++;
            Question = next;
            State = RequirementState.Variant;
        }

        // The caller explicitly opens the next group after the wave, or sends all remaining groups to review.
        public void Advance(LearningStep step = LearningStep.NextRequirement)
        {
            bool validStep = GroupFinished && !InReview
                ? step is LearningStep.NextGroup or LearningStep.Review
                : step == LearningStep.NextRequirement;
            if (!RequirementFinished || Complete || !validStep)
            {
                throw new InvalidOperationException("Cannot advance in this state.");
            }

            InReview |= step == LearningStep.Review;
            _index++;
            StartRequirement();
        }

        private void StartRequirement()
        {
            _retries = 0;
            Question = _practice ? NextVariant()! : Current.Original;
            State = _practice ? RequirementState.Variant : RequirementState.Original;
        }

        private Question? NextVariant()
        {
            IReadOnlyList<Question> variants = Current.Variants;
            int start = 0;
            if (_lastVariant.TryGetValue(Current.Code, out string last))
            {
                for (int i = 0; i < variants.Count; i++)
                {
                    if (variants[i].Code == last)
                    {
                        start = i + 1;
                        break;
                    }
                }
            }

            for (int i = 0; i < variants.Count; i++)
            {
                Question candidate = variants[(start + i) % variants.Count];
                if (!_grades.ContainsKey(candidate.Code))
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
