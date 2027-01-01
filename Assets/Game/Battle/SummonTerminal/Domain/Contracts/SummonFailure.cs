namespace Tatica.Battle.SummonTerminal.Domain.Contracts
{
    /// <summary>터미널이 요청을 거절한 이유. 거절하면 마나, 카드, 소환수와 배치 상한은 바뀌지 않는다.</summary>
    public enum SummonFailure
    {
        None = 0,

        /// <summary>정비 중이 아니다.</summary>
        NotInMaintenance,

        /// <summary>지금 터미널에 없는 카드다. 이전 스캔의 카드에 낸 입력도 여기에 든다.</summary>
        StaleOffer,

        AlreadySold,

        NotEnoughMana,

        /// <summary>대기석에 빈자리가 없다.</summary>
        BenchFull,

        /// <summary>배치 상한을 더 늘릴 수 없다.</summary>
        MaxDeploymentLimit,

        /// <summary>환원할 소환수가 이미 떠났거나 다른 생성 건이다.</summary>
        UnitNotFound,

        /// <summary>다른 요청을 확정하고 알리는 중이다.</summary>
        TradeInProgress,
    }
}
