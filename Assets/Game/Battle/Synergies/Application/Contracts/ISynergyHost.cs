using System.Collections.Generic;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>
    /// 시너지 판정 결과를 전장의 소환수에 반영하는 쪽.
    /// 한 번의 변경은 Remove, Show, Apply, PublishRecalculated 순서로 온다. 바뀐 것이 없는 단계는 오지 않는다.
    /// </summary>
    public interface ISynergyHost
    {
        /// <summary>효과를 걷는다. 이전 단계의 상태를 아직 읽을 수 있다.</summary>
        void Remove(SynergyDefinition synergy, UnitSpawnId unit);

        /// <summary>바뀐 수와 단계를 보여 준다. 걸려 있는 효과는 이때 새 단계의 수치로 바뀐다.</summary>
        void Show(ISynergyState state);

        /// <summary>켜진 시너지의 효과를 건다. 시너지가 없는 소환수에게도 전체 효과를 줄 수 있도록 보유 여부를 함께 알린다.</summary>
        void Apply(SynergyDefinition synergy, UnitSpawnId unit, bool isHolder);

        /// <summary>모든 반영이 끝난 뒤 보유 구성이 바뀐 시너지를 한 번에 알린다.</summary>
        void PublishRecalculated(IReadOnlyList<SynergyDefinition> changed);
    }
}
