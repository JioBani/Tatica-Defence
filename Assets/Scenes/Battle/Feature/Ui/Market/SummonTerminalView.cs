using DG.Tweening;
using Scenes.Battle.Feature.Markets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────
// SummonTerminalView: 소환터미널 UI를 관리한다.
// 마나 표시, 배치 상한 증가 버튼, 재스캔 버튼, 스캔 잠금 버튼, 터미널 열기/닫기.
// 비즈니스 로직은 SummonCoordinator가 담당한다.
// ─────────────────────────────────────────────
namespace Scenes.Battle.Feature.Ui.Markets
{
    public class SummonTerminalView : MonoBehaviour
    {
        [SerializeField] private SummonCoordinator summonCoordinator;
        [SerializeField] private TextMeshProUGUI manaText;

        /// <summary>다음 라운드 마나 수입 예상치 표시 텍스트. 현재 마나 표시와 동일 가시성으로 갱신된다.</summary>
        [SerializeField] private TextMeshProUGUI incomeEstimateText;
        [SerializeField] private TextMeshProUGUI levelUpCostText;
        [SerializeField] private GameObject levelUpButton;
        [SerializeField] private TextMeshProUGUI scanLockText;
        [SerializeField] private RectTransform marketPanel;
        [SerializeField] private float slideDuration = 0.3f;
        [SerializeField] private TextMeshProUGUI toggleText;

        /// <summary>터미널 열기/닫기 버튼. 상점 비활성 시 interactable을 끈다.</summary>
        [SerializeField] private Button toggleButton;

        private bool _isOpen = true;

        /// <summary>터미널 패널이 열려 있는지(QA 관측·열기/닫기 판정용 read-only).</summary>
        public bool IsOpen => _isOpen;

        private float _shownX;
        private float _hiddenX;
        private Tweener _tween;

        private void Awake()
        {
            _shownX = marketPanel.anchoredPosition.x;
            _hiddenX = _shownX + marketPanel.rect.width;
        }

        private void OnEnable()
        {
            summonCoordinator.Mana.OnChange += OnManaChange;
            summonCoordinator.NextRoundIncomeEstimate.OnChange += OnIncomeEstimateChange;
            summonCoordinator.Level.OnChange += OnLevelChange;
            summonCoordinator.IsScanLocked.OnChange += OnScanLockChange;
            summonCoordinator.IsMarketAvailable.OnChange += OnMarketAvailableChange;
            OnLevelChange(summonCoordinator.Level.Value);
            // RxValue는 구독 시 초기값을 통지하지 않으므로 현재 예상치를 1회 렌더한다.
            OnIncomeEstimateChange(summonCoordinator.NextRoundIncomeEstimate.Value);
        }

        private void OnDisable()
        {
            summonCoordinator.Mana.OnChange -= OnManaChange;
            summonCoordinator.NextRoundIncomeEstimate.OnChange -= OnIncomeEstimateChange;
            summonCoordinator.Level.OnChange -= OnLevelChange;
            summonCoordinator.IsScanLocked.OnChange -= OnScanLockChange;
            summonCoordinator.IsMarketAvailable.OnChange -= OnMarketAvailableChange;
        }

        public void OnClickLevelUp()
        {
            summonCoordinator.LevelUp();
        }

        private void OnManaChange(int mana)
        {
            manaText.text = $"{mana} MANA";
        }

        /// <summary>다음 라운드 수입 예상치가 바뀔 때 호출된다.</summary>
        private void OnIncomeEstimateChange(int estimate)
        {
            incomeEstimateText.text = $"다음 수입 +{estimate}";
        }

        private void OnLevelChange(int level)
        {
            if (summonCoordinator.IsMaxLevel())
            {
                levelUpCostText.text = "MAX";
                levelUpButton.SetActive(false);
            }
            else
            {
                levelUpCostText.text = $"배치 증가\n({summonCoordinator.LevelUpMana.Value})";
                levelUpButton.SetActive(true);
            }
        }

        public void OnClickReroll()
        {
            summonCoordinator.Reroll();
        }

        /// <summary>스캔 잠금 버튼 클릭 핸들러.</summary>
        public void OnClickScanLock()
        {
            summonCoordinator.ToggleScanLock();
        }

        private void OnScanLockChange(bool isLocked)
        {
            scanLockText.text = isLocked ? "잠금 해제" : "스캔 잠금";
        }

        public void OnClickToggle()
        {
            if (!summonCoordinator.IsMarketAvailable.Value) return;
            SlidePanel(!_isOpen);
        }

        private void OnMarketAvailableChange(bool isAvailable)
        {
            SlidePanel(isAvailable);
            toggleButton.interactable = isAvailable;
        }

        /// <summary>패널 열기/닫기 슬라이드 애니메이션을 실행한다.</summary>
        private void SlidePanel(bool open)
        {
            _isOpen = open;
            float targetX = _isOpen ? _shownX : _hiddenX;

            _tween?.Kill();
            _tween = marketPanel.DOAnchorPosX(targetX, slideDuration)
                .SetEase(Ease.InOutSine);

            toggleText.text = _isOpen ? "터미널\n닫기" : "터미널\n열기";
        }
    }
}
