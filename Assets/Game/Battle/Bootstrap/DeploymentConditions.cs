using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Shared;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>라운드와 소환 터미널이 정한 배치 조건을 배치에 전달한다.</summary>
    internal sealed class DeploymentConditions : IDeploymentConditions
    {
        private readonly IStateSource<RoundPhase> _phases;
        private readonly ISummonTerminalStatus _terminal;

        public DeploymentConditions(IStateSource<RoundPhase> phases, ISummonTerminalStatus terminal)
        {
            _phases = phases;
            _terminal = terminal;
        }

        public bool IsMaintenance => _phases.CurrentState == RoundPhase.Maintenance;

        public int DeploymentLimit => _terminal.DeploymentLimit;
    }
}
