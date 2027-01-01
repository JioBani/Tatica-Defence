using System;
using System.Threading;
using Common.Scripts.Extensions;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.SceneTransfer;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Scenes.Battle.Feature.Events.RoundEvents;
using Tatica.Battle.Hud.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    public class BattleDefeatView : MonoBehaviour
    {
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] private BattleUiQueue uiQueue;

        private const float ShowAnimationDuration = 0.5f;

        private IDisposable _battleLoseSubscription;

        private void OnEnable()
        {
            _battleLoseSubscription = GlobalEventBus.Subscribe<OnBattleLoseEventDto>(OnBattleLose);
            gameOverPanel.SetActive(false);
        }

        private void OnDisable()
        {
            _battleLoseSubscription?.Dispose();
            _battleLoseSubscription = null;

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

        private void OnBattleLose(OnBattleLoseEventDto _)
        {
            uiQueue.Enqueue(ShowUntilClearedAsync);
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

        /// <summary>재도전 버튼 클릭 시 호출된다(인스펙터 onClick 연결). 선택 전장을 유지한 채 전투 씬을 재로드해 처음부터 다시 시작한다.</summary>
        public void OnRetryButtonClick()
        {
            uiQueue.Clear();
            // 선택 전장 데이터는 초기화하지 않는다(같은 전장 승계). 전투 씬 재로드로 전투 전용 매니저가 파괴·재생성되며 자연 초기화된다.
            SceneManager.LoadScene("Battle");
        }

        /// <summary>로비 버튼 클릭 시 호출된다(인스펙터 onClick 연결). 씬 데이터를 초기화하고 전장 선택 화면으로 나간다.</summary>
        public void OnLobbyButtonClick()
        {
            uiQueue.Clear();
            SceneTransferStore.Instance.ClearAll();
            SceneManager.LoadScene("BattleFront");
        }
    }
}
