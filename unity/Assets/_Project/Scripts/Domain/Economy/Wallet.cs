using System;
using System.Collections.Generic;
using System.Linq;

namespace DaoTriThuc.Domain.Economy
{
    public sealed record Badge(string ContestId, string Tier);
    public sealed record AttemptBalance(string AttemptId, int Reinforcement);

    /// <summary>Read-only view. Only materials can fund an island command.</summary>
    public sealed class Wallet
    {
        public Wallet(int materials, AttemptBalance? attempt = null, IEnumerable<Badge>? badges = null)
        {
            if (materials < 0 || attempt?.Reinforcement < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(materials));
            }

            Materials = materials;
            Attempt = attempt;
            Badges = Array.AsReadOnly(badges?.ToArray() ?? Array.Empty<Badge>());
        }

        public int Materials { get; }
        public AttemptBalance? Attempt { get; }
        public IReadOnlyList<Badge> Badges { get; }

        public Wallet PreviewDelta(int delta) => new Wallet(checked(Materials + delta), Attempt, Badges);
    }
}
