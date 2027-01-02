using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Content.Synergies;

namespace Tatica.Content.Summoners
{
    /// <summary>한 소환술사의 시너지와 소환할 수 있는 소환수 목록.</summary>
    public sealed class SummonerDefinition
    {
        /// <param name="summonIds">소환할 수 있는 소환수의 UnitDefinition.Id.</param>
        public SummonerDefinition(int id, string displayName, SynergyId synergyId, IEnumerable<int> summonIds)
        {
            Id = id;
            DisplayName = displayName;
            SynergyId = synergyId;
            SummonIds = Array.AsReadOnly(summonIds?.ToArray() ?? throw new ArgumentNullException(nameof(summonIds)));
        }

        public int Id { get; }

        public string DisplayName { get; }

        public SynergyId SynergyId { get; }

        public IReadOnlyList<int> SummonIds { get; }
    }
}
