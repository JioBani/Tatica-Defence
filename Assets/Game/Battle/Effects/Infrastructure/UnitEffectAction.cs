using System;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>유닛 하나에 하는 효과 행동. 만들 때의 스폰을 기억해, 풀로 돌아가거나 다시 나온 유닛에는 실행되지 않는다.</summary>
    public sealed class UnitEffectAction : IEffectAction
    {
        private readonly Unit _target;
        private readonly UnitSpawnId _targetId;
        private readonly Action _execute;

        /// <param name="isIndependent">효과가 먼저 걷혀도 실행하면 true.</param>
        public UnitEffectAction(Unit target, Action execute, bool isIndependent = false)
        {
            _target = target;
            _targetId = target.SpawnId;
            _execute = execute;
            IsIndependent = isIndependent;
        }

        public bool IsIndependent { get; }

        public bool HasValidTarget => _targetId.IsValid && _targetId.Equals(_target.SpawnId);

        public void Execute()
        {
            _execute();
        }
    }
}
