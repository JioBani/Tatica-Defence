using Common.Scripts.GlobalEventBus;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Rounds;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Infrastructure.Contracts;
using TMPro;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>전장에 놓은 소환수 수와 배치 상한을 표시한다.</summary>
    public class DeploymentLimitText : MonoBehaviour, IStateListener<RoundPhase>
    {
        private TextMeshProUGUI _text;
        private IDeployment _deployment;
        private ISummonTerminal _terminal;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _deployment = DeploymentCoordinator.Instance.Deployment;
            _terminal = SummonCoordinator.Instance.Terminal;
            RoundCoordinator.Instance.RegisterListener(this);
        }

        private void OnEnable()
        {
            _terminal.DeploymentLimitChanged += Refresh;
            GlobalEventBus.Subscribe<OnSummonedUnitPlacementChangedEventDto>(HandlePlacementChanged);
            GlobalEventBus.Subscribe<OnSummonedUnitChangedEventDto>(HandleSummonedUnitChanged);
        }

        private void OnDisable()
        {
            _terminal.DeploymentLimitChanged -= Refresh;
            GlobalEventBus.Unsubscribe<OnSummonedUnitPlacementChangedEventDto>(HandlePlacementChanged);
            GlobalEventBus.Unsubscribe<OnSummonedUnitChangedEventDto>(HandleSummonedUnitChanged);
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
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

        private void HandlePlacementChanged(OnSummonedUnitPlacementChangedEventDto dto)
        {
            Refresh();
        }

        private void HandleSummonedUnitChanged(OnSummonedUnitChangedEventDto dto)
        {
            Refresh();
        }

        private void Refresh()
        {
            _text.text = $"{_deployment.GetCount(Placement.Battlefield)}/{_terminal.DeploymentLimit}";
        }
    }
}
