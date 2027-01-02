using System;
using Tatica.Battle.Effects.Application.Contracts;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>유닛의 사건 통지를 전장의 반응 대기열에 연결하는 컴포넌트. 프리팹의 HookProviders 오브젝트에 부착한다.</summary>
    public abstract class EffectHookBinder : MonoBehaviour, IEffectReactionReceiver
    {
        private IEffectReactionQueue _reactions;

        /// <inheritdoc/>
        public void SetDependencies(IEffectReactionQueue reactions)
        {
            _reactions = reactions ?? throw new ArgumentNullException(nameof(reactions));
        }

        /// <summary>효과가 걸린 유닛에 사건이 일어났을 때 읽는다.</summary>
        protected IEffectReactionQueue GetReactions()
        {
            return _reactions ?? throw new InvalidOperationException($"'{name}'에 반응 대기열이 전달되지 않았다. 유닛은 전장의 ObjectPooler가 만들어야 한다.");
        }
    }
}
