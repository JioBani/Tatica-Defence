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
using Tests.Editor;
using UnityEngine;

namespace Tatica.Tests.Editor.Summoners.Shurima
{
    /// <summary>비전 마법사와 다른 소환수가 배치에 따라 서로 다른 공격력을 받는지 검증한다.</summary>
    public class ArcanistSynergyTests
    {
        private SynergyAsset _definition;
        private SynergyActivation _activation;
        private SynergyBinder _binder;
        private EventBus _events;

        private SummonedUnit _arcanistSummonedUnit;
        private SummonedUnit _nonArcanistSummonedUnit;
        private GameObject _arcanistGo;
        private GameObject _nonArcanistGo;

        private readonly List<ScriptableObject> _createdAssets = new();

        private const float Tier1SpellPower = 15f;
        private const float Tier1ArcanistSpellPower = 25f;
        private const float BaseAttack = 10f;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();
            _createdAssets.Add(_definition);

            var constants1 = new SerializableDictionary<string, float>();
            constants1["spellPower"] = Tier1SpellPower;
            constants1["arcanistSpellPower"] = Tier1ArcanistSpellPower;

            var tiers = new List<SynergyTier>
            {
                CreateTier(1, 1, constants1),
            };
            SetTiers(_definition, tiers);
            _activation = new SynergyActivation(_definition);

            _arcanistGo = new GameObject("ArcanistUnit");
            _arcanistSummonedUnit = CreateSummonedUnitWithSynergy(_arcanistGo, _definition, unitId: 1);
            _arcanistSummonedUnit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.Attack, BaseAttack)));

            _nonArcanistGo = new GameObject("NonArcanistUnit");
            _nonArcanistSummonedUnit = CreateSummonedUnitWithSynergy(_nonArcanistGo, synergy: null, unitId: 2);
            _nonArcanistSummonedUnit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.Attack, BaseAttack)));

            _events = new EventBus();
            _binder = new SynergyBinder(
                new[] { _activation.CreateController("Arcanist") }, new SynergyFactory(), _events);
        }

        [TearDown]
        public void TearDown()
        {
            _binder.Dispose();
            Object.DestroyImmediate(_arcanistGo);
            Object.DestroyImmediate(_nonArcanistGo);

            foreach (ScriptableObject asset in _createdAssets)
            {
                Object.DestroyImmediate(asset);
            }
            _createdAssets.Clear();
        }

        // ── 시너지 보유 SummonedUnit가 전장 진입 시 ArcanistSSE가 적용된다 ──

        [Test]
        public void PlacementChanged_Battlefield_AppliesSSEToSynergySummonedUnit()
        {
            PublishPlacement(_arcanistSummonedUnit, Placement.Battlefield);

            float expected = BaseAttack + Tier1ArcanistSpellPower;
            Assert.AreEqual(expected, _arcanistSummonedUnit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        // ── 비보유 SummonedUnit가 전장 진입 시 SpellPowerEffect가 적용된다 ──

        [Test]
        public void PlacementChanged_Battlefield_AppliesSpellPowerToNonSynergySummonedUnit()
        {
            // 시너지 활성화를 위해 arcanist가 먼저 진입
            PublishPlacement(_arcanistSummonedUnit, Placement.Battlefield);
            PublishPlacement(_nonArcanistSummonedUnit, Placement.Battlefield);

            float expected = BaseAttack + Tier1SpellPower;
            Assert.AreEqual(expected, _nonArcanistSummonedUnit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        // ── 시너지가 켜지기 전부터 전장에 있던 비보유 SummonedUnit도 SpellPowerEffect를 받는다 ──

        [Test]
        public void TierActivated_NonSynergySummonedUnitAlreadyDeployed_AppliesSpellPower()
        {
            PublishPlacement(_nonArcanistSummonedUnit, Placement.Battlefield);
            Assert.AreEqual(BaseAttack, _nonArcanistSummonedUnit.StatSheet.Attack.CurrentValue, 0.01f);

            PublishPlacement(_arcanistSummonedUnit, Placement.Battlefield);

            Assert.AreEqual(BaseAttack + Tier1SpellPower, _nonArcanistSummonedUnit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        // ── 비보유 SummonedUnit가 퇴장 시 SpellPowerEffect가 해제된다 ──

        [Test]
        public void PlacementChanged_Bench_RemovesSpellPowerFromNonSynergySummonedUnit()
        {
            PublishPlacement(_arcanistSummonedUnit, Placement.Battlefield);
            PublishPlacement(_nonArcanistSummonedUnit, Placement.Battlefield);

            PublishPlacement(_nonArcanistSummonedUnit, Placement.Bench);

            Assert.AreEqual(BaseAttack, _nonArcanistSummonedUnit.StatSheet.Attack.CurrentValue, 0.01f);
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

            // UnitAsset 설정
            var unitDef = ScriptableObject.CreateInstance<UnitAsset>();
            _createdAssets.Add(unitDef);
            SetPrivateField(unitDef, "id", unitId);
            summonedUnit.AssignSpawnId(unitId);
            if (synergy != null)
            {
                // 전장에서는 소환할 때 편성에서 정한 시너지를 이렇게 넣는다.
                summonedUnit.SetSynergies(new[] { synergy });
            }

            // UnitLoadoutAsset 설정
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

        /// <summary>테스트용 SummonedUnit stub. OnEnable 등 Unity 콜백을 비활성화한다.</summary>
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
