using System.Collections.Generic;
using Tatica.Content.Summoners;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>한 전장에서 소환수 종류마다 가질 특성을 무작위로 정한다.</summary>
    public interface ISummonTraitDraw
    {
        /// <summary>편성 순서대로, 소환술사의 소환수 목록 순서대로 하나씩 뽑는다. 같은 난수라도 편성 순서가 다르면 결과가 다르다.</summary>
        /// <param name="traitCount">특성 목록의 길이. 1 이상이어야 한다.</param>
        /// <returns>소환수 종류의 Id마다 특성 목록에서 고른 번호.</returns>
        IReadOnlyDictionary<int, int> Draw(IReadOnlyList<SummonerDefinition> summoners, int traitCount);
    }
}
