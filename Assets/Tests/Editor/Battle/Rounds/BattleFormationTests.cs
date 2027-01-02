using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Content.Summoners;
using Tatica.Content.Synergies;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>에셋 없이 편성의 중복·누락 규칙과 소환수 순서를 확인한다.</summary>
    public class BattleFormationTests
    {
        [Test]
        public void SummonIds_FormationOrderChanged_StaySortedWhileSummonersKeepOrder()
        {
            SummonerDefinition first = CreateSummoner(1, 102, 101);
            SummonerDefinition second = CreateSummoner(2, 201);

            var formation = new BattleFormation(new[] { first, second });
            var reversed = new BattleFormation(new[] { second, first });

            Assert.That(formation.Summoners, Is.EqualTo(new[] { first, second }));
            Assert.That(reversed.Summoners, Is.EqualTo(new[] { second, first }));
            Assert.That(formation.SummonIds, Is.EqualTo(new[] { 101, 102, 201 }));
            Assert.That(reversed.SummonIds, Is.EqualTo(formation.SummonIds));
        }

        [Test]
        public void SummonIds_SummonerReplaced_ContainOnlyNewFormation()
        {
            SummonerDefinition kept = CreateSummoner(1, 101);

            var formation = new BattleFormation(new[] { kept, CreateSummoner(3, 301, 302) });

            Assert.That(formation.SummonIds, Is.EqualTo(new[] { 101, 301, 302 }));
        }

        [Test]
        public void Constructor_SourceChangedLater_KeepsFormation()
        {
            SummonerDefinition first = CreateSummoner(1, 101);
            SummonerDefinition[] source = { first };
            var formation = new BattleFormation(source);

            source[0] = CreateSummoner(2, 201);

            Assert.That(formation.Summoners.Single(), Is.SameAs(first));
            Assert.That(formation.SummonIds, Is.EqualTo(new[] { 101 }));
        }

        [Test]
        public void Constructor_RepeatedSummonerId_Throws()
        {
            Assert.That(() => new BattleFormation(new[] { CreateSummoner(1, 101), CreateSummoner(1, 201) }),
                Throws.ArgumentException.With.Message.Contains("소환술사 ID 1"));
        }

        [Test]
        public void Constructor_SummonSharedByTwoSummoners_Throws()
        {
            Assert.That(() => new BattleFormation(new[] { CreateSummoner(1, 101), CreateSummoner(2, 201, 101) }),
                Throws.ArgumentException.With.Message.Contains("소환수 ID 101"));
        }

        [Test]
        public void Constructor_SummonRepeatedInOneSummoner_Throws()
        {
            Assert.That(() => new BattleFormation(new[] { CreateSummoner(1, 101, 101) }),
                Throws.ArgumentException.With.Message.Contains("소환수 ID 101"));
        }

        [Test]
        public void Constructor_MissingSummonerOrSummons_Throws()
        {
            Assert.That(() => new BattleFormation(null), Throws.ArgumentNullException);
            Assert.That(() => new BattleFormation(new SummonerDefinition[0]), Throws.ArgumentException);
            Assert.That(() => new BattleFormation(new[] { CreateSummoner(1, 101), null }),
                Throws.ArgumentException.With.Message.Contains("2번째"));
            Assert.That(() => new BattleFormation(new[] { CreateSummoner(1) }), Throws.ArgumentException);
        }

        private static SummonerDefinition CreateSummoner(int id, params int[] summonIds)
        {
            return new SummonerDefinition(id, $"소환술사{id}", SynergyId.Bruiser, summonIds);
        }
    }
}
