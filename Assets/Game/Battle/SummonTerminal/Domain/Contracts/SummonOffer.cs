namespace Tatica.Battle.SummonTerminal.Domain.Contracts
{
    /// <summary>터미널 한 칸에 확정된 카드. 바뀌지 않으며, 팔리면 터미널이 판매된 카드로 바꿔 놓는다.</summary>
    public sealed class SummonOffer
    {
        public SummonOffer(SummonOfferId id, int unitDefinitionId, int star, int cost, bool isSold = false)
        {
            Id = id;
            UnitDefinitionId = unitDefinitionId;
            Star = star;
            Cost = cost;
            IsSold = isSold;
        }

        public SummonOfferId Id { get; }

        /// <summary>소환수의 종류. 성급이 달라도 같은 종류면 같다.</summary>
        public int UnitDefinitionId { get; }

        public int Star { get; }

        public int Cost { get; }

        public bool IsSold { get; }
    }
}
