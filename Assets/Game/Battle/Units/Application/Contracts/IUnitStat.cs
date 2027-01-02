using System;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Application.Contracts
{
    /// <summary>외부에서 읽고 변경을 구독할 수만 있는 능력치.</summary>
    public interface IUnitStat
    {
        UnitStatMetadata Metadata { get; }

        /// <summary>수정자와 범위를 적용한 값.</summary>
        float CurrentValue { get; }

        /// <summary>최종값이 달라졌을 때 바뀐 값으로 알린다. 이때 같은 유닛의 다른 능력치와 체력도 이미 확정되어 있다.</summary>
        event Action<float> OnChange;
    }
}
