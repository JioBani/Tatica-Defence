using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Units;
using Tatica.Shared.Infrastructure;
using Tatica.Tests.Editor.Battle.Units;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Combat
{
    /// <summary>
    /// 투사체가 발사마다 결과를 한 번만 전달하고, 재사용된 유닛과 지난 전투를 건드리지 않는지 검사한다.
    /// 편집 모드에서는 시간이 흐르지 않으므로 거리와 수명을 바꿔 한 프레임의 판정을 만든다.
    /// </summary>
    public class ProjectileTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private const float HitRadius = 0.5f;
        private const float LongLifetime = 1000f;
        private const float AlreadyExpired = -1f;
        private const float MaxHealth = 1000f;

        private static readonly BattleAttempt Battle = new BattleAttempt(1, 1);

        private readonly CombatResolver _combat = new CombatResolver();
        private readonly List<GameObject> _roots = new List<GameObject>();
        private BattleAttempt _currentBattle;
        private Transform _field;
        private ObjectPooler _pooler;
        private GameObject _prefab;
        private FakeAttackSource _attacker;
        private Victim _victim;

        [SetUp]
        public void SetUp()
        {
            _currentBattle = Battle;
            _field = CreateRoot("Field").transform;
            _pooler = CreateRoot("Pool").AddComponent<ObjectPooler>();
            SetField(_pooler, typeof(ObjectPooler), "poolParent", _pooler.transform);

            _prefab = CreateRoot("Projectile");
            Projectile projectile = _prefab.AddComponent<Projectile>();
            SetField(projectile, typeof(Projectile), "poolable", _prefab.AddComponent<Poolable>());
            SetField(projectile, typeof(Projectile), "hitRadius", HitRadius);
            SetField(projectile, typeof(Projectile), "maxLifetime", LongLifetime);

            GameObject attackerRoot = CreateRoot("Attacker");
            attackerRoot.AddComponent<UnitFlowFactory>();
            _attacker = attackerRoot.AddComponent<FakeAttackSource>();
            _attacker.Owner = attackerRoot.AddComponent<Unit>();
            SetAttack(10f);
            SetSpawn(_attacker.Unit, new UnitSpawnId(1));

            GameObject victimRoot = CreateRoot("Victim");
            victimRoot.AddComponent<UnitFlowFactory>();
            _victim = victimRoot.AddComponent<Victim>();
            SetField(_victim, typeof(Victim), "unit", victimRoot.AddComponent<Unit>());
            SetDefense(0f);
            SetSpawn(_victim.Unit, new UnitSpawnId(2));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject root in _roots)
            {
                Object.DestroyImmediate(root);
            }
            _roots.Clear();
        }

        [Test]
        public void Update_TwoProjectilesInFlight_EachReportsItsOwnExecution()
        {
            var first = new RecordingExecution();
            var second = new RecordingExecution();
            Projectile firstShot = Launch(first);
            Projectile secondShot = Launch(second);

            Step(secondShot);
            Assert.That(first.Results, Is.Empty);
            Assert.That(second.Results, Is.EqualTo(new[] { "적중 True" }));

            Step(firstShot);
            Assert.That(first.Results, Is.EqualTo(new[] { "적중 True" }));
            Assert.That(second.Results.Count, Is.EqualTo(1));
        }

        [Test]
        public void Update_HitAndExpiredInSameFrame_HitsAndReturnsOnce()
        {
            var execution = new RecordingExecution();
            Projectile shot = Launch(execution);
            ExpireNextFrame(shot);

            Step(shot);

            Assert.That(execution.Results, Is.EqualTo(new[] { "적중 True" }));
            Assert.That(shot.gameObject.activeSelf, Is.False);
            InvokeDisable(shot);
            Assert.That(execution.Results.Count, Is.EqualTo(1), "반환되며 꺼져도 결과를 다시 전달하지 않는다.");
        }

        [Test]
        public void Update_ExpiredOutOfReach_CancelsOnce()
        {
            _victim.transform.position = Vector3.right * 100f;
            var execution = new RecordingExecution();
            Projectile shot = Launch(execution);
            ExpireNextFrame(shot);

            Step(shot);

            Assert.That(execution.Results, Is.EqualTo(new[] { "취소" }));
            Assert.That(shot.gameObject.activeSelf, Is.False);
        }

        [TestCase(0)]
        [TestCase(3)]
        public void Update_TargetReturnedOrReused_CancelsWithoutDamage(int newSpawnNumber)
        {
            Projectile shot = Launch(CreateStrike());
            SetSpawn(_victim.Unit, newSpawnNumber == 0 ? UnitSpawnId.None : new UnitSpawnId(newSpawnNumber));

            Step(shot);

            Assert.That(_victim.Unit.StatSheet.Health.Value, Is.EqualTo(MaxHealth));
            Assert.That(_attacker.HitCount, Is.Zero);
            Assert.That(shot.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void Update_BattleEndedOrRetried_CancelsWithoutDamage(
            [Values(0, 2)] int newAttempt)
        {
            Projectile shot = Launch(CreateStrike());
            _currentBattle = newAttempt == 0 ? BattleAttempt.None : new BattleAttempt(1, newAttempt);

            Step(shot);

            Assert.That(_victim.Unit.StatSheet.Health.Value, Is.EqualTo(MaxHealth));
            Assert.That(shot.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void Update_AttackerStillPresent_UsesStatsAtHit()
        {
            Projectile shot = Launch(CreateStrike());
            SetAttack(30f);
            SetDefense(0.5f);

            Step(shot);

            AssertDamage(baseDamage: 30f, defense: 0.5f);
            Assert.That(_attacker.HitCount, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void Update_AttackerReturnedOrReused_UsesLaunchStatsAndSkipsHook(int newSpawnNumber)
        {
            Projectile shot = Launch(CreateStrike());
            SetAttack(30f);
            SetDefense(0.5f);
            SetSpawn(_attacker.Unit, newSpawnNumber == 0 ? UnitSpawnId.None : new UnitSpawnId(newSpawnNumber));

            Step(shot);

            AssertDamage(baseDamage: 10f, defense: 0.5f);
            Assert.That(_attacker.HitCount, Is.Zero, "다시 꺼낸 유닛에 이전 발사의 적중을 알리지 않는다.");
        }

        [Test]
        public void OnDisable_InFlight_CancelsOnce()
        {
            var execution = new RecordingExecution();
            Projectile shot = Launch(execution);

            InvokeDisable(shot);
            InvokeDisable(shot);

            Assert.That(execution.Results, Is.EqualTo(new[] { "취소" }));
        }

        [Test]
        public void Launch_OutsideBattle_Throws()
        {
            _currentBattle = BattleAttempt.None;

            Assert.That(() => Launch(new RecordingExecution()), Throws.ArgumentException);
        }

        [Test]
        public void Update_StrikeHit_NotifiesEndAfterDamage()
        {
            var healthAtEnd = new List<float>();
            Projectile shot = Launch(CreateStrike(() => healthAtEnd.Add(_victim.Unit.StatSheet.Health.Value)));

            Step(shot);

            Assert.That(healthAtEnd.Count, Is.EqualTo(1));
            Assert.That(healthAtEnd[0], Is.LessThan(MaxHealth));
        }

        [Test]
        public void OnDisable_StrikeInFlight_NotifiesEndWithoutDamage()
        {
            int endedCount = 0;
            Projectile shot = Launch(CreateStrike(() => endedCount++));

            InvokeDisable(shot);

            Assert.That(endedCount, Is.EqualTo(1));
            Assert.That(_victim.Unit.StatSheet.Health.Value, Is.EqualTo(MaxHealth));
        }

        [Test]
        public void StrikeHit_HitHookThrows_StillNotifiesEnd()
        {
            int endedCount = 0;
            AttackStrike strike = CreateStrike(() => endedCount++);
            _attacker.OnAttackHitEvent += _ => throw new System.InvalidOperationException("적중 효과 실패");

            Assert.That(() => strike.Hit(true), Throws.InvalidOperationException);

            Assert.That(endedCount, Is.EqualTo(1));
        }

        [Test]
        public void StrikeHit_Shot_ReportsUnitsDamageAndCause()
        {
            var hits = new List<AttackHit>();
            _attacker.OnAttackHitEvent += context => hits.Add(context.Hit);

            CreateStrike().Hit(true);

            Assert.That(hits, Has.Count.EqualTo(1));
            Assert.That(hits[0].Attacker, Is.EqualTo(_attacker.Unit.SpawnId));
            Assert.That(hits[0].Target, Is.EqualTo(_victim.Unit.SpawnId));
            Assert.That(hits[0].Damage, Is.EqualTo(MaxHealth - _victim.Unit.StatSheet.Health.Value).Within(0.001f));
            Assert.That(hits[0].Cause, Is.EqualTo(AttackCause.Skill));
            Assert.That(hits[0].Source, Is.Null);
        }

        private AttackStrike CreateStrike(System.Action onEnded = null)
        {
            return new AttackStrike(
                _attacker, _victim, new ShotRequest(AttackCause.Skill, stats => stats.Attack.CurrentValue), onEnded, _combat);
        }

        private Projectile Launch(IShotExecution execution)
        {
            Projectile projectile = _pooler.Spawn(_prefab, _field).GetComponent<Projectile>();
            projectile.Launch(_attacker, _victim, execution, _combat, () => _currentBattle);
            return projectile;
        }

        /// <summary>대상까지의 거리는 그대로 두고 수명만 이미 지난 비행으로 바꾼다.</summary>
        private void ExpireNextFrame(Projectile projectile)
        {
            SetField(projectile, typeof(Projectile), "_flight", new ProjectileFlight(
                _attacker.Unit.SpawnId, _victim.Unit.SpawnId, _currentBattle, HitRadius, AlreadyExpired));
        }

        private void AssertDamage(float baseDamage, float defense)
        {
            float damage = _combat.ResolveDamage(new DamageInput(baseDamage, 0f, 0f, defense, 0f), 1f);
            Assert.That(damage, Is.GreaterThan(0f));
            Assert.That(_victim.Unit.StatSheet.Health.Value, Is.EqualTo(MaxHealth - damage).Within(0.001f));
        }

        private void SetAttack(float value)
        {
            _attacker.Unit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.Attack, value)));
        }

        private void SetDefense(float value)
        {
            _victim.Unit.StatSheet.Initialize(TestStatTables.Create(
                (UnitStatKind.MaxHealth, MaxHealth), (UnitStatKind.Defense, value)));
        }

        private GameObject CreateRoot(string name)
        {
            var root = new GameObject(name);
            _roots.Add(root);
            return root;
        }

        private static void Step(Projectile projectile)
        {
            typeof(Projectile).GetMethod("Update", PrivateInstance).Invoke(projectile, null);
        }

        /// <summary>편집 모드에서는 꺼져도 OnDisable이 불리지 않는다.</summary>
        private static void InvokeDisable(Projectile projectile)
        {
            typeof(Projectile).GetMethod("OnDisable", PrivateInstance).Invoke(projectile, null);
        }

        private static void SetSpawn(Unit unit, UnitSpawnId id)
        {
            typeof(Unit).GetProperty(nameof(Unit.SpawnId)).SetValue(unit, id);
        }

        private static void SetField(object target, System.Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, PrivateInstance);
            Assert.That(field, Is.Not.Null, $"{type.Name}.{name} 필드를 찾지 못했다.");
            field.SetValue(target, value);
        }

        private sealed class RecordingExecution : IShotExecution
        {
            public readonly List<string> Results = new List<string>();

            public void Hit(bool isAttackerPresent)
            {
                Results.Add($"적중 {isAttackerPresent}");
            }

            public void Cancel()
            {
                Results.Add("취소");
            }
        }

        private sealed class FakeAttackSource : AttackSource
        {
            public Unit Owner;

            public FakeAttackSource()
            {
                OnAttackHitEvent += _ => HitCount++;
            }

            public int HitCount { get; private set; }

            public override Unit Unit => Owner;

            public override AttackTarget Victim => null;

            public override void Launch(AttackTarget target, ShotRequest request, System.Action onEnded)
            {
                throw new System.NotSupportedException("시험은 투사체를 직접 발사한다.");
            }
        }
    }
}
