using System;
using System.Collections.Generic;
using Tatica.Content.Economy;

namespace Tatica.Battle.Economy.Domain
{
    /// <summary>정비에 들어갈 때 받는 마나를 계산한다.</summary>
    public static class ManaIncomeRule
    {
        /// <summary>기본 마나에 보유 마나의 이자와 연승·연패 보너스를 더한다. 표의 끝을 넘은 회차는 마지막 기본 마나를 쓴다.</summary>
        public static int Calculate(ManaIncomeDefinition income, int roundNumber, int currentMana, int winStreak, int loseStreak)
        {
            int round = Math.Max(0, Math.Min(roundNumber, income.BaseManaByRound.Count - 1));
            int interestSteps = Math.Min(currentMana / income.ManaPerInterestStep, income.MaxInterestSteps);
            return income.BaseManaByRound[round]
                + interestSteps * income.InterestPerStep
                + FindBonus(income.WinStreakBonuses, winStreak)
                + FindBonus(income.LoseStreakBonuses, loseStreak);
        }

        private static int FindBonus(IReadOnlyList<int> bonuses, int streak)
        {
            return streak > 0 && streak < bonuses.Count ? bonuses[streak] : 0;
        }
    }
}
