using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units;
using Tatica.Shared.Infrastructure;
using Tatica.Tests.Editor.Battle.Units;
using Tests.Editor;
using UnityEngine;

namespace Tatica.Tests.Editor.Summoners.Bilgewater
{
    /// <summary>총잡이의 공격력 비율 적용/갱신/해제와 4회 적중 추가 피해를 검증한다.</summary>
    public class GunslingerEffectTests
    {
        private SpawnedUnits _units;
        private SynergyAsset _definition;
        private SynergyActivation _activation;
        private Unit _unit;
        private GameObject _gameObject;

        private const float Tier1AttackPercent = 0.22f;
        private const float Tier1ExtraDamage = 100f;
        private const float Tier2AttackPercent = 0.40f;
        private const float Tier2ExtraDamage = 200f;
        private const float BaseAttack = 50f;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();

            var constants1 = new SerializableDictionary<string, float>();
            constants1["attackPercent"] = Tier1AttackPercent;
            constants1["extraDamage"] = Tier1ExtraDamage;
            var constants2 = new SerializableDictionary<string, float>();
            constants2["attackPercent"] = Tier2AttackPercent;
            constants2["extraDamage"] = Tier2ExtraDamage;

            var tiers = new List<SynergyTier>
            {
                CreateTier(1, 2, constants1),
                CreateTier(2, 4, constants2),
            };
            SetTiers(_definition, tiers);
            _activation = new SynergyActivation(_definition);

            _units = new SpawnedUnits();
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

        // ── 공격력 % 버프 ──

        [Test]
        public void OnSynergyActivated_AppliesAttackPercentModifier()
        {
            _activation.Recalculate(2);
            CreateAndApplyEffect();

            float expected = BaseAttack * (1f + Tier1AttackPercent);
            Assert.AreEqual(expected, _unit.StatSheet.Attack.CurrentValue, 0.1f);
        }

        [Test]
        public void OnSynergyTierChanged_UpdatesAttackPercentModifier()
        {
            _activation.Recalculate(2);
            CreateAndApplyEffect();

            _activation.Recalculate(4);

            float expected = BaseAttack * (1f + Tier2AttackPercent);
            Assert.AreEqual(expected, _unit.StatSheet.Attack.CurrentValue, 0.1f);
        }

        [Test]
        public void OnSynergyDeactivated_RemovesModifier()
        {
            _activation.Recalculate(2);
            CreateAndApplyEffect();

            _activation.Recalculate(0);

            Assert.AreEqual(BaseAttack, _unit.StatSheet.Attack.CurrentValue, 0.1f);
        }

        [Test]
        public void OnRemove_RemovesModifier()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            effect.OnRemove();

            Assert.AreEqual(BaseAttack, _unit.StatSheet.Attack.CurrentValue, 0.1f);
        }

        // ── 4회 공격 추가 피해 ──

        [Test]
        public void OnAttackHit_Before4thHit_NoDamage()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            var victim = CreateVictim(100f);

            PublishHits(effect, victim, 3);

            Assert.AreEqual(100f, victim.Unit.StatSheet.Health.Value, 0.1f);
        }

        [Test]
        public void OnAttackHit_On4thHit_DealsExtraDamage()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            var victim = CreateVictim(500f);

            PublishHits(effect, victim, 4);

            Assert.AreEqual(500f - Tier1ExtraDamage, victim.Unit.StatSheet.Health.Value, 0.1f);
        }

        [Test]
        public void OnSynergyDeactivated_ResetsAttackCount()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            var victim = CreateVictim(500f);

            // 3회 공격 후 비활성화
            PublishHits(effect, victim, 3);
            _activation.Recalculate(0);

            // 재활성화 후 4회 공격해야 추가 피해
            _activation.Recalculate(2);
            PublishHits(effect, victim, 3);

            Assert.AreEqual(500f, victim.Unit.StatSheet.Health.Value, 0.1f,
                "비활성화로 카운트 리셋 → 3회 공격에는 추가 피해 없음");

            PublishHits(effect, victim, 1);

            Assert.AreEqual(500f - Tier1ExtraDamage, victim.Unit.StatSheet.Health.Value, 0.1f, "다시 켜진 뒤 4회째");
        }

        [Test]
        public void OnSynergyTierChanged_KeepsAttackCount()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            var victim = CreateVictim(500f);
            PublishHits(effect, victim, 3);

            _activation.Recalculate(4);
            PublishHits(effect, victim, 1);

            Assert.That(victim.Unit.StatSheet.Health.Value, Is.EqualTo(500f - Tier2ExtraDamage));
        }

        // ── 헬퍼 ──

        private static void PublishHits(SynergyStatusEffect effect, Victim victim, int count)
        {
            var reactions = new EffectReactionQueue(() => BattleAttempt.None);
            for (int i = 0; i < count; i++)
            {
                reactions.PublishHit(victim, effect);
            }
        }

        private SynergyStatusEffect CreateAndApplyEffect()
        {
            SynergyStatusEffect effect = _activation.CreateEffect("Gunslinger", _unit, units: _units);
            effect.OnApply(new StatusEffectContext());
            return effect;
        }

        /// <summary>테스트용 Victim을 생성한다.</summary>
        private Victim CreateVictim(float maxHealth)
        {
            var victimGo = new GameObject("Victim");
            victimGo.AddComponent<UnitFlowFactory>();
            var victimUnit = victimGo.AddComponent<StubUnit>();
            victimUnit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, maxHealth)));
            var victim = victimGo.AddComponent<Victim>();
            SetVictimUnit(victim, victimUnit);
            victimUnit.AssignSpawnId(2);
            _units.Add(victimUnit.SpawnId, victimUnit);
            return victim;
        }

        /// <summary>리플렉션으로 Victim.unit 필드를 설정한다.</summary>
        private static void SetVictimUnit(Victim victim, Unit unit)
        {
            var field = typeof(Victim).GetField("unit", BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(victim, unit);
        }

        /// <summary>테스트용 Unit stub.</summary>
        private class StubUnit : Unit
        {
            protected override void Awake() { }
        }

        /// <summary>리플렉션으로 SynergyTier를 생성한다.</summary>
        private static SynergyTier CreateTier(int tierLevel, int requiredCount,
            SerializableDictionary<string, float> constants)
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
