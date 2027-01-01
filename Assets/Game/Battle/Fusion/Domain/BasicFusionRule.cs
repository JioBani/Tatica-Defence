using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Fusion.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Fusion.Domain
{
    /// <summary>같은 종류, 같은 성급의 소환수 셋을 한 성급 높은 하나로 합치는 규칙. 3성부터는 합치지 않는다.</summary>
    public sealed class BasicFusionRule
    {
        private const int GroupSize = 3;
        private const int MaxStar = 3;

        /// <summary>함께 합성할 셋을 칸의 위치 순서로 찾는다. 첫 번째가 살아남고 나머지는 재료가 된다. 없으면 null이다.</summary>
        public IReadOnlyList<UnitSpawnId> FindGroup(IReadOnlyList<FusionCandidate> candidates)
        {
            return candidates
                .Where(candidate => candidate.Star < MaxStar)
                .GroupBy(candidate => (candidate.UnitDefinitionId, candidate.Star))
                .Where(group => group.Count() >= GroupSize)
                .Select(group => group.OrderBy(candidate => candidate.CellOrder)
                    .Take(GroupSize).Select(candidate => candidate.Unit).ToArray())
                .FirstOrDefault();
        }
    }
}
