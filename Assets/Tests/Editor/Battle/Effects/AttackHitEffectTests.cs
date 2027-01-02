using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Effects.Infrastructure;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units;
using Tatica.Shared.Infrastructure;
using Tatica.Tests.Editor.Battle.Units;
using Tests.Editor;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Effects
{
    /// <summary>적중에 반응하는 실제 시너지 효과를 훅 연결까지 이어 추가 피해와 둔화의 순서, 출처, 수명을 검사한다.</summary>
    public class AttackHitEffectTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private const float MaxHealth = 1000f;
        private const float MoveSpeed = 5f;
        private const float HitDamage = 10f;
        private const float ExtraDamage = 100f;
        private const float SlowPercent = 0.2f;

        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        private FakeAttackSource _attacker;
        private StatusEffectController _attackerEffects;
        private Unit _victimUnit;
        private Victim _victim;
        private OnAttackHitHookProvider _provider;
        private SpawnedUnits _units;
        private List<AttackHit> _hits;
        private SynergyActivation _gunslinger;
        private SynergyActivation _freljord;

        [SetUp]
        public void SetUp()
        {
            GameObject attackerRoot = CreateRoot("Attacker");
            attackerRoot.AddComponent<UnitFlowFactory>();
            _attackerEffects = attackerRoot.AddComponent<StatusEffectController>();
            _attacker = attackerRoot.AddComponent<FakeAttackSource>();
            _attacker.Owner = attackerRoot.AddComponent<Unit>();
            _attacker.Owner.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.Attack, 50f)));
            _attacker.Owner.AssignSpawnId(1);

            GameObject victimRoot = CreateRoot("Victim");
            victimRoot.AddComponent<UnitFlowFactory>();
            _victimUnit = victimRoot.AddComponent<Unit>();
            SetField(typeof(Unit), _victimUnit, "statusEffectController", victimRoot.AddComponent<StatusEffectController>());
            _victimUnit.StatSheet.Initialize(TestStatTables.Create(
                (UnitStatKind.MaxHealth, MaxHealth), (UnitStatKind.MoveSpeed, MoveSpeed)));
            _victimUnit.AssignSpawnId(2);
            _victim = victimRoot.AddComponent<Victim>();
            SetField(typeof(Victim), _victim, "unit", _victimUnit);

            _units = new SpawnedUnits();
            _units.Add(_attacker.Owner.SpawnId, _attacker.Owner);
            _units.Add(_victimUnit.SpawnId, _victimUnit);

            // 효과가 일으킨 적중보다 원인이 된 적중을 먼저 적도록 훅보다 앞에 구독한다.
            _hits = new List<AttackHit>();
            _attacker.OnAttackHitEvent += context => _hits.Add(context.Hit);

            var reactions = new EffectReactionQueue(() => new BattleAttempt(1, 1));
            _provider = new OnAttackHitHookProvider(_attacker, () => reactions);
            _attackerEffects.AddHookProvider(_provider);

            _gunslinger = CreateActivation(SynergyId.Gunslinger, ("attackPercent", 0f), ("extraDamage", ExtraDamage));
            _freljord = CreateActivation(SynergyId.Freljord, ("slowPercent", SlowPercent), ("slowDuration", 3f));
        }

        [TearDown]
        public void TearDown()
        {
            _provider.Dispose();
            foreach (UnityEngine.Object created in _created)
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
            _created.Clear();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Hit_FourTimes_SameResultInAnyRegistrationOrder(bool isGunslingerFirst)
        {
            if (isGunslingerFirst)
            {
                Apply("Gunslinger", _gunslinger);
                Apply("Freljord", _freljord);
            }
            else
            {
                Apply("Freljord", _freljord);
                Apply("Gunslinger", _gunslinger);
            }

            HitVictim(AttackCause.BasicAttack);
            HitVictim(AttackCause.Skill);
            HitVictim(AttackCause.BasicAttack);
            HitVictim(AttackCause.Skill);

            Assert.That(_hits.Select(hit => hit.Cause), Is.EqualTo(new[]
            {
                AttackCause.BasicAttack, AttackCause.Skill, AttackCause.BasicAttack, AttackCause.Skill, AttackCause.ExtraDamage,
            }));
            Assert.That(_victimUnit.StatSheet.Health.Value, Is.EqualTo(MaxHealth - 4 * HitDamage - ExtraDamage).Within(0.01f));
            Assert.That(_victimUnit.StatSheet.MoveSpeed.CurrentValue, Is.EqualTo(MoveSpeed * (1f - SlowPercent)).Within(0.01f));
        }

        [Test]
        public void Hit_ExtraDamage_NamesSourceEffectAndUnits()
        {
            Apply("Gunslinger", _gunslinger);

            HitVictim(4);

            AttackHit extra = _hits.Last();
            Assert.That(extra.Source, Is.EqualTo(new EffectKey($"Synergy/{(int)SynergyId.Gunslinger}", new UnitSpawnId(1))));
            Assert.That(extra.Attacker, Is.EqualTo(new UnitSpawnId(1)));
            Assert.That(extra.Target, Is.EqualTo(new UnitSpawnId(2)));
            Assert.That(extra.Damage, Is.EqualTo(ExtraDamage));
        }

        /// <summary>추가 피해는 세지 않으므로 여덟 번째 적중에서 두 번째 추가 피해가 나온다.</summary>
        [Test]
        public void Hit_EightTimes_DoesNotCountOwnExtraDamage()
        {
            Apply("Gunslinger", _gunslinger);

            HitVictim(7);
            Assert.That(_hits.Count(hit => hit.Cause == AttackCause.ExtraDamage), Is.EqualTo(1));

            HitVictim(1);
            Assert.That(_hits.Count(hit => hit.Cause == AttackCause.ExtraDamage), Is.EqualTo(2));
        }

        [Test]
        public void Hit_EffectRemoved_StopsReacting()
        {
            SynergyStatusEffect effect = Apply("Gunslinger", _gunslinger);
            HitVictim(3);

            _attackerEffects.RemoveImmediate(effect);
            HitVictim(2);

            Assert.That(_hits, Has.Count.EqualTo(5));
            Assert.That(_hits.Any(hit => hit.Cause == AttackCause.ExtraDamage), Is.False);
        }

        /// <summary>판정한 뒤 대상이 풀로 돌아갔다가 다시 나오면 이전 대상에게 걸 둔화를 적용하지 않는다.</summary>
        [Test]
        public void React_VictimRespawnedBeforeExecution_DoesNotSlowNewUnit()
        {
            SynergyStatusEffect effect = Apply("Freljord", _freljord);
            var requests = new RecordingRequests();
            effect.FindReaction<AttackHit>().React(CreateHit(AttackCause.BasicAttack), requests);
            Assert.That(requests.Actions.Single().HasValidTarget, Is.True);

            _victimUnit.AssignSpawnId(3);

            Assert.That(requests.Actions.Single().HasValidTarget, Is.False);
        }

        /// <summary>공격자가 전장을 떠난 뒤 실행된 추가 피해는 적중을 알릴 곳이 없어도 대상에게 들어간다.</summary>
        [Test]
        public void Execute_AttackerGone_DamagesWithoutNotifyingHit()
        {
            SynergyStatusEffect effect = Apply("Gunslinger", _gunslinger);
            var requests = new RecordingRequests();
            for (int i = 0; i < 4; i++)
            {
                effect.FindReaction<AttackHit>().React(CreateHit(AttackCause.BasicAttack), requests);
            }
            _attacker.Owner.AssignSpawnId(9);

            requests.Actions.Single().Execute();

            Assert.That(_victimUnit.StatSheet.Health.Value, Is.EqualTo(MaxHealth - ExtraDamage).Within(0.01f));
            Assert.That(_hits, Is.Empty);
        }

        private SynergyStatusEffect Apply(string behaviorId, SynergyActivation activation)
        {
            activation.Recalculate(2);
            SynergyStatusEffect effect = activation.CreateEffect(behaviorId, _attacker.Owner, units: _units);
            _attackerEffects.Apply(effect, new StatusEffectContext());
            return effect;
        }

        private void HitVictim(int count)
        {
            for (int i = 0; i < count; i++)
            {
                HitVictim(AttackCause.BasicAttack);
            }
        }

        private void HitVictim(AttackCause cause)
        {
            _victim.Hit(new AttackContext(CreateHit(cause), _attacker, _victim));
        }

        private AttackHit CreateHit(AttackCause cause)
        {
            return new AttackHit(_attacker.Unit.SpawnId, _victimUnit.SpawnId, HitDamage, cause);
        }

        private SynergyActivation CreateActivation(SynergyId id, params (string key, float value)[] constants)
        {
            var values = new SerializableDictionary<string, float>();
            foreach ((string key, float value) in constants)
            {
                values[key] = value;
            }
            object tier = new SynergyTier();
            SetField(typeof(SynergyTier), tier, "tier", 1);
            SetField(typeof(SynergyTier), tier, "requiredCount", 2);
            SetField(typeof(SynergyTier), tier, "constants", values);

            SynergyAsset asset = ScriptableObject.CreateInstance<SynergyAsset>();
            _created.Add(asset);
            SetField(typeof(SynergyAsset), asset, "id", id);
            SetField(typeof(SynergyAsset), asset, "tiers", new List<SynergyTier> { (SynergyTier)tier });
            return new SynergyActivation(asset);
        }

        private GameObject CreateRoot(string name)
        {
            var root = new GameObject(name);
            _created.Add(root);
            return root;
        }

        private static void SetField(Type type, object target, string name, object value)
        {
            FieldInfo field = type.GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, $"{type.Name}.{name} 필드를 찾지 못했다.");
            field.SetValue(target, value);
        }

        private sealed class RecordingRequests : IEffectRequests
        {
            public readonly List<IEffectAction> Actions = new List<IEffectAction>();

            public void Add(IEffectAction action)
            {
                Actions.Add(action);
            }
        }

        private sealed class FakeAttackSource : AttackSource
        {
            public Unit Owner;

            public override Unit Unit => Owner;

            public override AttackTarget Victim => null;

            public override void Launch(AttackTarget target, ShotRequest request, Action onEnded)
            {
                throw new NotSupportedException("시험은 적중을 직접 일으킨다.");
            }
        }
    }
}
