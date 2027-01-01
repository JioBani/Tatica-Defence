// ─────────────────────────────────────────────
// ActionStateController: 유닛의 행동 상태(Idle/Move/Attack/Downed/Freeze/Waiting) 전환을 관리한다.
// - 상태 전환 조건과 Phase 연동은 이 클래스 내부에서만 작성한다.
// - 상태 변화에 따른 동작(HP 회복, 외형 변경 등)은 외부에서 IStateListener<ActionStateType>를 구독하여 처리한다.
// ─────────────────────────────────────────────
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Units.ActionStates;
using Scenes.Battle.Feature.Units.Attackers;
using Tatica.Battle.Rounds.Domain.Contracts;
using UnityEngine;

namespace Scenes.Battle.Feature.Units.ActionStates
{
    public class ActionStateController : StateBaseController<ActionStateType>, IStateListener<RoundPhase>
    {
        [SerializeField] private Unit self;
        [SerializeField] private Attacker attacker;
        [SerializeField] private bool canMove;

        private readonly ActionStateTransitionRule _transitionRule = new();

        protected override ActionStateType CheckStateTransition(ActionStateType currentState)
        {
            return _transitionRule.CheckTransition(
                currentState, self.StatSheet.Health.Value, attacker.Victim, canMove);
        }

        private void OnEnable()
        {
            RoundCoordinator.Instance.RegisterListener(this);
            StartStateBase(canMove ? ActionStateType.Move : ActionStateType.Idle);
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
        }

        // ── IStateListener<RoundPhase> ──

        /// <summary>
        /// Phase 전환에 따라 ActionState를 변경한다.
        /// End/RoundLose/BattleWin/BattleLose → Freeze, Maintenance → Waiting, Combat → Idle/Move
        /// </summary>
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            var target = _transitionRule.ResolvePhaseTransition(phaseType, canMove);
            if (target.HasValue) RequestStateChange(target.Value);
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType) { }
        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType) { }
    }
}