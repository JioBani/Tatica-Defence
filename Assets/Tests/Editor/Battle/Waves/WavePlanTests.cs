using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Waves.Application.Contracts;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.Waves
{
    public class WavePlanTests
    {
        private static UnitDefinition CreateMockInvader()
        {
            return new UnitDefinition(1, "침략자", cost: 0);
        }

        // TC-011: groups=null → ArgumentNullException
        [Test]
        public void Test_TC011_NullGroups_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new WavePlan(null));
        }

        // TC-012: 빈 groups → Groups.Count=0, TotalCount=0
        [Test]
        public void Test_TC012_EmptyGroups_HasZeroGroupCountAndTotalCount()
        {
            var groups = new List<WavePlanGroup>();

            var composition = new WavePlan(groups);

            Assert.That(composition.Groups.Count, Is.EqualTo(0));
            Assert.That(composition.TotalCount, Is.EqualTo(0));
        }

        // TC-013: 단일 그룹 → TotalCount=그룹.Count
        [Test]
        public void Test_TC013_SingleGroup_TotalCountMatchesGroupCount()
        {
            UnitDefinition invader = CreateMockInvader();
            int groupCount = 5;
            var groups = new List<WavePlanGroup>
            {
                new WavePlanGroup(invader, 1, groupCount)
            };

            var composition = new WavePlan(groups);

            Assert.That(composition.TotalCount, Is.EqualTo(groupCount));
        }

        // TC-014: 복수 그룹 → TotalCount=모든 그룹.Count 합산 (단일 진실 소스)
        [Test]
        public void Test_TC014_MultipleGroups_TotalCountIsSumOfAllGroupCounts()
        {
            UnitDefinition invader = CreateMockInvader();
            int countA = 3;
            int countB = 4;
            int countC = 2;
            var groups = new List<WavePlanGroup>
            {
                new WavePlanGroup(invader, 1, countA),
                new WavePlanGroup(invader, 2, countB),
                new WavePlanGroup(invader, 3, countC)
            };

            var composition = new WavePlan(groups);

            Assert.That(composition.TotalCount, Is.EqualTo(countA + countB + countC));
        }

        // TC-015: 외부 목록 변경이 Groups에 영향 없음 (방어적 복사)
        [Test]
        public void Test_TC015_ExternalListModification_DoesNotAffectGroups()
        {
            UnitDefinition invader = CreateMockInvader();
            var groups = new List<WavePlanGroup>
            {
                new WavePlanGroup(invader, 1, 3)
            };
            var composition = new WavePlan(groups);
            int countBeforeExternalChange = composition.Groups.Count;

            groups.Add(new WavePlanGroup(invader, 2, 4));

            Assert.That(composition.Groups.Count, Is.EqualTo(countBeforeExternalChange));
        }

        // TC-016: WavePlanGroup(null,...) → ArgumentNullException
        [Test]
        public void Test_TC016_NullInvaderInGroup_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new WavePlanGroup(null, 1, 1));
        }
    }
}
