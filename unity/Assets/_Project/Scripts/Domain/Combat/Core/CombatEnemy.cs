using System;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatEnemy : CombatUnit
    {
        internal CombatEnemy(int entityId, EnemyConfig type, SpawnPoint point, string? boatGroupId, CombatGrid grid, int offsetMm)
            : base(entityId, SpawnPosition(grid, point, offsetMm), type.Hp)
        {
            Type = type;
            SpawnPointId = point.Id;
            BoatGroupId = boatGroupId;
        }

        public EnemyConfig Type { get; }
        public string SpawnPointId { get; }
        public string? BoatGroupId { get; }
        public int SlowPct { get; private set; }
        public long SlowUntilTick { get; private set; }
        internal GridCell? Destination { get; set; }

        internal long MovementBudget(int tickMs, long tick)
        {
            if (tick >= SlowUntilTick)
            {
                SlowPct = 0;
            }

            return MovementBudget(Type.SpeedMmPerS, tickMs, 100 - SlowPct);
        }

        internal void ApplySlow(int percent, long nextTick, int durationTicks)
        {
            // Simultaneous or overlapping hits keep the strongest active slow and refresh its duration.
            SlowPct = Math.Max(SlowPct, percent);
            SlowUntilTick = nextTick + durationTicks;
        }

        private static PositionMm SpawnPosition(CombatGrid grid, SpawnPoint point, int offsetMm)
        {
            PositionMm center = grid.Center(point.Cell);
            return new PositionMm(center.X + offsetMm, center.Y);
        }
    }
}
