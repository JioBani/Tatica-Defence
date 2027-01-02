using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Combat.Infrastructure
{
    // TODO: 필요 시 OnGetHit 이벤트를 추가하여 피격 사실을 외부에 알린다.
    //       AttackSource.OnAttackHitEvent는 "공격 주체가 공격에 성공했음"을 알리는 이벤트이고,
    //       Victim.OnGetHit은 "자신이 피격당했음"을 알리는 이벤트로 역할을 분리한다.
    //       (예: 피격 시 반격, 가시 효과, 피격 VFX 등에 활용)

    public class Victim : AttackTarget
    {
        [SerializeField] private Unit unit;
        public override Unit Unit => unit;

        public override void Hit(AttackContext context)
        {
            unit.TakeDamage(context.Hit.Damage);
            context.Attacker?.NotifyAttackHit(context);
        }
    }
}
