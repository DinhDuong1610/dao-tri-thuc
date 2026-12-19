using System;
using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatTower
    {
        internal CombatTower(int entityId, TowerSlot slot, TowerConfig type, CombatGrid grid, int level = 1)
        {
            EntityId = entityId;
            Slot = slot;
            grid.TryGetCell(slot.Position, out GridCell cell);
            _footprint = new CombatStructure(entityId, new StructurePlacement("tower", type.Id, 1, cell, 1, 1), type.Hp, grid);
            Type = type;
            Level = level;
            Hp = type.Hp;
        }

        public int EntityId { get; }
        public TowerSlot Slot { get; }
        public TowerConfig Type { get; }
        public int Level { get; internal set; }
        public int Hp { get; private set; }
        public int MaxHp => Type.Hp;
        internal long ReadyAtTick { get; set; }

        private readonly CombatStructure _footprint;
        internal PositionMm NearestPoint(PositionMm position) => _footprint.NearestPoint(position);

        internal void ApplyDamage(long damage) => Hp = (int)Math.Max(0, Hp - damage);
    }
}
