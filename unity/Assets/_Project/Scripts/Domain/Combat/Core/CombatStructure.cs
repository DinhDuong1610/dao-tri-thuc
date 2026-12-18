using System;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatStructure
    {
        private readonly int _left;
        private readonly int _right;
        private readonly int _bottom;
        private readonly int _top;

        internal CombatStructure(int entityId, StructurePlacement placement, int maxHp, CombatGrid grid)
        {
            EntityId = entityId;
            Placement = placement;
            MaxHp = maxHp;
            Hp = placement.StartingHp ?? (placement.RuinedAtAttemptStart ? Math.Max(1, maxHp / 4) : maxHp);
            if (Hp < 0 || Hp > MaxHp)
            {
                throw new ArgumentException($"Invalid starting HP for structure '{placement.Id}'.", nameof(placement));
            }

            LowestHp = Hp;
            _left = placement.Cell.Column * grid.CellMm;
            _bottom = placement.Cell.Row * grid.CellMm;
            _right = _left + placement.Width * grid.CellMm - 1;
            _top = _bottom + placement.Height * grid.CellMm - 1;
            Position = new PositionMm(_left + (_right - _left + 1) / 2, _bottom + (_top - _bottom + 1) / 2);
        }

        internal CombatStructure(CombatStructure previous, CombatGrid grid)
            : this(previous.EntityId, previous.Placement, previous.MaxHp, grid)
        {
            Hp = previous.Hp;
            LowestHp = previous.LowestHp;
        }

        public int EntityId { get; }
        public StructurePlacement Placement { get; }
        public PositionMm Position { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public int LowestHp { get; private set; }
        internal long ReadyAtTick { get; set; }

        internal PositionMm NearestPoint(PositionMm from) =>
            new PositionMm(Math.Clamp(from.X, _left, _right), Math.Clamp(from.Y, _bottom, _top));

        internal void ApplyDamage(long damage)
        {
            Hp = (int)Math.Max(0, Hp - damage);
            LowestHp = Math.Min(LowestHp, Hp);
        }
    }
}
