using System;
using Common.Scripts.ObjectPool;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using UnityEngine;

namespace Tatica.Battle.Combat.Infrastructure
{
    /// <summary>대상을 따라가는 투사체. 적중이나 취소를 한 번만 전달하고 풀로 돌아간다.</summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private Poolable poolable;
        [SerializeField] private float speed;     // 이동 속도 (units/sec)
        [SerializeField] private float hitRadius;// 타겟에 도달했다고 보는 거리
        [SerializeField] private float maxLifetime;// 안전 타이머

        private ProjectileFlight _flight;
        private AttackSource _attacker;
        private Victim _target;
        private IShotExecution _execution;
        private ObjectPooler _pooler;
        private Func<BattleAttempt> _readBattle;

        /// <summary>풀에서 꺼낼 때마다 한 번 호출한다. 전투 중이 아니거나 유닛이 전장에 없으면 예외가 난다.</summary>
        public void Launch(
            AttackSource attacker, Victim target, IShotExecution execution,
            ObjectPooler pooler, Func<BattleAttempt> readBattle)
        {
            _flight = new ProjectileFlight(
                attacker.Unit.SpawnId, target.Unit.SpawnId, readBattle(), hitRadius, maxLifetime);
            _attacker = attacker;
            _target = target;
            _execution = execution;
            _pooler = pooler;
            _readBattle = readBattle;

            Vector3 origin = attacker.transform.position;
            transform.position = new Vector3(origin.x, origin.y, transform.position.z);
        }

        private void Update()
        {
            if (_flight.CanContinue(_target.Unit.SpawnId, _readBattle()))
            {
                Fly();
            }
            else
            {
                Finish(isHit: false);
            }
        }

        /// <summary>풀 반환이 아닌 경로로 꺼져도 시전자가 끝을 기다리며 멈추지 않게 한다.</summary>
        private void OnDisable()
        {
            Release()?.Cancel();
        }

        private void Fly()
        {
            Vector3 targetPosition = _target.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);

            FlightState state = _flight.Advance(
                Vector3.SqrMagnitude(targetPosition - transform.position), Time.deltaTime);
            if (state != FlightState.Flying)
            {
                Finish(state == FlightState.Hit);
            }
        }

        private void Finish(bool isHit)
        {
            bool isAttackerPresent = _flight.IsAttackerPresent(_attacker.Unit.SpawnId);

            // 결과 처리 중에 꺼지거나 예외가 나도 두 번 끝내지 않도록 먼저 비운다.
            IShotExecution execution = Release();
            try
            {
                if (isHit)
                {
                    execution.Hit(isAttackerPresent);
                }
                else
                {
                    execution.Cancel();
                }
            }
            finally
            {
                _pooler.DeSpawn(poolable);
            }
        }

        /// <summary>맡은 발사를 내려놓고 돌려준다. 이미 끝났으면 null이다.</summary>
        private IShotExecution Release()
        {
            IShotExecution execution = _execution;
            _flight = null;
            _attacker = null;
            _target = null;
            _execution = null;
            return execution;
        }
    }
}
