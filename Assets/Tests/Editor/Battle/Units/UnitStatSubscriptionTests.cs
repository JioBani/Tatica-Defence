using System;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Battle.Units.Presentation;
using Tatica.Content.Units;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Units
{
    /// <summary>유닛 컴포넌트가 능력치 통지를 빠뜨리거나 재스폰마다 겹쳐 받지 않는지 검사한다.</summary>
    public class UnitStatSubscriptionTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        private GameObject _root;
        private Unit _unit;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Unit");
            _root.AddComponent<UnitFlowFactory>();
            _unit = _root.AddComponent<Unit>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_root);
        }

        [Test]
        public void HealthBar_OnlyMaxHealthChanged_ShowsNewRate()
        {
            SpriteRenderer outline = CreateBarSprite();
            SpriteRenderer inside = CreateBarSprite();
            HealthBar healthBar = _root.AddComponent<HealthBar>();
            SetField(healthBar, typeof(HealthBar), "outlineSprite", outline);
            SetField(healthBar, typeof(HealthBar), "insideSprite", inside);
            SetField(_unit, typeof(Unit), "healthBar", healthBar);

            // 편집 모드에서는 Awake가 불리지 않는다.
            typeof(Unit).GetMethod("Awake", PrivateInstance).Invoke(_unit, null);
            _unit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, 100f)));
            Assert.That(inside.size.x, Is.EqualTo(1f));

            _unit.StatSheet.SetModifier(
                UnitStatKind.MaxHealth, new StatModifierSource(), StatModifierType.Percent, 1f);

            Assert.That(_unit.StatSheet.Health.Value, Is.EqualTo(100f));
            Assert.That(inside.size.x, Is.EqualTo(0.5f));
        }

        [Test]
        public void Attacker_SpawnedAgain_SubscribesOnce()
        {
            Attacker attacker = _root.AddComponent<Attacker>();
            SetField(attacker, typeof(Attacker), "_circleCollider2D", _root.AddComponent<CircleCollider2D>());
            MethodInfo setStats = typeof(Attacker).GetMethod("SetStats", PrivateInstance);

            _unit.StatSheet.Initialize(TestStatTables.Create((UnitStatKind.AttackSpeed, 1f)));
            setStats.Invoke(attacker, new object[] { _unit });
            setStats.Invoke(attacker, new object[] { _unit });

            Assert.That(CountListeners(_unit.StatSheet.AttackRange), Is.EqualTo(1));
            Assert.That(CountListeners(_unit.StatSheet.AttackSpeed), Is.EqualTo(1));
        }

        [Test]
        public void Mover_SpawnedAgainAndReturned_SubscribesOnceThenReleases()
        {
            Mover mover = _root.AddComponent<Mover>();
            SetField(mover, typeof(Mover), "unit", _unit);
            SetField(mover, typeof(Mover), "actionStateController", _root.AddComponent<ActionStateController>());
            SetField(mover, typeof(Mover), "_rigidbody2D", _root.AddComponent<Rigidbody2D>());
            MethodInfo onSpawn = typeof(Mover).GetMethod("OnSpawn", PrivateInstance);

            onSpawn.Invoke(mover, new object[] { _unit });
            onSpawn.Invoke(mover, new object[] { _unit });
            Assert.That(CountListeners(_unit.StatSheet.MoveSpeed), Is.EqualTo(1));

            typeof(Mover).GetMethod("OnDisable", PrivateInstance).Invoke(mover, null);
            Assert.That(CountListeners(_unit.StatSheet.MoveSpeed), Is.Zero);
        }

        private SpriteRenderer CreateBarSprite()
        {
            var child = new GameObject("Bar");
            child.transform.SetParent(_root.transform);
            var sprite = child.AddComponent<SpriteRenderer>();
            sprite.drawMode = SpriteDrawMode.Sliced;
            sprite.size = Vector2.one;
            return sprite;
        }

        private static int CountListeners(IUnitStat stat)
        {
            var handlers = (Delegate)stat.GetType().GetField(nameof(IUnitStat.OnChange), PrivateInstance).GetValue(stat);
            return handlers == null ? 0 : handlers.GetInvocationList().Length;
        }

        private static void SetField(object target, Type type, string name, object value)
        {
            type.GetField(name, PrivateInstance).SetValue(target, value);
        }
    }
}
