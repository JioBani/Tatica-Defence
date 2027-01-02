using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Synergies;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.Editor
{
    /// <summary>
    /// SummonTrait 통합 (post-refactor) 테스트. SynergyCoordinator 단일 클래스로 응집된
    /// 분배·통합·보관·정리·조회 책임을 black-box 검증한다.
    /// </summary>
    public class SummonTraitIntegrationTests
    {
        private readonly List<ScriptableObject> _createdAssets = new();
        private readonly List<GameObject> _createdGameObjects = new();

        private EventBus _events;
        private BattleEntry _battleEntry;

        [SetUp]
        public void SetUp()
        {
            _events = new EventBus();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _createdGameObjects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _createdGameObjects.Clear();

            foreach (var asset in _createdAssets)
            {
                if (asset != null) Object.DestroyImmediate(asset);
            }
            _createdAssets.Clear();
        }

        // ── reflection helpers ──

        /// <summary>EditMode 에서 자동 발화하지 않는 비공개 메서드를 reflection 으로 호출한다.</summary>
        private static object InvokeNonPublic(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            return method?.Invoke(target, args);
        }

        /// <summary>비공개 [SerializeField] 필드에 값을 주입한다.</summary>
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(target, value);
        }

        /// <summary>상속 체인을 따라 비공개 필드를 검색하여 값을 읽는다.</summary>
        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = null;
            var type = target.GetType();
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
                type = type.BaseType;
            }
            return (T)field?.GetValue(target);
        }

        // ── 픽스처 생성 ──

        /// <summary>UnitAsset (id 지정) + UnitLoadoutAsset 묶음을 in-memory 로 생성한다.</summary>
        private UnitLoadoutAsset CreateUnit(int id)
        {
            var unitDef = ScriptableObject.CreateInstance<UnitAsset>();
            _createdAssets.Add(unitDef);
            SetPrivateField(unitDef, "id", id);

            var loadOut = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            _createdAssets.Add(loadOut);
            SetPrivateField(loadOut, "unit", unitDef);
            return loadOut;
        }

        /// <summary>SynergyType=SummonTrait 인 SynergyAsset 생성.</summary>
        private SynergyAsset CreateTrait(string displayName = "TestTrait")
        {
            var trait = ScriptableObject.CreateInstance<SynergyAsset>();
            _createdAssets.Add(trait);
            SetPrivateField(trait, "synergyType", SynergyType.SummonTrait);
            SetPrivateField(trait, "displayName", displayName);
            SetPrivateField(trait, "behaviorId", "SummonTrait");
            return trait;
        }

        /// <summary>SynergyType=SummonerEffect + 지정된 SynergyId 인 SynergyAsset 생성.</summary>
        private SynergyAsset CreateSummonerEffect(SynergyId id = SynergyId.Bruiser, string displayName = "TestSummonerEffect")
        {
            var effect = ScriptableObject.CreateInstance<SynergyAsset>();
            _createdAssets.Add(effect);
            SetPrivateField(effect, "synergyType", SynergyType.SummonerEffect);
            SetPrivateField(effect, "id", id);
            SetPrivateField(effect, "displayName", displayName);
            SetPrivateField(effect, "behaviorId", "Bruiser");
            return effect;
        }

        /// <summary>주어진 SummonPool 과 SummonerEffect 를 가진 SummonerLoadoutAsset 생성.</summary>
        private SummonerLoadoutAsset CreateSummoner(int id, UnitLoadoutAsset[] summonPool, SynergyAsset summonerEffect)
        {
            var summonerDef = ScriptableObject.CreateInstance<SummonerAsset>();
            _createdAssets.Add(summonerDef);
            SetPrivateField(summonerDef, "id", id);
            SetPrivateField(summonerDef, "summonPool", summonPool);
            SetPrivateField(summonerDef, "summonerEffect", summonerEffect);

            var summonerLoadOut = ScriptableObject.CreateInstance<SummonerLoadoutAsset>();
            _createdAssets.Add(summonerLoadOut);
            SetPrivateField(summonerLoadOut, "summoner", summonerDef);
            return summonerLoadOut;
        }

        /// <summary>SummonTraitRegistry SO 생성 (전달된 trait 배열을 traits 필드에 주입).</summary>
        private SummonTraitRegistry CreateRegistry(SynergyAsset[] traits)
        {
            var registry = ScriptableObject.CreateInstance<SummonTraitRegistry>();
            _createdAssets.Add(registry);
            SetPrivateField(registry, "traits", traits ?? new SynergyAsset[0]);
            return registry;
        }

        /// <summary>시너지를 준비할 때 읽을 편성을 BattleEntry에 담는다.</summary>
        private void CreateBattleEntry(SummonerLoadoutAsset[] summoners)
        {
            var go = new GameObject("TestBattleEntry");
            _createdGameObjects.Add(go);
            var battlefield = ScriptableObject.CreateInstance<BattlefieldAsset>();
            _createdAssets.Add(battlefield);
            _battleEntry = go.AddComponent<BattleEntry>();
            SetPrivateField(_battleEntry, "battlefield", battlefield);
            SetPrivateField(_battleEntry, "summoners", summoners);
        }

        /// <summary>컨트롤러가 쓰는 시너지별 구현을 읽는다.</summary>
        private static ISynergyBehavior GetBehavior(SynergyController controller)
        {
            return GetPrivateField<ISynergyBehavior>(controller, "_behavior");
        }

        /// <summary>SynergyCoordinator 인스턴스 생성 (registry 주입 옵션). 편성의 시너지는 아직 준비하지 않는다.</summary>
        private SynergyCoordinator CreateSynergyCoordinatorInScene(SummonTraitRegistry registry = null)
        {
            var go = new GameObject("TestSynergyCoordinator");
            _createdGameObjects.Add(go);
            var synergyCoordinator = go.AddComponent<SynergyCoordinator>();
            if (registry != null)
            {
                SetPrivateField(synergyCoordinator, "summonTraitRegistry", registry);
            }
            synergyCoordinator.SetDependencies(
                new SynergyFactory(), new SummonTraitDraw(count => Random.Range(0, count)),
                new SpawnedUnits(), roster: null, messages: null, _events);
            return synergyCoordinator;
        }

        /// <summary>전장을 조립할 때처럼 편성을 넘겨 시너지를 준비한다.</summary>
        private void PrepareSynergies(SynergyCoordinator synergyCoordinator)
        {
            synergyCoordinator.PrepareSynergies(_battleEntry.Loadouts);
        }

        /// <summary>StubSummonedUnit + UnitLoadoutAsset 주입.</summary>
        private SummonedUnit CreateStubSummonedUnit(UnitLoadoutAsset unit)
        {
            var go = new GameObject("TestStubSummonedUnit");
            _createdGameObjects.Add(go);
            go.AddComponent<UnitFlowFactory>();
            var summonedUnit = go.AddComponent<StubSummonedUnit>();
            summonedUnit.Loadout = unit;
            return summonedUnit;
        }

        /// <summary>summonTraitMap 필드(SerializableDictionary) 반환.</summary>
        private static SerializableDictionary<UnitLoadoutAsset, SynergyAsset> GetTraitMap(SynergyCoordinator synergyCoordinator)
        {
            return GetPrivateField<SerializableDictionary<UnitLoadoutAsset, SynergyAsset>>(synergyCoordinator, "summonTraitMap");
        }

        /// <summary>표준 통합 셋업 — 4 summoners(각 8 unit) + 3 trait + SynergyCoordinator(registry 주입).</summary>
        private (SynergyCoordinator synergyCoordinator, SummonerLoadoutAsset[] summoners, SynergyAsset[] traits, SynergyAsset summonerEffect)
            SetupStandardIntegration()
        {
            var summonerEffect = CreateSummonerEffect(SynergyId.Bruiser, "BruiserEffect");
            var traits = new[] { CreateTrait("TraitA"), CreateTrait("TraitB"), CreateTrait("TraitC") };

            var summoners = new SummonerLoadoutAsset[4];
            int unitIdCounter = 1;
            for (int i = 0; i < 4; i++)
            {
                var pool = new UnitLoadoutAsset[8];
                for (int j = 0; j < 8; j++)
                {
                    pool[j] = CreateUnit(unitIdCounter++);
                }
                summoners[i] = CreateSummoner(i + 1, pool, summonerEffect);
            }
            CreateBattleEntry(summoners);

            var registry = CreateRegistry(traits);
            var synergyCoordinator = CreateSynergyCoordinatorInScene(registry);
            return (synergyCoordinator, summoners, traits, summonerEffect);
        }

        // ── DoD-S1·S2·S3·S5·S6·S7: PrepareSynergies() 통합 흐름 ──

        [Test]
        public void Test_TC001_PrepareSynergies_Distributes_32_Units_Into_SummonTraitMap()
        {
            var (synergyCoordinator, summoners, traits, _) = SetupStandardIntegration();
            var traitPoolSet = new HashSet<SynergyAsset>(traits);

            PrepareSynergies(synergyCoordinator);

            var traitMap = GetTraitMap(synergyCoordinator);
            Assert.That(traitMap.Count, Is.EqualTo(32),
                "4 summoners × 8 units = 32 entries 가 summonTraitMap 에 저장되어야 함");

            foreach (var summoner in summoners)
            {
                foreach (var unit in summoner.Summoner.SummonPool)
                {
                    Assert.That(traitMap.ContainsKey(unit), Is.True, $"unit {unit.name} 배정 누락");
                    Assert.That(traitPoolSet.Contains(traitMap[unit]), Is.True,
                        "배정된 trait 는 풀의 멤버여야 함");
                }
            }
        }

        [Test]
        public void Test_TC002_PrepareSynergies_Coexists_SummonerEffect_And_SummonTrait_In_SynergyActivations()
        {
            var (synergyCoordinator, _, _, summonerEffect) = SetupStandardIntegration();

            PrepareSynergies(synergyCoordinator);

            Assert.That(synergyCoordinator.SynergyActivations.ContainsKey(summonerEffect), Is.True,
                "SummonerEffect 활성화가 등록되어야 함");
            // SummonTrait 활성화는 분배 결과의 unique trait 수만큼 등록 — 최소 1 개 이상 존재해야 함
            int summonTraitActivationCount = 0;
            foreach (var kv in synergyCoordinator.SynergyActivations)
            {
                if (kv.Key.SynergyType == SynergyType.SummonTrait)
                {
                    summonTraitActivationCount++;
                }
            }
            Assert.That(summonTraitActivationCount, Is.GreaterThan(0),
                "SummonTrait 활성화도 같은 사전에 등록되어야 함 (시너지 종류 분기 없는 동등 표시)");
        }

        [Test]
        public void Test_TC003_PrepareSynergies_Adds_SummonTrait_Entries_To_SynergyMembers()
        {
            var (synergyCoordinator, _, _, summonerEffect) = SetupStandardIntegration();

            PrepareSynergies(synergyCoordinator);

            // SummonerEffect 항목 보존
            Assert.That(synergyCoordinator.SynergyMembers.ContainsKey(summonerEffect), Is.True);
            // SummonTrait 항목 추가 — 분배에 등장한 trait 별로
            int summonTraitMemberEntries = 0;
            int totalSummonTraitMemberUnits = 0;
            foreach (var kv in synergyCoordinator.SynergyMembers)
            {
                if (kv.Key.SynergyType == SynergyType.SummonTrait)
                {
                    summonTraitMemberEntries++;
                    totalSummonTraitMemberUnits += kv.Value.Count;
                }
            }
            Assert.That(summonTraitMemberEntries, Is.GreaterThan(0),
                "SummonTrait 별 SynergyMembers 항목이 합산형으로 등록되어야 함");
            Assert.That(totalSummonTraitMemberUnits, Is.EqualTo(32),
                "SummonTrait 항목들의 unit 합계가 분배된 32 체와 일치해야 함");
        }

        [Test]
        public void Test_TC004_PrepareSynergies_Creates_CountOnlyController_Per_Trait()
        {
            var (synergyCoordinator, _, _, _) = SetupStandardIntegration();

            PrepareSynergies(synergyCoordinator);

            var controllers = GetPrivateField<Dictionary<SynergyAsset, SynergyController>>(synergyCoordinator, "_controllers");
            int summonTraitControllerCount = 0;
            foreach (var kv in controllers)
            {
                if (kv.Key.SynergyType == SynergyType.SummonTrait)
                {
                    Assert.That(GetBehavior(kv.Value), Is.InstanceOf<CountOnlySynergy>(),
                        $"SummonTrait '{kv.Key.DisplayName}' 의 동작은 CountOnlySynergy 여야 함");
                    summonTraitControllerCount++;
                }
            }
            Assert.That(summonTraitControllerCount, Is.GreaterThan(0),
                "분배에 등장한 SummonTrait 마다 컨트롤러가 생성되어야 함");
        }

        // ── DoD-S3: GetSummonTrait public API ──

        [Test]
        public void Test_TC101_GetSummonTrait_Assigned_Unit_Returns_Assigned_Trait()
        {
            var (synergyCoordinator, summoners, _, _) = SetupStandardIntegration();
            PrepareSynergies(synergyCoordinator);

            var traitMap = GetTraitMap(synergyCoordinator);
            var someUnit = summoners[0].Summoner.SummonPool[0];

            SynergyAsset fetched = synergyCoordinator.GetSummonTrait(someUnit);

            Assert.That(fetched, Is.SameAs(traitMap[someUnit]));
        }

        [Test]
        public void Test_TC102_GetSummonTrait_Unassigned_Unit_Returns_Null()
        {
            var (synergyCoordinator, _, _, _) = SetupStandardIntegration();
            PrepareSynergies(synergyCoordinator);
            var unrelatedUnit = CreateUnit(9999); // 분배에 포함되지 않은 unit

            Assert.That(synergyCoordinator.GetSummonTrait(unrelatedUnit), Is.Null);
        }

        [Test]
        public void Test_TC103_GetSummonTrait_Null_Logs_Error_And_Returns_Null()
        {
            var synergyCoordinator = CreateSynergyCoordinatorInScene();

            LogAssert.Expect(LogType.Error, new Regex(@"\[SynergyCoordinator\].*unit.*null"));
            var result = synergyCoordinator.GetSummonTrait(null);

            Assert.That(result, Is.Null);
        }

        // ── DoD-S4: 전장 종료 초기화 ──

        [Test]
        public void Test_TC201_OnBattleWin_Clears_SummonTraitMap()
        {
            var (synergyCoordinator, _, _, _) = SetupStandardIntegration();
            PrepareSynergies(synergyCoordinator);
            InvokeNonPublic(synergyCoordinator, "OnEnable"); // EditMode 자동 비발화 보정 — Battle 이벤트 구독
            Assert.That(GetTraitMap(synergyCoordinator).Count, Is.EqualTo(32), "전제 검증: 준비 후 분배됨");

            _events.Publish(new BattleWon());

            Assert.That(GetTraitMap(synergyCoordinator).Count, Is.EqualTo(0));
        }

        [Test]
        public void Test_TC202_OnBattleLose_Clears_SummonTraitMap()
        {
            var (synergyCoordinator, _, _, _) = SetupStandardIntegration();
            PrepareSynergies(synergyCoordinator);
            InvokeNonPublic(synergyCoordinator, "OnEnable");
            Assert.That(GetTraitMap(synergyCoordinator).Count, Is.EqualTo(32));

            _events.Publish(new BattleLost());

            Assert.That(GetTraitMap(synergyCoordinator).Count, Is.EqualTo(0));
        }

        [Test]
        public void Test_TC203_AfterOnDisable_BattleEvents_Do_Not_Clear_Map()
        {
            var (synergyCoordinator, _, _, _) = SetupStandardIntegration();
            PrepareSynergies(synergyCoordinator);
            InvokeNonPublic(synergyCoordinator, "OnEnable");
            Assert.That(GetTraitMap(synergyCoordinator).Count, Is.EqualTo(32));

            InvokeNonPublic(synergyCoordinator, "OnDisable");
            _events.Publish(new BattleWon());
            _events.Publish(new BattleLost());

            Assert.That(GetTraitMap(synergyCoordinator).Count, Is.EqualTo(32),
                "OnDisable 후에는 Battle 이벤트가 SummonTraitMap 을 비우지 않아야 함");
        }

        // ── DoD-S7: AssignSynergies 결정 테이블 ──

        private SynergyCoordinator SetupSynergiesWithSummonedUnits(
            Dictionary<UnitLoadoutAsset, SynergyAsset> summonerEffectMap,
            Dictionary<UnitLoadoutAsset, SynergyAsset> summonTraitMap)
        {
            var synergyCoordinator = CreateSynergyCoordinatorInScene();
            var unitSummonerEffectMap = GetPrivateField<Dictionary<UnitLoadoutAsset, SynergyAsset>>(synergyCoordinator, "_unitSummonerEffectMap");
            foreach (var kv in summonerEffectMap) unitSummonerEffectMap[kv.Key] = kv.Value;
            var traitMap = GetTraitMap(synergyCoordinator);
            foreach (var kv in summonTraitMap) traitMap[kv.Key] = kv.Value;
            return synergyCoordinator;
        }

        [Test]
        public void Test_TC301_SummonedUnitSpawn_BothMaps_Adds_Both_Synergies()
        {
            var effect = CreateSummonerEffect();
            var trait = CreateTrait();
            var unit = CreateUnit(1);
            var synergyCoordinator = SetupSynergiesWithSummonedUnits(
                new Dictionary<UnitLoadoutAsset, SynergyAsset> { { unit, effect } },
                new Dictionary<UnitLoadoutAsset, SynergyAsset> { { unit, trait } });
            var summonedUnit = CreateStubSummonedUnit(unit);

            synergyCoordinator.AssignSynergies(summonedUnit);

            Assert.That(summonedUnit.HasSynergy(effect), Is.True);
            Assert.That(summonedUnit.HasSynergy(trait), Is.True);
            Assert.That(summonedUnit.Synergies.Count, Is.EqualTo(2));
        }

        /// <summary>풀에서 다시 나온 객체는 이전 소환수의 시너지를 이어받지 않는다.</summary>
        [Test]
        public void AssignSynergies_ReusedSummonedUnit_KeepsOnlyNewSynergies()
        {
            var oldEffect = CreateSummonerEffect();
            var newEffect = CreateSummonerEffect();
            var oldUnit = CreateUnit(1);
            var newUnit = CreateUnit(2);
            var synergyCoordinator = SetupSynergiesWithSummonedUnits(
                new Dictionary<UnitLoadoutAsset, SynergyAsset> { { oldUnit, oldEffect }, { newUnit, newEffect } },
                new Dictionary<UnitLoadoutAsset, SynergyAsset>());
            var summonedUnit = CreateStubSummonedUnit(oldUnit);
            synergyCoordinator.AssignSynergies(summonedUnit);

            summonedUnit.Loadout = newUnit;
            synergyCoordinator.AssignSynergies(summonedUnit);

            Assert.That(summonedUnit.Synergies, Is.EqualTo(new[] { newEffect }));
        }

        [Test]
        public void Test_TC302_SummonedUnitSpawn_OnlySummonerEffect_Adds_Only_That()
        {
            var effect = CreateSummonerEffect();
            var unit = CreateUnit(1);
            var synergyCoordinator = SetupSynergiesWithSummonedUnits(
                new Dictionary<UnitLoadoutAsset, SynergyAsset> { { unit, effect } },
                new Dictionary<UnitLoadoutAsset, SynergyAsset>());
            var summonedUnit = CreateStubSummonedUnit(unit);

            synergyCoordinator.AssignSynergies(summonedUnit);

            Assert.That(summonedUnit.HasSynergy(effect), Is.True);
            Assert.That(summonedUnit.Synergies.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test_TC303_SummonedUnitSpawn_OnlySummonTrait_Adds_Only_That()
        {
            var trait = CreateTrait();
            var unit = CreateUnit(1);
            var synergyCoordinator = SetupSynergiesWithSummonedUnits(
                new Dictionary<UnitLoadoutAsset, SynergyAsset>(),
                new Dictionary<UnitLoadoutAsset, SynergyAsset> { { unit, trait } });
            var summonedUnit = CreateStubSummonedUnit(unit);

            synergyCoordinator.AssignSynergies(summonedUnit);

            Assert.That(summonedUnit.HasSynergy(trait), Is.True);
            Assert.That(summonedUnit.Synergies.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test_TC304_SummonedUnitSpawn_NoMaps_AddNoSynergies()
        {
            var unit = CreateUnit(1);
            var synergyCoordinator = SetupSynergiesWithSummonedUnits(
                new Dictionary<UnitLoadoutAsset, SynergyAsset>(),
                new Dictionary<UnitLoadoutAsset, SynergyAsset>());
            var summonedUnit = CreateStubSummonedUnit(unit);

            synergyCoordinator.AssignSynergies(summonedUnit);

            Assert.That(summonedUnit.Synergies.Count, Is.EqualTo(0));
        }

        // ── DoD-S2: 가드 (registry 미연결) ──

        [Test]
        public void Test_TC401_PrepareSynergies_With_Null_Registry_Logs_Error_And_Skips_SummonTrait()
        {
            var summonerEffect = CreateSummonerEffect();
            var unit = CreateUnit(1);
            var summoner = CreateSummoner(1, new[] { unit }, summonerEffect);
            CreateBattleEntry(new[] { summoner });
            var synergyCoordinator = CreateSynergyCoordinatorInScene(registry: null);

            LogAssert.Expect(LogType.Error, new Regex(@"\[SynergyCoordinator\].*summonTraitRegistry"));
            PrepareSynergies(synergyCoordinator);

            // summonTraitMap 비어 있고 SummonTrait 활성화 없음. SummonerEffect 만 등록.
            Assert.That(GetTraitMap(synergyCoordinator).Count, Is.EqualTo(0));
            Assert.That(synergyCoordinator.SynergyActivations.ContainsKey(summonerEffect), Is.True);
            foreach (var kv in synergyCoordinator.SynergyActivations)
            {
                Assert.That(kv.Key.SynergyType, Is.Not.EqualTo(SynergyType.SummonTrait),
                    "registry 미연결 시 SummonTrait 활성화는 등록되지 않아야 함");
            }
        }

        [Test]
        public void PrepareSynergies_EmptyTraitPool_LogsErrorAndKeepsSummonerEffect()
        {
            var summonerEffect = CreateSummonerEffect();
            CreateBattleEntry(new[] { CreateSummoner(1, new[] { CreateUnit(1) }, summonerEffect) });
            var synergyCoordinator = CreateSynergyCoordinatorInScene(CreateRegistry(new SynergyAsset[0]));

            LogAssert.Expect(LogType.Error, new Regex(@"\[SynergyCoordinator\].*특성 풀"));
            PrepareSynergies(synergyCoordinator);

            Assert.That(synergyCoordinator.SynergyActivations.Keys, Is.EquivalentTo(new[] { summonerEffect }));
        }

        // ── DoD-S7: Factory routing ──

        [Test]
        public void Test_TC501_Factory_Routes_SummonTraitType_To_CountOnlySynergy()
        {
            var trait = CreateTrait();

            ISynergyBehavior behavior = new SynergyFactory().CreateBehavior(trait.CreateDefinition());

            Assert.That(behavior, Is.InstanceOf<CountOnlySynergy>());
        }

        [Test]
        public void Test_TC502_Factory_Routes_SummonerEffect_To_Own_Behavior()
        {
            var effect = CreateSummonerEffect(SynergyId.Bruiser);

            ISynergyBehavior behavior = new SynergyFactory().CreateBehavior(effect.CreateDefinition());

            Assert.That(behavior.GetType().Name, Is.EqualTo("BruiserSynergy"),
                "동작 키 Bruiser → BruiserSynergy");
        }

        // ── DoD-S7: 특성은 효과를 걸지 않는다 ──

        [Test]
        public void Test_TC601_SummonTrait_Creates_No_Effect()
        {
            var behavior = SynergyTestExtensions.CreateBehavior("SummonTrait");

            Assert.That(behavior.TryCreateEffect(null, isHolder: true, out var holderEffect), Is.False);
            Assert.That(behavior.TryCreateEffect(null, isHolder: false, out var otherEffect), Is.False);
            Assert.That(holderEffect, Is.Null);
            Assert.That(otherEffect, Is.Null);
        }

        /// <summary>테스트용 SummonedUnit stub.</summary>
        private class StubSummonedUnit : SummonedUnit { }
    }
}
