using Common.Scripts.GlobalEventBus;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Markets;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Rounds.Phases;
using Scenes.Battle.Feature.Unit.Defenders;
using TMPro;
using UnityEngine;

namespace Scenes.Battle.Feature.Ui.Markets
{
    public class DefenderPlacementLimitText : MonoBehaviour, IStateListener<PhaseType>
    {
        TextMeshProUGUI _text;
        [SerializeField] DefenderManager defenderManager;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();

            // IStateListener 등록
            RoundManager.Instance.RegisterListener(this);
        }

        private void OnEnable()
        {
            MarketManager.Instance.DefenderPlacementLimit.OnChange += OnDefenderPlacementLimitChanged;
            GlobalEventBus.Subscribe<OnDefenderPlacementChangedEventDto>(OnDefenderPlacementChanged);
            GlobalEventBus.Subscribe<OnDefenderChangedEventDto>(OnDefenderChange);
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 MarketManager가 먼저 파괴될 수 있어 존재를 확인한다.
            if (MarketManager.Instance != null)
            {
                MarketManager.Instance.DefenderPlacementLimit.OnChange -= OnDefenderPlacementLimitChanged;
            }
            GlobalEventBus.Unsubscribe<OnDefenderPlacementChangedEventDto>(OnDefenderPlacementChanged);
            GlobalEventBus.Unsubscribe<OnDefenderChangedEventDto>(OnDefenderChange);
        }

        // IStateListener 명시적 구현
        void IStateListener<PhaseType>.OnStateEnter(PhaseType phaseType)
        {
            if (phaseType == PhaseType.Maintenance)
            {
                OnRoundStart();
            }
        }

        void IStateListener<PhaseType>.OnStateRun(PhaseType phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<PhaseType>.OnStateExit(PhaseType phaseType)
        {
            // Exit 단계에서는 특별한 동작 없음
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundManager가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundManager.Instance != null)
            {
                RoundManager.Instance.UnregisterListener(this);
            }
        }

        private void OnRoundStart()
        {
            RefreshText(
                defenderManager.GetPlacementCount(Placement.BattleArea),
                MarketManager.Instance.DefenderPlacementLimit.Value
            );
        }

        /// <summary>수호자가 배치될 때.</summary>
        private void OnDefenderPlacementChanged(OnDefenderPlacementChangedEventDto dto)
        {
            RefreshText(
                defenderManager.GetPlacementCount(Placement.BattleArea),
                MarketManager.Instance.DefenderPlacementLimit.Value
            );
        }

        /// <summary>수호자 배치 상한이 변경될 때.</summary>
        private void OnDefenderPlacementLimitChanged(int limit)
        {
            RefreshText(
                defenderManager.GetPlacementCount(Placement.BattleArea),
                limit
            );
        }

        /// <summary>수호자가 생성/환원될 때.</summary>
        private void OnDefenderChange(OnDefenderChangedEventDto dto)
        {
            RefreshText(
                defenderManager.GetPlacementCount(Placement.BattleArea),
                MarketManager.Instance.DefenderPlacementLimit.Value
            );
        }

        private void RefreshText(int placeCount, int limit)
        {
            _text.text = $"{placeCount}/{limit}";
        }
    }
}
