using System.Collections.Generic;

namespace Tatica.Battle.Effects.Infrastructure.Contracts
{
    /// <summary>
    /// SE에서 특정 훅을 찾아 모아 두는 추상 기본 클래스.
    /// 서브클래스는 게임 이벤트 발생 시 StatusEffects를 읽어 훅을 실행한다.
    /// </summary>
    /// <typeparam name="T">실행할 훅의 타입.</typeparam>
    public abstract class StatusEffectHookProvider<T> : IStatusEffectHookProvider where T : class
    {
        /// <summary>걸려 있는 SE의 훅 목록. 훅이 실행되는 동안 늘거나 줄 수 있으므로 직접 순회하며 실행하지 않는다.</summary>
        protected readonly List<T> StatusEffects = new();

        /// <summary>SE 추가 시 훅이 있으면 캐싱한다.</summary>
        public void OnStatusEffectAdded(StatusEffect statusEffect)
        {
            T hook = FindHook(statusEffect);
            if (hook != null)
            {
                StatusEffects.Add(hook);
            }
        }

        /// <summary>SE 제거 시 캐시에서 제거한다.</summary>
        public void OnStatusEffectRemoved(StatusEffect statusEffect)
        {
            T hook = FindHook(statusEffect);
            if (hook != null)
            {
                StatusEffects.Remove(hook);
            }
        }

        /// <summary>리소스를 정리한다. 필요 시 서브클래스에서 오버라이드한다.</summary>
        public virtual void Dispose()
        {
        }

        /// <summary>SE에 이 훅이 없으면 null이다. 기본은 SE가 직접 구현한 훅을 쓴다.</summary>
        protected virtual T FindHook(StatusEffect statusEffect)
        {
            return statusEffect as T;
        }
    }
}
