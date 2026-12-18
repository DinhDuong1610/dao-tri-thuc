using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;

namespace DaoTriThuc.Domain.Economy
{
    public enum RewardMode { Mission, Practice, Contest, Makeup }
    public sealed record FirstClaim(string StudentId, string RewardScopeId, string Condition, string AttemptId);
    public sealed record PracticeClaim(string StudentId, DateTime ServiceDay, int Slot, string AttemptId);
    public sealed record RewardAttempt(string StudentId, string RewardScopeId, string AttemptId, RewardMode Mode,
        bool LearningPassed, bool Won, DateTime ServiceDay);
    public sealed record RewardPreview(int Learning, int Combat, int Practice, int? Slot, int RewardsLeftToday)
    {
        public int Total => checked(Learning + Combat + Practice);
    }

    public sealed record RankPreview(int Materials, Badge? Badge);

    public sealed class RewardRules
    {
        private readonly int _learning;
        private readonly int _combat;
        private readonly int _perPass;
        private readonly int _slots;
        private readonly IReadOnlyList<int> _bonuses;

        private RewardRules(CombatJsonValue root)
        {
            root.Get("schemaVersion").Int(1, 1);
            ConfigVersion = root.Get("configVersion").String();
            CombatJsonValue first = root.Get("firstTimeRewards");
            _learning = first.Get("learning").Int(1);
            _combat = first.Get("combat").Int(1);
            CombatJsonValue practice = root.Get("practice");
            _perPass = practice.Get("materialsPerPass").Int(1);
            _slots = practice.Get("dailyCap").Int() / _perPass;
            _bonuses = root.Get("contestRankBonus").Array(value => value.Int());
            if (_bonuses.Count != 3 || root.Get("regradeClawback").Bool() ||
                root.Get("contestCompletionWhenAlreadyRewarded").String() != "practice" ||
                practice.Get("combatReward").Int() != 0 || root.Get("walletMin").Int() != 0)
            {
                throw new FormatException("Unsupported economy policy.");
            }
        }

        public string ConfigVersion { get; }
        public static RewardRules Parse(string json) => new RewardRules(CombatJsonValue.Parse(json));

        /// <summary>ServiceDay is supplied in class-local calendar time. Mode is fixed at attempt start.</summary>
        public RewardPreview Preview(RewardAttempt attempt, IEnumerable<FirstClaim> first, IEnumerable<PracticeClaim> practice)
        {
            var claims = first.Where(item => item.StudentId == attempt.StudentId &&
                item.RewardScopeId == attempt.RewardScopeId).ToArray();
            var history = practice.Where(item => item.StudentId == attempt.StudentId).ToArray();
            var used = history.Where(item => item.ServiceDay.Date == attempt.ServiceDay.Date).Select(item => item.Slot);
            int[] available = Enumerable.Range(1, _slots).Except(used).ToArray();
            FirstClaim? learned = claims.SingleOrDefault(item => item.Condition == "learning");
            bool previouslyPassed = learned != null && learned.AttemptId != attempt.AttemptId;
            if (attempt.Mode == RewardMode.Practice || (attempt.Mode == RewardMode.Contest && previouslyPassed))
            {
                bool grant = previouslyPassed && attempt.LearningPassed && available.Length > 0 &&
                    !history.Any(item => item.AttemptId == attempt.AttemptId);
                return new RewardPreview(0, 0, grant ? _perPass : 0, grant ? available[0] : null,
                    available.Length - (grant ? 1 : 0));
            }

            int learning = attempt.LearningPassed && learned == null ? _learning : 0;
            int combat = attempt.Won && !claims.Any(item => item.Condition == "combat") ? _combat : 0;
            return new RewardPreview(learning, combat, 0, null, available.Length);
        }

        /// <summary>Rank is the finalized competition rank, shared by tied students.</summary>
        public RankPreview PreviewRank(string contestId, int rank, int score, bool finalized, bool alreadyClaimed)
        {
            if (!finalized || alreadyClaimed || score <= 0 || rank < 1 || rank > _bonuses.Count)
            {
                return new RankPreview(0, null);
            }

            string tier = rank == 1 ? "gold" : rank == 2 ? "silver" : "bronze";
            return new RankPreview(_bonuses[rank - 1], new Badge(contestId, tier));
        }

        public int PreviewRegrade(string studentId, string rewardScopeId, bool previouslyPassed,
            bool nowPassed, IEnumerable<FirstClaim> first)
        {
            return !previouslyPassed && nowPassed && !first.Any(item => item.StudentId == studentId &&
                item.RewardScopeId == rewardScopeId && item.Condition == "learning") ? _learning : 0;
        }
    }
}
