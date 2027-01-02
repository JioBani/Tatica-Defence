using System;
using Tatica.Content.Units;

namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>환원할 마나를 정하는 데 필요한 소환수의 현재 상태.</summary>
    public sealed class RefundableUnit
    {
        public RefundableUnit(UnitPrices prices, int star, int reinforcement)
        {
            Prices = prices ?? throw new ArgumentNullException(nameof(prices));
            Star = star;
            Reinforcement = reinforcement;
        }

        public UnitPrices Prices { get; }

        public int Star { get; }

        public int Reinforcement { get; }
    }
}
