using System;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Fusion.Domain;
using Tatica.Battle.Fusion.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Fusion.Domain
{
    /// <summary>함께 합성할 셋과 살아남는 소환수를 고르는 규칙을 검사한다.</summary>
    public class BasicFusionRuleTests
    {
        private readonly BasicFusionRule _rule = new BasicFusionRule();

        [Test]
        public void FindGroup_ThreeSameUnits_ReturnsInCellOrder()
        {
            Assert.That(Find((1, 1, 5), (1, 1, 2), (1, 1, 9)), Is.EqualTo(new[] { 2, 1, 3 }));
        }

        [Test]
        public void FindGroup_SixSameUnits_ReturnsFirstThreeCells()
        {
            Assert.That(
                Find((1, 1, 5), (1, 1, 4), (1, 1, 3), (1, 1, 2), (1, 1, 1), (1, 1, 0)), Is.EqualTo(new[] { 6, 5, 4 }));
        }

        [Test]
        public void FindGroup_TwoSameUnitsOrNone_ReturnsNull()
        {
            Assert.That(Find((1, 1, 0), (1, 1, 1)), Is.Null);
            Assert.That(Find(), Is.Null);
        }

        [Test]
        public void FindGroup_DifferentUnitTypes_ReturnsNull()
        {
            Assert.That(Find((1, 1, 0), (2, 1, 1), (3, 1, 2)), Is.Null);
        }

        [Test]
        public void FindGroup_SameUnitDifferentStars_ReturnsNull()
        {
            Assert.That(Find((1, 1, 0), (1, 2, 1), (1, 1, 2)), Is.Null);
        }

        [Test]
        public void FindGroup_MixedUnits_ReturnsMatchingGroup()
        {
            Assert.That(
                Find((1, 1, 0), (2, 1, 1), (1, 1, 2), (2, 1, 3), (2, 1, 4)), Is.EqualTo(new[] { 2, 4, 5 }));
        }

        [Test]
        public void FindGroup_ThreeMaxStarUnits_ReturnsNull()
        {
            Assert.That(Find((1, 3, 0), (1, 3, 1), (1, 3, 2)), Is.Null);
        }

        /// <summary>적은 순서대로 1부터 번호를 매기고, 찾은 셋의 번호를 돌려준다.</summary>
        private int[] Find(params (int definition, int star, int order)[] units)
        {
            FusionCandidate[] candidates = units
                .Select((unit, index) => new FusionCandidate(
                    new UnitSpawnId(index + 1), unit.definition, unit.star, unit.order))
                .ToArray();
            return _rule.FindGroup(candidates)
                ?.Select(unit => Array.FindIndex(candidates, candidate => candidate.Unit.Equals(unit)) + 1).ToArray();
        }
    }
}
