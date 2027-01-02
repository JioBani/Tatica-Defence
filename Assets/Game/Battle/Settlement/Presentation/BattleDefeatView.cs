using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Settlement.Presentation
{
    public class BattleDefeatView : MonoBehaviour, IDependencyReceiver<IRoundStatus>, IDependencyReceiver<IBattleExit>
    {
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] private BattleUiQueue uiQueue;

        private const float ShowAnimationDuration = 0.5f;

        /// <summary>이번에 켜진 뒤 표시를 요청했는지 나타낸다. 꺼지면 큐도 비워지므로 다시 켤 때 초기화한다.</summary>
        private bool _isQueued;

        private IRoundStatus _round;
        private IBattleExit _exit;

        public void SetDependency(IRoundStatus round)
        {
            _round = round;
        }

        public void SetDependency(IBattleExit exit)
        {
            _exit = exit;
        }

        private void OnEnable()
        {
            gameOverPanel.SetActive(false);
            _isQueued = false;
        }

        /// <summary>
        /// 확정된 패배를 한 번 표시한다. 방금 끝난 전장과 HUD가 꺼진 동안 끝난 전장을 같은 경로로 처리한다.
        /// 함께 켜지는 큐가 준비된 뒤여야 하므로 OnEnable에서 하지 않는다.
        /// </summary>
        private void LateUpdate()
        {
            BattleResult result = _round.Result;
            if (!_isQueued && result != null && !result.IsVictory)
            {
                _isQueued = true;
                uiQueue.Enqueue(ShowUntilClearedAsync);
            }
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 패널이 먼저 파괴될 수 있어 파괴 여부를 확인한다.
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.transform.DOKill();
            }
        }

        /// <summary>패널을 표시하고 큐가 비워질 때까지 자리를 지킨다. 버튼은 모두 씬을 떠나므로 다음 표시로 넘어가지 않는다.</summary>
        private async UniTask ShowUntilClearedAsync(CancellationToken cancellationToken)
        {
            await ShowPanel().ToUniTask(cancellationToken);
            await UniTask.Never(cancellationToken);
        }

        private Tween ShowPanel()
        {
            gameOverPanel.transform.DOComplete();
            gameOverPanel.transform.localScale = Vector3.one * 0.5f;
            gameOverPanel.SetActive(true);
            return gameOverPanel.transform.DOScale(Vector3.one, ShowAnimationDuration).SetEase(Ease.OutBack);
        }

        /// <summary>재도전 버튼 클릭 시 호출된다(인스펙터 onClick 연결). 같은 전장을 처음부터 다시 시작한다.</summary>
        public void OnRetryButtonClick()
        {
            _exit.Restart(_round.Result);
            uiQueue.Clear();
        }

        /// <summary>로비 버튼 클릭 시 호출된다(인스펙터 onClick 연결). 전장을 떠나 전선 화면으로 나간다.</summary>
        public void OnLobbyButtonClick()
        {
            _exit.ReturnToBattleFront(_round.Result);
            uiQueue.Clear();
        }
    }
}
