using System;

namespace Tatica.Battle.SummonTerminal.Domain.Contracts
{
    /// <summary>스캔한 카드 한 장을 가리킨다. 다시 스캔하면 같은 칸이라도 달라지므로 이전 카드에 낸 입력을 구분한다.</summary>
    public readonly struct SummonOfferId : IEquatable<SummonOfferId>
    {
        /// <param name="scanNumber">전장마다 1부터 세는 스캔 번호. 0은 아직 스캔하지 않은 상태다.</param>
        /// <param name="slotIndex">0부터 세는 터미널 칸.</param>
        public SummonOfferId(int scanNumber, int slotIndex)
        {
            ScanNumber = scanNumber;
            SlotIndex = slotIndex;
        }

        public int ScanNumber { get; }

        public int SlotIndex { get; }

        public bool Equals(SummonOfferId other)
        {
            return ScanNumber == other.ScanNumber && SlotIndex == other.SlotIndex;
        }

        public override bool Equals(object other)
        {
            return other is SummonOfferId id && Equals(id);
        }

        public override int GetHashCode()
        {
            return (ScanNumber * 397) ^ SlotIndex;
        }

        public override string ToString()
        {
            return $"{ScanNumber}번째 스캔의 {SlotIndex}번 칸";
        }
    }
}
