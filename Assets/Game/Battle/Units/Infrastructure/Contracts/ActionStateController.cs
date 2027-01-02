using System;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>
    /// 유닛의 행동 상태를 씬에 연결한다. 프레임과 라운드 단계를 전달하고 상태 리스너에 알린다.
    /// 상태의 원본과 전이 순서는 UnitActionFlow에 있다.
    /// HP 회복이나 외형 변경처럼 상태에 따른 동작은 IStateListener로 구독해 처리한다.
    /// </summary>
    public class ActionStateController : MonoBehaviour,
        IStateSource<UnitActionState>, IStateListener<RoundPhase>, IUnitActionHost
    {
        [SerializeField] private UnitActionState showState; // 인스펙터 노출용

        [SerializeField] private Unit self;
        [SerializeField] private AttackSource attacker;
        [SerializeField] private bool canMove;

        private readonly SafeIterationList<IStateListener<UnitActionState>> _listeners = new();

        private IUnitActionFlow _flow;
        private RoundCoordinator _roundCoordinator; // 리스너를 등록한 라운드. 해제도 이 객체에 요청한다.

        // 다른 컴포넌트가 이 컴포넌트의 Awake보다 먼저 상태를 읽을 수 있어 처음 쓸 때 만든다.
        private IUnitActionFlow Flow => _flow ??= CreateFlow();

        public UnitActionState CurrentState => Flow.CurrentState;

        /// <summary>이 상태를 가진 유닛의 생성 번호. 풀로 돌아가면 None이 된다.</summary>
        public UnitSpawnId UnitId => self.SpawnId;

        private void OnEnable()
        {
            _roundCoordinator = RoundCoordinator.Instance;
            _roundCoordinator.RegisterListener(this);
            Flow.Start();
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (_roundCoordinator != null)
            {
                _roundCoordinator.UnregisterListener(this);
            }
            _roundCoordinator = null;
        }

        private void Update()
        {
            showState = CurrentState;
            Flow.Tick();
        }

        private IUnitActionFlow CreateFlow()
        {
            IUnitFlowFactory factory = GetComponent<IUnitFlowFactory>()
                ?? throw new InvalidOperationException($"유닛 '{name}'에 IUnitFlowFactory 컴포넌트가 없어 행동 상태를 만들 수 없다.");
            return factory.CreateActionFlow(this, canMove);
        }

        public void RegisterListener(IStateListener<UnitActionState> listener)
        {
            if (listener != null && !_listeners.Contains(listener))
            {
                _listeners.Add(listener);
            }
        }

        public void UnregisterListener(IStateListener<UnitActionState> listener)
        {
            if (listener != null)
            {
                _listeners.Remove(listener);
            }
        }

        /// <summary>다음 웨이브 미리보기로 세워 둘 때 호출된다.</summary>
        public void FreezeForPreview()
        {
            Flow.FreezeForPreview();
        }

        // IStateListener<RoundPhase> 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            Flow.HandlePhaseEntered(phaseType);
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType) { }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType) { }

        // IUnitActionHost 명시적 구현
        float IUnitActionHost.Health => self.StatSheet.Health.Value;

        bool IUnitActionHost.HasTarget => attacker.Victim != null;

        void IUnitActionHost.NotifyStateExited(UnitActionState state)
        {
            foreach (IStateListener<UnitActionState> listener in _listeners)
            {
                listener.OnStateExit(state);
            }
        }

        void IUnitActionHost.NotifyStateEntered(UnitActionState state)
        {
            foreach (IStateListener<UnitActionState> listener in _listeners)
            {
                listener.OnStateEnter(state);
            }
        }

        void IUnitActionHost.NotifyStateRunning(UnitActionState state)
        {
            foreach (IStateListener<UnitActionState> listener in _listeners)
            {
                listener.OnStateRun(state);
            }
        }
    }
}
