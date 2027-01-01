using Common.Scripts.GlobalEventBus;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Markets;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.Rounds.Domain.Contracts;
using TMPro;
using UnityEngine;

namespace Scenes.Battle.Feature.Ui.Markets
{
    public class DefenderPlacementLimitText : MonoBehaviour, IStateListener<RoundPhase>
    {
        TextMeshProUGUI _text;
        [SerializeField] SummonedUnitRoster summonedUnitRoster;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();

            // IStateListener 등록
            RoundCoordinator.Instance.RegisterListener(this);
        }

        private void OnEnable()
        {
            SummonCoordinator.Instance.DefenderPlacementLimit.OnChange += OnDefenderPlacementLimitChanged;
            GlobalEventBus.Subscribe<OnDefenderPlacementChangedEventDto>(OnDefenderPlacementChanged);
            GlobalEventBus.Subscribe<OnDefenderChangedEventDto>(OnDefenderChange);
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 SummonCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (SummonCoordinator.Instance != null)
            {
                SummonCoordinator.Instance.DefenderPlacementLimit.OnChange -= OnDefenderPlacementLimitChanged;
            }
            GlobalEventBus.Unsubscribe<OnDefenderPlacementChangedEventDto>(OnDefenderPlacementChanged);
            GlobalEventBus.Unsubscribe<OnDefenderChangedEventDto>(OnDefenderChange);
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                OnRoundStart();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            // Exit 단계에서는 특별한 동작 없음
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
        }

        private void OnRoundStart()
        {
            RefreshText(
                summonedUnitRoster.GetPlacementCount(Placement.BattleArea),
                SummonCoordinator.Instance.DefenderPlacementLimit.Value
            );
        }

        /// <summary>수호자가 배치될 때.</summary>
        private void OnDefenderPlacementChanged(OnDefenderPlacementChangedEventDto dto)
        {
            RefreshText(
                summonedUnitRoster.GetPlacementCount(Placement.BattleArea),
                SummonCoordinator.Instance.DefenderPlacementLimit.Value
            );
        }

        /// <summary>수호자 배치 상한이 변경될 때.</summary>
        private void OnDefenderPlacementLimitChanged(int limit)
        {
            RefreshText(
                summonedUnitRoster.GetPlacementCount(Placement.BattleArea),
                limit
            );
        }

        /// <summary>수호자가 생성/환원될 때.</summary>
        private void OnDefenderChange(OnDefenderChangedEventDto dto)
        {
            RefreshText(
                summonedUnitRoster.GetPlacementCount(Placement.BattleArea),
                SummonCoordinator.Instance.DefenderPlacementLimit.Value
            );
        }

        private void RefreshText(int placeCount, int limit)
        {
            _text.text = $"{placeCount}/{limit}";
        }
    }
}
