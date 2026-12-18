using System.Collections.Generic;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatSquad
    {
        internal CombatSquad(int squadId, SquadTypeConfig type, RallyPoint rallyPoint, List<CombatRobot> robots)
        {
            SquadId = squadId;
            Type = type;
            RallyPoint = rallyPoint;
            Robots = robots.AsReadOnly();
        }

        public int SquadId { get; }
        public SquadTypeConfig Type { get; }
        public RallyPoint RallyPoint { get; internal set; }
        /// <summary>Includes fallen robots (HP 0) so a client can identify their last position.</summary>
        public IReadOnlyList<CombatRobot> Robots { get; }
    }
}
