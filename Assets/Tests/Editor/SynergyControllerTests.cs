using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using Tatica.Tests.Editor.Battle.Units;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>
    /// SynergyController 기본 동작을 검증한다.
    /// 효과가 단순한 난동꾼으로 진입/퇴장/판매 시나리오를 테스트한다.
    /// </summary>
    public class SynergyControllerTests
    {
        private SynergyAsset _definition;
        private SynergyActivation _activation;
        private SynergyBinder _binder;
        private EventBus _events;

        private SummonedUnit _summonedUnit1;
        private SummonedUnit _summonedUnit2;
        private GameObject _go1;
        private GameObject _go2;

        private readonly List<ScriptableObject> _createdAssets = new();

        private const float Tier1HealthPercent = 0.25f;
        private const float BaseMaxHealth = 100f;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();
            _createdAssets.Add(_definition);

            var constants1 = new SerializableDictionary<string, float>();
            constants1["healthPercent"] = Tier1HealthPercent;

            var tiers = new List<SynergyTier>
            {
                CreateTier(1, 2, constants1),
            };
            SetTiers(_definition, tiers);
            _activation = new SynergyActivation(_definition);

            _go1 = new GameObject("BruiserUnit1");
            _summonedUnit1 = CreateSummonedUnitWithSynergy(_go1, _definition, unitId: 1);
            _summonedUnit1.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, BaseMaxHealth)));

            _go2 = new GameObject("BruiserUnit2");
            _summonedUnit2 = CreateSummonedUnitWithSynergy(_go2, _definition, unitId: 2);
            _summonedUnit2.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, BaseMaxHealth)));

            _events = new EventBus();
            _binder = new SynergyBinder(
                new[] { _activation.CreateController("Bruiser") }, new SynergyFactory(), _events);
        }

        [TearDown]
        public void TearDown()
        {
            _binder.Dispose();
            Object.DestroyImmediate(_go1);
            Object.DestroyImmediate(_go2);

            foreach (ScriptableObject asset in _createdAssets)
            {
                Object.DestroyImmediate(asset);
            }
            _createdAssets.Clear();
        }

        // ── 시너지 활성화: 2유닛 진입 시 SSE가 부여된다 ──

        [Test]
        public void TwoSummonedUnitsEnter_TierActivates_SSEApplied()
        {
            PublishPlacement(_summonedUnit1, Placement.Battlefield);
            PublishPlacement(_summonedUnit2, Placement.Battlefield);

            float expected = BaseMaxHealth * (1f + Tier1HealthPercent);
            Assert.AreEqual(expected, _summonedUnit1.StatSheet.MaxHealth.CurrentValue, 0.01f);
            Assert.AreEqual(expected, _summonedUnit2.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        // ── 시너지 활성 상태에서 유닛 퇴장 시 SSE가 해제된다 ──

        [Test]
        public void SummonedUnitLeavesWhileActive_SSERemoved_StatRestored()
        {
            PublishPlacement(_summonedUnit1, Placement.Battlefield);
            PublishPlacement(_summonedUnit2, Placement.Battlefield);

            PublishPlacement(_summonedUnit1, Placement.Bench);

            Assert.AreEqual(BaseMaxHealth, _summonedUnit1.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        // ── 남은 유닛으로 티어가 유지되어도 나간 유닛의 SSE만 해제된다 ──

        [Test]
        public void OneOfThreeLeaves_TierStaysActive_RemovesOnlyLeavingEffect()
        {
            var go3 = new GameObject("BruiserUnit3");
            SummonedUnit summonedUnit3 = CreateSummonedUnitWithSynergy(go3, _definition, unitId: 3);
            summonedUnit3.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, BaseMaxHealth)));
            PublishPlacement(_summonedUnit1, Placement.Battlefield);
            PublishPlacement(_summonedUnit2, Placement.Battlefield);
            PublishPlacement(summonedUnit3, Placement.Battlefield);

            PublishPlacement(_summonedUnit1, Placement.Bench);

            Assert.AreEqual(BaseMaxHealth, _summonedUnit1.StatSheet.MaxHealth.CurrentValue, 0.01f);
            Assert.AreEqual(BaseMaxHealth * (1f + Tier1HealthPercent), _summonedUnit2.StatSheet.MaxHealth.CurrentValue, 0.01f);

            Object.DestroyImmediate(go3);
        }

        // ── 판매(Despawn) 시 SSE가 해제된다 ──

        [Test]
        public void SummonedUnitDespawned_SSERemoved_StatRestored()
        {
            PublishPlacement(_summonedUnit1, Placement.Battlefield);
            PublishPlacement(_summonedUnit2, Placement.Battlefield);

            _events.Publish(new SummonedUnitRosterChanged(_summonedUnit1, SummonedUnitChanges.Despawn));

            Assert.AreEqual(BaseMaxHealth, _summonedUnit1.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        // ── 시너지 활성 상태에서 새 유닛 진입 시 SSE가 부여된다 ──

        [Test]
        public void NewSummonedUnitEntersWhileActive_SSEApplied()
        {
            // 3번째 SummonedUnit 생성
            var go3 = new GameObject("BruiserUnit3");
            SummonedUnit summonedUnit3 = CreateSummonedUnitWithSynergy(go3, _definition, unitId: 3);
            summonedUnit3.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, BaseMaxHealth)));

            // 2유닛으로 티어 활성화
            PublishPlacement(_summonedUnit1, Placement.Battlefield);
            PublishPlacement(_summonedUnit2, Placement.Battlefield);

            // 시너지 활성 상태에서 3번째 유닛 진입
            PublishPlacement(summonedUnit3, Placement.Battlefield);

            float expected = BaseMaxHealth * (1f + Tier1HealthPercent);
            Assert.AreEqual(expected, summonedUnit3.StatSheet.MaxHealth.CurrentValue, 0.01f);

            Object.DestroyImmediate(go3);
        }

        // ── 퇴장 후 재진입 시 SSE가 다시 부여된다 ──

        [Test]
        public void SummonedUnitLeavesAndReenters_SSEReapplied()
        {
            PublishPlacement(_summonedUnit1, Placement.Battlefield);
            PublishPlacement(_summonedUnit2, Placement.Battlefield);

            // 퇴장
            PublishPlacement(_summonedUnit1, Placement.Bench);
            Assert.AreEqual(BaseMaxHealth, _summonedUnit1.StatSheet.MaxHealth.CurrentValue, 0.01f);

            // 재진입
            PublishPlacement(_summonedUnit1, Placement.Battlefield);

            float expected = BaseMaxHealth * (1f + Tier1HealthPercent);
            Assert.AreEqual(expected, _summonedUnit1.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        // ── 헬퍼 ──

        private void PublishPlacement(SummonedUnit summonedUnit, Placement placement)
        {
            _events.Publish(new SummonedUnitPlacementChanged((summonedUnit, placement)));
        }

        /// <summary>SummonedUnit에 StatusEffectController와 UnitLoadoutAsset를 설정한다.</summary>
        private SummonedUnit CreateSummonedUnitWithSynergy(GameObject go, SynergyAsset synergy, int unitId)
        {
            go.AddComponent<UnitFlowFactory>();
            var sec = go.AddComponent<StatusEffectController>();
            var summonedUnit = go.AddComponent<StubSummonedUnit>();

            var secField = typeof(Unit)
                .GetField("statusEffectController", BindingFlags.NonPublic | BindingFlags.Instance);
            secField.SetValue(summonedUnit, sec);

            var unitDef = ScriptableObject.CreateInstance<UnitAsset>();
            _createdAssets.Add(unitDef);
            SetPrivateField(unitDef, "id", unitId);
            summonedUnit.AssignSpawnId(unitId);
            if (synergy != null)
            {
                // 전장에서는 소환할 때 편성에서 정한 시너지를 이렇게 넣는다.
                summonedUnit.SetSynergies(new[] { synergy });
            }

            var loadOut = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            _createdAssets.Add(loadOut);
            SetPrivateField(loadOut, "unit", unitDef);

            summonedUnit.Loadout = loadOut;

            return summonedUnit;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType()
                .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(target, value);
        }

        /// <summary>테스트용 SummonedUnit stub.</summary>
        private class StubSummonedUnit : SummonedUnit { }

        private static SynergyTier CreateTier(int tierLevel, int requiredCount, SerializableDictionary<string, float> constants)
        {
            var tier = new SynergyTier();
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            object boxed = tier;
            typeof(SynergyTier).GetField("tier", flags).SetValue(boxed, tierLevel);
            typeof(SynergyTier).GetField("requiredCount", flags).SetValue(boxed, requiredCount);
            typeof(SynergyTier).GetField("constants", flags).SetValue(boxed, constants);
            return (SynergyTier)boxed;
        }

        private static void SetTiers(SynergyAsset definition, List<SynergyTier> tiers)
        {
            var tiersField = typeof(SynergyAsset)
                .GetField("tiers", BindingFlags.NonPublic | BindingFlags.Instance);
            tiersField.SetValue(definition, tiers);
        }
    }
}
