using System.Collections.Generic;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>보유한 소환수를 찾아 읽는 창구. 소환하거나 제거하지 않는 화면과 시너지 효과가 쓴다.</summary>
    public interface ISummonedUnitList
    {
        /// <summary>대기석과 전장의 모든 소환수. 보유한 순서다.</summary>
        IReadOnlyList<SummonedUnit> SummonedUnits { get; }

        /// <summary>전장에 놓인 소환수.</summary>
        List<SummonedUnit> GetDeployedUnits();
    }
}
