using System;
using System.Collections.Generic;
using Common.Scripts.DynamicRepeater;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Units.ActionStates;
using Scenes.Battle.Feature.Unit.Skills.Castables;
using Scenes.Battle.Feature.Units.Attackables;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using UnityEngine;


namespace Scenes.Battle.Feature.Units.Attackers
{
    public class Attacker : MonoBehaviour, IStateListener<UnitActionState>
    {
        [SerializeField] private float range;
        [SerializeField] private float attackSpeed;
        [SerializeField] private Unit unit;
        [SerializeField] private ActionStateController actionStateController;
        public Unit Unit => unit;

        private CircleCollider2D _circleCollider2D;
        private Victim _victim;
        public Victim Victim => _victim;

        public Action<Victim> OnTargetEnter;
        public Action<Victim> OnTargetExit;

        /// <summary>공격이 대상에 적중했을 때 발생한다. HookProvider가 구독하여 SE에 전달한다.</summary>
        public event Action<AttackContext> OnAttackHitEvent;

        private DynamicRepeater _attackRepeater;
        /// <summary>사거리 내에 있는 적 Victim 목록. 타겟 소실 시 재탐색에 사용한다.</summary>
        private readonly List<Victim> _victimsInRange = new();

        private AttackCast _attackCast;

        /// <summary>_victimsInRange와 같은 순서의 위치. 대상을 고를 때마다 할당하지 않도록 재사용한다.</summary>
        private readonly List<CombatPosition> _candidatePositions = new();

        private void Awake()
        {
            _circleCollider2D = GetComponent<CircleCollider2D>();
            unit.OnSpawnEvent += SetStats;

            // IStateListener 등록
            actionStateController.RegisterListener(this);

            _attackCast = new AttackCast(this);
        }

        // Update는 더 이상 필요 없음 - 상태 전환 로직이 ActionStateController로 이동

        private void SetStats(Unit unit)
        {
            _circleCollider2D.radius = unit.StatSheet.AttackRange.CurrentValue;
            attackSpeed = unit.StatSheet.AttackSpeed.CurrentValue;

            // 풀에서 다시 나온 유닛이면 이전 스폰의 구독이 남아 있다.
            unit.StatSheet.AttackRange.OnChange -= OnAttackRangeChanged;
            unit.StatSheet.AttackSpeed.OnChange -= OnAttackSpeedChanged;
            unit.StatSheet.AttackRange.OnChange += OnAttackRangeChanged;
            unit.StatSheet.AttackSpeed.OnChange += OnAttackSpeedChanged;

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
            int nearest = CombatResolver.FindNearestTarget(ReadPosition(transform), _candidatePositions);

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

        /// <summary>공격 적중을 알린다. Victim.Hit에서 호출된다.</summary>
        public void NotifyAttackHit(AttackContext context) => OnAttackHitEvent?.Invoke(context);

        /// <summary>풀로 반환되면 Attack 상태의 Exit가 오지 않으므로 공격 반복을 직접 멈춘다.</summary>
        private void OnDisable()
        {
            _attackRepeater?.Stop();
        }

        private void OnDestroy()
        {
            unit.OnSpawnEvent -= SetStats;
            unit.StatSheet.AttackRange.OnChange -= OnAttackRangeChanged;
            unit.StatSheet.AttackSpeed.OnChange -= OnAttackSpeedChanged;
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
            if (_victim != null)
            {
                _attackCast.Cast();
            }
        }

    }
}
