using DG.Tweening;
using Tatica.Battle.Economy.Application.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using TMPro;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;
using UnityEngine.UI;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>
    /// 소환 터미널의 마나, 버튼과 열기/닫기를 표시하고 버튼 입력을 터미널에 전달한다.
    /// 소환수를 끄는 동안에는 터미널을 숨기고, 환원할 수 있는 정비 중이면 그 자리에 환원 영역을 보여준다.
    /// </summary>
    public class SummonTerminalView : MonoBehaviour, IDependencyReceiver<ISummonTerminal>, IDependencyReceiver<IEconomy>,
        IDependencyReceiver<BubbleMessageSpawner>, IDependencyReceiver<EventBus>
    {
        /// <summary>드래그하는 동안 숨기는 터미널 전체.</summary>
        [SerializeField] private GameObject terminalRoot;
        [SerializeField] private RefundDropZone refundDropZone;
        [SerializeField] private TextMeshProUGUI manaText;

        /// <summary>다음 라운드 마나 수입 예상치 표시 텍스트. 현재 마나 표시와 동일 가시성으로 갱신된다.</summary>
        [SerializeField] private TextMeshProUGUI incomeEstimateText;
        [SerializeField] private TextMeshProUGUI levelUpCostText;
        [SerializeField] private GameObject levelUpButton;
        [SerializeField] private TextMeshProUGUI scanLockText;
        [SerializeField] private RectTransform marketPanel;
        [SerializeField] private float slideDuration = 0.3f;
        [SerializeField] private TextMeshProUGUI toggleText;

        /// <summary>터미널 열기/닫기 버튼. 터미널을 쓸 수 없으면 누를 수 없다.</summary>
        [SerializeField] private Button toggleButton;

        private IEconomy _economy;
        private ISummonTerminal _terminal;
        private BubbleMessageSpawner _messages;
        private EventBus _events;
        private float _shownX;
        private float _hiddenX;
        private Tweener _tween;

        /// <summary>터미널 패널이 열려 있는지(QA 관측·열기/닫기 판정용 read-only).</summary>
        public bool IsOpen { get; private set; }

        public void SetDependency(ISummonTerminal terminal)
        {
            _terminal = terminal;
        }

        public void SetDependency(IEconomy economy)
        {
            _economy = economy;
        }

        public void SetDependency(BubbleMessageSpawner messages)
        {
            _messages = messages;
        }

        public void SetDependency(EventBus events)
        {
            _events = events;
        }

        private void Awake()
        {
            _shownX = marketPanel.anchoredPosition.x;
            _hiddenX = _shownX + marketPanel.rect.width;

            // 씬에는 열린 위치로 놓여 있다. 첫 정비가 열 때까지 연출 없이 닫아 둔다.
            marketPanel.anchoredPosition = new Vector2(_hiddenX, marketPanel.anchoredPosition.y);
            toggleButton.interactable = false;
            ShowOpen(false);
        }

        private void OnEnable()
        {
            _economy.ManaChanged += HandleManaChanged;
            _economy.NextRoundIncomeChanged += HandleNextRoundIncomeChanged;
            _terminal.DeploymentLimitChanged += HandleDeploymentLimitChanged;
            _terminal.ScanLockChanged += HandleScanLockChanged;
            _terminal.AvailabilityChanged += HandleAvailabilityChanged;
            _events.Subscribe<SummonedUnitDragged>(HandleSummonedUnitDragged);

            // 구독할 때 현재 값을 알려주지 않으므로 한 번 직접 표시한다.
            HandleDeploymentLimitChanged();
            HandleNextRoundIncomeChanged(_economy.NextRoundIncome);
        }

        private void OnDisable()
        {
            _economy.ManaChanged -= HandleManaChanged;
            _economy.NextRoundIncomeChanged -= HandleNextRoundIncomeChanged;
            _terminal.DeploymentLimitChanged -= HandleDeploymentLimitChanged;
            _terminal.ScanLockChanged -= HandleScanLockChanged;
            _terminal.AvailabilityChanged -= HandleAvailabilityChanged;
            _events.Unsubscribe<SummonedUnitDragged>(HandleSummonedUnitDragged);
        }

        /// <summary>배치 상한 증가 버튼이 호출한다.</summary>
        public void OnClickIncreaseDeploymentLimit()
        {
            if (!_terminal.TryIncreaseDeploymentLimit(out SummonFailure failure))
            {
                SummonFailureMessage.Show(failure, _messages);
            }
        }

        /// <summary>재스캔 버튼이 호출한다.</summary>
        public void OnClickScan()
        {
            if (!_terminal.TryScan(out SummonFailure failure))
            {
                SummonFailureMessage.Show(failure, _messages);
            }
        }

        /// <summary>스캔 잠금 버튼이 호출한다.</summary>
        public void OnClickScanLock()
        {
            if (!_terminal.TryToggleScanLock(out SummonFailure failure))
            {
                SummonFailureMessage.Show(failure, _messages);
            }
        }

        /// <summary>열기/닫기 버튼이 호출한다.</summary>
        public void OnClickToggle()
        {
            if (_terminal.IsAvailable)
            {
                SlidePanel(!IsOpen);
            }
        }

        private void HandleManaChanged(int mana)
        {
            manaText.text = $"{mana} MANA";
        }

        private void HandleNextRoundIncomeChanged(int income)
        {
            incomeEstimateText.text = $"다음 수입 +{income}";
        }

        private void HandleDeploymentLimitChanged()
        {
            bool isMax = _terminal.IsMaxDeploymentLimit;
            levelUpCostText.text = isMax ? "MAX" : $"배치 증가\n({_terminal.DeploymentLimitCost})";
            levelUpButton.SetActive(!isMax);
        }

        private void HandleScanLockChanged(bool isLocked)
        {
            scanLockText.text = isLocked ? "잠금 해제" : "스캔 잠금";
        }

        private void HandleAvailabilityChanged(bool isAvailable)
        {
            SlidePanel(isAvailable);
            toggleButton.interactable = isAvailable;
        }

        private void HandleSummonedUnitDragged(SummonedUnitDragged dto)
        {
            if (dto.State == DragState.DragStart)
            {
                terminalRoot.SetActive(false);
                refundDropZone.gameObject.SetActive(_terminal.IsAvailable);
            }
            else if (dto.State == DragState.DragEnd)
            {
                terminalRoot.SetActive(true);

                // 끄는 동안 정비가 끝났으면 터미널이 거절하고 이유를 보여준다.
                if (refundDropZone.gameObject.activeSelf)
                {
                    refundDropZone.TryRefund(dto.SummonedUnit);
                    refundDropZone.gameObject.SetActive(false);
                }
            }
            else if (dto.State == DragState.DragCancel)
            {
                // 끌던 소환수가 합성 재료로 사라지면 놓는 입력이 오지 않으므로 숨긴 터미널을 여기서 되돌린다.
                terminalRoot.SetActive(true);
                refundDropZone.gameObject.SetActive(false);
            }
        }

        /// <summary>패널 열기/닫기 슬라이드 애니메이션을 실행한다.</summary>
        private void SlidePanel(bool isOpen)
        {
            _tween?.Kill();
            _tween = DOTween.To(() => marketPanel.anchoredPosition, position => marketPanel.anchoredPosition = position,
                    new Vector2(isOpen ? _shownX : _hiddenX, 0f), slideDuration)
                .SetOptions(AxisConstraint.X)
                .SetTarget(marketPanel)
                .SetEase(Ease.InOutSine);
            ShowOpen(isOpen);
        }

        private void ShowOpen(bool isOpen)
        {
            IsOpen = isOpen;
            toggleText.text = isOpen ? "터미널\n닫기" : "터미널\n열기";
        }
    }
}
