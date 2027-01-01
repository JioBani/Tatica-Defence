using System.Collections.Generic;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Tatica.Battle.Deployment.Domain.Contracts;
using UnityEngine;
using UnityEngine.UIElements;

namespace Scenes.Battle.Feature.Ui.SynergyInfo
{
    /// <summary>
    /// 시너지 상세 패널의 보유 소환수 목록 섹션 뷰.
    /// SynergyCoordinator 가 노출하는 시너지 → 보유 소환수 역참조 통로에서 목록을 조회하여 항목을 생성하고,
    /// 각 소환수의 전장(Battlefield) 배치 여부를 시각 상태로 적용한다.
    /// 표시 상태 동안 SummonedUnitRoster가 발행하는 배치/제거 변경 알림(GlobalEventBus)을 구독하여
    /// 영향받는 항목 1개의 시각만 재판정한다.
    /// 시너지 종류(소환술사 효과 / 소환수 특성) 무관 일반 책임 — 역참조에 보유 정보가 누적되지 않은 시너지는
    /// 자연스럽게 빈 목록으로 표시된다 (분기 / 배제 로직 없음).
    /// </summary>
    public class SynergyDetailMemberList
    {
        private const string UnitClass = "unit";
        private const string UnitPlacedClass = "unit--placed";
        private const string UnitBenchClass = "unit--bench";
        private const string UnitPortraitClass = "unit__portrait";

        private readonly VisualElement _sectionRoot;
        private readonly VisualElement _listContainer;
        private readonly SummonedUnitRoster _summonedUnitRoster;
        private readonly Dictionary<UnitLoadoutAsset, VisualElement> _itemsByUnit = new();

        private SynergyActivation _activation;
        private bool _loggedListContainerMissing;
        private bool _loggedSynergyCoordinatorMissing;
        private bool _loggedSummonedUnitRosterMissing;

        public SynergyDetailMemberList(VisualElement sectionRoot, SummonedUnitRoster summonedUnitRoster = null)
        {
            _sectionRoot = sectionRoot;
            _listContainer = sectionRoot?.Q<VisualElement>("member-list");
            _summonedUnitRoster = summonedUnitRoster;
        }

        /// <summary>표시 대상 설정 + 항목 생성 + 배치 상태 시각 적용 + 알림 구독 개시.</summary>
        public void Bind(SynergyActivation activation)
        {
            if (activation == null)
            {
                return;
            }

            _activation = activation;
            CreateItems();
            RefreshAllPlacementStates();
            SubscribeSummonedUnitEvents();
        }

        /// <summary>표시 상태 유지 교체 — 이전 구독 해제 + 항목 재생성·구독.</summary>
        public void Rebind(SynergyActivation activation)
        {
            Unbind();
            Bind(activation);
        }

        /// <summary>알림 구독 해제 + 항목 정리.</summary>
        public void Unbind()
        {
            UnsubscribeSummonedUnitEvents();
            ClearItems();
            _activation = null;
        }

        // ── 항목 생성 ──

        private void CreateItems()
        {
            if (_listContainer == null)
            {
                if (!_loggedListContainerMissing)
                {
                    Debug.LogError("[SynergyDetailMemberList] UXML 의 'member-list' 컨테이너를 찾을 수 없습니다. SynergyDetailPanel.uxml 의 member-section 자식 구조를 확인하세요.");
                    _loggedListContainerMissing = true;
                }
                return;
            }

            SynergyCoordinator synergyCoordinator = SynergyCoordinator.Instance;
            if (synergyCoordinator == null)
            {
                if (!_loggedSynergyCoordinatorMissing)
                {
                    Debug.LogError("[SynergyDetailMemberList] SynergyCoordinator 인스턴스를 찾을 수 없습니다. 씬에 SynergyCoordinator 가 배치되어 있는지 확인하세요.");
                    _loggedSynergyCoordinatorMissing = true;
                }
                return;
            }

            // 키 부재 시 자연스럽게 빈 목록 — 시너지 종류 분기 없음.
            // 이 분기는 *정상 흐름* (소환수 특성 시너지의 자연 상태) 이므로 로그 없음.
            if (!synergyCoordinator.SynergyMembers.TryGetValue(_activation.Definition, out IReadOnlyList<UnitLoadoutAsset> units))
            {
                return;
            }

            foreach (UnitLoadoutAsset unit in units)
            {
                if (unit == null)
                {
                    continue;
                }

                VisualElement item = CreateItem(unit);
                _listContainer.Add(item);
                _itemsByUnit[unit] = item;
            }
        }

