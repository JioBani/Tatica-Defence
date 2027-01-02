using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using TMPro;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Rounds.Presentation
{
    public class RoundPhaseView : MonoBehaviour, IStateListener<RoundPhase>,
        IDependencyReceiver<IStateSource<RoundPhase>>, IDependencyReceiver<IRoundStatus>
    {
        [SerializeField] private GameObject roundPanel;
        [SerializeField] private TextMeshProUGUI phaseText;
        [SerializeField] private BattleUiQueue uiQueue;

        private const float ShowAnimationDuration = 0.5f;
        private const float HideAnimationDuration = 0.3f;
        private const float DisplayDuration = 2f;

        /// <summary>큐를 거치지 않고 바로 실행한 마지막 트윈. 큐의 취소가 닿지 않아 직접 끊는다.</summary>
        private Tween _directTween;

        private IStateSource<RoundPhase> _phases;
        private IRoundStatus _round;

        public void SetDependency(IStateSource<RoundPhase> phases)
        {
            _phases = phases;
        }

        public void SetDependency(IRoundStatus round)
        {
            _round = round;
        }

        private void OnEnable()
        {
            roundPanel.SetActive(false);
            _phases.RegisterListener(this);
        }

        private void OnDisable()
        {
            _phases.UnregisterListener(this);

            // 큐가 실행한 트윈까지 끊으면 아직 닫히지 않은 큐가 다음 표시를 시작할 수 있어, 그쪽은 큐의 취소에 맡긴다.
            _directTween?.Kill();
            _directTween = null;

            // 씬 언로드 시 패널이 먼저 파괴될 수 있어 파괴 여부를 확인한다.
            if (roundPanel != null)
            {
                roundPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (roundPanel != null)
            {
                roundPanel.transform.DOKill();
            }
        }

        public void OnStateEnter(RoundPhase phaseType)
        {
            switch (phaseType)
            {
                case RoundPhase.Maintenance:
                    EnqueueShowAndHide("정비하세요!");
                    break;

                case RoundPhase.Ready:
                    ShowPhasePanel("전투 시작!");
                    break;

                case RoundPhase.Combat:
                    HidePhasePanel();
                    break;

                case RoundPhase.End:
                    EnqueueShowAndHide($"라운드 {_round.RoundNumber} 클리어!");
                    break;

                case RoundPhase.RoundLose:
                    EnqueueShowAndHide("라운드 실패!");
                    break;
            }
        }

        public void OnStateRun(RoundPhase phaseType)
        {

        }

        public void OnStateExit(RoundPhase phaseType)
        {
            switch (phaseType)
            {
                case RoundPhase.Ready:
                case RoundPhase.End:
                case RoundPhase.RoundLose:
                case RoundPhase.BattleLose:
                case RoundPhase.BattleWin:
                    HidePhasePanel();
                    break;
            }
        }

        private void ShowPhasePanel(string message)
        {
            phaseText.text = message;

            // 진행 중인 애니메이션이 있으면 완료 후 시작, 없으면 바로 시작
            roundPanel.transform.DOComplete();

            // 초기 상태: 약간 작게
            roundPanel.transform.localScale = Vector3.one * 0.5f;
            roundPanel.SetActive(true);

            // DOTween 애니메이션: 스케일업 (튕기는 효과)
            _directTween = roundPanel.transform.DOScale(Vector3.one, ShowAnimationDuration)
                .SetEase(Ease.OutBack)
                .SetLink(roundPanel);
        }

        private void HidePhasePanel()
        {
            // 진행 중인 애니메이션이 있으면 완료 후 시작, 없으면 바로 시작
            roundPanel.transform.DOComplete();

            // DOTween 애니메이션: 스케일다운
            _directTween = roundPanel.transform.DOScale(Vector3.one * 0.5f, HideAnimationDuration)
                .SetEase(Ease.InBack)
                .SetLink(roundPanel)
                .OnComplete(() => roundPanel.SetActive(false));
        }

        /// <summary>
        /// 패널 표시 후 숨김 동작을 HUD 큐에 추가
        /// </summary>
        private void EnqueueShowAndHide(string message)
        {
            uiQueue.Enqueue(cancellationToken => ShowAndHidePanelAsync(message, cancellationToken));
        }

        private async UniTask ShowAndHidePanelAsync(string message, CancellationToken cancellationToken)
        {
            phaseText.text = message;
            roundPanel.transform.DOComplete();
            roundPanel.transform.localScale = Vector3.one * 0.5f;
            roundPanel.SetActive(true);

            // 등장 애니메이션
            await roundPanel.transform.DOScale(Vector3.one, ShowAnimationDuration)
                .SetEase(Ease.OutBack)
                .ToUniTask(cancellationToken);

            // 표시 시간 대기
            await UniTask.Delay(TimeSpan.FromSeconds(DisplayDuration), cancellationToken: cancellationToken);

            // 숨김 애니메이션
            await roundPanel.transform.DOScale(Vector3.one * 0.5f, HideAnimationDuration)
                .SetEase(Ease.InBack)
                .ToUniTask(cancellationToken);

            roundPanel.SetActive(false);
        }
    }
}
