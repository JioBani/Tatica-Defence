using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Common.Data.Skills.SkillDefinitions;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.Timers;
using NUnit.Framework;
using Scenes.Battle.Feature.Unit.Castables;
using Scenes.Battle.Feature.Unit.Skills;
using Scenes.Battle.Feature.Unit.Skills.Skills;
using UnityEngine;
using BattleUnit = Scenes.Battle.Feature.Units.Unit;

namespace Tatica.Tests.Editor
{
    /// <summary>스폰마다 만든 스킬과 타이머의 수명, 타이머 순회 중 변경을 확인한다.</summary>
    public class SkillCasterLifetimeTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        private TimerScheduler _scheduler;
        private BattleUnit _unit;
        private SkillCaster _caster;

        [SetUp]
        public void SetUp()
        {
            var root = new GameObject("SkillCaster(Test)");
            _created.Add(root);
            _scheduler = root.AddComponent<TimerScheduler>();

            _unit = root.AddComponent<BattleUnit>();
            _unit.Loadout = CreateLoadout(hasSkill: true);
            _caster = root.AddComponent<SkillCaster>();
            SetField(_caster, "unit", _unit);
            _caster.SetDependencies(_scheduler, root.AddComponent<SkillFactory>());
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object created in _created)
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
            _created.Clear();
        }

        [Test]
        public void Spawn_Repeated_KeepsOnlyCurrentSkill()
        {
            Invoke(_caster, "Initialize");
            var previous = GetValue<SkillCast>("_skill");
            Invoke(_caster, "Initialize");

            previous.OnExecuteEnd();

            Assert.That(GetValue<Timer>("_skillTimer").IsRunning, Is.False, "이전 스폰의 투사체가 새 타이머를 재개하면 안 된다.");
            AssertOwnedCounts(1);
        }

        [Test]
        public void Spawn_WithoutSkillAfterSkill_LeavesNothing()
        {
            Invoke(_caster, "Initialize");
            _unit.Loadout = CreateLoadout(hasSkill: false);

            Invoke(_caster, "Initialize");

            Assert.That(GetValue<SkillCast>("_skill"), Is.Null);
            AssertOwnedCounts(0);
        }

        [Test]
        public void OnDisable_Spawned_ReleasesSkillAndStaysNotReady()
        {
            Invoke(_caster, "Initialize");
            _caster.ResetCooldown();

            Invoke(_caster, "OnDisable");
            Invoke(_caster, "OnDisable");
            _caster.ResetCooldown();

            Assert.That(GetValue<bool>("_isSkillReady"), Is.False, "풀에 있는 동안 전투가 끝나도 준비 상태가 되면 안 된다.");
            AssertOwnedCounts(0);
        }

        [Test]
        public void TimerUpdate_DeleteAndMakeInCallback_SkipsDeletedAndStartsNewNextFrame()
        {
            int deletedCalls = 0;
            int addedCalls = 0;
            Timer first = _scheduler.Make(0f);
            Timer deleted = _scheduler.Make(0f);
            first.Start();
            deleted.Start();
            deleted.OnTimeOutChange += (_, _) => deletedCalls++;
            first.OnTimeOutChange += (_, _) =>
            {
                _scheduler.Delete(deleted);
                Timer added = _scheduler.Make(0f);
                added.Start();
                added.OnTimeOutChange += (_, _) => addedCalls++;
            };

            Invoke(_scheduler, "Update");
            Assert.That(deletedCalls, Is.Zero);
            Assert.That(addedCalls, Is.Zero);

            Invoke(_scheduler, "Update");
            Assert.That(addedCalls, Is.EqualTo(1));
        }

        private void AssertOwnedCounts(int expected)
        {
            var timers = (IEnumerable<Timer>)GetField(typeof(TimerScheduler), "_timers").GetValue(_scheduler);
            Assert.That(timers.Count(), Is.EqualTo(expected), "타이머 수");

            object stat = _unit.StatSheet.CooldownReduction;
            var handlers = (Delegate)GetField(stat.GetType(), "OnChange").GetValue(stat);
            Assert.That(handlers?.GetInvocationList().Length ?? 0, Is.EqualTo(expected), "쿨타임 구독 수");
        }

        private UnitLoadoutAsset CreateLoadout(bool hasSkill)
        {
            UnitLoadoutAsset loadout = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            _created.Add(loadout);
            if (hasSkill)
            {
                FireArrowAsset skill = ScriptableObject.CreateInstance<FireArrowAsset>();
                _created.Add(skill);
                SetField(skill, "coolTime", 5f, typeof(SkillAsset));
                SetField(loadout, "skill", skill);
            }
            return loadout;
        }

        private T GetValue<T>(string fieldName)
        {
            return (T)GetField(typeof(SkillCaster), fieldName).GetValue(_caster);
        }

        private static void Invoke(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"{target.GetType().Name}.{methodName}을 찾지 못했다.");
            method.Invoke(target, null);
        }

        private static void SetField(object target, string fieldName, object value, Type declaringType = null)
        {
            GetField(declaringType ?? target.GetType(), fieldName).SetValue(target, value);
        }

        private static FieldInfo GetField(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(
                fieldName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{type.Name}.{fieldName} 필드를 찾지 못했다.");
            return field;
        }
    }
}
