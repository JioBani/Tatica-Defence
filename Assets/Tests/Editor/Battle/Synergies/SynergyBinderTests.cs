using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Scenes.Battle.Feature.Synergy;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using Tests.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tatica.Tests.Editor.Battle.Synergies
{
    /// <summary>배치와 소환수 통지가 시너지 상태로 이어지는지 검사한다. 효과 수치는 컨트롤러 테스트에서 본다.</summary>
    public class SynergyBinderTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        private SynergyAsset _synergy;
        private SynergyActivation _activation;
        private SynergyBinder _binder;
        private int _notices;

        [SetUp]
        public void SetUp()
        {
            _synergy = Create<SynergyAsset>();
            SetField(_synergy, "displayName", "시험");
            SetField(_synergy, "tiers", new List<SynergyTier> { CreateTier(requiredCount: 2) });
            _activation = new SynergyActivation(_synergy);
            _binder = new SynergyBinder(new[] { _activation.CreateController("SummonTrait") });

            _notices = 0;
            GlobalEventBus.Subscribe<SynergiesRecalculated>(CountNotice);
        }

        [TearDown]
        public void TearDown()
        {
            GlobalEventBus.Unsubscribe<SynergiesRecalculated>(CountNotice);
            _binder.Dispose();
            foreach (UnityEngine.Object created in _created)
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
            _created.Clear();
        }

        [Test]
        public void PlacementChanged_Swap_KeepsTierAndNotifiesOnce()
        {
            SummonedUnit staying = CreateSummonedUnit(1, unitId: 1);
            SummonedUnit leaving = CreateSummonedUnit(2, unitId: 2);
            SummonedUnit entering = CreateSummonedUnit(3, unitId: 3);
            Move(staying, Placement.Battlefield);
            Move(leaving, Placement.Battlefield);
            int tierChanges = 0;
            _activation.ActiveTier.OnChange += _ => tierChanges++;
            _notices = 0;

            GlobalEventBus.Publish(new SummonedUnitPlacementChanged(
                (leaving, Placement.Bench), (entering, Placement.Battlefield)));

            Assert.That(_activation.Count, Is.EqualTo(2));
            Assert.That(_notices, Is.EqualTo(1));
            Assert.That(tierChanges, Is.Zero, "교환 중간의 구성으로 티어가 꺼졌다 켜지면 안 된다.");
        }

        [Test]
        public void PlacementChanged_MoveInsideBattlefield_DoesNotNotify()
        {
            SummonedUnit summonedUnit = CreateSummonedUnit(1, unitId: 1);
            Move(summonedUnit, Placement.Battlefield);
            _notices = 0;

            Move(summonedUnit, Placement.Battlefield);

            Assert.That(_notices, Is.Zero);
        }

        [Test]
        public void Despawn_ReusedSummonedUnit_CountsNewSpawnOnly()
        {
            SummonedUnit summonedUnit = CreateSummonedUnit(1, unitId: 1);
            Move(summonedUnit, Placement.Battlefield);
            GlobalEventBus.Publish(new SummonedUnitRosterChanged(summonedUnit, SummonedUnitChanges.Despawn));
            Assert.That(_activation.Count, Is.Zero);

            Invoke(summonedUnit, "OnDisable");
            summonedUnit.AssignSpawnId(2);
            summonedUnit.SetSynergies(new[] { _synergy });
            Move(summonedUnit, Placement.Battlefield);

            Assert.That(_activation.Count, Is.EqualTo(1));
        }

        [Test]
        public void CombatRemoval_LogsErrorAndAppliesAfterCombat()
        {
            SummonedUnit first = CreateSummonedUnit(1, unitId: 1);
            Move(first, Placement.Battlefield);
            Move(CreateSummonedUnit(2, unitId: 2), Placement.Battlefield);
            _binder.BeginCombat();
            _notices = 0;

            LogAssert.Expect(LogType.Error, new Regex("전투 중에.*제거"));
            GlobalEventBus.Publish(new SummonedUnitRosterChanged(first, SummonedUnitChanges.Despawn));
            Assert.That(_activation.Count, Is.EqualTo(2));
            Assert.That(_notices, Is.Zero);

            _binder.EndCombat();
            Assert.That(_activation.Count, Is.EqualTo(1));
            Assert.That(_activation.ActiveTier.Value, Is.Null);
            Assert.That(_notices, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_LaterPlacement_IsIgnored()
        {
            SummonedUnit summonedUnit = CreateSummonedUnit(1, unitId: 1);

            _binder.Dispose();
            Move(summonedUnit, Placement.Battlefield);

            Assert.That(_activation.Count, Is.Zero);
        }

        private void CountNotice(SynergiesRecalculated dto)
        {
            _notices++;
        }

        private static void Move(SummonedUnit summonedUnit, Placement placement)
        {
            GlobalEventBus.Publish(new SummonedUnitPlacementChanged((summonedUnit, placement)));
        }

        private SummonedUnit CreateSummonedUnit(long spawnId, int unitId)
        {
            UnitAsset unit = Create<UnitAsset>();
            SetField(unit, "id", unitId);
            UnitLoadoutAsset loadout = Create<UnitLoadoutAsset>();
            SetField(loadout, "unit", unit);

            var root = new GameObject("SummonedUnit(Test)");
            _created.Add(root);
            root.AddComponent<UnitFlowFactory>();
            StatusEffectController effects = root.AddComponent<StatusEffectController>();
            SummonedUnit summonedUnit = root.AddComponent<SummonedUnit>();
            SetUnitField(summonedUnit, "statusEffectController", effects);
            SetUnitField(summonedUnit, "actionStateController", root.AddComponent<ActionStateController>());
            SetField(summonedUnit, "draggable", root.AddComponent<Draggable2D>());
            summonedUnit.Loadout = loadout;
            summonedUnit.AssignSpawnId(spawnId);
            summonedUnit.SetSynergies(new[] { _synergy });
            return summonedUnit;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private static SynergyTier CreateTier(int requiredCount)
        {
            object tier = new SynergyTier();
            SetField(tier, "tier", 1);
            SetField(tier, "requiredCount", requiredCount);
            return (SynergyTier)tier;
        }

        private static void SetUnitField(Unit unit, string name, object value)
        {
            typeof(Unit).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(unit, value);
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static void Invoke(object target, string methodName)
        {
            target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }
    }
}
