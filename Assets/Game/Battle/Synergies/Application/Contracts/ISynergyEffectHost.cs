using System;
using System.Collections.Generic;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>시너지 효과가 걸린 소환수와 전장을 읽고 바꾸는 창구. 효과 하나가 하나씩 가진다.</summary>
    public interface ISynergyEffectHost
    {
        /// <summary>사건 반응과 추가 피해의 출처를 구분하는 키. 시너지 하나는 소환수 하나에 효과를 하나만 건다.</summary>
        EffectKey Key { get; }

        /// <summary>효과가 걸린 소환수의 능력치와 체력.</summary>
        IUnitStats Stats { get; }

        /// <summary>효과가 걸린 소환수의 능력치에 이 효과가 주던 수정을 한 번에 새 값으로 바꾼다.</summary>
        void SetModifier(UnitStatKind kind, StatModifierType type, float value);

        /// <summary>이 효과가 준 수정만 걷는다. 준 적이 없으면 아무것도 바뀌지 않는다.</summary>
        void RemoveModifiers();

        /// <summary>효과가 걸린 소환수를 빼고, 같은 시너지를 배정받아 지금 전장에 배치된 소환수.</summary>
        IReadOnlyList<ISynergyHolder> GetOtherHolders();

        /// <summary>대상에게 할 행동을 만든다. 실행할 때 대상이 전장을 떠났거나 다른 유닛으로 재사용됐으면 실행하지 않는다.</summary>
        /// <param name="isIndependent">이 효과가 먼저 걷혀도 실행하면 true.</param>
        IEffectAction CreateAction(UnitSpawnId target, Action<IEffectTarget> execute, bool isIndependent = false);
    }
}
