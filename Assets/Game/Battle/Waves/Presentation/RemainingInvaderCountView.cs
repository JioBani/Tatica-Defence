using Tatica.Battle.Rounds.Domain.Contracts;
using TMPro;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Waves.Infrastructure;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Waves.Presentation
{
    /// <summary>
    /// 전투 페이즈에 화면 우상단에 '남은 침략자 수: n'을 표시하는 HUD.
    /// 전투 진입 시 노출·구독, 이탈 시 미노출·구독 해제한다(전투 페이즈에만 노출).
    /// </summary>
    public class RemainingInvaderCountView : MonoBehaviour, IStateListener<RoundPhase>
    {
        /// <summary>남은 침략자 수 관측 표면의 소유자.</summary>
        [SerializeField] private WaveSpawner waveSpawner;
        /// <summary>노출/미노출 토글 대상(우상단 표시 패널의 루트).</summary>
        [SerializeField] private GameObject displayRoot;
        /// <summary>'남은 침략자 수: n' 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI remainingCountText;

        /// <summary>관측 표면 구독 여부. 중복 구독/해제를 막는다.</summary>
        private bool _subscribed;

        private RoundCoordinator _roundCoordinator;

        /// <summary>전장을 조립할 때 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(RoundCoordinator roundCoordinator)
        {
            _roundCoordinator = roundCoordinator;
        }

        private void Awake()
        {
            _roundCoordinator.RegisterListener(this);
            // 전투 페이즈 전에는 표시하지 않는다.
            displayRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            _roundCoordinator.UnregisterListener(this);
            Unsubscribe();
        }

        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                displayRoot.SetActive(true);
                Subscribe();
                // RxValue는 구독 시점의 현재 값을 통지하지 않으므로 초기 1회 수동 갱신한다.
                UpdateText();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                Unsubscribe();
                displayRoot.SetActive(false);
            }
        }

        /// <summary>전투 진입 시 남은 침략자 수 변화 구독을 시작한다.</summary>
        private void Subscribe()
        {
            if (!_subscribed)
            {
                waveSpawner.RemainingWaveInvaderCount.OnChange += OnRemainingCountChange;
                _subscribed = true;
            }
        }

        /// <summary>전투 이탈·파괴 시 구독을 해제한다.</summary>
        private void Unsubscribe()
        {
            if (_subscribed)
            {
                waveSpawner.RemainingWaveInvaderCount.OnChange -= OnRemainingCountChange;
                _subscribed = false;
            }
        }

        private void OnRemainingCountChange(int _)
        {
            UpdateText();
        }

        private void UpdateText()
        {
            remainingCountText.text = $"남은 침략자 수: {waveSpawner.RemainingWaveInvaderCount.Value}";
        }
    }
}
