using System;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Domain;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Application
{
    /// <summary>시너지 하나의 수와 켜진 단계. 상태를 바꾸는 쪽만 이 타입을 보유하고 다른 기능에는 ISynergyState를 준다.</summary>
    public sealed class SynergyState : ISynergyState
    {
        public SynergyState(SynergyDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        public SynergyDefinition Definition { get; }

        public int Count { get; private set; }

        public bool IsActive => ActiveTierIndex != SynergyTierRule.InactiveIndex;

        public int ActiveTierIndex { get; private set; } = SynergyTierRule.InactiveIndex;

        /// <summary>새 수로 켜진 단계를 다시 정한다. 수가 그대로면 false를 반환한다.</summary>
        public bool Recalculate(int count)
        {
            bool isChanged = Count != count;
            Count = count;
            ActiveTierIndex = SynergyTierRule.FindActiveIndex(Definition.RequiredCounts, count);
            return isChanged;
        }
    }
}
