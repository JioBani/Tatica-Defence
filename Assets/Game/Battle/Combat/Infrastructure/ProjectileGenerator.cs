using System;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Combat.Infrastructure
{
    /// <summary>투사체를 풀에서 꺼내 발사한다.</summary>
    public class ProjectileGenerator : MonoBehaviour, IDependencyReceiver<ICombatResolver>, IDependencyReceiver<IRoundStatus>
    {
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private Transform projectileParent;

        [Header("씬 의존성")]
        [SerializeField] private ObjectPooler objectPooler;

        private ICombatResolver _combat;
        private IRoundStatus _round;
        private Func<BattleAttempt> _readBattle; // 발사마다 할당하지 않도록 재사용한다.

        public void SetDependency(ICombatResolver combat)
        {
            _combat = combat;
        }

        public void SetDependency(IRoundStatus round)
        {
            _round = round;
        }

        /// <summary>전투 중이고 대상이 전장에 있는지 알린다. 정비 중에는 미리보기 침략자가 사거리에 들 수 있다.</summary>
        public bool CanLaunchAt(AttackTarget target)
        {
            return _round.CurrentBattle.IsActive && target.Unit.SpawnId.IsValid;
        }

        /// <summary>대상에게 투사체 한 발을 쏜다. 발사하지 못하면 투사체를 풀로 돌려보내고 예외를 그대로 전달한다.</summary>
        public void Launch(AttackSource attacker, AttackTarget target, IShotExecution execution)
        {
            _readBattle ??= () => _round.CurrentBattle;

            GameObject spawned = objectPooler.Spawn(projectilePrefab, projectileParent);
            try
            {
                spawned.GetComponent<Projectile>().Launch(attacker, target, execution, _combat, _readBattle);
            }
            catch
            {
                objectPooler.DeSpawn(spawned.GetComponent<Poolable>());
                throw;
            }
        }
    }
}
