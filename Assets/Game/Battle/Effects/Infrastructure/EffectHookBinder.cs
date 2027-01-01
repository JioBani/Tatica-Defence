using System;
using Tatica.Battle.Effects.Application;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>유닛의 사건 통지를 전장의 반응 대기열에 연결하는 컴포넌트. 프리팹의 HookProviders 오브젝트에 부착한다.</summary>
    public abstract class EffectHookBinder : MonoBehaviour
    {
        private EffectReactionQueue _reactions;

        /// <summary>스폰할 때마다 Unit.SetSpawn보다 먼저 호출한다. 한 전장의 유닛은 같은 대기열을 쓴다.</summary>
        public void SetDependencies(EffectReactionQueue reactions)
        {
            _reactions = reactions ?? throw new ArgumentNullException(nameof(reactions));
        }

        /// <summary>효과가 걸린 유닛에 사건이 일어났을 때 읽는다.</summary>
        protected EffectReactionQueue GetReactions()
        {
            return _reactions ?? throw new InvalidOperationException($"'{name}'에 반응 대기열이 전달되지 않았다. 유닛은 UnitGenerator로 꺼내야 한다.");
        }
    }
}
