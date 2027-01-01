using System;
using NUnit.Framework;
using Tatica.Battle.Combat.Domain;
using Tatica.Battle.Combat.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Combat.Domain
{
    public class NearestTargetRuleTests
    {
        [Test]
        public void FindIndex_ManyCandidates_ReturnsNearestRegardlessOfOrder()
        {
            Assert.That(Find(At(3f, 0f), At(1f, 0f), At(2f, 0f)), Is.EqualTo(1));
            Assert.That(Find(At(3f, 0f), At(0f, -2f)), Is.EqualTo(1));
        }

        [Test]
        public void FindIndex_SingleCandidate_ReturnsIt()
        {
            Assert.That(Find(At(5f, 0f)), Is.Zero);
        }

        [Test]
        public void FindIndex_NoCandidates_ReturnsMinusOne()
        {
            Assert.That(Find(), Is.EqualTo(-1));
        }

        [Test]
        public void FindIndex_EqualDistance_ReturnsFirst()
        {
            Assert.That(Find(At(2f, 0f), At(1f, 0f), At(-1f, 0f), At(0f, 1f)), Is.EqualTo(1));
        }

        [Test]
        public void FindIndex_MovedOrigin_MeasuresFromOrigin()
        {
            var candidates = new[] { At(0f, 0f), At(9f, 9f) };

            Assert.That(NearestTargetRule.FindIndex(At(10f, 10f), candidates), Is.EqualTo(1));
        }

        [Test]
        public void FindIndex_NullCandidates_Throws()
        {
            Assert.That(() => NearestTargetRule.FindIndex(At(0f, 0f), null), Throws.TypeOf<ArgumentNullException>());
        }

        private static int Find(params CombatPosition[] candidates)
        {
            return NearestTargetRule.FindIndex(At(0f, 0f), candidates);
        }

        private static CombatPosition At(float x, float y)
        {
            return new CombatPosition(x, y);
        }
    }
}
