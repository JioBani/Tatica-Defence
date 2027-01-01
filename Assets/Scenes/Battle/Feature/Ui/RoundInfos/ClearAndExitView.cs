using Common.Scripts.Rxs;
using DG.Tweening;
using Scenes.Battle.Feature.Rounds;
using UnityEngine;

namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    /// <summary>
    /// 엑스트라 라운드 진행 중에만 노출되는 '클리어 확정 후 퇴장' 버튼과 그 확인 다이얼로그를 소유하는 얇은 UI 매니저.
    /// 판정·전이 로직은 갖지 않고, 엑스트라 진행 관측값에 따라 버튼을 노출하고 확인 시 라운드 진행 관리자의 인텐트를 호출하기만 한다.
    /// </summary>
    public class ClearAndExitView : MonoBehaviour
    {
        /// <summary>엑스트라 구간에서만 노출되는 '클리어 확정 후 퇴장' 버튼 루트.</summary>
        [SerializeField] private GameObject exitButtonRoot;

        /// <summary>'전장을 클리어하고 퇴장하시겠습니까?' 확인 다이얼로그 패널.</summary>
        [SerializeField] private GameObject confirmDialogPanel;

        private const float ShowAnimationDuration = 0.5f;

        /// <summary>구독 시점에 확보한 라운드 진행 관리자. 표시·확인·구독 해제에 동일 인스턴스를 사용한다.</summary>
        private RoundCoordinator _roundCoordinator;

        private void OnEnable()
        {
            // 다이얼로그는 항상 닫힌 상태로 시작한다.
            confirmDialogPanel.SetActive(false);

            // 구독할 관리자를 한 번 확보해 보관한다(해제 시 새로 찾지 않고 동일 발행자에서 해제하기 위함).
            _roundCoordinator = RoundCoordinator.Instance;
            if (_roundCoordinator != null)
            {
                // 현재 엑스트라 진행 여부로 버튼 노출을 초기화한 뒤 변경을 구독한다(남은 패배 횟수 UI와 동일한 초기화+구독 순서).
                UpdateExitButtonVisibility();
                _roundCoordinator.IsExtraRoundActive.OnChange += OnExtraRoundActiveChange;
            }
            else
            {
                Debug.LogError("[ClearAndExitView] RoundCoordinator를 찾을 수 없어 엑스트라 퇴장 버튼 노출을 초기화할 수 없다.");
            }
        }

        private void OnDisable()
        {
            // 구독했던 동일 인스턴스에서만 해제한다(종료 순서에 따라 새 조회로 null을 역참조하지 않도록).
            if (_roundCoordinator != null)
            {
                _roundCoordinator.IsExtraRoundActive.OnChange -= OnExtraRoundActiveChange;
            }
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 패널이 먼저 파괴될 수 있어 파괴 여부를 확인한다.
            if (confirmDialogPanel != null)
            {
                confirmDialogPanel.transform.DOKill();
            }
        }

        /// <summary>엑스트라 진행 여부가 바뀔 때 호출된다.</summary>
        private void OnExtraRoundActiveChange(bool _)
        {
            UpdateExitButtonVisibility();
        }

        /// <summary>엑스트라 구간이면 퇴장 버튼을 노출하고, 아니면 숨긴다.</summary>
        private void UpdateExitButtonVisibility()
        {
            exitButtonRoot.SetActive(_roundCoordinator.IsExtraRoundActive.Value);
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
            _roundCoordinator.ConfirmExtraClearAndExit();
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
            confirmDialogPanel.transform.DOScale(Vector3.one, ShowAnimationDuration).SetEase(Ease.OutBack);
        }
    }
}
