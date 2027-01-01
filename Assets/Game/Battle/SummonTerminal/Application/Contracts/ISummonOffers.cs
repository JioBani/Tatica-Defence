using System;
using System.Collections.Generic;
using Tatica.Battle.SummonTerminal.Domain.Contracts;

namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>터미널에 지금 나와 있는 카드를 읽는 창구. 판매 가능한 카드를 조건으로 쓰는 효과도 이 창구만 읽는다.</summary>
    public interface ISummonOffers
    {
        /// <summary>칸 순서의 현재 카드. 팔린 카드도 IsSold로 남는다. 첫 스캔 전에는 비어 있다.</summary>
        IReadOnlyList<SummonOffer> Offers { get; }

        /// <summary>스캔하거나 카드가 팔려 Offers가 달라진 뒤 알린다. 잠가서 그대로 둔 카드에는 알리지 않는다.</summary>
        event Action OffersChanged;

        /// <summary>새로 스캔한 카드가 확정된 뒤, OffersChanged 다음에 알린다. 판매에는 알리지 않는다.</summary>
        event Action ScanCompleted;
    }
}
