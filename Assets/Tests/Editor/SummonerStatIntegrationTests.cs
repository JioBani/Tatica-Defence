using NUnit.Framework;
using Scenes.Battle.Feature.Unit.Summoners;
using Scenes.Battle.Feature.Units;

namespace Tests.Editor
{
    public class SummonerStatIntegrationTests
    {
        // TC-001 (DoD-S1 구조): Summoner가 Unit을 상속한다 — 공통 능력치 시트·데미지 경로 공유 구조 전제
        // 능력치 시트가 10종을 모두 제공하는지는 UnitStatSheetTests가 확인한다.
        [Test]
        public void Test_TC001_Summoner_IsSubclassOfUnit()
        {
            Assert.That(typeof(Summoner).IsSubclassOf(typeof(Unit)), Is.True);
        }
    }
}
