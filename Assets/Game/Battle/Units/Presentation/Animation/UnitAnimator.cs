// ─────────────────────────────────────────────
// UnitAnimator: Unit 소환 시 애니메이션 컨트롤러를 할당하고,
// 공격속도에 따라 Attack 애니메이션 속도를 자동 조절한다.
// ─────────────────────────────────────────────
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Units.Presentation.Animation
{
    /// <summary>Unit의 ActionState에 연동하여 애니메이션을 자동 전환하는 컴포넌트.</summary>
    public class UnitAnimator : StateAnimator<UnitActionState>
    {
        [SerializeField] private Unit unit;

        private float _attackSpeed;

        protected override void Awake()
        {
            base.Awake();
            unit.OnSpawnEvent += OnSpawn;
        }

        /// <summary>유닛 소환 시 호출된다.</summary>
        private void OnSpawn(Unit spawnedUnit)
        {
            var controller = spawnedUnit.Loadout.Unit.GetAnimatorByStar(spawnedUnit.StatSheet.Star);
            Initialize(controller);

            _attackSpeed = spawnedUnit.StatSheet.AttackSpeed.CurrentValue;

            // 풀에서 다시 나온 유닛이면 이전 스폰의 구독이 남아 있다.
            spawnedUnit.StatSheet.AttackSpeed.OnChange -= OnAttackSpeedChanged;
            spawnedUnit.StatSheet.AttackSpeed.OnChange += OnAttackSpeedChanged;
            SetTargetDuration(UnitActionState.Attack, 1f / _attackSpeed);
        }

        /// <summary>공격속도 변경 시 호출된다.</summary>
        private void OnAttackSpeedChanged(float value)
        {
            _attackSpeed = value;
            SetTargetDuration(UnitActionState.Attack, 1f / _attackSpeed);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            unit.OnSpawnEvent -= OnSpawn;
            unit.StatSheet.AttackSpeed.OnChange -= OnAttackSpeedChanged;
        }
    }
}
