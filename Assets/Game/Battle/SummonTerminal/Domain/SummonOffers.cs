using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.SummonTerminal.Domain.Contracts;

namespace Tatica.Battle.SummonTerminal.Domain
{
    /// <summary>현재 스캔과 칸별 판매 여부의 원본. 바꿀 때마다 새 목록을 만들어 이미 넘겨준 목록은 그대로 둔다.</summary>
    public sealed class SummonOffers
    {
        private int _scanNumber;

        public IReadOnlyList<SummonOffer> Current { get; private set; } = Array.Empty<SummonOffer>();

        /// <summary>지금 살 수 있는 카드면 None이다.</summary>
        public SummonFailure Check(SummonOfferId id)
        {
            SummonFailure failure = SummonFailure.None;
            if (id.ScanNumber != _scanNumber || id.SlotIndex < 0 || id.SlotIndex >= Current.Count)
            {
                failure = SummonFailure.StaleOffer;
            }
            else if (Current[id.SlotIndex].IsSold)
            {
                failure = SummonFailure.AlreadySold;
            }
            return failure;
        }

        /// <summary>모든 칸을 새 카드로 바꾼다. 뽑다가 실패하면 지금 카드를 그대로 둔다.</summary>
        /// <param name="draw">받은 번호로 카드 한 장을 만든다. 칸 순서대로 부른다.</param>
        public void Replace(int slotCount, Func<SummonOfferId, SummonOffer> draw)
        {
            int scanNumber = _scanNumber + 1;
            SummonOffer[] next = Enumerable.Range(0, slotCount)
                .Select(slot => draw(new SummonOfferId(scanNumber, slot)))
                .ToArray();

            _scanNumber = scanNumber;
            Current = Array.AsReadOnly(next);
        }

        public void MarkSold(SummonOfferId id)
        {
            SummonFailure failure = Check(id);
            if (failure != SummonFailure.None)
            {
                throw new InvalidOperationException($"{id}의 카드를 팔 수 없다: {failure}");
            }

            Current = Array.AsReadOnly(Current.Select(offer => offer.Id.Equals(id)
                ? new SummonOffer(offer.Id, offer.UnitDefinitionId, offer.Star, offer.Cost, isSold: true)
                : offer).ToArray());
        }
    }
}
