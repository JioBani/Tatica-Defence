using System;

namespace Tatica.Battle.Economy.Domain
{
    /// <summary>이번 전장에서 보유한 마나의 원본. 0보다 작아지지 않는다.</summary>
    public sealed class ManaBalance
    {
        public int Amount { get; private set; }

        public bool CanAfford(int cost)
        {
            RequireNonNegative(cost, nameof(cost));
            return cost <= Amount;
        }

        public void Spend(int cost)
        {
            if (!CanAfford(cost))
            {
                throw new InvalidOperationException($"마나 {Amount}에서 {cost}을 낼 수 없다.");
            }
            Amount -= cost;
        }

        public void Earn(int amount)
        {
            RequireNonNegative(amount, nameof(amount));
            Amount += amount;
        }

        private static void RequireNonNegative(int value, string name)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name, value, "마나 변동량은 0 이상이어야 한다.");
            }
        }
    }
}
