using System;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;

namespace DaoTriThuc.Domain.Contest
{
    public sealed class ContestRules
    {
        private readonly int _first;
        private readonly int _retry;
        private readonly int _hp;
        private readonly int _win;

        public ContestRules(string json, CombatConfig combat)
        {
            CombatJsonValue root = CombatJsonValue.Parse(json);
            root.Get("schemaVersion").Int(1, 1);
            ConfigVersion = root.Get("configVersion").String();
            CombatJsonValue score = root.Get("score");
            _first = score.Get("perFirstTry").Int();
            _retry = score.Get("perAfterRetry").Int();
            _hp = score.Get("perBaseHp").Int();
            _win = score.Get("winBonus").Int();
            CombatJsonValue duration = root.Get("durationMinutes");
            MinMinutes = duration.Get("min").Int(1);
            MaxMinutes = duration.Get("max").Int(MinMinutes);
            DefaultMinutes = duration.Get("default").Int(MinMinutes, MaxMinutes);
            CombatJsonValue normalized = root.Get("normalized");
            if (normalized.Get("workshopLevel").Int() != 0 ||
                normalized.Get("layoutId").String() != combat.StandardLayout.Id ||
                !root.Get("autoFinalizeOnClose").Bool() || !root.Get("topRequiresPositiveScore").Bool() ||
                root.Get("rankingMethod").String() != "standardCompetition" ||
                !root.Get("badgeTiers").Array(x => x.String()).SequenceEqual(new[] { "gold", "silver", "bronze" }))
            {
                throw new FormatException("Unsupported contest policy.");
            }

            BaseHp = combat.BaseHp;
            WaveCount = combat.Waves.Count;
        }

        public string ConfigVersion { get; }
        public int MinMinutes { get; }
        public int MaxMinutes { get; }
        public int DefaultMinutes { get; }
        public int BaseHp { get; }
        public int WaveCount { get; }
        public CombatAttemptOptions CombatOptions => new CombatAttemptOptions(IsContest: true, StartingTownHallHp: BaseHp);

        public int Score(int firstTry, int afterRetry, int townHallHp, bool won)
        {
            if (firstTry < 0 || afterRetry < 0 || townHallHp < 0 || townHallHp > BaseHp || (won && townHallHp == 0))
            {
                throw new ArgumentException("Invalid confirmed contest result.");
            }

            // Internal HP only. Integer division floors the non-negative ratio.
            int hpPoints = (int)(townHallHp * 10L / BaseHp);
            return checked(firstTry * _first + afterRetry * _retry + hpPoints * _hp + (won ? _win : 0));
        }
    }
}
