using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Units;
using Scenes.Battle.Feature.Units.ActionStates;
using Tatica.Battle.Units.Domain.Contracts;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure
{
    /// <summary>이동 상태인 유닛을 현재 이동 속도로 움직인다. 능력치 구독은 스폰부터 풀 반환까지만 유지한다.</summary>
    public class Mover : MonoBehaviour, IStateListener<UnitActionState>
    {
        [SerializeField] private ActionStateController actionStateController;
        [SerializeField] private Unit unit;

        private Rigidbody2D _rigidbody2D;

        private void Awake()
        {
            _rigidbody2D = GetComponent<Rigidbody2D>();
            unit.OnSpawnEvent += OnSpawn;

            // IStateListener 등록
            actionStateController.RegisterListener(this);
        }

        private void OnSpawn(Unit _)
        {
            unit.StatSheet.MoveSpeed.OnChange -= OnMoveSpeedChanged;
            unit.StatSheet.MoveSpeed.OnChange += OnMoveSpeedChanged;

            // 능력치보다 이동 상태가 먼저 정해졌으면 이전 속도로 움직이고 있으므로 맞춘다.
            OnMoveSpeedChanged(unit.StatSheet.MoveSpeed.CurrentValue);
        }

        private void OnMoveSpeedChanged(float value)
        {
            if (actionStateController.CurrentState == UnitActionState.Move)
            {
                Move();
            }
        }

        private void Move()
        {
            _rigidbody2D.linearVelocity = Vector2.left * unit.StatSheet.MoveSpeed.CurrentValue;
        }

        private void Stop()
        {
            _rigidbody2D.linearVelocity = Vector2.zero;
        }

        // IStateListener 명시적 구현
        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Move)
            {
                Move();
            }
        }

        void IStateListener<UnitActionState>.OnStateRun(UnitActionState stateType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Move)
            {
                Stop();
            }
        }

        /// <summary>풀로 돌아가며 걷히는 둔화가 멈춘 유닛을 다시 움직이지 않게 한다.</summary>
        private void OnDisable()
        {
            unit.StatSheet.MoveSpeed.OnChange -= OnMoveSpeedChanged;
            Stop();
        }

        private void OnDestroy()
        {
            unit.OnSpawnEvent -= OnSpawn;
            unit.StatSheet.MoveSpeed.OnChange -= OnMoveSpeedChanged;
            actionStateController.UnregisterListener(this);
        }
    }
}
