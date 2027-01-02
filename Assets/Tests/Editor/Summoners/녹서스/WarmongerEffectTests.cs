using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units;
using Tatica.Shared.Infrastructure;
using Tatica.Tests.Editor.Battle.Units;
using Tests.Editor;
using UnityEngine;

namespace Tatica.Tests.Editor.Summoners.Noxus
{
    /// <summary>전쟁기계의 체력에 따른 방어력 적용/갱신/해제와 다운될 때의 회복 대상을 검증한다.</summary>
    public class WarmongerEffectTests
    {
        private SynergyAsset _definition;
        private SynergyActivation _activation;
        private Unit _unit;
        private GameObject _gameObject;

        private const float Tier1LowReduction = 0.18f;
        private const float Tier1HighReduction = 0.25f;
        private const float Tier2LowReduction = 0.20f;
        private const float Tier2HighReduction = 0.30f;
        private const float HealPercent = 0.05f;
        private const float BaseMaxHealth = 100f;
        private const float BaseDamageReduction = 0f;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();

            var constants1 = new SerializableDictionary<string, float>();
            constants1["lowDamageReduction"] = Tier1LowReduction;
            constants1["highDamageReduction"] = Tier1HighReduction;
            constants1["healPercent"] = HealPercent;
            var constants2 = new SerializableDictionary<string, float>();
            constants2["lowDamageReduction"] = Tier2LowReduction;
            constants2["highDamageReduction"] = Tier2HighReduction;
            constants2["healPercent"] = HealPercent;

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
            _unit.StatSheet.Initialize(TestStatTables.Create(
                (UnitStatKind.MaxHealth, BaseMaxHealth), (UnitStatKind.Defense, BaseDamageReduction)));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            Object.DestroyImmediate(_definition);
        }

        // ── 체력 50% 이상에서 highDamageReduction 적용 ──

