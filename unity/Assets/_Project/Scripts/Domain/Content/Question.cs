using System;
using System.Collections.Generic;

namespace DaoTriThuc.Domain.Content
{
    /// <summary>One question version of a requirement (original or variant).</summary>
    public sealed record Question
    {
        public Question(
            string code,
            QuestionRole role,
            string prompt,
            string? codeBlock,
            IReadOnlyList<ChoiceOption> options,
            AnswerKey key,
            string explanation,
            string? answerDisplay)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            Role = role;
            Prompt = prompt ?? throw new ArgumentNullException(nameof(prompt));
            CodeBlock = codeBlock;
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Options = ContentLists.Copy(options, nameof(options));
            Explanation = explanation ?? throw new ArgumentNullException(nameof(explanation));
            AnswerDisplay = answerDisplay;

            bool isChoice = key.Kind == QuestionKind.SingleChoice;
            if (isChoice != (Options.Count > 0))
            {
                throw new ArgumentException("Only single-choice questions have options, and they must have some.", nameof(options));
            }
        }

        public string Code { get; }

        public QuestionRole Role { get; }

        public QuestionKind Kind => Key.Kind;

        public string Prompt { get; }

        public string? CodeBlock { get; }

        public IReadOnlyList<ChoiceOption> Options { get; }

        public AnswerKey Key { get; }

        public string Explanation { get; }

        public string? AnswerDisplay { get; }
    }
}
