using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.SummonTerminal
{
    /// <summary>배치 레벨별 성급 등장 확률표. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class StarRateTable
    {
        private readonly StarRate[] _rates;

        public StarRateTable(IEnumerable<StarRate> rates)
        {
            _rates = rates?.ToArray() ?? throw new ArgumentNullException(nameof(rates));
        }

        /// <summary>주어진 레벨 이하에서 가장 높은 레벨의 확률. 해당하는 항목이 없으면 null이다.</summary>
        public StarRate? Find(int level)
        {
            StarRate? best = null;
            foreach (StarRate rate in _rates)
            {
                if (rate.Level <= level && (!best.HasValue || rate.Level > best.Value.Level))
                {
                    best = rate;
                }
            }
            return best;
        }
    }
}
