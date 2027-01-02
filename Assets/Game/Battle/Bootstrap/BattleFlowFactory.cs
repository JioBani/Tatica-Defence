using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>전장 씬에 하나만 두고 라운드 진행과 효과 대기열을 만들어 준다.</summary>
    [DisallowMultipleComponent]
    public sealed class BattleFlowFactory : MonoBehaviour, IRoundFlowFactory, IEffectReactionQueueFactory
    {
        public IRoundControl Create(IRoundHost host)
        {
            return new RoundFlow(host);
        }

        public IEffectReactionQueue Create(IRoundFlow rounds)
        {
            return EffectReactionQueue.CreateFor(rounds);
        }
    }
}
