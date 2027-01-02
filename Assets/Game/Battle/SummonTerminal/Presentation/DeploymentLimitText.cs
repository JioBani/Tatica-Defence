using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using TMPro;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>전장에 놓은 소환수 수와 배치 상한을 표시한다.</summary>
    public class DeploymentLimitText : MonoBehaviour, IStateListener<RoundPhase>,
        IDependencyReceiver<IDeploymentStatus>, IDependencyReceiver<ISummonTerminalStatus>,
        IDependencyReceiver<IStateSource<RoundPhase>>, IDependencyReceiver<EventBus>
    {
        private TextMeshProUGUI _text;
        private IDeploymentStatus _deployment;
        private ISummonTerminalStatus _terminal;
        private IStateSource<RoundPhase> _phases;
        private EventBus _events;

        public void SetDependency(IDeploymentStatus deployment)
        {
            _deployment = deployment;
        }

        public void SetDependency(ISummonTerminalStatus terminal)
        {
            _terminal = terminal;
        }

        public void SetDependency(IStateSource<RoundPhase> phases)
        {
            _phases = phases;
        }

        public void SetDependency(EventBus events)
        {
            _events = events;
        }

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _phases.RegisterListener(this);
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
            _phases.UnregisterListener(this);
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
