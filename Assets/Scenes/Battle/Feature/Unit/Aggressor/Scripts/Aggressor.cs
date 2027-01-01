using Common.Scripts.GlobalEventBus;
using Common.Scripts.ObjectPool;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Units.ActionStates;
using Tatica.Battle.Units.Domain.Contracts;
using UnityEngine;

namespace Scenes.Battle.Feature.Aggressors
{
    public class Aggressor : MonoBehaviour, IStateListener<UnitActionState>
    {
        private Rigidbody2D _rigidbody2d;

        [SerializeField] private Poolable poolable;
        [SerializeField] private ActionStateController actionStateController;

        private void Awake()
        {
            _rigidbody2d = GetComponent<Rigidbody2D>();

            // IStateListener 등록
            actionStateController.RegisterListener(this);
        }

        private void OnDisable()
        {
            _rigidbody2d.linearVelocity = Vector2.zero;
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
            GlobalEventBus.Publish(new AggressorDefeatedEventDto());
            poolable.DeSpawn();
        }

    }
}
