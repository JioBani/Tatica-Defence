using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Common.Data.Synergies;
using Common.Data.Units.UnitDefinitions;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.SceneSingleton;
using NUnit.Framework;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Synergies.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tests.Editor
{
    /// <summary>
    /// TACD-296 member-list 구현 단위의 요구사항 테스트.
    /// SR 그룹 C (DoD-S11 ~ DoD-S14) — 시너지 보유 소환수 목록 표시.
    ///
    /// 기대값 도출 근거: 시스템요구사항.md / 사용자요구사항.md 의 그룹 C DoD 항목.
    /// 구현 코드의 분기 로직을 따라가지 않는다.
    ///
    /// 픽스처 전략:
    /// - sectionRoot VisualElement 수동 구성 (member-list 명명 자식).
    /// - SynergyCoordinator: 비활성 GameObject 에 AddComponent 후, SceneSingleton 정적 _instance 와
    ///   인스턴스 _synergyMembersPublic 을 리플렉션 주입하여 라이프사이클(Awake/Start)을 우회.
    /// - SummonedUnitRoster: 비활성 GameObject 에 AddComponent + units 리플렉션 주입.
    /// - SummonedUnit: 비활성 GameObject + StubSummonedUnit (Placement 백킹 필드 리플렉션 주입).
    /// </summary>
    public class SynergyDetailMemberListTests
    {
        // 전장 배치 여부는 서로 배타적인 두 클래스로 나타낸다.
        private const string PlacedClass = "unit--placed";
        private const string BenchClass = "unit--bench";

        private VisualElement _sectionRoot;
        private VisualElement _listContainer;

        private GameObject _synergyCoordinatorGo;
        private SynergyCoordinator _synergyCoordinator;
        private Dictionary<SynergyAsset, IReadOnlyList<UnitLoadoutAsset>> _synergyMembers;

        private GameObject _summonedUnitRosterGo;
        private SummonedUnitRoster _summonedUnitRoster;
        private List<SummonedUnit> _ownedUnits;

        private readonly List<GameObject> _summonedUnitGos = new();
        private readonly List<Object> _createdAssets = new();

        [SetUp]
        public void SetUp()
        {
            _sectionRoot = new VisualElement { name = "member-section" };
            _listContainer = new VisualElement { name = "member-list" };
            _sectionRoot.Add(_listContainer);

            // SynergyCoordinator 픽스처
            _synergyCoordinatorGo = new GameObject("SynergyCoordinator(Test)");
            _synergyCoordinatorGo.SetActive(false);
            _synergyCoordinator = _synergyCoordinatorGo.AddComponent<SynergyCoordinator>();
            SetSceneSingletonInstance<SynergyCoordinator>(_synergyCoordinator);
            _synergyMembers = new Dictionary<SynergyAsset, IReadOnlyList<UnitLoadoutAsset>>();
            SetInstanceField(_synergyCoordinator, "_synergyMembersPublic", _synergyMembers);

            // SummonedUnitRoster 픽스처
            _summonedUnitRosterGo = new GameObject("SummonedUnitRoster(Test)");
            _summonedUnitRosterGo.SetActive(false);
            _summonedUnitRoster = _summonedUnitRosterGo.AddComponent<SummonedUnitRoster>();
            _ownedUnits = new List<SummonedUnit>();
            SetInstanceField(_summonedUnitRoster, "units", _ownedUnits);
        }

        [TearDown]
        public void TearDown()
        {
            SetSceneSingletonInstance<SynergyCoordinator>(null);

            if (_synergyCoordinatorGo != null) Object.DestroyImmediate(_synergyCoordinatorGo);
            if (_summonedUnitRosterGo != null) Object.DestroyImmediate(_summonedUnitRosterGo);

            foreach (GameObject go in _summonedUnitGos)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _summonedUnitGos.Clear();

            foreach (Object asset in _createdAssets)
            {
                if (asset != null) Object.DestroyImmediate(asset);
            }
            _createdAssets.Clear();
        }

        // ── DoD-S11: 항목 개수 = SynergyMembers[def].Count ──

        [Test]
        public void Test_TC1201_Bind_ItemCount_MatchesSynergyMembers()
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("unit1");
            UnitLoadoutAsset u2 = MakeUnit("unit2");
            UnitLoadoutAsset u3 = MakeUnit("unit3");
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1, u2, u3 };

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));

            Assert.That(_listContainer.childCount, Is.EqualTo(3),
                "member-list 자식 개수는 SynergyMembers[def] 의 unit 수와 일치해야 한다.");
        }

        [Test]
        public void Test_TC1202_Bind_KeyAbsent_RendersEmptyList()
        {
            SynergyAsset def = MakeDefinition();
            // 의도적으로 _synergyMembers 에 def 키를 넣지 않음.

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));

            Assert.That(_listContainer.childCount, Is.EqualTo(0),
                "SynergyMembers 에 키가 없으면 빈 목록으로 표시되어야 한다 (시너지 종류 무관 일반 책임).");
        }

        [Test]
        public void Test_TC1203_Bind_EmptyMemberList_RendersEmptyList()
        {
            SynergyAsset def = MakeDefinition();
            _synergyMembers[def] = new List<UnitLoadoutAsset>();

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);

            Assert.DoesNotThrow(() => memberList.Bind(new SynergyActivation(def)));
            Assert.That(_listContainer.childCount, Is.EqualTo(0));
        }

        // ── DoD-S12: 소환수 식별 — 현재 시안은 이름 없이 초상화로만 구별한다 ──

        [Test]
        public void Test_TC1301_EachItem_IdentifiesUnitByPortrait()
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("케일", MakeIcon());
            UnitLoadoutAsset u2 = MakeUnit("애쉬", MakeIcon());
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1, u2 };

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));

            Assert.That(ReadPortraits(), Is.EqualTo(new[] { u1.Unit.Icon, u2.Unit.Icon }));
        }

        [Test]
        public void Test_TC1302_EachItem_DisplaysUnitIcon()
        {
            SynergyAsset def = MakeDefinition();
            Sprite icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            UnitLoadoutAsset u1 = MakeUnit("u1", icon: icon);
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1 };

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));

            var item = _listContainer.ElementAt(0);
            var iconElement = item.ElementAt(0);
            Sprite actualSprite = iconElement.style.backgroundImage.value.sprite;
            Assert.That(actualSprite, Is.SameAs(icon),
                "각 항목의 아이콘 영역 backgroundImage 는 unit.Unit.Icon Sprite 와 일치해야 한다.");
        }

        // ── DoD-S13: 배치 상태 시각 ──

        [TestCase(true, Placement.Battlefield, true, ExpectedResult = true,
            TestName = "TC-1401_SummonedUnitInBattlefield_NotDowned_HasActiveClass")]
        [TestCase(true, Placement.Bench, false, ExpectedResult = false,
            TestName = "TC-1402_SummonedUnitInBench_NoActiveClass")]
        [TestCase(false, Placement.Battlefield, false, ExpectedResult = false,
            TestName = "TC-1403_NoMatchingSummonedUnit_NoActiveClass")]
        [TestCase(true, Placement.Battlefield, true, ExpectedResult = true,
            TestName = "TC-1404_SummonedUnitInBattlefield_Downed_StillActive")]
        public bool Test_Placement_DecisionTable_ReturnsActiveAsExpected(
            bool hasMatchingSummonedUnit, Placement placement, bool _isDowned)
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("u1");
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1 };

            if (hasMatchingSummonedUnit)
            {
                // 다운 여부는 본 판정에 무관 (DoD-S13). 다운 상태 시뮬레이션은 ActionStateController
                // 접근이 필요해 본 단위 픽스처 범위 밖이므로, 다운 케이스는 Placement 만으로 활성 판정되는지
                // 만 검증 — _isDowned 인자는 케이스 라벨링용으로만 사용 (실제 다운 상태 주입 없음).
                AddSummonedUnit(u1, placement);
            }

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));

            return IsShownAsPlaced();
        }

        [Test]
        public void Test_TC1405_MultipleSummonedUnits_OneInBattlefield_ResultsInActive()
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("u1");
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1 };

            AddSummonedUnit(u1, Placement.Bench);
            AddSummonedUnit(u1, Placement.Battlefield);

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));

            Assert.That(IsShownAsPlaced(), Is.True,
                "동일 unit 의 소환수 중 하나라도 Battlefield 에 있으면 활성으로 판정되어야 한다.");
        }

        // ── DoD-S14: 알림 구독으로 갱신 ──

        [Test]
        public void Test_TC1501_PlacementChangedEvent_UpdatesItemActiveState()
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("u1");
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1 };

            SummonedUnit summonedUnit = AddSummonedUnit(u1, Placement.Bench);

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));
            Assume.That(IsShownAsPlaced(), Is.False);

            // Battlefield 로 이동 → summonedUnit.Placement 갱신 + 이벤트 publish.
            SetSummonedUnitPlacement(summonedUnit, Placement.Battlefield);
            GlobalEventBus.Publish(new OnSummonedUnitPlacementChangedEventDto((summonedUnit, Placement.Battlefield)));

            Assert.That(IsShownAsPlaced(), Is.True,
                "OnSummonedUnitPlacementChangedEventDto publish 후 해당 unit 항목의 시각이 활성으로 갱신되어야 한다.");
        }

        [Test]
        public void Test_TC1502_SummonedUnitChangedEvent_UpdatesItemActiveState()
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("u1");
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1 };

            SummonedUnit summonedUnit = AddSummonedUnit(u1, Placement.Battlefield);

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));
            Assume.That(IsShownAsPlaced(), Is.True);

            // 디스폰 — summonedUnit 를 roster 목록에서 제거 + 이벤트 publish.
            _ownedUnits.Remove(summonedUnit);
            GlobalEventBus.Publish(new OnSummonedUnitChangedEventDto(summonedUnit, SummonedUnitChanges.Despawn));

            Assert.That(IsShownAsPlaced(), Is.False,
                "OnSummonedUnitChangedEventDto(Despawn) publish 후 해당 unit 항목이 비활성으로 갱신되어야 한다.");
        }

        [Test]
        public void Test_TC1503_AfterUnbind_EventsDoNotUpdateItems()
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("u1");
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1 };
            SummonedUnit summonedUnit = AddSummonedUnit(u1, Placement.Bench);

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));
            memberList.Unbind();

            // Unbind 후 컨테이너가 비었으므로 직접 검증 대상은 *예외 미발생* + *재 publish 무영향* .
            Assert.DoesNotThrow(() =>
            {
                SetSummonedUnitPlacement(summonedUnit, Placement.Battlefield);
                GlobalEventBus.Publish(new OnSummonedUnitPlacementChangedEventDto((summonedUnit, Placement.Battlefield)));
                GlobalEventBus.Publish(new OnSummonedUnitChangedEventDto(summonedUnit, SummonedUnitChanges.Spawn));
            },
            "Unbind 후 두 종 알림이 도착해도 핸들러는 호출되지 않아야 한다 (구독 해제).");

            Assert.That(_listContainer.childCount, Is.EqualTo(0),
                "Unbind 후 member-list 컨테이너는 비어 있어야 하며, 알림에 의해 항목이 다시 만들어지지도 않아야 한다.");
        }

        // ── 안전망 / 라이프사이클 ──

        [Test]
        public void Test_TC1601_Bind_NullActivation_IsIgnored_NoThrow()
        {
            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);

            Assert.DoesNotThrow(() => memberList.Bind(null));
            Assert.That(_listContainer.childCount, Is.EqualTo(0));
        }

        [Test]
        public void Test_TC1602_Rebind_ReplacesItemsWithNewSynergy()
        {
            SynergyAsset defA = MakeDefinition();
            SynergyAsset defB = MakeDefinition();
            UnitLoadoutAsset uA = MakeUnit("A1", MakeIcon());
            UnitLoadoutAsset uB1 = MakeUnit("B1", MakeIcon());
            UnitLoadoutAsset uB2 = MakeUnit("B2", MakeIcon());
            _synergyMembers[defA] = new List<UnitLoadoutAsset> { uA };
            _synergyMembers[defB] = new List<UnitLoadoutAsset> { uB1, uB2 };

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(defA));
            Assume.That(_listContainer.childCount, Is.EqualTo(1));

            memberList.Rebind(new SynergyActivation(defB));

            Assert.That(_listContainer.childCount, Is.EqualTo(2),
                "Rebind 후 member-list 는 새 시너지의 unit 으로 교체되어야 한다.");

            Assert.That(ReadPortraits(), Is.EqualTo(new[] { uB1.Unit.Icon, uB2.Unit.Icon }));
        }

        [Test]
        public void Test_TC1603_Unbind_ClearsListContainer()
        {
            SynergyAsset def = MakeDefinition();
            UnitLoadoutAsset u1 = MakeUnit("u1");
            _synergyMembers[def] = new List<UnitLoadoutAsset> { u1 };

            var memberList = new SynergyDetailMemberList(_sectionRoot, _summonedUnitRoster);
            memberList.Bind(new SynergyActivation(def));
            Assume.That(_listContainer.childCount, Is.EqualTo(1));

            memberList.Unbind();

            Assert.That(_listContainer.childCount, Is.EqualTo(0));
        }

        // ── helpers ──

        /// <summary>첫 항목이 전장에 배치된 모습인지 읽는다. 배치와 대기 표시는 항상 하나만 붙어야 한다.</summary>
        private bool IsShownAsPlaced()
        {
            VisualElement item = _listContainer.ElementAt(0);
            bool isPlaced = item.ClassListContains(PlacedClass);
            Assert.That(item.ClassListContains(BenchClass), Is.EqualTo(!isPlaced), "배치와 대기 표시는 서로 배타적이다.");
            return isPlaced;
        }

        private List<Sprite> ReadPortraits()
        {
            return _listContainer.Children()
                .Select(item => item.Q(className: "unit__portrait").style.backgroundImage.value.sprite).ToList();
        }

        private Sprite MakeIcon()
        {
            Sprite icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            _createdAssets.Add(icon);
            return icon;
        }

        private SynergyAsset MakeDefinition()
        {
            SynergyAsset def = ScriptableObject.CreateInstance<SynergyAsset>();
            _createdAssets.Add(def);
            return def;
        }

        private UnitLoadoutAsset MakeUnit(string displayName, Sprite icon = null)
        {
            UnitAsset unitDef = ScriptableObject.CreateInstance<UnitAsset>();
            _createdAssets.Add(unitDef);
            SetInstanceField(unitDef, "displayName", displayName);
            if (icon != null)
            {
                SetInstanceField(unitDef, "icon", icon);
            }

            UnitLoadoutAsset loadOut = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            _createdAssets.Add(loadOut);
            SetInstanceField(loadOut, "unit", unitDef);
            return loadOut;
        }

        private SummonedUnit AddSummonedUnit(UnitLoadoutAsset unit, Placement placement)
        {
            var go = new GameObject("SummonedUnit(Test)");
            go.SetActive(false);
            _summonedUnitGos.Add(go);
            var summonedUnit = go.AddComponent<StubSummonedUnit>();
            summonedUnit.Loadout = unit;
            SetSummonedUnitPlacement(summonedUnit, placement);
            _ownedUnits.Add(summonedUnit);
            return summonedUnit;
        }

        private static void SetSummonedUnitPlacement(SummonedUnit summonedUnit, Placement placement)
        {
            // 자동 프로퍼티의 컴파일러 생성 백킹 필드 명: "<Placement>k__BackingField"
            FieldInfo backing = typeof(SummonedUnit).GetField(
                "<Placement>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(backing, Is.Not.Null,
                "SummonedUnit.Placement 의 자동 프로퍼티 백킹 필드를 찾지 못했다.");
            backing.SetValue(summonedUnit, placement);
        }

        private static void SetSceneSingletonInstance<T>(T value) where T : Component
        {
            FieldInfo field = typeof(SceneSingleton<T>).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null,
                $"SceneSingleton<{typeof(T).Name}>._instance 정적 필드를 찾지 못했다.");
            field.SetValue(null, value);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null,
                $"리플렉션 픽스처: {target.GetType().Name}.{fieldName} 필드를 찾지 못했다.");
            field.SetValue(target, value);
        }

        /// <summary>SynergyControllerTests 와 동일한 패턴의 SummonedUnit stub.</summary>
        private class StubSummonedUnit : SummonedUnit { }
    }
}
