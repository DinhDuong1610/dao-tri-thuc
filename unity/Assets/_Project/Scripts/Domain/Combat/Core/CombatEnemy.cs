using System;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatEnemy
    {
        private GridCell _destination;

        internal CombatEnemy(int entityId, EnemyConfig type, SpawnPoint point, string? boatGroupId, CombatGrid grid, int offsetMm)
        {
            EntityId = entityId;
            Type = type;
            SpawnPointId = point.Id;
            BoatGroupId = boatGroupId;
            _destination = point.Cell;
            PositionMm center = grid.Center(point.Cell);
            Position = new PositionMm(center.X + offsetMm, center.Y);
        }

        public int EntityId { get; }
        public EnemyConfig Type { get; }
        public string SpawnPointId { get; }
        public string? BoatGroupId { get; }
        public PositionMm Position { get; private set; }
        internal int MovementRemainder { get; private set; }
        internal GridCell Destination => _destination;

        internal bool Move(int tickMs, CombatGrid grid, FlowField flow)
        {
            long budget = (long)Type.SpeedMmPerS * tickMs + MovementRemainder;
            MovementRemainder = (int)(budget % 1000);
            budget /= 1000;

            // Complete each center-to-center step before asking for another direction.
            while (true)
            {
                PositionMm target = grid.Center(_destination);
                int dx = target.X - Position.X;
                int dy = target.Y - Position.Y;
                int distance = Math.Abs(dx) + Math.Abs(dy);
                if (budget < distance)
                {
                    int step = (int)budget;
                    Position = new PositionMm(Position.X + Math.Sign(dx) * step, Position.Y + Math.Sign(dy) * step);
                    return false;
                }

                Position = target;
                budget -= distance;
                if (!flow.TryGetNextCell(Position, out _destination))
                {
                    return true;
                }

                if (budget == 0)
                {
                    return false;
                }
            }
        }
    }
}
