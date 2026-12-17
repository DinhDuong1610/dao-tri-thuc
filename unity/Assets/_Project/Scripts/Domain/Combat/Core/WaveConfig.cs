using System.Collections.Generic;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class WaveConfig
    {
        internal WaveConfig(int index, int spawnIntervalMs, string sequence, IReadOnlyList<SpawnGroup> spawnGroups)
        {
            Index = index;
            SpawnIntervalMs = spawnIntervalMs;
            Sequence = sequence;
            SpawnGroups = spawnGroups;
        }

        public int Index { get; }
        public int SpawnIntervalMs { get; }
        public string Sequence { get; }
        public IReadOnlyList<SpawnGroup> SpawnGroups { get; }
    }

    public sealed record SpawnGroup(string SpawnPointId, int Count, string? BoatGroupId);
}
