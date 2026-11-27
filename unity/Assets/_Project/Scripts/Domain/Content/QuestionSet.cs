using System;
using System.Collections.Generic;

namespace DaoTriThuc.Domain.Content
{
    /// <summary>An imported, immutable question set version (DATA_MODEL 3).</summary>
    public sealed record QuestionSet
    {
        public QuestionSet(
            string code,
            string rewardScopeId,
            string title,
            string subject,
            int grade,
            int version,
            int passThreshold,
            IReadOnlyList<int> waveGroupSizes,
            IReadOnlyList<Requirement> requirements)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            RewardScopeId = rewardScopeId ?? throw new ArgumentNullException(nameof(rewardScopeId));
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Subject = subject ?? throw new ArgumentNullException(nameof(subject));
            Grade = grade;
            Version = version;
            WaveGroupSizes = ContentLists.Copy(waveGroupSizes, nameof(waveGroupSizes));
            Requirements = ContentLists.Copy(requirements, nameof(requirements));
            if (passThreshold < 1 || passThreshold > Requirements.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(passThreshold));
            }

            PassThreshold = passThreshold;
        }

        public string Code { get; }

        public string RewardScopeId { get; }

        public string Title { get; }

        public string Subject { get; }

        public int Grade { get; }

        public int Version { get; }

        public int PassThreshold { get; }

        public IReadOnlyList<int> WaveGroupSizes { get; }

        public IReadOnlyList<Requirement> Requirements { get; }

        public int WaveCount => WaveGroupSizes.Count;

        /// <summary>Requirements of one wave group, sorted by Order then Code (deterministic).</summary>
        public IReadOnlyList<Requirement> RequirementsInWave(int wave)
        {
            var result = new List<Requirement>();
            foreach (Requirement requirement in Requirements)
            {
                if (requirement.WaveGroup == wave)
                {
                    result.Add(requirement);
                }
            }

            result.Sort(CompareByOrder);
            return result.AsReadOnly();
        }

        private static int CompareByOrder(Requirement left, Requirement right)
        {
            int byOrder = left.Order.CompareTo(right.Order);
            return byOrder != 0 ? byOrder : string.CompareOrdinal(left.Code, right.Code);
        }
    }
}
