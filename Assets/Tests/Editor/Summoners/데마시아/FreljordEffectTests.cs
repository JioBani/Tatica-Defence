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

namespace Tatica.Tests.Editor.Summoners.Demacia
{
    /// <summary>프렐요드의 둔화 적용/갱신/해제를 검증한다. 적중은 훅 연결 없이 반응 대기열에 직접 알린다.</summary>
    public class FreljordEffectTests
    {
        private SynergyAsset _definition;
        private SynergyActivation _activation;

        private Unit _attackerUnit;
        private GameObject _attackerGo;

        private Unit _victimUnit;
        private Victim _victim;
        private StatusEffectController _victimStatusEffectController;
        private GameObject _victimGo;

        private EffectReactionQueue _reactions;

        private const float Tier1SlowPercent = 0.2f;
        private const float Tier2SlowPercent = 0.35f;
        private const float SlowDuration = 3f;
        private const float BaseMoveSpeed = 5f;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();

            var tiers = new List<SynergyTier>
            {
                CreateTier(1, 2, CreateConstants(Tier1SlowPercent, SlowDuration)),
                CreateTier(2, 4, CreateConstants(Tier2SlowPercent, SlowDuration)),
            };
            SetTiers(_definition, tiers);
            _activation = new SynergyActivation(_definition);

            // 공격자 유닛 (SSE 부여 대상)
            _attackerGo = new GameObject("AttackerUnit");
            _attackerGo.AddComponent<UnitFlowFactory>();
            _attackerUnit = _attackerGo.AddComponent<StubUnit>();

