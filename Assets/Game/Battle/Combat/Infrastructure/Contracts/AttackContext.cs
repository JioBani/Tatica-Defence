using Tatica.Battle.Combat.Domain.Contracts;

namespace Tatica.Battle.Combat.Infrastructure.Contracts
{
    // TODO: 논타겟 스킬(범위 공격 등)의 경우 Victim이 null일 수 있다.
    //       Victim을 nullable로 변경하거나, 논타겟용 컨텍스트를 별도로 분리하는 리팩토링이 필요하다.

    /// <summary>확정된 적중과 그 적중에 관련된 씬 객체. 객체는 나중에 다른 유닛으로 재사용될 수 있으므로 식별에는 Hit의 번호를 쓴다.</summary>
    public class AttackContext
    {
        public AttackContext(AttackHit hit, AttackSource attacker, AttackTarget victim)
        {
            Hit = hit;
            Attacker = attacker;
            Victim = victim;
        }

        public AttackHit Hit { get; }

        /// <summary>공격을 수행한 쪽. 투사체가 나는 동안 풀로 돌아갔으면 null이다.</summary>
        public AttackSource Attacker { get; }

        /// <summary>피격 대상.</summary>
        public AttackTarget Victim { get; }
    }
}
