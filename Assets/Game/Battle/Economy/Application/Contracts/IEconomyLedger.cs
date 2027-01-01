namespace Tatica.Battle.Economy.Application.Contracts
{
    /// <summary>
    /// 마나를 바꾸는 유일한 창구. 변경은 바로 확정하되 알리지는 않는다.
    /// 마나와 함께 바꿀 상태가 모두 확정된 뒤 호출자가 NotifyChanges를 불러야 구독자가 반쯤 바뀐 상태를 읽지 않는다.
    /// </summary>
    public interface IEconomyLedger : IEconomy
    {
        /// <summary>정비를 시작하는 회차의 수입을 지급한다. 재도전도 새 정비이므로 다시 지급한다.</summary>
        void PayRoundIncome(int roundNumber);

        /// <summary>마나를 낸다. 부족하면 예외를 던지므로 먼저 CanAfford로 확인한다.</summary>
        void Spend(int cost);

        void Earn(int amount);

        /// <summary>마지막으로 알린 뒤 달라진 값만 알린다.</summary>
        void NotifyChanges();
    }
}
