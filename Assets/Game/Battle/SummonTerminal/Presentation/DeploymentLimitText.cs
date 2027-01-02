using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using TMPro;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>전장에 놓은 소환수 수와 배치 상한을 표시한다.</summary>
    public class DeploymentLimitText : MonoBehaviour, IStateListener<RoundPhase>
    {
        private TextMeshProUGUI _text;
        private IDeployment _deployment;
        private ISummonTerminal _terminal;
        private RoundCoordinator _roundCoordinator;
        private EventBus _events;

        /// <summary>전장을 조립할 때 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(
            IDeployment deployment, ISummonTerminal terminal, RoundCoordinator roundCoordinator, EventBus events)
        {
            _deployment = deployment;
            _terminal = terminal;
            _roundCoordinator = roundCoordinator;
            _events = events;
        }

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _roundCoordinator.RegisterListener(this);
        }

        private void OnEnable()
        {
            _terminal.DeploymentLimitChanged += Refresh;
            _events.Subscribe<SummonedUnitPlacementChanged>(HandlePlacementChanged);
            _events.Subscribe<SummonedUnitRosterChanged>(HandleSummonedUnitChanged);
        }

        private void OnDisable()
        {
            _terminal.DeploymentLimitChanged -= Refresh;
            _events.Unsubscribe<SummonedUnitPlacementChanged>(HandlePlacementChanged);
            _events.Unsubscribe<SummonedUnitRosterChanged>(HandleSummonedUnitChanged);
        }

        private void OnDestroy()
        {
            _roundCoordinator.UnregisterListener(this);
        }

        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                Refresh();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType) { }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType) { }

        private void HandlePlacementChanged(SummonedUnitPlacementChanged dto)
        {
            Refresh();
        }

        private void HandleSummonedUnitChanged(SummonedUnitRosterChanged dto)
        {
            Refresh();
        }

        private void Refresh()
        {
            _text.text = $"{_deployment.GetCount(Placement.Battlefield)}/{_terminal.DeploymentLimit}";
        }
    }
}
