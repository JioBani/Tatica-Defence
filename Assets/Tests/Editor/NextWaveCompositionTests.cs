using System;
using System.Collections.Generic;
using NUnit.Framework;
using Scenes.Battle.Feature.Rounds;
using Tatica.Content.Units;

namespace Tests.Editor
{
    public class NextWaveCompositionTests
    {
        private static UnitDefinition CreateMockAggressor()
        {
            return new UnitDefinition(1, "침략자", cost: 0);
        }

        // TC-011: groups=null → ArgumentNullException
        [Test]
        public void Test_TC011_NullGroups_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new NextWaveComposition(null));
        }

        // TC-012: 빈 groups → Groups.Count=0, TotalCount=0
        [Test]
        public void Test_TC012_EmptyGroups_HasZeroGroupCountAndTotalCount()
        {
            var groups = new List<NextWaveAggressorGroup>();

            var composition = new NextWaveComposition(groups);

            Assert.That(composition.Groups.Count, Is.EqualTo(0));
            Assert.That(composition.TotalCount, Is.EqualTo(0));
        }

        // TC-013: 단일 그룹 → TotalCount=그룹.Count
        [Test]
        public void Test_TC013_SingleGroup_TotalCountMatchesGroupCount()
        {
            UnitDefinition aggressor = CreateMockAggressor();
            int groupCount = 5;
            var groups = new List<NextWaveAggressorGroup>
            {
                new NextWaveAggressorGroup(aggressor, 1, groupCount)
            };

            var composition = new NextWaveComposition(groups);

            Assert.That(composition.TotalCount, Is.EqualTo(groupCount));
        }

        // TC-014: 복수 그룹 → TotalCount=모든 그룹.Count 합산 (단일 진실 소스)
        [Test]
        public void Test_TC014_MultipleGroups_TotalCountIsSumOfAllGroupCounts()
        {
            UnitDefinition aggressor = CreateMockAggressor();
            int countA = 3;
            int countB = 4;
            int countC = 2;
            var groups = new List<NextWaveAggressorGroup>
            {
                new NextWaveAggressorGroup(aggressor, 1, countA),
                new NextWaveAggressorGroup(aggressor, 2, countB),
                new NextWaveAggressorGroup(aggressor, 3, countC)
            };

            var composition = new NextWaveComposition(groups);

            Assert.That(composition.TotalCount, Is.EqualTo(countA + countB + countC));
        }

        // TC-015: 외부 목록 변경이 Groups에 영향 없음 (방어적 복사)
        [Test]
        public void Test_TC015_ExternalListModification_DoesNotAffectGroups()
        {
            UnitDefinition aggressor = CreateMockAggressor();
            var groups = new List<NextWaveAggressorGroup>
            {
                new NextWaveAggressorGroup(aggressor, 1, 3)
            };
            var composition = new NextWaveComposition(groups);
            int countBeforeExternalChange = composition.Groups.Count;

            groups.Add(new NextWaveAggressorGroup(aggressor, 2, 4));

            Assert.That(composition.Groups.Count, Is.EqualTo(countBeforeExternalChange));
        }

        // TC-016: NextWaveAggressorGroup(null,...) → ArgumentNullException
        [Test]
        public void Test_TC016_NullAggressorInGroup_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new NextWaveAggressorGroup(null, 1, 1));
        }
    }
}
