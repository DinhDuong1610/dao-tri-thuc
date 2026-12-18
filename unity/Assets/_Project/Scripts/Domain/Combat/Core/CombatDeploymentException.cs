using System;

namespace DaoTriThuc.Domain.Combat.Core
{
    public sealed class CombatDeploymentException : ArgumentException
    {
        internal CombatDeploymentException(DeployCommand command, string code, string message)
            : base(message, "commands")
        {
            Command = command;
            Code = code;
        }

        public DeployCommand Command { get; }
        public string Code { get; }
    }
}
