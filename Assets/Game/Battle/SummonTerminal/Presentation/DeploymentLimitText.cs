using Common.Scripts.GlobalEventBus;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Unit.Defenders;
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
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;

        private TextMeshProUGUI _text;
        private ISummonTerminal _terminal;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _terminal = SummonCoordinator.Instance.Terminal;
            RoundCoordinator.Instance.RegisterListener(this);
        }

        private void OnEnable()
        {
            _terminal.DeploymentLimitChanged += Refresh;
            GlobalEventBus.Subscribe<OnDefenderPlacementChangedEventDto>(HandlePlacementChanged);
            GlobalEventBus.Subscribe<OnDefenderChangedEventDto>(HandleDefenderChanged);
        }

        private void OnDisable()
        {
            _terminal.DeploymentLimitChanged -= Refresh;
            GlobalEventBus.Unsubscribe<OnDefenderPlacementChangedEventDto>(HandlePlacementChanged);
            GlobalEventBus.Unsubscribe<OnDefenderChangedEventDto>(HandleDefenderChanged);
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

        private void HandlePlacementChanged(OnDefenderPlacementChangedEventDto dto)
        {
            Refresh();
        }

        private void HandleDefenderChanged(OnDefenderChangedEventDto dto)
        {
            Refresh();
        }

        private void Refresh()
        {
            _text.text = $"{summonedUnitRoster.GetPlacementCount(Placement.BattleArea)}/{_terminal.DeploymentLimit}";
        }
    }
}