            // 피해자 유닛 (둔화 적용 대상)
            _victimGo = new GameObject("VictimUnit");
            _victimGo.AddComponent<UnitFlowFactory>();
            _victimUnit = _victimGo.AddComponent<StubUnit>();
            _victimUnit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MoveSpeed, BaseMoveSpeed)));

            _victimStatusEffectController = _victimGo.AddComponent<StatusEffectController>();
            SetPrivateField(_victimUnit, "statusEffectController", _victimStatusEffectController);

            _victim = _victimGo.AddComponent<Victim>();
            SetPrivateField(_victim, "unit", _victimUnit);
            _victimUnit.AssignSpawnId(2);

            _reactions = new EffectReactionQueue(() => BattleAttempt.None);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_attackerGo);
            Object.DestroyImmediate(_victimGo);
            Object.DestroyImmediate(_definition);
        }

        // ── 적중 시 victim의 MoveSpeed에 둔화 수정자 적용 ──

        [Test]
        public void OnAttackHit_AppliesSlowToVictimMoveSpeed()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _reactions.PublishHit(_victim, effect);

            float expected = BaseMoveSpeed * (1f - Tier1SlowPercent);
            Assert.AreEqual(expected, _victimUnit.StatSheet.MoveSpeed.CurrentValue, 0.01f);
        }

        // ── 동일 대상 재적중 시 리프레시 (수정자 중복 없음) ──

        [Test]
        public void OnAttackHit_SameVictimTwice_DoesNotStackSlow()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _reactions.PublishHit(_victim, effect);
            _reactions.PublishHit(_victim, effect);

            float expected = BaseMoveSpeed * (1f - Tier1SlowPercent);
            Assert.AreEqual(expected, _victimUnit.StatSheet.MoveSpeed.CurrentValue, 0.01f);
        }

        // ── 비활성화 시 모든 둔화 제거 ──

        [Test]
        public void OnSynergyDeactivated_RemovesAllSlows()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            _reactions.PublishHit(_victim, effect);

            _activation.Recalculate(0);

            Assert.AreEqual(BaseMoveSpeed, _victimUnit.StatSheet.MoveSpeed.CurrentValue, 0.01f);
        }

        // ── 티어 변경 후 활성 둔화의 수치가 갱신됨 ──

        [Test]
        public void OnSynergyTierChanged_UpdatesActiveSlowPercent()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            _reactions.PublishHit(_victim, effect);

            _activation.Recalculate(4);

            float expected = BaseMoveSpeed * (1f - Tier2SlowPercent);
            Assert.AreEqual(expected, _victimUnit.StatSheet.MoveSpeed.CurrentValue, 0.01f);
        }

        /// <summary>끝난 둔화가 티어 변경으로 되살아나면 걷을 시점이 없어 계속 느려진다.</summary>
        [Test]
        public void OnSynergyTierChanged_ExpiredSlow_IsNotAppliedAgain()
        {
            // 지속시간을 0으로 두어 첫 갱신에서 만료되게 한다.
            SetTiers(_definition, new List<SynergyTier>
            {
                CreateTier(1, 2, CreateConstants(Tier1SlowPercent, 0f)),
                CreateTier(2, 4, CreateConstants(Tier2SlowPercent, 0f)),
            });
            _activation = new SynergyActivation(_definition);
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            _reactions.PublishHit(_victim, effect);
            Assert.That(_victimUnit.StatSheet.MoveSpeed.CurrentValue, Is.LessThan(BaseMoveSpeed));
            typeof(StatusEffectController).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(_victimStatusEffectController, null);
            Assert.That(_victimUnit.StatSheet.MoveSpeed.CurrentValue, Is.EqualTo(BaseMoveSpeed));

            _activation.Recalculate(4);

            Assert.That(_victimUnit.StatSheet.MoveSpeed.CurrentValue, Is.EqualTo(BaseMoveSpeed));
        }

        /// <summary>만료 전에 풀로 돌아간 대상을 계속 추적하면, 다시 꺼낸 유닛을 때려도 둔화가 붙지 않는다.</summary>
        [Test]
        public void OnAttackHit_VictimRespawned_AppliesSlowAgain()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            _reactions.PublishHit(_victim, effect);
            ReturnVictimToPool();
            Assert.That(_victimUnit.StatSheet.MoveSpeed.CurrentValue, Is.EqualTo(BaseMoveSpeed), "반환할 때 걷힌다.");
            _victimUnit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MoveSpeed, BaseMoveSpeed)));

            _reactions.PublishHit(_victim, effect);

            Assert.That(_victimUnit.StatSheet.MoveSpeed.CurrentValue,
                Is.EqualTo(BaseMoveSpeed * (1f - Tier1SlowPercent)).Within(0.01f));
        }

        [Test]
        public void OnSynergyTierChanged_VictimRespawned_DoesNotRestoreOldSlow()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            _reactions.PublishHit(_victim, effect);
            ReturnVictimToPool();
            _victimUnit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MoveSpeed, BaseMoveSpeed)));

            _activation.Recalculate(4);

            Assert.That(_victimUnit.StatSheet.MoveSpeed.CurrentValue, Is.EqualTo(BaseMoveSpeed));
        }

        // ── 티어 변경 후 새 적중 시 새 수치 적용 ──

        [Test]
        public void OnSynergyTierChanged_NewHitUsesNewPercent()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();

            _activation.Recalculate(4);

            // 티어 변경 후 첫 적중
            _reactions.PublishHit(_victim, effect);

            float expected = BaseMoveSpeed * (1f - Tier2SlowPercent);
            Assert.AreEqual(expected, _victimUnit.StatSheet.MoveSpeed.CurrentValue, 0.01f);
        }

        // ── OnRemove 시 모든 둔화 제거 (안전장치) ──

        [Test]
        public void OnRemove_RemovesAllSlows()
        {
            _activation.Recalculate(2);
            var effect = CreateAndApplyEffect();
            _reactions.PublishHit(_victim, effect);

            effect.OnRemove();

            Assert.AreEqual(BaseMoveSpeed, _victimUnit.StatSheet.MoveSpeed.CurrentValue, 0.01f);
        }

        // ── 비활성 상태에서 Apply 시 적중해도 둔화 미적용 ──

        [Test]
        public void OnAttackHit_WhenInactive_DoesNotApplySlow()
        {
            var effect = CreateAndApplyEffect();

            _reactions.PublishHit(_victim, effect);

            Assert.AreEqual(BaseMoveSpeed, _victimUnit.StatSheet.MoveSpeed.CurrentValue, 0.01f);
        }

        // ── 헬퍼 ──

        private SynergyStatusEffect CreateAndApplyEffect()
        {
            var units = new SpawnedUnits();
            units.Add(_victimUnit.SpawnId, _victimUnit);
            SynergyStatusEffect effect = _activation.CreateEffect("Freljord", _attackerUnit, units: units);
            effect.OnApply(new StatusEffectContext());
            return effect;
        }

        /// <summary>편집 모드에서는 OnDisable이 불리지 않으므로 풀 반환 때의 호출을 직접 재현한다.</summary>
        private void ReturnVictimToPool()
        {
            typeof(StatusEffectController).GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(_victimStatusEffectController, null);
        }

        /// <summary>테스트용 Unit stub. Awake 호출 없이 StatSheet만 사용한다.</summary>
        private class StubUnit : Unit { }

        /// <summary>리플렉션으로 private 필드를 설정한다. 부모 클래스 필드도 탐색한다.</summary>
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var type = target.GetType();
            while (type != null)
            {
                var field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
                type = type.BaseType;
            }
        }

        private static SerializableDictionary<string, float> CreateConstants(float slowPercent, float slowDuration)
        {
            return new SerializableDictionary<string, float>
            {
                ["slowPercent"] = slowPercent,
                ["slowDuration"] = slowDuration,
            };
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
