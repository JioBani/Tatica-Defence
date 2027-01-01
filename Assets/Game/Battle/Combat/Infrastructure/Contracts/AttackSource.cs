using System;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Combat.Application.Contracts;
using UnityEngine;

namespace Tatica.Battle.Combat.Infrastructure.Contracts
{
    /// <summary>공격을 발사하고 적중을 알리는 유닛 쪽 창구. 스킬과 효과는 구체 공격기 대신 이 타입을 쓴다.</summary>
    public abstract class AttackSource : MonoBehaviour
    {
        /// <summary>공격이 대상에 적중했을 때 발생한다. HookProvider가 구독하여 SE에 전달한다.</summary>
        public event Action<AttackContext> OnAttackHitEvent;

        public abstract Unit Unit { get; }

        /// <summary>현재 노리는 대상. 사거리 안에 없으면 null이다.</summary>
        public abstract Victim Victim { get; }

        /// <summary>대상에게 투사체를 쏜다. 결과는 execution에 적중이나 취소로 한 번만 전달된다.</summary>
        public abstract void Launch(Victim target, IShotExecution execution);

        /// <summary>공격 적중을 알린다. Victim.Hit에서 호출된다.</summary>
        public void NotifyAttackHit(AttackContext context)
        {
            OnAttackHitEvent?.Invoke(context);
        }
    }
}
