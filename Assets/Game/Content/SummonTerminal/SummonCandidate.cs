using System;
using Tatica.Content.Units;

namespace Tatica.Content.SummonTerminal
{
    /// <summary>스캔에 나올 수 있는 소환수 한 종류.</summary>
    public sealed class SummonCandidate
    {
        /// <param name="drawCost">등장 확률을 나누는 소환수의 코스트. 실제로 내는 마나는 Prices가 정한다.</param>
        public SummonCandidate(int unitDefinitionId, int drawCost, UnitPrices prices)
        {
            UnitDefinitionId = unitDefinitionId;
            DrawCost = drawCost;
            Prices = prices ?? throw new ArgumentNullException(nameof(prices));
        }

        public int UnitDefinitionId { get; }

        public int DrawCost { get; }

        public UnitPrices Prices { get; }
    }
}
