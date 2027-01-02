using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Content.SummonTerminal;

namespace Tatica.Battle.SummonTerminal.Domain
{
    /// <summary>스캔에 나올 소환수와 성급을 뽑는다. 한 장마다 코스트, 종류, 성급 순서로 난수를 쓴다.</summary>
    public sealed class SummonDraw
    {
        private const int TotalWeight = 100;

        // TODO: 코스트별 유닛이 추가되면 확률 분배 복원
        private static readonly (int Cost, int Weight)[] WeightByCost = { (1, TotalWeight) };

        private readonly Dictionary<int, List<SummonCandidate>> _candidatesByCost;
        private readonly StarRateTable _starRates;
        private readonly ISummonRandom _random;

        public SummonDraw(IEnumerable<SummonCandidate> candidates, StarRateTable starRates, ISummonRandom random)
        {
            _starRates = starRates ?? throw new ArgumentNullException(nameof(starRates));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _candidatesByCost = candidates.GroupBy(candidate => candidate.DrawCost)
                .ToDictionary(group => group.Key, group => group.ToList());

            foreach ((int cost, int _) in WeightByCost)
            {
                if (!_candidatesByCost.ContainsKey(cost))
                {
                    throw new ArgumentException($"등장 확률이 있는 코스트 {cost}의 소환수가 없다.", nameof(candidates));
                }
            }
        }

        public (SummonCandidate Candidate, int Star) Draw(int deploymentLevel)
        {
            List<SummonCandidate> candidates = _candidatesByCost[PickCost()];
            SummonCandidate candidate = candidates[_random.PickIndex(candidates.Count)];
            return (candidate, PickStar(deploymentLevel));
        }

        private int PickCost()
        {
            int roll = _random.PickIndex(TotalWeight);
            int cumulative = 0;
            foreach ((int cost, int weight) in WeightByCost)
            {
                cumulative += weight;
                if (roll < cumulative)
                {
                    return cost;
                }
            }

            throw new InvalidOperationException("코스트별 등장 확률의 합이 맞지 않는다.");
        }

        /// <summary>레벨에 맞는 확률이 없으면 난수를 쓰지 않고 1성으로 정한다.</summary>
        private int PickStar(int deploymentLevel)
        {
            int star = 1;
            StarRate? rate = _starRates.Find(deploymentLevel);
            if (rate.HasValue)
            {
                float roll = _random.PickRate();
                if (roll < rate.Value.ThreeStar)
                {
                    star = 3;
                }
                else if (roll < rate.Value.ThreeStar + rate.Value.TwoStar)
                {
                    star = 2;
                }
            }
            return star;
        }
    }
}
