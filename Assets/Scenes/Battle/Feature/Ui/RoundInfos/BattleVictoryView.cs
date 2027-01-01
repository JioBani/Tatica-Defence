using System;
using System.Threading;
using Common.Scripts.Extensions;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.SceneTransfer;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Scenes.Battle.Feature.Events.RoundEvents;
using Scenes.Battle.Feature.Rounds;
using Tatica.Battle.Hud.Presentation;
using Tatica.Battle.Rounds.Domain.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    public class BattleVictoryView : MonoBehaviour
    {
        [SerializeField] GameObject battleWinPanel;
        [SerializeField] private RoundCoordinator roundCoordinator;
        [SerializeField] private BattleUiQueue uiQueue;

        [Header("정산 — 전투 정보")]
        /// <summary>실제로 이긴 라운드 수 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI totalRoundsText;
        /// <summary>도달 엑스트라 회차 행. 엑스트라 미진행 시 숨긴다.</summary>
        [SerializeField] private GameObject extraOrdinalRow;
        /// <summary>도달 엑스트라 회차 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI extraOrdinalText;

        [Header("정산 — 보상")]
        /// <summary>확정 기본 보상(마나·경험치) 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI baseRewardText;
        /// <summary>엑스트라 배수·최종 보상 행. SubFeature-29 실제 값이 있을 때만 표시한다.</summary>
        [SerializeField] private GameObject finalRewardRow;
        /// <summary>엑스트라 보상 배수 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI multiplierText;
        /// <summary>배수 적용 최종 보상 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI finalRewardText;

        private const float ShowAnimationDuration = 0.5f;

        private IDisposable _battleWinSubscription;

        /// <summary>정산 표시 데이터 조립을 뷰에서 분리한 순수 조립 계층.</summary>
        private readonly BattleSettlementAssembler _settlementAssembler = new BattleSettlementAssembler();

        /// <summary>이번에 켜진 뒤 표시를 요청했는지 나타낸다. 꺼지면 큐도 비워지므로 다시 켤 때 초기화한다.</summary>
        private bool _isQueued;

        private void OnEnable()
        {
            _battleWinSubscription = GlobalEventBus.Subscribe<OnBattleWinEventDto>(OnBattleWin);
            battleWinPanel.SetActive(false);
            _isQueued = false;
        }

        /// <summary>꺼진 동안 끝났거나 다시 켠 전장의 결과를 표시한다. 함께 켜지는 큐가 준비된 뒤여야 하므로 OnEnable에서 하지 않는다.</summary>
        private void LateUpdate()
        {
            ShowVictory();
        }

        private void OnDisable()
        {
            _battleWinSubscription?.Dispose();
            _battleWinSubscription = null;

            // 씬 언로드(재도전 재로드 등) 시 패널이 먼저 파괴될 수 있어 파괴 여부를 확인한다.
            if (battleWinPanel != null)
            {
                battleWinPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (battleWinPanel != null)
            {
                battleWinPanel.transform.DOKill();
            }
        }

        private void OnBattleWin(OnBattleWinEventDto _)
        {
            ShowVictory();
        }

        private void ShowVictory()
        {
            BattleResult result = roundCoordinator.Result;
            if (!_isQueued && result != null && result.IsVictory)
            {
                _isQueued = true;
                ApplySettlementResult(BuildSettlementResult(result));
                uiQueue.Enqueue(ShowUntilClearedAsync);
            }
        }

        /// <summary>전장이 끝날 때 확정된 결과를 정산 표시 데이터로 조립한다. 전장 설정의 보상을 다시 읽지 않는다.</summary>
        private BattleSettlementResult BuildSettlementResult(BattleResult result)
        {
            BattleReward reward = result.Reward.Value;

            // 엑스트라 배수·최종 보상은 SubFeature-29가 외부에서 계산해 finalReward 입력으로 공급한다(여기서 계산하지 않는다).
            // 현재는 미착수라 null을 넘겨 기본 보상만 표시한다(실제 값이 있을 때만 노출, 가짜값 금지).
            return _settlementAssembler.Assemble(
                result.ClearedRoundCount,
                result.ExtraOrdinal,
                reward.Mana,
                reward.Experience,
                null);
        }

        /// <summary>정산 표시 데이터를 화면 요소에 반영한다. 엑스트라 회차·배수·최종은 값이 있을 때만 노출한다.</summary>
        private void ApplySettlementResult(BattleSettlementResult data)
        {
            totalRoundsText.text = $"클리어 라운드 : {data.TotalClearedRounds}";

            // 엑스트라를 진행한 경우에만 도달 회차를 표시한다(0-기반 서수 → 1-기반 표기).
            bool hasExtra = data.ExtraOrdinalReached >= 0;
            extraOrdinalRow.SetActive(hasExtra);
            if (hasExtra)
            {
                extraOrdinalText.text = $"엑스트라 {data.ExtraOrdinalReached + 1}회차 도달";
            }

            baseRewardText.text = $"마나 {data.BaseMana} · 경험치 {data.BaseExperience}";

            // 엑스트라 배수·최종 보상은 실제 값이 있을 때만 표시한다(SF-29 미연동 시 가짜값 노출 금지).
            finalRewardRow.SetActive(data.HasFinalReward);
            if (data.HasFinalReward)
            {
                multiplierText.text = $"엑스트라 배수 ×{data.ExtraRewardMultiplier:F1}";
                finalRewardText.text = $"최종 보상 : 마나 {data.FinalMana} · 경험치 {data.FinalExperience}";
            }
        }

        /// <summary>패널을 표시하고 큐가 비워질 때까지 자리를 지킨다. 확인 버튼은 씬을 떠나므로 다음 표시로 넘어가지 않는다.</summary>
        private async UniTask ShowUntilClearedAsync(CancellationToken cancellationToken)
        {
            await ShowPanel().ToUniTask(cancellationToken);
            await UniTask.Never(cancellationToken);
        }

        private Tween ShowPanel()
        {
            battleWinPanel.transform.DOComplete();
            battleWinPanel.transform.localScale = Vector3.one * 0.5f;
            battleWinPanel.SetActive(true);
            return battleWinPanel.transform.DOScale(Vector3.one, ShowAnimationDuration).SetEase(Ease.OutBack);
        }

        /// <summary>
        /// 확인 버튼 클릭 시 BattleFront 씬으로 이동
        /// </summary>
        public void OnConfirmButtonClick()
        {
            uiQueue.Clear();
            SceneTransferStore.Instance.ClearAll();
            SceneManager.LoadScene("BattleFront");
        }
    }
}
