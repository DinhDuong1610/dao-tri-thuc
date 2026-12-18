namespace DaoTriThuc.Domain.Combat.Core
{
    /// <param name="StartingReinforcement">Authoritative available balance before this wave's commands. Defaults to config initial.</param>
    /// <param name="WorkshopPct">Damage bonus from the attempt-start snapshot.</param>
    /// <param name="IsContest">Uses the standard layout and zero workshop bonus.</param>
    /// <param name="StartingTownHallHp">Initial hall HP, for an island snapshot. Defaults to config base HP.</param>
    public sealed record CombatAttemptOptions(int? StartingReinforcement = null, int WorkshopPct = 0,
        bool IsContest = false, int? StartingTownHallHp = null);
}
