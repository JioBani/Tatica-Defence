using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Skills.Infrastructure;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Skills;
using Tatica.Content.Skills.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using Tatica.Tests.Editor.Battle.Rounds;
using UnityEngine;
using BattleUnit = Tatica.Battle.Units.Infrastructure.Contracts.Unit;

namespace Tatica.Tests.Editor
{
    /// <summary>스폰마다 만든 스킬과 타이머의 수명, 시전의 끝과 쿨타임의 짝, 타이머 순회 중 변경을 확인한다.</summary>
    public class SkillCasterLifetimeTests
    {
        private const float CoolTimeSeconds = 5f;

        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        private TimerScheduler _scheduler;
        private BattleUnit _unit;
        private SkillCaster _caster;
        private FakeAttackSource _attacker;
        private RoundFlow _round;

        [SetUp]
        public void SetUp()
        {
            var root = new GameObject("SkillCaster(Test)");
            _created.Add(root);
            _scheduler = root.AddComponent<TimerScheduler>();

            // 씬의 전장을 시작하지 않고 단계만 바꿀 수 있도록 라운드 진행만 넣는다.
            RoundCoordinator coordinator = root.AddComponent<RoundCoordinator>();
            _round = new RoundFlow(new FakeRoundHost(), new FakePhaseSteps());
            _round.TryStart(2, false);
            SetField(coordinator, "_flow", _round);

            root.AddComponent<UnitFlowFactory>();
            _unit = root.AddComponent<BattleUnit>();
            _unit.Loadout = CreateLoadout(hasSkill: true);
            _attacker = root.AddComponent<FakeAttackSource>();
            _caster = root.AddComponent<SkillCaster>();
            SetField(_caster, "unit", _unit);
            SetField(_caster, "attacker", _attacker);
            SetField(_caster, "actionStateController", root.AddComponent<ActionStateController>());
            _caster.SetDependencies(_scheduler, new FakeSkillFactory(), coordinator, messages: null);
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
            Action endPrevious = CastOnce();
            Invoke(_caster, "Initialize");

            endPrevious();

            Assert.That(SkillTimer.IsRunning, Is.False, "이전 스폰의 투사체가 새 타이머를 재개하면 안 된다.");
            AssertOwnedCounts(1);
        }

        [Test]
        public void Spawn_WithoutSkillAfterSkill_LeavesNothing()
        {
            Invoke(_caster, "Initialize");
            _unit.Loadout = CreateLoadout(hasSkill: false);

            Invoke(_caster, "Initialize");

            Assert.That(GetValue<ISkillCasting>("_casting"), Is.Null);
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
            Assert.That(_attacker.Shots, Is.Empty);

            EnterCombat();
            Invoke(_caster, "Update");
            Assert.That(_attacker.Shots.Count, Is.EqualTo(1));
        }

        /// <summary>적중과 취소가 모두 끝을 알리는지는 ProjectileTests가 검사한다.</summary>
        [Test]
        public void ShotEnded_Twice_StartsCooldownOnce()
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            Action endShot = CastOnce();
            Assert.That(SkillTimer.IsRunning, Is.False, "날아가는 동안에는 쿨타임이 흐르지 않는다.");

            endShot();
            Assert.That(SkillTimer.IsRunning, Is.True);

            SkillTimer.Stop();
            endShot();
            Assert.That(SkillTimer.IsRunning, Is.False, "한 번 닫힌 시전은 쿨타임을 다시 시작하지 않는다.");
        }

        [Test]
        public void ShotEnded_AfterDowned_DoesNotResumeCooldown()
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            Action endShot = CastOnce();

            ((IStateListener<UnitActionState>)_caster).OnStateEnter(UnitActionState.Downed);
            endShot();

            Assert.That(SkillTimer.IsRunning, Is.False);
            Assert.That(IsReady, Is.False);
        }

        [Test]
        public void ShotEnded_AfterBattleRestarted_ResumesOnlyCurrentCast()
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            Action endPrevious = CastOnce();
            ((IStateListener<RoundPhase>)_caster).OnStateExit(RoundPhase.Combat);
            _round.LoseCombat();
            _round.CompleteDefeat();
            EnterCombat();
            Action endCurrent = CastOnce();

            endPrevious();
            Assert.That(SkillTimer.IsRunning, Is.False, "지난 전투의 시전이 이번 쿨타임을 시작하면 안 된다.");

            endCurrent();
            Assert.That(SkillTimer.IsRunning, Is.True);
        }

        [Test]
        public void Cast_LaunchFails_ClosesCastAndStartsCooldown()
        {
            Invoke(_caster, "Initialize");
            EnterCombat();
            _attacker.IsLaunchFailing = true;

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

        /// <summary>한 번 시전하고, 그 공격이 끝났음을 알리는 함수를 돌려준다.</summary>
        private Action CastOnce()
        {
            int before = _attacker.Shots.Count;
            Invoke(_caster, "Update");
            Assert.That(_attacker.Shots.Count, Is.EqualTo(before + 1), "시전 수");
            return _attacker.Shots.Last();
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
                FakeSkillAsset skill = ScriptableObject.CreateInstance<FakeSkillAsset>();
                _created.Add(skill);
                SetField(skill, "coolTime", CoolTimeSeconds, typeof(SkillAsset));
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
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{type.Name}.{fieldName} 필드를 찾지 못했다.");
            return field;
        }

        /// <summary>항상 쓸 수 있는 스킬을 실제 공통 시전 순서에 연결한다.</summary>
        private sealed class FakeSkillFactory : ISkillFactory
        {
            public void Validate(SkillDefinition definition)
            {
            }

            public ISkillCasting Create(SkillDefinition definition, ISkillHost host)
            {
                return new SkillCasting(new FakeSkill(), new FakePresentation(), host);
            }
        }

        private sealed class FakeSkill : ISkill
        {
            public bool CanCast(ISkillCasterState caster)
            {
                return true;
            }

            public ShotRequest CreateShot()
            {
                return new ShotRequest(AttackCause.Skill, _ => 0f);
            }
        }

        private sealed class FakePresentation : ISkillPresentation
        {
            public void ShowCast()
            {
            }
        }

        private sealed class FakeSkillAsset : SkillAsset
        {
            protected override SkillDefinition CreateDefinition(
                int id, string displayName, float coolTimeSeconds, IReadOnlyDictionary<string, SkillCoefficient> coefficients)
            {
                return new FakeSkillDefinition(id, displayName, coolTimeSeconds, coefficients);
            }
        }

        private sealed class FakeSkillDefinition : SkillDefinition
        {
            public FakeSkillDefinition(
                int id, string displayName, float coolTimeSeconds, IReadOnlyDictionary<string, SkillCoefficient> coefficients)
                : base(id, displayName, coolTimeSeconds, coefficients)
            {
            }

            public override string BehaviorId => "Fake";
        }

        /// <summary>투사체를 만들지 않고, 발사마다 받은 끝 알림을 시험이 부를 수 있게 보관한다.</summary>
        private sealed class FakeAttackSource : AttackSource
        {
            public readonly List<Action> Shots = new List<Action>();

            public bool IsLaunchFailing;

            public override BattleUnit Unit => null;

            public override AttackTarget Victim => null;

            public override void Launch(AttackTarget target, ShotRequest request, Action onEnded)
            {
                if (IsLaunchFailing)
                {
                    throw new InvalidOperationException("발사 실패");
                }
                Shots.Add(onEnded);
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
