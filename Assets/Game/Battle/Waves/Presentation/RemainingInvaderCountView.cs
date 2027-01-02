using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Waves.Infrastructure.Contracts;
using TMPro;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Waves.Presentation
{
    /// <summary>
    /// 전투 중에만 남은 침략자 수를 표시한다.
    /// 읽기만 하는 화면의 본보기다. 쓰는 계약을 IDependencyReceiver로 선언하면 전장을 조립할 때 연결되고, 씬에는 표시할 객체만 연결한다.
    /// </summary>
    public class RemainingInvaderCountView : MonoBehaviour,
        IStateListener<RoundPhase>, IDependencyReceiver<IStateSource<RoundPhase>>, IDependencyReceiver<IWaveStatus>
    {
        /// <summary>전투 중에만 켜는 표시 전체.</summary>
        [SerializeField] private GameObject displayRoot;

        [SerializeField] private TextMeshProUGUI remainingCountText;

        private IStateSource<RoundPhase> _phases;
        private IWaveStatus _wave;

        public void SetDependency(IStateSource<RoundPhase> phases)
        {
            _phases = phases;
        }

        public void SetDependency(IWaveStatus wave)
        {
            _wave = wave;
        }

        private void Awake()
        {
            _phases.RegisterListener(this);
            displayRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            _phases.UnregisterListener(this);

            // 전투 중에 파괴되면 OnStateExit를 받지 못한다. 이미 해제했으면 아무 일도 하지 않는다.
            _wave.RemainingWaveInvaderCount.OnChange -= ShowCount;
        }

        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                displayRoot.SetActive(true);
                _wave.RemainingWaveInvaderCount.OnChange += ShowCount;

                // 구독할 때 현재 값을 알리지 않으므로 처음 한 번은 직접 읽는다.
                ShowCount(_wave.RemainingWaveInvaderCount.Value);
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                _wave.RemainingWaveInvaderCount.OnChange -= ShowCount;
                displayRoot.SetActive(false);
            }
        }

        private void ShowCount(int count)
        {
            remainingCountText.text = $"남은 침략자 수: {count}";
        }
    }
}
