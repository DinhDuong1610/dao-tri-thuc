using System;
using System.Linq;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Combat.Map;
using DaoTriThuc.Domain.Island;

namespace DaoTriThuc.Application.Ports
{
    public static class BattleReplay
    {
        public static DeployCommand ToCommand(DeploymentCommand command, int wave, CombatLayout layout)
        {
            var c = command;
            return (c.Kind, c.SlotId, c.TowerType, c.SquadId, c.SquadType, c.RallyPointId) switch
            {
                (DeploymentKinds.PlaceTower, int slot, string tower, null, null, null) =>
                    new DeployCommand.PlaceTower(wave, slot, tower),
                (DeploymentKinds.UpgradeTower, int slot, null, null, null, null) =>
                    new DeployCommand.UpgradeTower(wave, slot),
                (DeploymentKinds.BuySquad, null, null, int squad, string type, null) =>
                    new DeployCommand.BuySquad(wave, squad, type, layout.RallyPoints[0].Id),
                (DeploymentKinds.SetRally, null, null, int squad, null, int rally) =>
                    new DeployCommand.SetRallyPoint(wave, squad, rally),
                _ => throw new BackendException(BackendErrorCodes.UnknownCommand, 400, null)
            };
        }

        // Replay only completed waves. Leave the current wave at tick zero for rendering.
        public static CombatState Restore(StartAttemptResponse start, AttemptState state, CombatConfig config, IslandRules rules)
        {
            if (start.ConfigVersion != config.ConfigVersion)
                throw new BackendException(BackendErrorCodes.ConfigMismatch, 409, null);
            if (state.AttemptId != start.AttemptId || state.Phase != AttemptPhases.WaveRunning ||
                state.Waves.Count != state.CurrentWave)
                throw new ArgumentException("Expected a running wave for this attempt.", nameof(state));

            var layout = config.StandardLayout;
            // Older snapshots have no town hall and use the preset layout.
            if (start.Buildings.Any(b => b.Type == "town_hall"))
            {
                var island = new IslandState(0, start.Buildings.Select(b => new Building(b.Id, b.Type, b.Level,
                    new GridCell(b.Cell![0], b.Cell[1]), b.Rotation, 0, Enum.Parse<StructureRepairStatus>(b.Status, true))));
                layout = rules.ToBattle(island).Layout;
            }

            CombatState? sim = null;
            foreach (var wave in state.Waves)
            {
                var commands = wave.Commands.Select(c => ToCommand(c, wave.Wave, layout));
                if (sim == null)
                    sim = new CombatState(config, layout, checked((uint)start.Seed), commands, 1,
                        new CombatAttemptOptions(wave.Reinforcement, start.WorkshopPct, start.BaseHp));
                else
                {
                    while (!sim.IsFinished) sim.Tick();
                    sim = sim.StartNextWave(commands, wave.Reinforcement);
                }
            }

            return sim!;
        }
    }
}
