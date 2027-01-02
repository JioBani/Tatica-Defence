using System;
using System.Collections.Generic;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Content.Summoners;

namespace Tatica.Battle.Synergies.Application
{
    /// <inheritdoc/>
    public sealed class SummonTraitDraw : ISummonTraitDraw
    {
        private readonly Func<int, int> _pickIndex;

        /// <param name="pickIndex">받은 수보다 작은 0 이상의 정수를 고르게 뽑는다.</param>
        public SummonTraitDraw(Func<int, int> pickIndex)
        {
            _pickIndex = pickIndex ?? throw new ArgumentNullException(nameof(pickIndex));
        }

        /// <inheritdoc/>
        public IReadOnlyDictionary<int, int> Draw(IReadOnlyList<SummonerDefinition> summoners, int traitCount)
        {
            if (traitCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(traitCount), traitCount, "뽑을 특성이 없다.");
            }

            var traits = new Dictionary<int, int>();
            foreach (SummonerDefinition summoner in summoners)
            {
                foreach (int summonId in summoner.SummonIds)
                {
                    traits[summonId] = _pickIndex(traitCount);
                }
            }
            return traits;
        }
    }
}
