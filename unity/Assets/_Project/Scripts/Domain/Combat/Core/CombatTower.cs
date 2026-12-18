using System;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatTower
    {
        internal CombatTower(int entityId, TowerSlot slot, TowerConfig type, int level = 1)
        {
            EntityId = entityId;
            Slot = slot;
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

        internal void ApplyDamage(long damage) => Hp = (int)Math.Max(0, Hp - damage);
    }
}
