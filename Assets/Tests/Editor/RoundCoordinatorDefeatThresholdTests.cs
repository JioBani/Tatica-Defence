using NUnit.Framework;
using Scenes.Battle.Feature.Rounds;

namespace Tests.Editor
{
    public class RoundCoordinatorDefeatThresholdTests
    {
        [Test]
        public void Test_TC001_MaxFailCount_IsThree()
        {
            int expectedThreshold = 3;

            Assert.That(RoundCoordinator.MaxFailCount, Is.EqualTo(expectedThreshold));
        }
    }
}
