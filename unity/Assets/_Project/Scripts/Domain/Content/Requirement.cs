using System;
using System.Collections.Generic;

namespace DaoTriThuc.Domain.Content
{
    /// <summary>A knowledge requirement: one original question plus equivalent variants.</summary>
    public sealed record Requirement
    {
        public Requirement(string code, string title, int waveGroup, int order, bool isMandatory, IReadOnlyList<Question> questions)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            Title = title ?? throw new ArgumentNullException(nameof(title));
            WaveGroup = waveGroup;
            Order = order;
            IsMandatory = isMandatory;
            Questions = ContentLists.Copy(questions, nameof(questions));

            Question? original = null;
            var variants = new List<Question>();
            foreach (Question question in Questions)
            {
                if (question.Role == QuestionRole.Variant)
                {
                    variants.Add(question);
                }
                else if (original == null)
                {
                    original = question;
                }
                else
                {
                    throw new ArgumentException("A requirement has exactly one original question.", nameof(questions));
                }
            }

            Original = original ?? throw new ArgumentException("A requirement has exactly one original question.", nameof(questions));
            Variants = ContentLists.Copy(variants, nameof(questions));
        }

        public string Code { get; }

        public string Title { get; }

        public int WaveGroup { get; }

        public int Order { get; }

        public bool IsMandatory { get; }

        /// <summary>All questions in file order.</summary>
        public IReadOnlyList<Question> Questions { get; }

        public Question Original { get; }

        /// <summary>Variants in file order (variant_ord 1, 2, ...).</summary>
        public IReadOnlyList<Question> Variants { get; }
    }
}
