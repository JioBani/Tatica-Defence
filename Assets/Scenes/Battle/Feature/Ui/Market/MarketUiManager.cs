using DG.Tweening;
using Scenes.Battle.Feature.Markets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────
// MarketUiManager: 소환터미널 UI를 관리한다.
// 마나 표시, 배치 상한 증가 버튼, 재스캔 버튼, 스캔 잠금 버튼, 터미널 열기/닫기.
// 비즈니스 로직은 MarketManager가 담당한다.
// ─────────────────────────────────────────────
namespace Scenes.Battle.Feature.Ui.Markets
{
    public class MarketUiManager : MonoBehaviour
    {
        [SerializeField] private MarketManager marketManager;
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
            marketManager.Mana.OnChange += OnManaChange;
            marketManager.NextRoundIncomeEstimate.OnChange += OnIncomeEstimateChange;
            marketManager.Level.OnChange += OnLevelChange;
            marketManager.IsScanLocked.OnChange += OnScanLockChange;
            marketManager.IsMarketAvailable.OnChange += OnMarketAvailableChange;
            OnLevelChange(marketManager.Level.Value);
            // RxValue는 구독 시 초기값을 통지하지 않으므로 현재 예상치를 1회 렌더한다.
            OnIncomeEstimateChange(marketManager.NextRoundIncomeEstimate.Value);
        }

        private void OnDisable()
        {
            marketManager.Mana.OnChange -= OnManaChange;
            marketManager.NextRoundIncomeEstimate.OnChange -= OnIncomeEstimateChange;
            marketManager.Level.OnChange -= OnLevelChange;
            marketManager.IsScanLocked.OnChange -= OnScanLockChange;
            marketManager.IsMarketAvailable.OnChange -= OnMarketAvailableChange;
        }

        public void OnClickLevelUp()
        {
            marketManager.LevelUp();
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
            if (marketManager.IsMaxLevel())
            {
                levelUpCostText.text = "MAX";
                levelUpButton.SetActive(false);
            }
            else
            {
                levelUpCostText.text = $"배치 증가\n({marketManager.LevelUpMana.Value})";
                levelUpButton.SetActive(true);
            }
        }

        public void OnClickReroll()
        {
            marketManager.Reroll();
        }

        /// <summary>스캔 잠금 버튼 클릭 핸들러.</summary>
        public void OnClickScanLock()
        {
            marketManager.ToggleScanLock();
        }

        private void OnScanLockChange(bool isLocked)
        {
            scanLockText.text = isLocked ? "잠금 해제" : "스캔 잠금";
        }

        public void OnClickToggle()
        {
            if (!marketManager.IsMarketAvailable.Value) return;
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
