using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure
{
    public class Invader : MonoBehaviour, IStateListener<UnitActionState>
    {
        [SerializeField] private Poolable poolable;
        [SerializeField] private ActionStateController actionStateController;

        private EventBus _events;

        /// <summary>풀이 객체를 만들 때 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(EventBus events)
        {
            _events = events;
        }

        private void Awake()
        {
            // IStateListener 등록
            actionStateController.RegisterListener(this);
        }

        // IStateListener 명시적 구현
        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Downed)
            {
                OnDown();
            }
        }

        void IStateListener<UnitActionState>.OnStateRun(UnitActionState stateType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType)
        {
            // Exit 단계에서는 특별한 동작 없음
        }

        private void OnDestroy()
        {
            actionStateController.UnregisterListener(this);
        }

        private void OnDown()
        {
            // 처치 순간을 1회 통지한다 — 남은 침략자 수 카운트다운이 처치를 누적 집계하는 원천(풀 재사용과 무관하게 정확).
            _events.Publish(new InvaderDefeated());
            poolable.DeSpawn();
        }

    }
}
