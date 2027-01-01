using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.Economy
{
    /// <summary>정비마다 지급하는 마나의 수치표. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class ManaIncomeDefinition
    {
        /// <param name="baseManaByRound">회차를 번호로 쓰는 기본 마나. 1회차가 1번 칸이고 0번 칸은 쓰지 않는다.</param>
        /// <param name="maxInterestSteps">이자를 받을 수 있는 최대 단계 수.</param>
        public ManaIncomeDefinition(
            IEnumerable<int> baseManaByRound, int manaPerInterestStep, int interestPerStep, int maxInterestSteps,
            IEnumerable<int> winStreakBonuses, IEnumerable<int> loseStreakBonuses)
        {
            BaseManaByRound = Array.AsReadOnly((baseManaByRound ?? Enumerable.Empty<int>()).ToArray());
            WinStreakBonuses = Array.AsReadOnly((winStreakBonuses ?? Enumerable.Empty<int>()).ToArray());
            LoseStreakBonuses = Array.AsReadOnly((loseStreakBonuses ?? Enumerable.Empty<int>()).ToArray());
            ManaPerInterestStep = manaPerInterestStep;
            InterestPerStep = interestPerStep;
            MaxInterestSteps = maxInterestSteps;

            if (BaseManaByRound.Count == 0)
            {
                throw new ArgumentException("회차별 기본 마나가 비어 있으면 수입이 조용히 0이 된다.", nameof(baseManaByRound));
            }
            if (manaPerInterestStep <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(manaPerInterestStep), manaPerInterestStep, "이자 단계의 마나는 1 이상이어야 한다.");
            }
        }

        public IReadOnlyList<int> BaseManaByRound { get; }

        public int ManaPerInterestStep { get; }

        public int InterestPerStep { get; }

        public int MaxInterestSteps { get; }

        /// <summary>연승 길이를 번호로 쓰는 보너스.</summary>
        public IReadOnlyList<int> WinStreakBonuses { get; }

        /// <summary>연패 길이를 번호로 쓰는 보너스.</summary>
        public IReadOnlyList<int> LoseStreakBonuses { get; }
    }
}
