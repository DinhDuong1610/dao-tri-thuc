using System;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatStructure
    {
        internal CombatStructure(int entityId, StructurePlacement placement, int maxHp)
        {
            EntityId = entityId;
            Placement = placement;
            MaxHp = maxHp;
            Hp = placement.StartingHp ?? maxHp;
            if (Hp < 0 || Hp > MaxHp)
            {
                throw new ArgumentException($"Invalid starting HP for structure '{placement.Id}'.", nameof(placement));
            }

            LowestHp = Hp;
        }

        public int EntityId { get; }
        public StructurePlacement Placement { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public int LowestHp { get; private set; }

        internal void ApplyDamage(int damage)
        {
            Hp = Math.Max(0, Hp - damage);
            LowestHp = Math.Min(LowestHp, Hp);
        }
    }
}
