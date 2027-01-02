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

namespace Tatica.Battle.Settlement.Presentation
{
    public class BattleVictoryView : MonoBehaviour, IDependencyReceiver<IRoundStatus>, IDependencyReceiver<IBattleExit>
    {
        [SerializeField] GameObject battleWinPanel;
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

        /// <summary>정산 표시 데이터 조립을 뷰에서 분리한 순수 조립 계층.</summary>
        private readonly BattleSettlementAssembler _settlementAssembler = new BattleSettlementAssembler();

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
            battleWinPanel.SetActive(false);
            _isQueued = false;
        }

        /// <summary>
        /// 확정된 승리를 한 번 표시한다. 방금 끝난 전장과 HUD가 꺼진 동안 끝난 전장을 같은 경로로 처리한다.
        /// 함께 켜지는 큐가 준비된 뒤여야 하므로 OnEnable에서 하지 않는다.
        /// </summary>
        private void LateUpdate()
        {
            BattleResult result = _round.Result;
            if (!_isQueued && result != null && result.IsVictory)
            {
                _isQueued = true;
                ApplySettlementResult(BuildSettlementResult(result));
                uiQueue.Enqueue(ShowUntilClearedAsync);
            }
        }

        private void OnDisable()
        {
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
        /// 확인 버튼 클릭 시 호출된다(인스펙터 onClick 연결). 전장을 떠나 전선 화면으로 나간다.
        /// </summary>
        public void OnConfirmButtonClick()
        {
            _exit.ReturnToBattleFront(_round.Result);
            uiQueue.Clear();
        }
    }
}
