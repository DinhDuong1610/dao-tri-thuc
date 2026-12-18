using System.Collections.Generic;

namespace DaoTriThuc.Domain.Combat.Core
{
    public static class CombatSimulator
    {
        /// <summary>Replays one wave from the supplied layout and base HP, using one-based wave numbering.</summary>
        public static CombatWaveResult Run(CombatConfig config, CombatLayout layout, uint seed,
            IEnumerable<DeployCommand> commands, int waveIndex)
        {
            var state = new CombatState(config, layout, seed, commands, waveIndex);
            while (!state.IsFinished)
            {
                state.Tick();
            }

            return state.GetResult();
        }
    }
}
