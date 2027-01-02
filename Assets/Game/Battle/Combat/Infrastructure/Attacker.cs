using System;
using System.Collections.Generic;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Combat.Infrastructure
{
    /// <summary>사거리 안의 대상을 고르고 공격 상태인 동안 공격 속도에 맞춰 투사체를 쏜다.</summary>
    public class Attacker : AttackSource,
        IStateListener<UnitActionState>, IDependencyReceiver<ProjectileGenerator>, IDependencyReceiver<ICombatResolver>
    {
        private static readonly ShotRequest NormalShot =
            new ShotRequest(AttackCause.BasicAttack, stats => stats.Attack.CurrentValue);

        [SerializeField] private float range;
        [SerializeField] private float attackSpeed;
        [SerializeField] private Unit unit;
        [SerializeField] private ActionStateController actionStateController;
        public override Unit Unit => unit;

        private CircleCollider2D _circleCollider2D;
        private Victim _victim;
        public override AttackTarget Victim => _victim;

        public Action<Victim> OnTargetEnter;
        public Action<Victim> OnTargetExit;

        private DynamicRepeater _attackRepeater;
        /// <summary>사거리 내에 있는 적 Victim 목록. 타겟 소실 시 재탐색에 사용한다.</summary>
        private readonly List<Victim> _victimsInRange = new();

        /// <summary>_victimsInRange와 같은 순서의 위치. 대상을 고를 때마다 할당하지 않도록 재사용한다.</summary>
        private readonly List<CombatPosition> _candidatePositions = new();

        private ProjectileGenerator _projectiles;
        private ICombatResolver _combat;

        public void SetDependency(ProjectileGenerator projectiles)
        {
            _projectiles = projectiles;
        }

        public void SetDependency(ICombatResolver combat)
        {
            _combat = combat;
        }

        private void Awake()
        {
            _circleCollider2D = GetComponent<CircleCollider2D>();
            unit.OnSpawnEvent += SetStats;

            // IStateListener 등록
            actionStateController.RegisterListener(this);
        }

        // Update는 더 이상 필요 없음 - 상태 전환 로직이 ActionStateController로 이동

        private void SetStats(Unit unit)
        {
            _circleCollider2D.radius = unit.Stats.AttackRange.CurrentValue;
            attackSpeed = unit.Stats.AttackSpeed.CurrentValue;

            // 풀에서 다시 나온 유닛이면 이전 스폰의 구독이 남아 있다.
            unit.Stats.AttackRange.OnChange -= OnAttackRangeChanged;
            unit.Stats.AttackSpeed.OnChange -= OnAttackSpeedChanged;
            unit.Stats.AttackRange.OnChange += OnAttackRangeChanged;
            unit.Stats.AttackSpeed.OnChange += OnAttackSpeedChanged;

            _attackRepeater?.Dispose();
            _attackRepeater = new DynamicRepeater(
                intervalNow: () => TimeSpan.FromSeconds(1 / attackSpeed),
                job : async () => Attack()
            );
        }

        private void OnAttackRangeChanged(float value)
        {
            _circleCollider2D.radius = value;
        }

        private void OnAttackSpeedChanged(float value)
        {
            attackSpeed = value;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Victim")) return;

            Victim newVictim = other.GetComponent<Victim>();
            if (newVictim.Unit.fraction == Unit.fraction) return;

            _victimsInRange.Add(newVictim);

            if (_victim == null)
            {
                TryAcquireTarget();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Victim")) return;

            Victim exitVictim = other.GetComponent<Victim>();
            _victimsInRange.Remove(exitVictim);

            if (_victim == exitVictim)
            {
                _victim = null;
                OnTargetExit?.Invoke(exitVictim);
                TryAcquireTarget();
            }
        }

        /// <summary>유효한 타겟이 없을 때 (재)선정을 위해 호출된다.</summary>
        private void TryAcquireTarget()
        {
            // 재선정 전에 파괴되었거나 다운된 후보를 목록에서 제거한다.
            for (int i = _victimsInRange.Count - 1; i >= 0; i--)
            {
                Victim candidate = _victimsInRange[i];
                if (candidate == null ||
                    candidate.Unit.ActionStateController.CurrentState == UnitActionState.Downed)
                {
                    _victimsInRange.RemoveAt(i);
                }
            }

            // 남은 유효 후보 중 공격 주체에서 가장 가까운 대상을 선정한다(진입 순서가 아니라 최근접 거리).
            _candidatePositions.Clear();
            foreach (Victim candidate in _victimsInRange)
            {
                _candidatePositions.Add(ReadPosition(candidate.transform));
            }
            int nearest = _combat.FindNearestTarget(ReadPosition(transform), _candidatePositions);

            // 사거리 안에 유효 후보가 없으면 타겟을 잡지 못한 채로 둔다(정상 흐름 — 획득 알림 없음).
            if (nearest >= 0)
            {
                _victim = _victimsInRange[nearest];
                OnTargetEnter?.Invoke(_victim);
            }
        }

        private static CombatPosition ReadPosition(Transform target)
        {
            Vector3 position = target.position;
            return new CombatPosition(position.x, position.y);
        }

        public override void Launch(AttackTarget target, ShotRequest request, Action onEnded)
        {
            _projectiles.Launch(this, target, new AttackStrike(this, target, request, onEnded, _combat));
        }

        /// <summary>풀로 반환되면 Attack 상태의 Exit가 오지 않으므로 공격 반복을 직접 멈춘다.</summary>
        private void OnDisable()
        {
            _attackRepeater?.Stop();
        }

        private void OnDestroy()
        {
            unit.OnSpawnEvent -= SetStats;
            unit.Stats.AttackRange.OnChange -= OnAttackRangeChanged;
            unit.Stats.AttackSpeed.OnChange -= OnAttackSpeedChanged;
            _attackRepeater?.Dispose();
            _victimsInRange.Clear();
            actionStateController.UnregisterListener(this);
        }

        // IStateListener 명시적 구현
        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Attack)
            {
                StartRepeat();
            }
        }

        void IStateListener<UnitActionState>.OnStateRun(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Attack && _victim != null &&
                _victim.Unit.ActionStateController.CurrentState == UnitActionState.Downed)
            {
                Victim downedVictim = _victim;
                _victim = null;
                OnTargetExit?.Invoke(downedVictim);
                TryAcquireTarget();
            }
        }

        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Attack)
            {
                EndAttackRepeat();
            }
        }

        private void StartRepeat()
        {
            _attackRepeater.Start();
        }

        private void EndAttackRepeat()
        {
            _attackRepeater.Stop();
        }

        private void Attack()
        {
            // 발사 예외는 공격 반복을 멈추므로 쏠 수 없는 동안은 이번 차례만 건너뛴다.
            if (_victim != null && _projectiles.CanLaunchAt(_victim))
            {
                Launch(_victim, NormalShot, onEnded: null);
            }
        }
    }
}
