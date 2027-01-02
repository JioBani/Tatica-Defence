using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>라운드와 소환 터미널이 정한 배치 조건을 배치에 전달한다.</summary>
    internal sealed class DeploymentConditions : IDeploymentConditions
    {
        private readonly RoundCoordinator _rounds;
        private readonly ISummonTerminal _terminal;

        public DeploymentConditions(RoundCoordinator rounds, ISummonTerminal terminal)
        {
            _rounds = rounds;
            _terminal = terminal;
        }

        public bool IsMaintenance => _rounds.CurrentState == RoundPhase.Maintenance;

        public int DeploymentLimit => _terminal.DeploymentLimit;
    }
}
