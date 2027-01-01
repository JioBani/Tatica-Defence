using Common.Data.Battlefields;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Rounds;
using Tatica.Battle.Rounds.Domain.Contracts;
using TMPro;
using UnityEngine;

// ─────────────────────────────────────────────
// RoundCounterView: 전장 라운드 카운터(현재/전체)를 전장 진행 중 상시 표시한다.
// 적 진영 뷰 전환과 무관하게 페이즈 생명주기로 노출·갱신하며, 엑스트라 구간·전장 종료 시 숨긴다.
// ─────────────────────────────────────────────
namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    public class RoundCounterView : MonoBehaviour, IStateListener<RoundPhase>
    {
        /// <summary>카운터 전체(라운드 라벨 + 분수)를 담는 루트. 가시성 토글 대상.</summary>
        [SerializeField] private GameObject counterRoot;

        /// <summary>현재/전체 분수를 표시하는 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI counterText;

        private readonly RoundCounterFormatter _formatter = new RoundCounterFormatter();

        private void Awake()
        {
            // 유효한 값이 조립되기 전(첫 페이즈 통지 전)에는 플레이스홀더가 노출되지 않도록 숨긴 채 시작한다.
            counterRoot.SetActive(false);

            // IStateListener 등록
            RoundCoordinator.Instance.RegisterListener(this);
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            RefreshCounter(phaseType);
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            // Exit 단계에서는 특별한 동작 없음
        }

        /// <summary>페이즈 진입 시 호출된다 — 전장 진행/종료·엑스트라 여부에 따라 카운터 노출과 텍스트를 갱신한다.</summary>
        private void RefreshCounter(RoundPhase phaseType)
        {
            // 전장 최종 승/패 종료, 또는 엑스트라 구간에서는 정규 카운터를 숨긴다.
            bool isBattleOver = phaseType == RoundPhase.BattleWin || phaseType == RoundPhase.BattleLose;
            bool isExtraRound = RoundCoordinator.Instance.IsExtraRoundActive.Value;

            if (isBattleOver || isExtraRound)
            {
                counterRoot.SetActive(false);
            }
            else
            {
                BattlefieldAsset battlefield = RoundCoordinator.Instance.Battlefield;

                if (battlefield == null || battlefield.Rounds == null || battlefield.Rounds.Count == 0)
                {
                    // 전장 정의/정규 라운드 목록 결손은 심각한 셋업 오류 — 조용히 넘기지 않고 드러낸다.
                    Debug.LogError("[RoundCounterView] 전장 정의 또는 정규 라운드 목록이 비어 있어 라운드 카운터를 표시할 수 없습니다.");
                    counterRoot.SetActive(false);
                }
                else
                {
                    counterRoot.SetActive(true);
                    counterText.text = _formatter.Build(RoundCoordinator.Instance.RoundNumber, battlefield.Rounds.Count);
                }
            }
        }
    }
}
