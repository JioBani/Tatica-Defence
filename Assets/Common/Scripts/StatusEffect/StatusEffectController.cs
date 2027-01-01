// ─────────────────────────────────────────────
// StatusEffectController: MonoBehaviour. SE 컬렉션과 생명주기를 관리한다.
// 서브클래스가 Awake에서 자기 유닛 유형에 맞는 HookProvider 조합을 등록한다.
// ─────────────────────────────────────────────
using System;
using System.Collections.Generic;
using Common.Scripts.SafeIterationList;
using Common.Scripts.StatusEffect.HookProvider;
using UnityEngine;

namespace Common.Scripts.StatusEffect
{
    /// <summary>
    /// MonoBehaviour. SE 컬렉션과 생명주기를 관리한다.
    /// 서브클래스가 Awake 등에서 AddHookProvider로 HookProvider를 등록한다.
    /// </summary>
    public class StatusEffectController : MonoBehaviour
    {
        private readonly SafeIterationList<StatusEffect> _statusEffects = new();
        private readonly List<IStatusEffectHookProvider> _hookProviders = new();

        /// <summary>인스펙터에서 현재 적용 중인 SE 목록을 확인하기 위한 디버그 리스트.</summary>
        [SerializeField] private List<string> debugActiveEffects = new();

        /// <summary>
        /// SE를 부여한다. OnApply 호출 후 HookProvider에 알림한다. SE 하나는 한 번에 한 유닛에만 걸 수 있다.
        /// </summary>
        public void Apply(StatusEffect statusEffect, StatusEffectContext context)
        {
            if (statusEffect.Controller != null)
            {
                throw new InvalidOperationException(
                    $"{statusEffect.GetType().Name}는 이미 '{statusEffect.Controller.name}'에 걸려 있다.");
            }

            statusEffect.Controller = this;
            _statusEffects.Add(statusEffect);
            debugActiveEffects.Add(GetDebugName(statusEffect));
            statusEffect.OnApply(context);

            // OnApply가 스스로를 걷었으면 사건에 반응하도록 등록하지 않는다.
            if (statusEffect.Controller == this)
            {
                foreach (var hookProvider in _hookProviders)
                {
                    hookProvider.OnStatusEffectAdded(statusEffect);
                }
            }
        }

        /// <summary>
        /// SE를 즉시 제거하고 OnRemove를 한 번 호출한다. 이 유닛에 걸려 있지 않으면 아무것도 하지 않는다.
        /// OnRemove가 일으킨 변화로 다시 제거를 요청받거나 사건이 일어나도 겹치지 않도록 보유와 훅부터 푼다.
        /// </summary>
        public void RemoveImmediate(StatusEffect statusEffect)
        {
            if (statusEffect.Controller == this)
            {
                statusEffect.Controller = null;
                _statusEffects.Remove(statusEffect);
                debugActiveEffects.Remove(GetDebugName(statusEffect));

                foreach (var hookProvider in _hookProviders)
                {
                    hookProvider.OnStatusEffectRemoved(statusEffect);
                }

                statusEffect.OnRemove();
            }
        }

        /// <summary>HookProvider를 등록한다. 바인더 컴포넌트에서 호출한다.</summary>
        public void AddHookProvider(IStatusEffectHookProvider hookProvider)
        {
            _hookProviders.Add(hookProvider);
        }

        /// <summary>여러 HookProvider를 한 번에 등록한다.</summary>
        protected void AddHookProviders(params IStatusEffectHookProvider[] hookProviders)
        {
            foreach (var hookProvider in hookProviders)
                _hookProviders.Add(hookProvider);
        }

        /// <summary>HookProvider를 해제한다.</summary>
        protected void RemoveHookProvider(IStatusEffectHookProvider hookProvider)
        {
            _hookProviders.Remove(hookProvider);
        }

        private void Update()
        {
            foreach (var statusEffect in _statusEffects)
            {
                // 앞선 SE의 갱신으로 걷힌 SE는 순회가 끝날 때까지 목록에 남는다.
                if (statusEffect.Controller == this)
                {
                    statusEffect.OnUpdate();
                }
            }

            RemoveExpiredEffects();
        }

        /// <summary>여러 시너지가 같은 SE 타입을 쓰므로 정의의 표시 이름을 함께 적는다.</summary>
        private static string GetDebugName(StatusEffect statusEffect)
        {
            string typeName = statusEffect.GetType().Name;
            return statusEffect.Definition != null ? $"{typeName}({statusEffect.Definition.DisplayName})" : typeName;
        }

        /// <summary>IsExpired == true인 SE를 일괄 RemoveImmediate한다.</summary>
        private void RemoveExpiredEffects()
        {
            foreach (var statusEffect in _statusEffects)
            {
                if (statusEffect.IsExpired)
                    RemoveImmediate(statusEffect);
            }
        }

        /// <summary>풀로 돌아간 유닛의 SE가 다음에 꺼낸 유닛에 남지 않게 모두 걷는다.</summary>
        private void OnDisable()
        {
            foreach (var statusEffect in _statusEffects)
            {
                RemoveImmediate(statusEffect);
            }
        }

        private void OnDestroy()
        {
            // SE는 먼저 불리는 OnDisable이 모두 걷는다.
            foreach (var hookProvider in _hookProviders)
                hookProvider.Dispose();
        }
    }
}