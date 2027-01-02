using System;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Effects.Infrastructure;

namespace Tatica.Battle.Effects.Infrastructure.Contracts
{
    /// <summary>생성 번호로 가리킨 유닛 하나에 하는 효과 행동. 풀로 돌아가거나 다시 나온 유닛에는 실행되지 않는다.</summary>
    public sealed class UnitEffectAction : IEffectAction
    {
        private readonly SpawnedUnits _units;
        private readonly StatusEffectAsset _definition;
        private readonly UnitSpawnId _target;
        private readonly Action<IEffectTarget> _execute;
        private readonly BubbleMessageSpawner _messages;

        /// <param name="messages">효과 문구를 띄울 곳. 화면이 없으면 null이고 문구를 표시하지 않는다.</param>
        /// <param name="definition">대상에게 상태 효과를 남길 때 쓰는 표시 정보.</param>
        /// <param name="isIndependent">효과가 먼저 걷혀도 실행하면 true.</param>
        public UnitEffectAction(
            SpawnedUnits units, BubbleMessageSpawner messages, StatusEffectAsset definition,
            UnitSpawnId target, Action<IEffectTarget> execute, bool isIndependent)
        {
            _units = units;
            _messages = messages;
            _definition = definition;
            _target = target;
            _execute = execute;
            IsIndependent = isIndependent;
        }

        public bool IsIndependent { get; }

        public bool HasValidTarget => _units.Find(_target) != null;

        public void Execute()
        {
            _execute(new UnitEffectTarget(_units.Find(_target), _units, _messages, _definition));
        }
    }
}
