using System;
using System.Collections.Generic;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.Draggable;
using Common.Scripts.GlobalEventBus;
using Common.Data.Configs;
using Common.Scripts.BubbleMessage;
using Common.Scripts.Rxs;
using Common.Scripts.SceneSingleton;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Rounds;
using Tatica.Battle.Rounds.Domain.Contracts;
using Scenes.Battle.Feature.Ui;
using Scenes.Battle.Feature.Unit.Defenders;
using UnityEngine;

// ─────────────────────────────────────────────
// SummonCoordinator: 소환터미널의 경제 로직을 관리한다.
// 마나, 스캔(리롤), 스캔 잠금, 소환수 구매, 배치 상한 증가.
// UI 표시는 SummonTerminalView가 담당한다.
// ─────────────────────────────────────────────
namespace Scenes.Battle.Feature.Markets
{
    public class SummonCoordinator : SceneSingleton<SummonCoordinator>, IStateListener<RoundPhase>
    {
        [SerializeField] private GameObject market;
        [SerializeField] private DefenderSellZone sellZone;
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;
        [SerializeField] private List<UnitLoadoutAsset> appearUnits;
        public RxValue<int> Mana = new RxValue<int>(0);
        [SerializeField] private ManaIncomeConfig manaIncomeConfig;
        [SerializeField] private PlacementConfig placementConfig;
        [SerializeField] private StarProbabilityConfig starProbabilityConfig;

        public readonly RxValue<int> DefenderPlacementLimit = new RxValue<int>(0);
        public readonly RxValue<int> Level = new RxValue<int>(1);
        public readonly RxValue<int> LevelUpMana = new RxValue<int>(0);
        public readonly RxValue<int> RerollMana = new RxValue<int>(2);

        /// <summary>다음 라운드에 지급될 마나 수입 예상치(기본 마나 + 보유 마나 기반 이자). 실제 지급과 동일 계산 경로를 공유한다.</summary>
        public readonly RxValue<int> NextRoundIncomeEstimate = new RxValue<int>(0);

        /// <summary>스캔 잠금 상태. true이면 라운드 시작 시 자동 재스캔을 스킵한다.</summary>
        public readonly RxValue<bool> IsScanLocked = new RxValue<bool>(false);

        /// <summary>상점 이용 가능 상태. 정비 페이즈에서만 true.</summary>
        public readonly RxValue<bool> IsMarketAvailable = new RxValue<bool>(true);

        int _levelUpIndex;

        MarketUnitRoller _roller;
        public MarketUnitRoller Roller => _roller;
        public StarProbabilityConfig StarProbabilityConfig => starProbabilityConfig;

        private List<MarketDefenderSlot> _currentSlots = new List<MarketDefenderSlot>();

        /// <summary>현재 터미널에 떠 있는 슬롯들(QA 관측용 read-only). RerollSlots 에서 갱신된다.</summary>
        public IReadOnlyList<MarketDefenderSlot> CurrentSlots => _currentSlots;

        public Action<List<MarketDefenderSlot>> OnSlotRerolled;
        public Action<OnManaNotEnoughDto> OnManaNotEnough;

        protected override void OnAwakeSingleton()
        {
            base.OnAwakeSingleton();

            _roller = new MarketUnitRoller(appearUnits, starProbabilityConfig);

            // TOOD: RoundCoordinator 에 게임 시작 상태를 만들고 그곳에 콜백 등록
            if (manaIncomeConfig == null)
            {
                throw new NullReferenceException("[SummonCoordinator] ManaIncomeConfig가 할당되지 않았습니다. 예상치·실제 지급 계산이 모두 이 설정에 의존합니다.");
            }
            if (manaIncomeConfig.baseManaPerRound == null || manaIncomeConfig.baseManaPerRound.Length == 0)
            {
                throw new InvalidOperationException("[SummonCoordinator] ManaIncomeConfig.baseManaPerRound가 비어있습니다. 기본 마나 지급·예상치가 조용히 0이 됩니다 — 설정을 확인하세요.");
            }
            if (placementConfig == null)
                throw new NullReferenceException("[SummonCoordinator] PlacementConfig가 할당되지 않았습니다.");
            if (placementConfig.levelUpTable.Length == 0)
                throw new InvalidOperationException("[SummonCoordinator] PlacementConfig.levelUpTable이 비어있습니다.");

            // 구매한 뒤에 실패하면 마나만 줄어들므로 소환 목록의 스킬을 먼저 확인한다.
            summonedUnitRoster.ValidateSkills(appearUnits);

            DefenderPlacementLimit.Value = placementConfig.initialPlacementLimit;
            _levelUpIndex = 0;
            LevelUpMana.Value = placementConfig.levelUpTable[0].cost;
        }

