using Tatica.Battle.Units.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Combat.Infrastructure.Contracts
{
    /// <summary>공격을 받는 유닛 쪽 창구. 효과는 구체 피격 컴포넌트 대신 이 타입을 쓴다.</summary>
    public abstract class AttackTarget : MonoBehaviour
    {
        public abstract Unit Unit { get; }

        /// <summary>피해를 적용하고, 전장에 남아 있는 공격자의 적중 이벤트를 발행한다.</summary>
        public abstract void Hit(AttackContext context);
    }
}