        private VisualElement CreateItem(UnitLoadoutAsset unit)
        {
            // 시안 구조: unit 박스(32x32) 안에 portrait 색면(18x18). 이름 라벨은 표시하지 않는다.
            var item = new VisualElement();
            item.AddToClassList(UnitClass);

            var portrait = new VisualElement();
            portrait.AddToClassList(UnitPortraitClass);
            if (unit.Unit != null && unit.Unit.Icon != null)
            {
                portrait.style.backgroundImage = new StyleBackground(unit.Unit.Icon);
            }
            item.Add(portrait);

            return item;
        }

        // ── 배치 상태 시각 ──

        private void RefreshAllPlacementStates()
        {
            foreach (KeyValuePair<UnitLoadoutAsset, VisualElement> kv in _itemsByUnit)
            {
                RefreshItemPlacement(kv.Key, kv.Value);
            }
        }

        private void RefreshItemPlacement(UnitLoadoutAsset unit, VisualElement item)
        {
            // placed / bench 클래스는 상호 배타적으로 유지한다 — 변경 시 양쪽 다 정리한 뒤 하나만 부여.
            item.RemoveFromClassList(UnitPlacedClass);
            item.RemoveFromClassList(UnitBenchClass);

            if (IsUnitPlacedInBattlefield(unit))
            {
                item.AddToClassList(UnitPlacedClass);
            }
            else
            {
                item.AddToClassList(UnitBenchClass);
            }
        }

        /// <summary>
        /// 동일 UnitLoadoutAsset 의 소환수가 하나라도 Battlefield 에 배치되어 있으면 활성으로 판정.
        /// 다운 여부(ActionStateController.CurrentState == Downed)는 본 판정에 영향을 주지 않는다 (DoD-S13).
        /// </summary>
        private bool IsUnitPlacedInBattlefield(UnitLoadoutAsset unit)
        {
            if (_summonedUnitRoster == null)
            {
                if (!_loggedSummonedUnitRosterMissing)
                {
                    Debug.LogError("[SynergyDetailMemberList] SummonedUnitRoster 가 주입되지 않았습니다 — 모든 항목이 비활성으로 표시됩니다. SynergyDetailPanel Inspector 의 'Summoned Unit Roster' [SerializeField] 를 연결하세요.");
                    _loggedSummonedUnitRosterMissing = true;
                }
                return false;
            }

            foreach (SummonedUnit summonedUnit in _summonedUnitRoster.SummonedUnits)
            {
                if (summonedUnit != null
                    && summonedUnit.Loadout == unit
                    && summonedUnit.Placement == Placement.Battlefield)
                {
                    return true;
                }
            }
            return false;
        }

        // ── 알림 구독 ──

        private void SubscribeSummonedUnitEvents()
        {
            GlobalEventBus.Subscribe<OnSummonedUnitChangedEventDto>(HandleSummonedUnitChanged);
            GlobalEventBus.Subscribe<OnSummonedUnitPlacementChangedEventDto>(HandlePlacementChanged);
        }

        private void UnsubscribeSummonedUnitEvents()
        {
            GlobalEventBus.Unsubscribe<OnSummonedUnitChangedEventDto>(HandleSummonedUnitChanged);
            GlobalEventBus.Unsubscribe<OnSummonedUnitPlacementChangedEventDto>(HandlePlacementChanged);
        }

        private void HandleSummonedUnitChanged(OnSummonedUnitChangedEventDto dto)
        {
            RefreshItemOf(dto.SummonedUnit);
        }

        private void HandlePlacementChanged(OnSummonedUnitPlacementChangedEventDto dto)
        {
            foreach ((SummonedUnit summonedUnit, _) in dto.Changes)
            {
                RefreshItemOf(summonedUnit);
            }
        }

        private void RefreshItemOf(SummonedUnit summonedUnit)
        {
            UnitLoadoutAsset unit = summonedUnit != null ? summonedUnit.Loadout : null;
            if (unit != null && _itemsByUnit.TryGetValue(unit, out VisualElement item))
            {
                RefreshItemPlacement(unit, item);
            }
        }

        // ── 정리 ──

        private void ClearItems()
        {
            _listContainer?.Clear();
            _itemsByUnit.Clear();
        }
    }
}