        [Test]
        public void OnSynergyActivated_FullHealth_AppliesHighReduction()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            Assert.AreEqual(Tier1HighReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── 체력 50% 미만에서 lowDamageReduction 적용 ──

        [Test]
        public void OnSynergyActivated_LowHealth_AppliesLowReduction()
        {
            _unit.StatSheet.TakeDamage(BaseMaxHealth * 0.7f);
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            Assert.AreEqual(Tier1LowReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── 체력 변화로 임계값 하향 교차 시 수정자 전환 ──

        [Test]
        public void OnHealthChanged_CrossesBelow50Percent_SwitchesToLowReduction()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _unit.StatSheet.TakeDamage(BaseMaxHealth * 0.6f);

            Assert.AreEqual(Tier1LowReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── 체력 변화로 임계값 상향 교차 시 수정자 전환 ──

        [Test]
        public void OnHealthChanged_CrossesAbove50Percent_SwitchesToHighReduction()
        {
            _unit.StatSheet.TakeDamage(BaseMaxHealth * 0.7f);
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _unit.StatSheet.Heal(BaseMaxHealth * 0.3f);

            Assert.AreEqual(Tier1HighReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── 임계값 내 체력 변화 시 수정자 유지 ──

        [Test]
        public void OnHealthChanged_StaysAbove50Percent_KeepsHighReduction()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _unit.StatSheet.TakeDamage(BaseMaxHealth * 0.3f);

            Assert.AreEqual(Tier1HighReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── 최대 체력만 변할 때 임계값 재평가 ──

        /// <summary>현재 체력이 그대로여도 최대 체력이 바뀌면 비율이 50%를 넘나든다.</summary>
        [Test]
        public void OnMaxHealthChanged_HealthUnchanged_ReevaluatesThreshold()
        {
            _unit.StatSheet.TakeDamage(BaseMaxHealth * 0.4f);
            _activation.Recalculate(2);
            CreateAndApplyEffect();
            var source = new StatModifierSource();

            _unit.StatSheet.SetModifier(UnitStatKind.MaxHealth, source, StatModifierType.Percent, 1f);

            Assert.That(_unit.StatSheet.Health.Value, Is.EqualTo(BaseMaxHealth * 0.6f).Within(0.01f), "시험 전제: 현재 체력은 그대로");
            Assert.That(_unit.StatSheet.Defense.CurrentValue, Is.EqualTo(Tier1LowReduction).Within(0.001f));

            _unit.StatSheet.RemoveModifiers(source);

            Assert.That(_unit.StatSheet.Defense.CurrentValue, Is.EqualTo(Tier1HighReduction).Within(0.001f));
        }

        [Test]
        public void OnMaxHealthChanged_AfterRemove_DoesNotRestoreModifier()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            effect.OnRemove();

            _unit.StatSheet.TakeDamage(BaseMaxHealth * 0.4f);
            _unit.StatSheet.SetModifier(UnitStatKind.MaxHealth, new StatModifierSource(), StatModifierType.Percent, 1f);

            Assert.That(_unit.StatSheet.Defense.CurrentValue, Is.EqualTo(BaseDamageReduction));
        }

        // ── 다운 시 회복 대상 ──

        /// <summary>회복 대상은 유닛 에셋이 아니라 이번 판에 배정된 시너지와 실제 배치로 고른다.</summary>
        [Test]
        public void OnDowned_HealsOtherDeployedHoldersOnly()
        {
            SummonedUnitRoster roster = _gameObject.AddComponent<SummonedUnitRoster>();
            SummonedUnit downed = CreateSummonedUnit(1, Placement.Battlefield, isHolder: true);
            SummonedUnit ally = CreateSummonedUnit(2, Placement.Battlefield, isHolder: true);
            SummonedUnit other = CreateSummonedUnit(3, Placement.Battlefield, isHolder: false);
            SummonedUnit benched = CreateSummonedUnit(4, Placement.Bench, isHolder: true);
            typeof(SummonedUnitRoster).GetField("units", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(roster, new List<SummonedUnit> { downed, ally, other, benched });
            _activation.Recalculate(2);
            var units = new SpawnedUnits();
            foreach (SummonedUnit summonedUnit in new[] { downed, ally, other, benched })
            {
                units.Add(summonedUnit.SpawnId, summonedUnit);
            }
            SynergyStatusEffect effect = _activation.CreateEffect("Warmonger", downed, units: units, roster: roster);
            effect.OnApply(new StatusEffectContext());
            var reactions = new EffectReactionQueue(() => BattleAttempt.None);

            Publish(UnitActionState.Attack, isEntered: true);
            Publish(UnitActionState.Downed, isEntered: false);
            Assert.That(ally.StatSheet.Health.Value, Is.EqualTo(BaseMaxHealth / 2), "다운에 들어갈 때만 회복한다.");

            Publish(UnitActionState.Downed, isEntered: true);

            Assert.That(ally.StatSheet.Health.Value, Is.EqualTo(BaseMaxHealth / 2 + BaseMaxHealth * HealPercent).Within(0.01f));
            Assert.That(downed.StatSheet.Health.Value, Is.EqualTo(BaseMaxHealth / 2), "자신");
            Assert.That(other.StatSheet.Health.Value, Is.EqualTo(BaseMaxHealth / 2), "시너지가 없는 소환수");
            Assert.That(benched.StatSheet.Health.Value, Is.EqualTo(BaseMaxHealth / 2), "대기석 소환수");

            void Publish(UnitActionState state, bool isEntered)
            {
                reactions.Publish<UnitStateChange>(
                    new[] { effect.FindReaction<UnitStateChange>() }, new UnitStateChange(downed.SpawnId, state, isEntered));
            }
        }

        /// <summary>다운이 확정되면 회복하는 도중에 효과가 걷혀도 나머지 소환수까지 회복한다.</summary>
        [Test]
        public void OnDowned_EffectRemovedWhileHealing_HealsRemainingHolders()
        {
            SummonedUnitRoster roster = _gameObject.AddComponent<SummonedUnitRoster>();
            SummonedUnit downed = CreateSummonedUnit(1, Placement.Battlefield, isHolder: true);
            SummonedUnit first = CreateSummonedUnit(2, Placement.Battlefield, isHolder: true);
            SummonedUnit second = CreateSummonedUnit(3, Placement.Battlefield, isHolder: true);
            typeof(SummonedUnitRoster).GetField("units", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(roster, new List<SummonedUnit> { downed, first, second });
            _activation.Recalculate(2);
            var units = new SpawnedUnits();
            foreach (SummonedUnit summonedUnit in new[] { downed, first, second })
            {
                units.Add(summonedUnit.SpawnId, summonedUnit);
            }
            SynergyStatusEffect effect = _activation.CreateEffect("Warmonger", downed, units: units, roster: roster);
            effect.OnApply(new StatusEffectContext());
            var active = new List<IEffectReaction<UnitStateChange>> { effect.FindReaction<UnitStateChange>() };
            first.StatSheet.Health.OnChange += _ => active.Clear();

            new EffectReactionQueue(() => BattleAttempt.None).Publish<UnitStateChange>(
                active, new UnitStateChange(downed.SpawnId, UnitActionState.Downed, true));

            Assert.That(active, Is.Empty, "시험 전제: 첫 회복 때 효과가 걷힘");
            Assert.That(second.StatSheet.Health.Value, Is.EqualTo(BaseMaxHealth / 2 + BaseMaxHealth * HealPercent).Within(0.01f));
        }

        // ── 티어 변경 시 수정자 값 갱신 ──

        [Test]
        public void OnSynergyTierChanged_UpdatesModifierValue()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _activation.Recalculate(4);

            Assert.AreEqual(Tier2HighReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── 비활성화 시 수정자 제거 ──

        [Test]
        public void OnSynergyDeactivated_RemovesModifier()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _activation.Recalculate(0);

            Assert.AreEqual(BaseDamageReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── OnRemove 시 수정자 제거 (안전장치) ──

        [Test]
        public void OnRemove_RemovesModifier()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            effect.OnRemove();

            Assert.AreEqual(BaseDamageReduction, _unit.StatSheet.Defense.CurrentValue, 0.01f);
        }

        // ── 헬퍼 ──

        /// <summary>체력이 절반인 소환수를 만든다. _gameObject의 자식이므로 함께 정리된다.</summary>
        private SummonedUnit CreateSummonedUnit(long spawnId, Placement placement, bool isHolder)
        {
            var root = new GameObject($"SummonedUnit({spawnId})");
            root.transform.SetParent(_gameObject.transform);
            root.AddComponent<UnitFlowFactory>();
            SummonedUnit summonedUnit = root.AddComponent<SummonedUnit>();
            summonedUnit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, BaseMaxHealth)));
            summonedUnit.StatSheet.TakeDamage(BaseMaxHealth / 2);
            summonedUnit.AssignSpawnId(spawnId);
            typeof(SummonedUnit).GetProperty(nameof(SummonedUnit.Placement)).SetValue(summonedUnit, placement);
            summonedUnit.SetSynergies(isHolder ? new[] { _definition } : new SynergyAsset[0]);
            return summonedUnit;
        }

        /// <summary>방어력만 시험할 때 쓴다. 소환수 명단이 없어 다운 회복은 시험할 수 없다.</summary>
        private SynergyStatusEffect CreateAndApplyEffect()
        {
            SynergyStatusEffect effect = _activation.CreateEffect("Warmonger", _unit);
            effect.OnApply(new StatusEffectContext());
            return effect;
        }

        /// <summary>테스트용 Unit stub. Awake의 healthBar 구독을 방지한다.</summary>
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
