using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Common.Data.Skills.SkillDefinitions;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.StateBase;
using Common.Scripts.Timers;
using NUnit.Framework;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Units.ActionStates;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Skills.Infrastructure;
using Tatica.Battle.Skills.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using UnityEngine;
using BattleUnit = Scenes.Battle.Feature.Units.Unit;

namespace Tatica.Tests.Editor
{
    /// <summary>스폰마다 만든 스킬과 타이머의 수명, 시전의 끝과 쿨타임의 짝, 타이머 순회 중 변경을 확인한다.</summary>
    public class SkillCasterLifetimeTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        private TimerScheduler _scheduler;
        private BattleUnit _unit;
        private SkillCaster _caster;
        private FakeSkillFactory _factory;
        private RoundFlow _round;

        [SetUp]
        public void SetUp()
        {
            var root = new GameObject("SkillCaster(Test)");
            _created.Add(root);
            _scheduler = root.AddComponent<TimerScheduler>();

            // 씬의 전장을 시작하지 않고 단계만 바꿀 수 있도록 라운드 진행만 넣는다.
            RoundCoordinator coordinator = root.AddComponent<RoundCoordinator>();
            _round = new RoundFlow(new FakeRoundHost());
            _round.TryStart(2, false);
            SetField(coordinator, "_flow", _round);

            _unit = root.AddComponent<BattleUnit>();
            _unit.Loadout = CreateLoadout(hasSkill: true);
            _caster = root.AddComponent<SkillCaster>();
            _factory = new FakeSkillFactory();
            SetField(_caster, "unit", _unit);
            SetField(_caster, "actionStateController", root.AddComponent<ActionStateController>());
            SetField(_caster, "_roundCoordinator", coordinator);
            _caster.SetDependencies(_scheduler, _factory);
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
            EnterCombat();
            FakeExecution previous = CastOnce();
            Invoke(_caster, "Initialize");

            previous.Hit(true);

            Assert.That(SkillTimer.IsRunning, Is.False, "이전 스폰의 투사체가 새 타이머를 재개하면 안 된다.");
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

            Assert.That(IsReady, Is.False, "풀에 있는 동안 전투가 끝나도 준비 상태가 되면 안 된다.");
            AssertOwnedCounts(0);
        }

        [Test]
        public void Update_ReadyInMaintenance_CastsOnlyAfterCombatStarts()
        {
            Invoke(_caster, "Initialize");
            _caster.ResetCooldown();

            Invoke(_caster, "Update");
            Assert.That(IsReady, Is.True);
            Assert.That(_factory.Skill.Executions, Is.Empty);

            EnterCombat();
            Invoke(_caster, "Update");
            Assert.That(_factory.Skill.Executions.Count, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExecutionEnded_HitOrCanceled_StartsCooldownOnce(bool isHit)
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            FakeExecution execution = CastOnce();
            Assert.That(SkillTimer.IsRunning, Is.False, "날아가는 동안에는 쿨타임이 흐르지 않는다.");

            End(execution, isHit);
            Assert.That(SkillTimer.IsRunning, Is.True);

            SkillTimer.Stop();
            End(execution, !isHit);
            Assert.That(SkillTimer.IsRunning, Is.False, "한 번 닫힌 시전은 쿨타임을 다시 시작하지 않는다.");
            Assert.That(execution.ExecutedCount, Is.EqualTo(isHit ? 1 : 0));
        }

        [Test]
        public void ExecutionEnded_AfterDowned_DoesNotResumeCooldown()
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            FakeExecution execution = CastOnce();

            ((IStateListener<UnitActionState>)_caster).OnStateEnter(UnitActionState.Downed);
            execution.Hit(true);

            Assert.That(SkillTimer.IsRunning, Is.False);
            Assert.That(IsReady, Is.False);
        }

        [Test]
        public void ExecutionEnded_AfterBattleRestarted_ResumesOnlyCurrentCast()
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            FakeExecution previous = CastOnce();
            ((IStateListener<RoundPhase>)_caster).OnStateExit(RoundPhase.Combat);
            _round.LoseCombat();
            _round.CompleteDefeat();
            EnterCombat();
            FakeExecution current = CastOnce();

            previous.Cancel();
            Assert.That(SkillTimer.IsRunning, Is.False, "지난 전투의 시전이 이번 쿨타임을 시작하면 안 된다.");

            current.Cancel();
            Assert.That(SkillTimer.IsRunning, Is.True);
        }

        [Test]
        public void Cast_LaunchFails_ClosesExecutionAndStartsCooldown()
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            _factory.Skill.IsLaunchFailing = true;

            Assert.That(() => Invoke(_caster, "Update"),
                Throws.InstanceOf<TargetInvocationException>().With.InnerException.InstanceOf<InvalidOperationException>());

            Assert.That(SkillTimer.IsRunning, Is.True, "끝을 알릴 투사체가 없어도 쿨타임이 멈춘 채 남지 않는다.");
            Assert.That(IsReady, Is.False);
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

        private Timer SkillTimer => GetValue<Timer>("_skillTimer");

        private bool IsReady => GetValue<bool>("_isSkillReady");

        private void EnterCombat()
        {
            _round.RequestReady();
            _round.CompleteReady();
            ((IStateListener<RoundPhase>)_caster).OnStateEnter(RoundPhase.Combat);
        }

        private FakeExecution CastOnce()
        {
            int before = _factory.Skill.Executions.Count;
            Invoke(_caster, "Update");
            Assert.That(_factory.Skill.Executions.Count, Is.EqualTo(before + 1), "시전 수");
            return _factory.Skill.Executions.Last();
        }

        private static void End(SkillExecution execution, bool isHit)
        {
            if (isHit)
            {
                execution.Hit(true);
            }
            else
            {
                execution.Cancel();
            }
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

        /// <summary>마지막으로 만든 시전을 시험이 조작할 수 있게 보관한다.</summary>
        private sealed class FakeSkillFactory : ISkillFactory
        {
            public FakeSkillCast Skill { get; private set; }

            public SkillCast CreateSkill(SkillAsset data, AttackSource attacker)
            {
                Skill = new FakeSkillCast();
                return Skill;
            }
        }

        private sealed class FakeSkillCast : SkillCast
        {
            public readonly List<FakeExecution> Executions = new List<FakeExecution>();

            public bool IsLaunchFailing;

            public override bool CanCast()
            {
                return true;
            }

            protected override SkillExecution CreateExecution()
            {
                var execution = new FakeExecution();
                Executions.Add(execution);
                return execution;
            }

            protected override void Launch(SkillExecution execution)
            {
                if (IsLaunchFailing)
                {
                    throw new InvalidOperationException("발사 실패");
                }
            }
        }

        private sealed class FakeExecution : SkillExecution
        {
            public int ExecutedCount { get; private set; }

            protected override void Execute(bool isAttackerPresent)
            {
                ExecutedCount++;
            }
        }

        private sealed class FakeRoundHost : IRoundHost
        {
            public BattleReward ReadReward()
            {
                return new BattleReward(0, 0);
            }

            public void NotifyPhaseExited(RoundPhase phase)
            {
            }

            public void NotifyPhaseEntered(RoundPhase phase)
            {
            }

            public void PublishMissionCompleted(BattleReward reward)
            {
            }

            public void PublishBattleWon()
            {
            }

            public void PublishBattleLost()
            {
            }
        }
    }
}
