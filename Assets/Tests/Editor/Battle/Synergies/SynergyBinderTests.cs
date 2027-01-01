using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Common.Data.Synergies;
using Common.Data.Units.UnitDefinitions;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.Draggable;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.StatusEffect;
using NUnit.Framework;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Synergy.SynergyControllers;
using Scenes.Battle.Feature.Unit.Defenders;
using Scenes.Battle.Feature.Units;
using Scenes.Battle.Feature.Units.ActionStates;
using Tatica.Battle.Synergies.Infrastructure;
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
            _binder = new SynergyBinder(new[] { new SummonTraitSynergyController(_activation) });

            _notices = 0;
            GlobalEventBus.Subscribe<OnSynergyRecalculatedEventDto>(CountNotice);
        }

        [TearDown]
        public void TearDown()
        {
            GlobalEventBus.Unsubscribe<OnSynergyRecalculatedEventDto>(CountNotice);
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
            Defender staying = CreateDefender(1, unitId: 1);
            Defender leaving = CreateDefender(2, unitId: 2);
            Defender entering = CreateDefender(3, unitId: 3);
            Move(staying, Placement.BattleArea);
            Move(leaving, Placement.BattleArea);
            int tierChanges = 0;
            _activation.ActiveTier.OnChange += _ => tierChanges++;
            _notices = 0;

            Move(leaving, Placement.WaitingArea, isSwapPending: true);
            Assert.That(_notices, Is.Zero);
            Move(entering, Placement.BattleArea);

            Assert.That(_activation.Count, Is.EqualTo(2));
            Assert.That(_notices, Is.EqualTo(1));
            Assert.That(tierChanges, Is.Zero, "교환 중간의 구성으로 티어가 꺼졌다 켜지면 안 된다.");
        }

        [Test]
        public void PlacementChanged_MoveInsideBattleArea_DoesNotNotify()
        {
            Defender defender = CreateDefender(1, unitId: 1);
            Move(defender, Placement.BattleArea);
            _notices = 0;

            Move(defender, Placement.BattleArea);

            Assert.That(_notices, Is.Zero);
        }

        [Test]
        public void Despawn_ReusedDefender_CountsNewSpawnOnly()
        {
            Defender defender = CreateDefender(1, unitId: 1);
            Move(defender, Placement.BattleArea);
            GlobalEventBus.Publish(new OnDefenderChangedEventDto(defender, DefenderChanges.Despawn));
            Assert.That(_activation.Count, Is.Zero);

            Invoke(defender, "OnDisable");
            defender.AssignSpawnId(2);
            defender.SetSynergies(new[] { _synergy });
            Move(defender, Placement.BattleArea);

            Assert.That(_activation.Count, Is.EqualTo(1));
        }

        [Test]
        public void Disable_ReturnedDefender_LeavesDropZone()
        {
            var root = new GameObject("DropZone(Test)", typeof(BoxCollider2D));
            _created.Add(root);
            ExclusiveDropZone2D zone = root.AddComponent<ExclusiveDropZone2D>();
            Defender defender = CreateDefender(1, unitId: 1);
            Draggable2D draggable = defender.GetComponent<Draggable2D>();
            draggable.MoveToDropZone(zone);
            Assert.That(zone.occupant, Is.SameAs(draggable));

            Invoke(defender, "OnDisable");

            Assert.That(zone.occupant, Is.Null, "반환한 소환수와 교환하려 하면 안 된다.");
            Assert.That(draggable.thisDropZone, Is.Null);
        }

        [Test]
        public void CombatRemoval_LogsErrorAndAppliesAfterCombat()
        {
            Defender first = CreateDefender(1, unitId: 1);
            Move(first, Placement.BattleArea);
            Move(CreateDefender(2, unitId: 2), Placement.BattleArea);
            _binder.BeginCombat();
            _notices = 0;

            LogAssert.Expect(LogType.Error, new Regex("전투 중에.*제거"));
            GlobalEventBus.Publish(new OnDefenderChangedEventDto(first, DefenderChanges.Despawn));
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
            Defender defender = CreateDefender(1, unitId: 1);

            _binder.Dispose();
            Move(defender, Placement.BattleArea);

            Assert.That(_activation.Count, Is.Zero);
        }

        private void CountNotice(OnSynergyRecalculatedEventDto dto)
        {
            _notices++;
        }

        private static void Move(Defender defender, Placement placement, bool isSwapPending = false)
        {
            GlobalEventBus.Publish(new OnDefenderPlacementChangedEventDto(defender, placement, isSwapPending));
        }

        private Defender CreateDefender(long spawnId, int unitId)
        {
            UnitAsset unit = Create<UnitAsset>();
            SetField(unit, "id", unitId);
            UnitLoadoutAsset loadout = Create<UnitLoadoutAsset>();
            SetField(loadout, "unit", unit);

            var root = new GameObject("Defender(Test)");
            _created.Add(root);
            StatusEffectController effects = root.AddComponent<StatusEffectController>();
            Defender defender = root.AddComponent<Defender>();
            SetUnitField(defender, "statusEffectController", effects);
            SetUnitField(defender, "actionStateController", root.AddComponent<ActionStateController>());
            SetField(defender, "draggable", root.AddComponent<Draggable2D>());
            defender.Loadout = loadout;
            defender.AssignSpawnId(spawnId);
            defender.SetSynergies(new[] { _synergy });
            return defender;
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
