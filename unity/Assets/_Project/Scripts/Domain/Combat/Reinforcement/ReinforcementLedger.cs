using System;
using System.Collections.Generic;
using DaoTriThuc.Domain.Combat.Core;
using DaoTriThuc.Domain.Learning;

namespace DaoTriThuc.Domain.Combat.Reinforcement
{
    public enum ReinforcementPhase
    {
        Questions,
        Deploying,
        WaveRunning,
        Review,
        Ended,
    }

    /// <summary>Attempt-local projection of confirmed grants and deployment costs.</summary>
    public sealed class ReinforcementLedger
    {
        private readonly HashSet<string> _credited = new HashSet<string>(StringComparer.Ordinal);
        private readonly int _perRequirementMet;

        public ReinforcementLedger(string attemptId, ReinforcementConfig config)
        {
            if (string.IsNullOrWhiteSpace(attemptId))
            {
                throw new ArgumentException("Missing attempt ID.", nameof(attemptId));
            }

            if (config.Initial < 0 || config.PerRequirementMet < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(config));
            }

            AttemptId = attemptId;
            Balance = config.Initial;
            _perRequirementMet = config.PerRequirementMet;
        }

        public string AttemptId { get; }
        public ReinforcementPhase Phase { get; private set; } = ReinforcementPhase.Questions;
        public int Balance { get; private set; }
        public int GrantedThisWave { get; private set; }

        public int Wave { get; private set; } = 1;

        public int Credit(GradeResult result)
        {
            string requirementId = result.RequirementId;
            if (!result.EligibleForReinforcement || result.Wave != Wave ||
                result.AttemptId != AttemptId || Phase != ReinforcementPhase.Questions ||
                string.IsNullOrWhiteSpace(requirementId) || _credited.Contains(requirementId))
            {
                return 0;
            }

            Balance = checked(Balance + _perRequirementMet);
            GrantedThisWave += _perRequirementMet;
            _credited.Add(requirementId);
            return _perRequirementMet;
        }

        public bool TrySpend(int amount)
        {
            if (Phase != ReinforcementPhase.Deploying || amount <= 0 || amount > Balance)
            {
                return false;
            }

            Balance -= amount;
            return true;
        }

        // Use the simulator's validated cost instead of calling TrySpend for the same commands.
        public CombatState DeployFirst(CombatConfig config, CombatLayout layout, uint seed,
            IEnumerable<DeployCommand> commands, CombatAttemptOptions? options = null)
        {
            RequireDeployment(1);
            var start = (options ?? new CombatAttemptOptions()) with { StartingReinforcement = Balance };
            return Confirm(new CombatState(config, layout, seed, commands, 1, start));
        }

        public CombatState DeployNext(CombatState previous, IEnumerable<DeployCommand> commands)
        {
            RequireDeployment(previous.WaveIndex + 1);
            if (previous.ReinforcementRemaining != Balance - GrantedThisWave)
            {
                throw new InvalidOperationException("Previous balance does not match the ledger.");
            }

            return Confirm(previous.StartNextWave(commands, reinforcementGranted: GrantedThisWave));
        }

        private void RequireDeployment(int wave)
        {
            if (Phase != ReinforcementPhase.Deploying || Wave != wave)
            {
                throw new InvalidOperationException("Unexpected deployment.");
            }
        }

        private CombatState Confirm(CombatState state)
        {
            Balance = state.ReinforcementRemaining;
            Enter(ReinforcementPhase.WaveRunning);
            return state;
        }

        public void Enter(ReinforcementPhase next)
        {
            bool valid = (Phase, next) switch
            {
                (ReinforcementPhase.Questions, ReinforcementPhase.Deploying) => true,
                (ReinforcementPhase.Deploying, ReinforcementPhase.WaveRunning) => true,
                (ReinforcementPhase.WaveRunning, ReinforcementPhase.Questions or ReinforcementPhase.Review) => true,
                (_, ReinforcementPhase.Ended) => true,
                _ => false,
            };
            if (!valid)
            {
                throw new InvalidOperationException("Invalid reinforcement phase transition.");
            }

            if (next == ReinforcementPhase.Ended)
            {
                Balance = 0;
            }
            else if (next == ReinforcementPhase.Questions)
            {
                Wave++;
            }

            if (next != ReinforcementPhase.Deploying)
            {
                GrantedThisWave = 0;
            }

            Phase = next;
        }
    }
}
