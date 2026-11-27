using System;
using System.Collections.Generic;

namespace DaoTriThuc.Domain.Content
{
    public sealed record ShortAnswerKey : AnswerKey
    {
        public ShortAnswerKey(IReadOnlyList<string> accepted, bool trimEdges, bool ignoreCase, bool collapseSpaces)
        {
            Accepted = ContentLists.Copy(accepted, nameof(accepted));
            if (Accepted.Count == 0)
            {
                throw new ArgumentException("A short answer needs at least one accepted answer.", nameof(accepted));
            }

            TrimEdges = trimEdges;
            IgnoreCase = ignoreCase;
            CollapseSpaces = collapseSpaces;
        }

        public override QuestionKind Kind => QuestionKind.ShortAnswer;

        public IReadOnlyList<string> Accepted { get; }

        public bool TrimEdges { get; }

        public bool IgnoreCase { get; }

        public bool CollapseSpaces { get; }
    }
}
