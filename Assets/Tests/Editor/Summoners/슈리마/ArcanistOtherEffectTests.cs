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

namespace Tatica.Tests.Editor.Summoners.Shurima
{
    /// <summary>비전 마법사가 아닌 소환수가 받는 공격력의 적용/갱신/해제를 검증한다.</summary>
    public class ArcanistOtherEffectTests
    {
        private SynergyAsset _definition;
        private SynergyActivation _activation;
        private Unit _unit;
        private GameObject _gameObject;

        private const float Tier1SpellPower = 15f;
        private const float Tier2SpellPower = 20f;
        private const float BaseAttack = 10f;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();
            var constants1 = new SerializableDictionary<string, float>();
            constants1["spellPower"] = Tier1SpellPower;
            var constants2 = new SerializableDictionary<string, float>();
            constants2["spellPower"] = Tier2SpellPower;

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
            _unit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.Attack, BaseAttack)));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            Object.DestroyImmediate(_definition);
        }

        [Test]
        public void OnTierActivated_AddsFlatModifierToAttack()
        {
            _activation.Recalculate(2);
            var effect = _activation.CreateEffect("Arcanist", _unit, isHolder: false);
            ApplyEffect(effect);

            float expected = BaseAttack + Tier1SpellPower;
            Assert.AreEqual(expected, _unit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        [Test]
        public void OnTierChanged_UpdatesModifierValue()
        {
            _activation.Recalculate(2);
            var effect = _activation.CreateEffect("Arcanist", _unit, isHolder: false);
            ApplyEffect(effect);

            _activation.Recalculate(4);

            float expected = BaseAttack + Tier2SpellPower;
            Assert.AreEqual(expected, _unit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        [Test]
        public void OnTierDeactivated_RemovesModifier()
        {
            _activation.Recalculate(2);
            var effect = _activation.CreateEffect("Arcanist", _unit, isHolder: false);
            ApplyEffect(effect);

            _activation.Recalculate(0);

            Assert.AreEqual(BaseAttack, _unit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        [Test]
        public void OnRemove_RemovesModifier()
        {
            _activation.Recalculate(2);
            var effect = _activation.CreateEffect("Arcanist", _unit, isHolder: false);
            ApplyEffect(effect);

            effect.OnRemove();

            Assert.AreEqual(BaseAttack, _unit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        [Test]
        public void OnApply_WhenInactive_DoesNotAddModifier()
        {
            var effect = _activation.CreateEffect("Arcanist", _unit, isHolder: false);
            ApplyEffect(effect);

            Assert.AreEqual(BaseAttack, _unit.StatSheet.Attack.CurrentValue, 0.01f);
        }

        private static void ApplyEffect(SynergyStatusEffect effect)
        {
            effect.OnApply(new StatusEffectContext());
        }

        private class StubUnit : Unit { }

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