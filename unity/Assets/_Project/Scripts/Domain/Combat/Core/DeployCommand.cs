namespace DaoTriThuc.Domain.Combat.Core
{
    /// <summary>A server-confirmed deployment, in log order within its one-based wave.</summary>
    public abstract record DeployCommand(int WaveIndex)
    {
        public sealed record PlaceTower(int WaveIndex, int SlotId, string TowerId) : DeployCommand(WaveIndex);
        public sealed record UpgradeTower(int WaveIndex, int SlotId) : DeployCommand(WaveIndex);
        public sealed record BuySquad(int WaveIndex, int SquadId, string SquadTypeId, int RallyPointId) : DeployCommand(WaveIndex);
        public sealed record SetRallyPoint(int WaveIndex, int SquadId, int RallyPointId) : DeployCommand(WaveIndex);
    }
}
