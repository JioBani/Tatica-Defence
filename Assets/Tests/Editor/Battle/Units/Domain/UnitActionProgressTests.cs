using System;
using NUnit.Framework;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Units.Domain
{
    public class UnitActionProgressTests
    {
        private const float FullHealth = 100f;

        [Test]
        public void UnitActionState_SerializedValues_KeepNumbersAndNames()
        {
            // 프리팹의 숫자와 애니메이터·QA 명세의 이름이 이 값을 그대로 쓴다.
            Assert.That(Enum.GetNames(typeof(UnitActionState)),
                Is.EqualTo(new[] { "Idle", "Move", "Attack", "Downed", "Freeze", "Waiting" }));
            Assert.That(Enum.GetValues(typeof(UnitActionState)), Is.EqualTo(new[]
            {
                (UnitActionState)0, (UnitActionState)1, (UnitActionState)2,
                (UnitActionState)3, (UnitActionState)4, (UnitActionState)5,
            }));
        }

        [TestCase(true, UnitActionState.Move)]
        [TestCase(false, UnitActionState.Idle)]
        public void StateWithoutTarget_ByMobility_ReturnsMoveOrIdle(bool canMove, UnitActionState expected)
        {
            Assert.That(new UnitActionProgress(canMove).StateWithoutTarget, Is.EqualTo(expected));
        }

        [TestCase(UnitActionState.Idle, false)]
        [TestCase(UnitActionState.Move, false)]
        [TestCase(UnitActionState.Attack, false)]
        [TestCase(UnitActionState.Idle, true)]
        [TestCase(UnitActionState.Move, true)]
        [TestCase(UnitActionState.Attack, true)]
        public void ResolveNext_NoHealthInCombat_ReturnsDownedRegardlessOfTarget(UnitActionState state, bool hasTarget)
        {
            UnitActionProgress progress = CreateIn(state, canMove: true);

            Assert.That(progress.ResolveNext(0f, hasTarget), Is.EqualTo(UnitActionState.Downed));
            Assert.That(progress.ResolveNext(-1f, hasTarget), Is.EqualTo(UnitActionState.Downed));
            Assert.That(progress.State, Is.EqualTo(state), "판정은 상태를 바꾸지 않는다.");
        }

        [Test]
        public void ResolveNext_OutOfCombat_KeepsState(
            [Values(UnitActionState.Downed, UnitActionState.Freeze, UnitActionState.Waiting)] UnitActionState state,
            [Values(0f, FullHealth)] float health,
            [Values] bool hasTarget)
        {
            Assert.That(CreateIn(state, canMove: true).ResolveNext(health, hasTarget), Is.EqualTo(state));
        }

        [TestCase(UnitActionState.Idle)]
        [TestCase(UnitActionState.Move)]
        [TestCase(UnitActionState.Attack)]
        public void ResolveNext_HasTarget_ReturnsAttack(UnitActionState state)
        {
            Assert.That(CreateIn(state, canMove: false).ResolveNext(FullHealth, true), Is.EqualTo(UnitActionState.Attack));
        }

        [TestCase(UnitActionState.Attack, true, UnitActionState.Move)]
        [TestCase(UnitActionState.Attack, false, UnitActionState.Idle)]
        [TestCase(UnitActionState.Idle, true, UnitActionState.Idle)]
        [TestCase(UnitActionState.Idle, false, UnitActionState.Idle)]
        [TestCase(UnitActionState.Move, true, UnitActionState.Move)]
        [TestCase(UnitActionState.Move, false, UnitActionState.Move)]
        public void ResolveNext_NoTarget_LeavesOnlyAttack(UnitActionState state, bool canMove, UnitActionState expected)
        {
            Assert.That(CreateIn(state, canMove).ResolveNext(FullHealth, false), Is.EqualTo(expected));
        }

        [TestCase(RoundPhase.End, UnitActionState.Freeze)]
        [TestCase(RoundPhase.RoundLose, UnitActionState.Freeze)]
        [TestCase(RoundPhase.BattleWin, UnitActionState.Freeze)]
        [TestCase(RoundPhase.BattleLose, UnitActionState.Freeze)]
        [TestCase(RoundPhase.Maintenance, UnitActionState.Waiting)]
        [TestCase(RoundPhase.Combat, UnitActionState.Idle)]
        public void ResolvePhase_PhaseWithFixedState_ReturnsState(RoundPhase phase, UnitActionState expected)
        {
            Assert.That(new UnitActionProgress(false).ResolvePhase(phase), Is.EqualTo(expected));
        }

        [Test]
        public void ResolvePhase_CombatForMovingUnit_ReturnsMove()
        {
            Assert.That(new UnitActionProgress(true).ResolvePhase(RoundPhase.Combat), Is.EqualTo(UnitActionState.Move));
        }

        [Test]
        public void ResolvePhase_Ready_KeepsState()
        {
            Assert.That(new UnitActionProgress(false).ResolvePhase(RoundPhase.Ready), Is.Null);
        }

        private static UnitActionProgress CreateIn(UnitActionState state, bool canMove)
        {
            var progress = new UnitActionProgress(canMove);
            progress.MoveTo(state);
            return progress;
        }
    }
}