        private void OnEnable()
        {
            RoundCoordinator.Instance.RegisterListener(this);
            GlobalEventBus.Subscribe<OnDefenderDragEventDto>(OnDefenderDrag);

            // 보유 마나 변화(소환·리롤·환원·지급)마다 이자분이 달라지므로 예상치를 재계산한다.
            Mana.OnChange += HandleManaChangedForEstimate;
            RecalculateNextRoundIncomeEstimate();
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
            GlobalEventBus.Unsubscribe<OnDefenderDragEventDto>(OnDefenderDrag);
            Mana.OnChange -= HandleManaChangedForEstimate;
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                OnRoundStart();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                IsMarketAvailable.Value = false;
            }
        }

        private void OnRoundStart()
        {
            IsMarketAvailable.Value = true;
            Mana.Value += GetRoundStartIncome();

            // 회차가 확정된 뒤이므로 예상치를 갱신한다.
            // 지급액이 0이면 Mana.OnChange가 울리지 않아 회차 전환이 반영되지 않으므로 여기서 명시적으로 재계산한다.
            RecalculateNextRoundIncomeEstimate();

            if (IsScanLocked.Value)
            {
                IsScanLocked.Value = false;
            }
            else
            {
                RerollSlots();
            }
        }

        private bool BuySomething(int mana, string notEnoughManaMessage = null)
        {
            if (mana > Mana.Value)
            {
                // TODO: UI에 표시
                OnManaNotEnough?.Invoke(new OnManaNotEnoughDto());
                if (notEnoughManaMessage != null)
                {
                    BubbleMessageSpawner.Instance.SpawnAtScreen(
                        "마나가 부족합니다.",
                        Vector2.zero,
                        new BubbleMessageParams(
                            fontSize: 20    
                        )
                    );
                }
                return false;
            }
            else
            {
                Mana.Value -= mana;
                return true;
            }
        }

        private void RerollSlots()
        {
            List<MarketDefenderSlot> slots = _roller.PickUnits(4, Level.Value);

            _currentSlots = slots;
            OnSlotRerolled?.Invoke(slots);
        }

        /// <summary>스캔 잠금 상태를 토글한다.</summary>
        public void ToggleScanLock()
        {
            if (!IsMarketAvailable.Value) return;
            IsScanLocked.Value = !IsScanLocked.Value;
        }

        public void Reroll()
        {
            if (!IsMarketAvailable.Value) return;
            if (BuySomething(RerollMana.Value, "마나가 부족합니다."))
            {
                RerollSlots();
            }
        }

        /// <summary>
        /// 마켓 슬롯의 소환수를 구매하여 대기석에 배치한다.
        /// </summary>
        public bool BuyDefender(MarketDefenderSlot slot)
        {
            if (!IsMarketAvailable.Value) return false;
            if (BuySomething(slot.Loadout.GetCostByStar(slot.Star), "마나가 부족합니다."))
            {
                summonedUnitRoster.GenerateDefender(slot.Loadout, slot.Star);
                slot.MarkAsSold();
                return true;
            }
            else
            {
                return false;
            }
        }

        public bool IsDefenderLimitExceeded()
        {
            return summonedUnitRoster.GetPlacementCount(Placement.BattleArea) >= DefenderPlacementLimit.Value;
        }

        public bool IsMaxLevel()
        {
            return _levelUpIndex >= placementConfig.levelUpTable.Length;
        }

