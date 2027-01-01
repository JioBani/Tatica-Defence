using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Domain
{
    /// <summary>유닛 하나의 행동 상태 원본과 전이 판정. 통지 순서는 Application이 정한다.</summary>
    public sealed class UnitActionProgress
    {
        private readonly bool _canMove;

        public UnitActionProgress(bool canMove)
        {
            _canMove = canMove;
        }

        public UnitActionState State { get; private set; } = UnitActionState.Idle;

        /// <summary>공격 대상이 없을 때의 상태. 이동하는 유닛은 전진하고 나머지는 제자리에 머문다.</summary>
        public UnitActionState StateWithoutTarget => _canMove ? UnitActionState.Move : UnitActionState.Idle;

        public void MoveTo(UnitActionState next)
        {
            State = next;
        }

        /// <summary>현재 체력과 공격 대상 유무로 다음 상태를 판정한다. 바꿀 조건이 없으면 현재 상태를 반환한다.</summary>
        public UnitActionState ResolveNext(float health, bool hasTarget)
        {
            switch (State)
            {
                case UnitActionState.Idle:
                case UnitActionState.Move:
                case UnitActionState.Attack:
                    // 대상이 있어도 쓰러지는 것이 먼저다.
                    if (health <= 0)
                    {
                        return UnitActionState.Downed;
                    }
                    if (hasTarget)
                    {
                        return UnitActionState.Attack;
                    }
                    return State == UnitActionState.Attack ? StateWithoutTarget : State;

                default:
                    return State;
            }
        }

        /// <summary>라운드 단계에 들어갈 때 바꿀 상태를 반환한다. 상태를 유지하는 단계이면 null이다.</summary>
        public UnitActionState? ResolvePhase(RoundPhase phase)
        {
            switch (phase)
            {
                case RoundPhase.End:
                case RoundPhase.RoundLose:
                case RoundPhase.BattleWin:
                case RoundPhase.BattleLose:
                    return UnitActionState.Freeze;

                case RoundPhase.Maintenance:
                    return UnitActionState.Waiting;

                case RoundPhase.Combat:
                    return StateWithoutTarget;

                default:
                    return null;
            }
        }
    }
}
