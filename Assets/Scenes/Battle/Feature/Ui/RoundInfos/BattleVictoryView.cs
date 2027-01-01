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
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    public class BattleVictoryView : MonoBehaviour
    {
        [SerializeField] GameObject battleWinPanel;
        [SerializeField] private BattleUiQueue uiQueue;

        [Header("정산 — 전투 정보")]
        /// <summary>총 클리어(도달) 라운드 수 텍스트.</summary>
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

        private IDisposable _missionCompletedSubscription;
        private IDisposable _battleWinSubscription;

        /// <summary>정산 표시 데이터 조립을 뷰에서 분리한 순수 조립 계층.</summary>
        private readonly BattleSettlementAssembler _settlementAssembler = new BattleSettlementAssembler();

        /// <summary>임무 완수 시점에 확정된 기본 보상 스냅샷. 승리 종료 정산에 쓰기 위해 보관한다.</summary>
        private OnMissionCompletedEventDto? _confirmedReward;

        private void OnEnable()
        {
            // 승리 종료(정산 조립) 전에 확정 보상 스냅샷을 받아 두기 위해 임무 완수 신호도 함께 구독한다.
            // 전장마다 씬을 새로 불러오므로 HUD를 다시 켤 때는 이미 받은 보상을 지우지 않는다.
            _missionCompletedSubscription = GlobalEventBus.Subscribe<OnMissionCompletedEventDto>(OnMissionCompleted);
            _battleWinSubscription = GlobalEventBus.Subscribe<OnBattleWinEventDto>(OnBattleWin);
            battleWinPanel.SetActive(false);
        }

        private void OnDisable()
        {
            _battleWinSubscription?.Dispose();
            _battleWinSubscription = null;
            _missionCompletedSubscription?.Dispose();
            _missionCompletedSubscription = null;

            // 씬 언로드(재도전 재로드 등) 시 패널이 먼저 파괴될 수 있어 파괴 여부를 확인한다.
            if (battleWinPanel != null)
            {
                battleWinPanel.SetActive(false);
            }
        }

        /// <summary>정규 라운드를 모두 클리어해 임무가 완수될 때 호출된다. 확정된 기본 보상 스냅샷을 승리 정산에 쓰기 위해 보관한다.</summary>
        private void OnMissionCompleted(OnMissionCompletedEventDto dto)
        {
            _confirmedReward = dto;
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
            // 승리 종료 시점에 전투 정보·확정 기본 보상을 조립해 정산 화면에 반영한 뒤 표시한다.
            ApplySettlementResult(BuildSettlementResult());
            uiQueue.Enqueue(ShowUntilClearedAsync);
        }

        /// <summary>승리 종료 시점의 전투 정보와 확정 기본 보상 스냅샷을 정산 표시 데이터로 조립한다.</summary>
        private BattleSettlementResult BuildSettlementResult()
        {
            // 확정 기본 보상은 임무 완수 시점에 발행된 불변 스냅샷을 소비한다(승리 종료 시 전장 보상을 재조회하지 않는다).
            // 모든 승리 종료 경로는 임무 완수(정규 전 라운드 클리어) 이후에만 도달하므로, 스냅샷 부재는 배선 불변식 위반이다.
            // 결손을 0 보상으로 대체해 정상 데이터처럼 표시하지 않고 즉시 중단한다(조용한 실패 금지).
            if (_confirmedReward == null)
            {
                throw new InvalidOperationException(
                    "[BattleVictoryView] 승리 종료 시 확정 보상 스냅샷이 없다 — 임무 완수 신호 없이 승리 종료에 도달했다(배선 불변식 위반).");
            }

            RoundCoordinator roundCoordinator = RoundCoordinator.Instance;
            OnMissionCompletedEventDto confirmed = _confirmedReward.Value;

            // 엑스트라 배수·최종 보상은 SubFeature-29가 외부에서 계산해 finalReward 입력으로 공급한다(여기서 계산하지 않는다).
            // 현재는 미착수라 null을 넘겨 기본 보상만 표시한다(실제 값이 있을 때만 노출, 가짜값 금지).
            return _settlementAssembler.Assemble(
                roundCoordinator.RoundIndex,
                roundCoordinator.CurrentExtraOrdinal,
                confirmed.ConfirmedMana,
                confirmed.ConfirmedExperience,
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
