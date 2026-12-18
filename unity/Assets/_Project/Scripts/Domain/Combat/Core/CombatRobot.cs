using DaoTriThuc.Domain.Combat.Map;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatRobot : CombatUnit
    {
        internal CombatRobot(int entityId, int squadId, PositionMm position, int maxHp)
            : base(entityId, position, maxHp)
        {
            SquadId = squadId;
        }

        public int SquadId { get; }
    }
}
