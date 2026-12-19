using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;

namespace DaoTriThuc.Presentation.Combat
{
    public sealed class BattleTimeline
    {
        public readonly List<(string group, string point, long tick)> Landings = new();
        public readonly List<(string point, char code, long tick)> GateEntries = new();
        private readonly long[] spawns;
        public int Total => spawns.Length;

        public BattleTimeline(WaveConfig wave, int tickMs)
        {
            spawns = new long[wave.Sequence.Length];
            int index = 0;
            long interval = wave.SpawnIntervalMs / tickMs;
            foreach (var group in wave.SpawnGroups)
            {
                // SpawnDueEnemies runs before TickCount increments. Views read the completed tick.
                long first = index * interval + 1;
                if (group.BoatGroupId != null)
                    Landings.Add((group.BoatGroupId, group.SpawnPointId, first));
                for (int i = 0; i < group.Count; i++)
                {
                    spawns[index] = first + (group.BoatGroupId == null ? i * interval : 0);
                    if (group.BoatGroupId == null)
                        GateEntries.Add((group.SpawnPointId, wave.Sequence[index], spawns[index]));
                    index++;
                }
            }
        }

        public int Defeated(long tick, int alive)
        {
            int spawned = 0;
            while (spawned < Total && spawns[spawned] <= tick) spawned++;
            return Math.Max(0, spawned - alive);
        }

        public static bool CanUsePad(CombatConfig config, int id, int level, bool upgrade) =>
            config.StandardLayout.Slots.Any(s => s.Id == id) &&
            (upgrade ? level > 0 && level < config.Upgrade.MaxLevel : level == 0);
    }
}
