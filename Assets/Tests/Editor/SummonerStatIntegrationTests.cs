using System.Linq;
using NUnit.Framework;
using Scenes.Battle.Feature.Unit.Summoners;
using Scenes.Battle.Feature.Units;
using Common.Data.Units.UnitStatsByLevel;
using Scenes.Battle.Feature.Units.UnitStats.UnitStatSheets;

namespace Tests.Editor
{
    public class SummonerStatIntegrationTests
    {
        // TC-001 (DoD-S1 구조): Summoner가 Unit을 상속한다 — 공통 능력치 시트·데미지 경로 공유 구조 전제
        [Test]
        public void Test_TC001_Summoner_IsSubclassOfUnit()
        {
            Assert.That(typeof(Summoner).IsSubclassOf(typeof(Unit)), Is.True);
        }

        // TC-002 (DoD-S2): UnitStatSheet.Enumerate()가 정확히 10종을 반환한다
        [Test]
        public void Test_TC002_UnitStatSheet_EnumeratesExactly10Stats()
        {
            var statSheet = new UnitStatSheet();

            int statCount = statSheet.Enumerate().Count();

            Assert.That(statCount, Is.EqualTo(10));
        }

        // TC-003 (DoD-S2 종목): UnitStatSheet 10종에 Req-99 요구 능력치 종목이 모두 포함된다
        [Test]
        public void Test_TC003_UnitStatSheet_ContainsAllRequiredStatKinds()
        {
            var statSheet = new UnitStatSheet();
            var presentKinds = statSheet.Enumerate().Select(pair => pair.kind).ToHashSet();
            var requiredKinds = new[]
            {
                UnitStatKind.MaxHealth,
                UnitStatKind.Attack,
                UnitStatKind.Defense,
                UnitStatKind.AttackSpeed,
                UnitStatKind.AttackRange,
                UnitStatKind.MoveSpeed,
                UnitStatKind.CriticalChance,
                UnitStatKind.CriticalDamageMultiplier,
                UnitStatKind.CooldownReduction,
                UnitStatKind.DamageDealtIncrease,
            };

            foreach (var kind in requiredKinds)
            {
                Assert.That(presentKinds.Contains(kind), Is.True, $"UnitStatSheet에 {kind} 종목이 없습니다");
            }
        }
    }
}
