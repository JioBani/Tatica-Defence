using DG.Tweening;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Settlement.Presentation
{
    /// <summary>
    /// 엑스트라 라운드 진행 중에만 노출되는 '클리어 확정 후 퇴장' 버튼과 그 확인 다이얼로그를 소유하는 얇은 UI 매니저.
    /// 판정·전이 로직은 갖지 않고, 엑스트라 진행 관측값에 따라 버튼을 노출하고 확인 시 라운드 진행 관리자의 인텐트를 호출하기만 한다.
    /// </summary>
    public class ClearAndExitView : MonoBehaviour, IDependencyReceiver<IRoundFlow>
    {
        /// <summary>엑스트라 구간에서만 노출되는 '클리어 확정 후 퇴장' 버튼 루트.</summary>
        [SerializeField] private GameObject exitButtonRoot;

        /// <summary>'전장을 클리어하고 퇴장하시겠습니까?' 확인 다이얼로그 패널.</summary>
        [SerializeField] private GameObject confirmDialogPanel;

        private const float ShowAnimationDuration = 0.5f;

        private IRoundFlow _round;

        public void SetDependency(IRoundFlow round)
        {
            _round = round;
        }

        private void OnEnable()
        {
            // 다이얼로그는 항상 닫힌 상태로 시작한다.
            confirmDialogPanel.SetActive(false);

            UpdateExitButtonVisibility();
            _round.IsExtraActive.OnChange += OnExtraRoundActiveChange;
        }

        private void OnDisable()
        {
            _round.IsExtraActive.OnChange -= OnExtraRoundActiveChange;
        }

        /// <summary>엑스트라 진행 여부가 바뀔 때 호출된다.</summary>
        private void OnExtraRoundActiveChange(bool _)
        {
            UpdateExitButtonVisibility();
        }

        /// <summary>엑스트라 구간이면 퇴장 버튼을 노출하고, 아니면 숨긴다.</summary>
        private void UpdateExitButtonVisibility()
        {
            exitButtonRoot.SetActive(_round.IsExtraActive.Value);
        }

        /// <summary>'클리어 확정 후 퇴장' 버튼 클릭 시 호출된다(인스펙터 onClick 연결).</summary>
        public void OnClickClearAndExit()
        {
            ShowConfirmDialog();
        }

        /// <summary>확인 다이얼로그의 '확인' 클릭 시 호출된다(인스펙터 onClick 연결).</summary>
        public void OnClickConfirmExit()
        {
            // 다이얼로그를 닫고, 승리(클리어 확정) 종료 전이는 라운드 진행 관리자의 게이팅된 인텐트에 위임한다.
            // (종료 진입 시 관리자가 엑스트라 관측을 내려 버튼을 닫으므로 연타로 인한 승리 중복은 인텐트 게이트와 함께 차단된다.)
            confirmDialogPanel.SetActive(false);
            if (!_round.TryExitWithVictory())
            {
                Debug.LogError(
                    $"[ClearAndExitView] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(페이즈={_round.CurrentPhase}, 엑스트라 서수={_round.ExtraOrdinal}, 회차={_round.RoundNumber}). 승리 종료로 전이하지 않는다.",
                    this);
            }
        }

        /// <summary>확인 다이얼로그의 '취소' 클릭 시 호출된다(인스펙터 onClick 연결).</summary>
        public void OnClickCancelExit()
        {
            confirmDialogPanel.SetActive(false);
        }

        /// <summary>확인 다이얼로그를 등장 애니메이션과 함께 노출한다.</summary>
        private void ShowConfirmDialog()
        {
            confirmDialogPanel.transform.DOComplete();
            confirmDialogPanel.transform.localScale = Vector3.one * 0.5f;
            confirmDialogPanel.SetActive(true);
            // 씬 언로드 시 패널이 이 객체보다 먼저 파괴될 수 있어 트윈 수명을 패널에 묶는다.
            confirmDialogPanel.transform.DOScale(Vector3.one, ShowAnimationDuration)
                .SetEase(Ease.OutBack)
                .SetLink(confirmDialogPanel);
        }
    }
}
