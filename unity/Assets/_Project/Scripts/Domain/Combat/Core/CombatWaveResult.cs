using System.Collections.Generic;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatWaveResult
    {
        internal CombatWaveResult(int waveIndex, int townHallHpAfter, IReadOnlyDictionary<string, int> enemyKillsByType,
            IReadOnlyDictionary<string, int> lowestStructureHp, string simHash)
        {
            WaveIndex = waveIndex;
            TownHallHpAfter = townHallHpAfter;
            EnemyKillsByType = enemyKillsByType;
            LowestStructureHp = lowestStructureHp;
            SimHash = simHash;
        }

        public int WaveIndex { get; }
        public int TownHallHpAfter { get; }
        public IReadOnlyDictionary<string, int> EnemyKillsByType { get; }
        public IReadOnlyDictionary<string, int> LowestStructureHp { get; }
        public string SimHash { get; }
    }
}
