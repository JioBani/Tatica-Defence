using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units;
using Tatica.Shared.Infrastructure;
using Tatica.Tests.Editor.Battle.Units;
using Tests.Editor;
using UnityEngine;

namespace Tatica.Tests.Editor.Synergies.Bruiser
{
    /// <summary>난동꾼이 받는 최대 체력의 적용/갱신/해제를 검증한다.</summary>
    public class BruiserSynergyTests
    {
        private SynergyAsset _definition;
        private SynergyActivation _activation;
        private Unit _unit;
        private GameObject _gameObject;

        private const float Tier1HealthPercent = 0.25f;
        private const float Tier2HealthPercent = 0.40f;
        private const float BaseMaxHealth = 100f;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();
            var constants1 = new SerializableDictionary<string, float>();
            constants1["healthPercent"] = Tier1HealthPercent;
            var constants2 = new SerializableDictionary<string, float>();
            constants2["healthPercent"] = Tier2HealthPercent;

            var tiers = new List<SynergyTier>
            {
                CreateTier(1, 2, constants1),
                CreateTier(2, 4, constants2),
            };
            SetTiers(_definition, tiers);
            _activation = new SynergyActivation(_definition);

            _gameObject = new GameObject("TestUnit");
            _gameObject.AddComponent<UnitFlowFactory>();
            _unit = _gameObject.AddComponent<StubUnit>();
            _unit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, BaseMaxHealth)));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            Object.DestroyImmediate(_definition);
        }

        // ── 활성화 시 MaxHealth에 % 수정자 적용 ──

        [Test]
        public void OnSynergyActivated_AddsPercentModifierToMaxHealth()
        {
            _activation.Recalculate(2); // 1티어 활성화
            var effect = _activation.CreateEffect("Bruiser", _unit);
            ApplyEffect(effect);

            float expected = BaseMaxHealth * (1f + Tier1HealthPercent);
            Assert.AreEqual(expected, _unit.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        // ── 티어 변경 시 수정자 값 갱신 ──

        [Test]
        public void OnSynergyTierChanged_UpdatesModifierValue()
        {
            _activation.Recalculate(2); // 1티어
            var effect = _activation.CreateEffect("Bruiser", _unit);
            ApplyEffect(effect);

            _activation.Recalculate(4); // 2티어로 변경

            float expected = BaseMaxHealth * (1f + Tier2HealthPercent);
            Assert.AreEqual(expected, _unit.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        [Test]
        public void OnSynergyTierChanged_FullHealth_KeepsCurrentHealth()
        {
            _activation.Recalculate(2);
            ApplyEffect(_activation.CreateEffect("Bruiser", _unit));
            _unit.StatSheet.RecoverFullHealth();

            _activation.Recalculate(4);

            // 1티어 수정자를 먼저 걷으면 최대 체력이 100으로 줄어 현재 체력도 깎인다.
            Assert.That(_unit.StatSheet.Health.Value, Is.EqualTo(125f));
        }

        [Test]
        public void OnSynergyTierChanged_TierWithoutValue_RemovesModifier()
        {
            SetTiers(_definition, new List<SynergyTier>
            {
                _definition.Tiers[0],
                CreateTier(2, 4, new SerializableDictionary<string, float>()),
            });
            _activation.Recalculate(2);
            ApplyEffect(_activation.CreateEffect("Bruiser", _unit));

            _activation.Recalculate(4);

            Assert.That(_unit.StatSheet.MaxHealth.CurrentValue, Is.EqualTo(BaseMaxHealth));
        }

        // ── 비활성화 시 수정자 제거 ──

        [Test]
        public void OnSynergyDeactivated_RemovesModifier()
        {
            _activation.Recalculate(2); // 1티어
            var effect = _activation.CreateEffect("Bruiser", _unit);
            ApplyEffect(effect);

            _activation.Recalculate(0); // 비활성화

            Assert.AreEqual(BaseMaxHealth, _unit.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        // ── OnRemove 시 수정자 제거 (안전장치) ──

        [Test]
        public void OnRemove_RemovesModifier()
        {
            _activation.Recalculate(2); // 1티어
            var effect = _activation.CreateEffect("Bruiser", _unit);
            ApplyEffect(effect);

            effect.OnRemove();

            Assert.AreEqual(BaseMaxHealth, _unit.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        // ── 비활성 상태에서 Apply 시 수정자 미적용 ──

        [Test]
        public void OnApply_WhenInactive_DoesNotAddModifier()
        {
            var effect = _activation.CreateEffect("Bruiser", _unit);
            ApplyEffect(effect);

            Assert.AreEqual(BaseMaxHealth, _unit.StatSheet.MaxHealth.CurrentValue, 0.01f);
        }

        private static void ApplyEffect(SynergyStatusEffect effect)
        {
            effect.OnApply(new StatusEffectContext());
        }

        /// <summary>테스트용 Unit stub. Awake 호출 없이 StatSheet만 사용한다.</summary>
        private class StubUnit : Unit { }

        /// <summary>리플렉션으로 SynergyTier를 생성한다.</summary>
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

        /// <summary>리플렉션으로 SynergyAsset의 tiers 필드를 설정한다.</summary>
        private static void SetTiers(SynergyAsset definition, List<SynergyTier> tiers)
        {
            var tiersField = typeof(SynergyAsset)
                .GetField("tiers", BindingFlags.NonPublic | BindingFlags.Instance);
            tiersField.SetValue(definition, tiers);
        }
    }
}
