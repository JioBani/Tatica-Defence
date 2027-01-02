using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.SummonTerminal.Domain;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Content.SummonTerminal;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.SummonTerminal.Domain
{
    /// <summary>후보마다 같은 기회를 주고, 배치 레벨의 확률표대로 성급을 정하는지 검사한다.</summary>
    public class SummonDrawTests
    {
        private static readonly UnitPrices Prices = new UnitPrices(new[] { 0, 1 }, new[] { 0, 1 });

        private FixedRandom _random;

        [SetUp]
        public void SetUp()
        {
            _random = new FixedRandom();
        }

        [Test]
        public void Draw_EveryIndex_ReachesFirstAndLastCandidate()
        {
            SummonDraw draw = CreateDraw(new StarRate[0], 11, 12, 13);

            int[] drawn = Enumerable.Range(0, 3).Select(index =>
            {
                _random.CandidateIndex = index;
                return draw.Draw(1).Candidate.UnitDefinitionId;
            }).ToArray();

            Assert.That(drawn, Is.EqualTo(new[] { 11, 12, 13 }));
            Assert.That(_random.Counts.Distinct(), Is.EqualTo(new[] { 100, 3 }), "후보 수 전체를 범위로 써야 한다.");
        }

        [Test]
        public void Draw_SingleCandidate_ReturnsIt()
        {
            Assert.That(CreateDraw(new StarRate[0], 11).Draw(1).Candidate.UnitDefinitionId, Is.EqualTo(11));
        }

        [Test]
        public void Constructor_NoCandidateForWeightedCost_Throws()
        {
            var expensive = new SummonCandidate(1, 2, Prices);

            Assert.That(() => new SummonDraw(new[] { expensive }, new StarRateTable(new StarRate[0]), _random), Throws.ArgumentException);
        }

        [Test]
        public void PickStar_NoEntries_ReturnsOneStar()
        {
            Assert.That(PickStar(5, 0f), Is.EqualTo(1));
            Assert.That(_random.RateCount, Is.Zero, "확률이 없으면 난수를 쓰지 않는다.");
        }

        [Test]
        public void PickStar_LevelBelowAllEntries_ReturnsOneStar()
        {
            Assert.That(PickStar(3, 0f, new StarRate(4, 1f, 0f)), Is.EqualTo(1));
        }

        [Test]
        public void PickStar_ThreeStarRate100Percent_ReturnsThreeStar()
        {
            Assert.That(PickStar(1, 0.999f, new StarRate(1, 0f, 1f)), Is.EqualTo(3));
        }

        [Test]
        public void PickStar_TwoStarRate100Percent_ReturnsTwoStar()
        {
            Assert.That(PickStar(1, 0f, new StarRate(1, 1f, 0f)), Is.EqualTo(2));
        }

        [Test]
        public void PickStar_ZeroRates_ReturnsOneStar()
        {
            Assert.That(PickStar(5, 0f, new StarRate(1, 0f, 0f)), Is.EqualTo(1));
        }

        [Test]
        public void PickStar_MatchesClosestLowerLevel()
        {
            var rates = new[] { new StarRate(1, 0f, 0f), new StarRate(4, 1f, 0f), new StarRate(7, 0f, 1f) };

            Assert.That(PickStar(5, 0.5f, rates), Is.EqualTo(2));
            Assert.That(PickStar(8, 0.5f, rates), Is.EqualTo(3));
        }

        [Test]
        public void PickStar_ExactLevelMatch()
        {
            Assert.That(PickStar(4, 0.5f, new StarRate(4, 1f, 0f)), Is.EqualTo(2));
        }

        /// <summary>3성 확률 구간이 먼저이고 경계값은 다음 구간에 든다.</summary>
        [TestCase(0f, 3)]
        [TestCase(0.24f, 3)]
        [TestCase(0.25f, 2)]
        [TestCase(0.74f, 2)]
        [TestCase(0.75f, 1)]
        [TestCase(1f, 1)]
        public void PickStar_RollAtBoundary_UsesNextRange(float roll, int expected)
        {
            Assert.That(PickStar(1, roll, new StarRate(1, 0.5f, 0.25f)), Is.EqualTo(expected));
        }

        private int PickStar(int level, float roll, params StarRate[] rates)
        {
            _random.Rate = roll;
            return CreateDraw(rates, 1).Draw(level).Star;
        }

        private SummonDraw CreateDraw(StarRate[] rates, params int[] unitDefinitionIds)
        {
            return new SummonDraw(
                unitDefinitionIds.Select(id => new SummonCandidate(id, 1, Prices)), new StarRateTable(rates), _random);
        }

        private sealed class FixedRandom : ISummonRandom
        {
            public int CandidateIndex { get; set; }

            public float Rate { get; set; }

            public int RateCount { get; private set; }

            public List<int> Counts { get; } = new List<int>();

            public int PickIndex(int count)
            {
                Counts.Add(count);
                return count == 100 ? 99 : Math.Min(CandidateIndex, count - 1);
            }

            public float PickRate()
            {
                RateCount++;
                return Rate;
            }
        }
    }
}