        public bool LevelUp()
        {
            if (!IsMarketAvailable.Value) return false;
            if (IsMaxLevel()) return false;

            var entry = placementConfig.levelUpTable[_levelUpIndex];

            if (BuySomething(entry.cost, "마나가 부족합니다."))
            {
                DefenderPlacementLimit.Value = entry.placementLimit;
                _levelUpIndex++;
                LevelUpMana.Value = IsMaxLevel() ? 0 : placementConfig.levelUpTable[_levelUpIndex].cost;
                Level.Value += 1;

                return true;
            }

            return false;
        }

        private void OnDefenderDrag(OnDefenderDragEventDto dto)
        {
            if (dto.state == DragState.DragStart)
            {
                market.SetActive(false);
                sellZone.gameObject.SetActive(true);
            }
            else if(dto.state == DragState.DragEnd)
            {
                market.SetActive(true);
                sellZone.TrySell(dto.defender);
                sellZone.gameObject.SetActive(false);
            }
        }

        /// <summary>소환수를 환원하여 성급·강화 단계에 따른 마나를 반환한다.</summary>
        public void Sell(Defender defender)
        {
            summonedUnitRoster.RemoveDefender(defender);
            Mana.Value += defender.Loadout.GetRefundMana(defender.StatSheet.Star, defender.StatSheet.Reinforcement);
        }

        /// <summary>정비 진입 시 현재 회차 기준으로 실제 지급할 마나 수입을 산출한다.</summary>
        private int GetRoundStartIncome()
        {
            return ComputeRoundStartIncome(RoundCoordinator.Instance.RoundNumber);
        }

        /// <summary>주어진 회차의 마나 수입을 계산한다 — 실제 지급·예상치가 공유하는 단일 계산 진입점.</summary>
        private int ComputeRoundStartIncome(int roundNumber)
        {
            // 실제 지급과 예상치는 이 래퍼 하나로 ManaIncomeConfig 순수 계산을 공유해 산식 불일치를 원천 차단한다.
            // 연승/연패 보너스는 현재 미반영이므로 0을 전달한다(인자가 0이면 보너스 가산 분기가 성립하지 않음).
            return manaIncomeConfig.GetRoundStartIncome(roundNumber, Mana.Value, 0, 0);
        }

        /// <summary>보유 마나가 바뀔 때 호출된다 — 이자분 변화를 다음 라운드 수입 예상치에 반영한다.</summary>
        private void HandleManaChangedForEstimate(int currentMana)
        {
            RecalculateNextRoundIncomeEstimate();
        }

        /// <summary>다음 라운드 수입 예상치를 현재 입력(다음 회차·보유 마나)으로 재계산한다.</summary>
        private void RecalculateNextRoundIncomeEstimate()
        {
            // 현재 라운드 수입은 정비 진입 시 이미 지급되었으므로, 앞으로 지급될 가장 가까운 수입은 다음 회차(RoundNumber + 1)의 것이다.
            //
            // [불변식 — 재도전 경로] "승리 진행" 기준으로 +1을 사용한다. 패배 후 재도전은 회차가 증가하지 않아
            // 다음 실제 지급이 현재 회차 기준이 되지만, 이 예상치는 재도전을 반영하지 않는다(항상 +1).
            // 이 근사가 안전한 근거: 재도전-대기 구간은 소환 터미널이 닫혀 예상치가 관측되지 않고,
            // 터미널이 열리는 정비 페이즈에선 +1이 항상 정확하다 — 즉 "관측 가능한 모든 상태에서 정확".
            // ⚠ 이월 의무: 향후 재도전-대기 상태에서 터미널이 보이도록 바뀌면, 예상치를 재도전-인지로 만들거나
            //    그 상태에서 숨겨야 한다(안 그러면 관측 불가하던 오차가 관측 가능한 오차가 된다).
            int nextRoundNumber = RoundCoordinator.Instance.RoundNumber + 1;
            NextRoundIncomeEstimate.Value = ComputeRoundStartIncome(nextRoundNumber);
        }
    }
}
