using System;
using Tatica.Content.Units;

namespace Tatica.Battle.Economy.Application.Contracts
{
    /// <summary>이번 전장의 마나와 가격을 읽는 창구.</summary>
    public interface IEconomy
    {
        int Mana { get; }

        /// <summary>
        /// 이기고 다음 회차로 넘어갔을 때 받을 수입. 실제 지급과 같은 식으로 계산한다.
        /// 재도전하면 회차가 그대로라 실제 수입과 다를 수 있으므로 정비 중에만 표시한다.
        /// </summary>
        int NextRoundIncome { get; }

        /// <summary>한 행동이 모두 확정된 뒤 달라진 마나를 알린다. 구독할 때 현재 값을 알리지는 않는다.</summary>
        event Action<int> ManaChanged;

        event Action<int> NextRoundIncomeChanged;

        bool CanAfford(int cost);

        int GetSummonCost(UnitPrices prices, int star);

        int GetRefund(UnitPrices prices, int star, int reinforcement);
    }
}
