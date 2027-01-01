using System;
using Tatica.Battle.Economy.Application.Contracts;
using Tatica.Battle.Economy.Domain;
using Tatica.Content.Economy;
using Tatica.Content.Units;

namespace Tatica.Battle.Economy.Application
{
    /// <summary>한 전장의 마나 잔액과 수입, 가격을 맡는다.</summary>
    public sealed class BattleEconomy : IEconomyLedger
    {
        private readonly ManaBalance _balance = new ManaBalance();
        private readonly ManaIncomeDefinition _income;
        private int _roundNumber;
        private int _notifiedMana;
        private int _notifiedIncome;

        public BattleEconomy(ManaIncomeDefinition income)
        {
            _income = income ?? throw new ArgumentNullException(nameof(income));
            _notifiedIncome = NextRoundIncome;
        }

        public event Action<int> ManaChanged;

        public event Action<int> NextRoundIncomeChanged;

        public int Mana => _balance.Amount;

        public int NextRoundIncome => CalculateIncome(_roundNumber + 1);

        public bool CanAfford(int cost)
        {
            return _balance.CanAfford(cost);
        }

        public int GetSummonCost(UnitPrices prices, int star)
        {
            return UnitPriceRule.GetSummonCost(prices, star);
        }

        public int GetRefund(UnitPrices prices, int star, int reinforcement)
        {
            return UnitPriceRule.GetRefund(prices, star, reinforcement);
        }

        public void PayRoundIncome(int roundNumber)
        {
            _roundNumber = roundNumber;
            _balance.Earn(CalculateIncome(roundNumber));
        }

        public void Spend(int cost)
        {
            _balance.Spend(cost);
        }

        public void Earn(int amount)
        {
            _balance.Earn(amount);
        }

        public void NotifyChanges()
        {
            int mana = Mana;
            int income = NextRoundIncome;
            bool isManaChanged = mana != _notifiedMana;
            bool isIncomeChanged = income != _notifiedIncome;

            // 구독자가 다시 알림을 일으켜도 같은 변경을 두 번 알리지 않게 먼저 기록한다.
            _notifiedMana = mana;
            _notifiedIncome = income;
            if (isManaChanged)
            {
                ManaChanged?.Invoke(mana);
            }
            if (isIncomeChanged)
            {
                NextRoundIncomeChanged?.Invoke(income);
            }
        }

        /// <summary>실제 지급과 예상치가 함께 쓰는 계산. 연승·연패 보너스는 아직 반영하지 않는다.</summary>
        private int CalculateIncome(int roundNumber)
        {
            return ManaIncomeRule.Calculate(_income, roundNumber, Mana, winStreak: 0, loseStreak: 0);
        }
    }
}
