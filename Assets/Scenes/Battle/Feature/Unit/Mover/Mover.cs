using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Units.ActionStates;
using Tatica.Battle.Units.Domain.Contracts;
using UnityEngine;

namespace Scenes.Battle.Feature.Units
{
    public class Mover : MonoBehaviour, IStateListener<UnitActionState>
    {
        [SerializeField] private ActionStateController actionStateController;
        [SerializeField] private Feature.Units.Unit unit;

        private Rigidbody2D _rigidbody2D;

        private void Awake()
        {
            _rigidbody2D = GetComponent<Rigidbody2D>();
            unit.StatSheet.MoveSpeed.OnChange += OnMoveSpeedChanged;

            // IStateListener 등록
            actionStateController.RegisterListener(this);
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

        private void OnDestroy()
        {
            unit.StatSheet.MoveSpeed.OnChange -= OnMoveSpeedChanged;
            actionStateController.UnregisterListener(this);
        }
    }
}
