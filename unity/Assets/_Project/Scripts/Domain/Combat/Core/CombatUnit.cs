using System;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public abstract class CombatUnit
    {
        internal CombatUnit(int entityId, PositionMm position, int maxHp)
        {
            EntityId = entityId;
            Position = position;
            MaxHp = maxHp;
            Hp = maxHp;
        }

        public int EntityId { get; }
        public PositionMm Position { get; private set; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        internal long ReadyAtTick { get; set; }
        internal int MovementRemainder { get; private set; }

        internal void ApplyDamage(long damage) => Hp = (int)Math.Max(0, Hp - damage);

        internal long MovementBudget(int speed, int tickMs, int speedPct = 100)
        {
            const int millisecondPercent = 100_000;
            long unscaled = (long)speed * tickMs;
            long fractional = unscaled % millisecondPercent * speedPct + MovementRemainder;
            MovementRemainder = (int)(fractional % millisecondPercent);
            return unscaled / millisecondPercent * speedPct + fractional / millisecondPercent;
        }

        internal bool MoveToward(PositionMm target, long budget)
        {
            int dx = target.X - Position.X;
            int dy = target.Y - Position.Y;
            // Round the distance up so a diagonal step stays within budget.
            long distance = dx == 0 || dy == 0 ? Math.Abs((long)dx + dy) : CeilingSquareRoot(DistanceSquared(Position, target));
            if (budget >= distance)
            {
                Position = target;
                return true;
            }

            if (budget > 0)
            {
                int x = (int)(dx * budget / distance);
                int y = (int)(dy * budget / distance);
                if (x == 0 && y == 0)
                {
                    if (Math.Abs(dx) >= Math.Abs(dy))
                    {
                        x = Math.Sign(dx);
                    }
                    else
                    {
                        y = Math.Sign(dy);
                    }
                }

                Position = new PositionMm(Position.X + x, Position.Y + y);
            }

            return false;
        }

        internal void Nudge(CombatGrid grid, int x, int y)
        {
            grid.TryGetCell(Position, out GridCell cell);
            int left = cell.Column * grid.CellMm;
            int bottom = cell.Row * grid.CellMm;
            Position = new PositionMm(
                (int)Math.Clamp((long)Position.X + x, left, left + grid.CellMm - 1),
                (int)Math.Clamp((long)Position.Y + y, bottom, bottom + grid.CellMm - 1));
        }

        internal static long DistanceSquared(PositionMm first, PositionMm second)
        {
            long x = (long)first.X - second.X;
            long y = (long)first.Y - second.Y;
            return x * x + y * y;
        }

        internal static long Square(int value) => (long)value * value;

        private static long CeilingSquareRoot(long value)
        {
            long root = value;
            long next = root / 2 + root % 2;
            while (next < root)
            {
                root = next;
                next = (root + value / root) / 2;
            }

            return root * root == value ? root : root + 1;
        }
    }
}
