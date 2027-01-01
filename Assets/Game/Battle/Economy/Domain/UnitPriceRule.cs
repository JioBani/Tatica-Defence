using System.Collections.Generic;
using Tatica.Content.Units;

namespace Tatica.Battle.Economy.Domain
{
    /// <summary>소환수를 살 때 내는 마나와 환원할 때 돌려받는 마나를 계산한다. 표에 없는 성급은 1성 값을 따른다.</summary>
    public static class UnitPriceRule
    {
        public static int GetSummonCost(UnitPrices prices, int star)
        {
            return GetByStar(prices.CostByStar, star);
        }

        /// <summary>강화 한 단계마다 1마나를 더 돌려준다.</summary>
        public static int GetRefund(UnitPrices prices, int star, int reinforcement)
        {
            return GetByStar(prices.RefundByStar, star) + reinforcement;
        }

        private static int GetByStar(IReadOnlyList<int> values, int star)
        {
            return star >= 0 && star < values.Count ? values[star] : values[1];
        }
    }
}
