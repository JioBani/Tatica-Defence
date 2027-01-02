using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Synergies.Application;
using Tatica.Content.Summoners;
using Tatica.Content.Synergies;

namespace Tatica.Tests.Editor.Battle.Synergies
{
    /// <summary>정해 둔 난수로 특성을 뽑아 편성 순서와 난수 사용 횟수를 확인한다.</summary>
    public class SummonTraitDrawTests
    {
        private static readonly SummonerDefinition First = CreateSummoner(1, 12, 11);
        private static readonly SummonerDefinition Second = CreateSummoner(2, 21);

        [Test]
        public void Draw_FixedRandom_FollowsFormationAndPoolOrder()
        {
            IReadOnlyDictionary<int, int> traits = Draw(First, Second);

            Assert.That(traits, Has.Count.EqualTo(3));
            Assert.That(new[] { traits[12], traits[11], traits[21] }, Is.EqualTo(new[] { 2, 0, 1 }));
        }

        [Test]
        public void Draw_FormationReordered_ChangesResultWithSameRandom()
        {
            IReadOnlyDictionary<int, int> traits = Draw(Second, First);

            Assert.That(new[] { traits[21], traits[12], traits[11] }, Is.EqualTo(new[] { 2, 0, 1 }));
        }

        [Test]
        public void Draw_EachSummon_UsesRandomOnceWithTraitCount()
        {
            var requests = new List<int>();
            var draw = new SummonTraitDraw(count =>
            {
                requests.Add(count);
                return 0;
            });

            draw.Draw(new[] { First, Second }, 5);

            Assert.That(requests, Is.EqualTo(new[] { 5, 5, 5 }));
        }

        [Test]
        public void Draw_NoTraits_Throws()
        {
            Assert.That(() => new SummonTraitDraw(_ => 0).Draw(new[] { First }, 0), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private static IReadOnlyDictionary<int, int> Draw(params SummonerDefinition[] summoners)
        {
            var picks = new Queue<int>(new[] { 2, 0, 1 });
            return new SummonTraitDraw(_ => picks.Dequeue()).Draw(summoners, 3);
        }

        private static SummonerDefinition CreateSummoner(int id, params int[] summonIds)
        {
            return new SummonerDefinition(id, $"소환술사 {id}", default(SynergyId), summonIds);
        }
    }
}
