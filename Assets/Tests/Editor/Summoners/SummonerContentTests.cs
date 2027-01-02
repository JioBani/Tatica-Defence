using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Synergies;
using Tatica.Content.Units.Infrastructure;
using UnityEditor;

namespace Tatica.Tests.Editor.Summoners
{
    /// <summary>소환술사 4명의 소유 자료와 소환수 풀, Battle 씬의 편성과 전장 연결을 검사한다.</summary>
    public class SummonerContentTests
    {
        private const string Root = "Assets/Game/Summoners/";
        private const string ScenePath = "Assets/Scenes/Battle/Battle.unity";
        private const string BattlefieldPath = "Assets/Game/Content/Battlefields/Battlefield.asset";
        private const string InvaderPath = "Assets/Game/Invaders/공뇽/Definition/공뇽 출전구성.asset";

        private static readonly string[] Names = { "데마시아", "녹서스", "빌지워터", "슈리마" };

        [TestCase("데마시아", 100, SynergyId.Freljord)]
        [TestCase("녹서스", 200, SynergyId.Warmonger)]
        [TestCase("빌지워터", 300, SynergyId.Gunslinger)]
        [TestCase("슈리마", 400, SynergyId.Arcanist)]
        public void Summoner_EachOwner_KeepsSynergyAndPool(string name, int group, SynergyId synergyId)
        {
            SummonerAsset summoner = AssetDatabase.LoadAssetAtPath<SummonerAsset>($"{Root}{name}/Definition/{name} 소환술사.asset");

            Assert.That(summoner, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(summoner.SummonerEffect), Is.EqualTo($"{Root}{name}/Synergy/{name}.asset"));
            Assert.That(summoner.SummonerEffect.Id, Is.EqualTo(synergyId));
            Assert.That(summoner.SummonPool.Select(loadout => loadout.ID), Is.EqualTo(Enumerable.Range(group + 1, 8)));
            Assert.That(summoner.SummonPool.Select(loadout => loadout.Unit.ID), Is.EqualTo(Enumerable.Range(group + 1, 8)));
            Assert.That(AssetDatabase.GetAssetPath(summoner.Icon), Is.EqualTo($"{Root}{name}/Visuals/Portraits/{name}.png"));
            Assert.That(AssetDatabase.GetAssetPath(summoner.Illustration),
                Is.EqualTo($"{Root}{name}/Visuals/Portraits/{name} 일러스트.png"));
        }

        [TestCaseSource(nameof(Names))]
        public void Loadout_EachOwner_ConnectsSummonerAndUnit(string name)
        {
            SummonerLoadoutAsset loadout = AssetDatabase.LoadAssetAtPath<SummonerLoadoutAsset>(GetLoadoutPath(name));

            Assert.That(loadout, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(loadout.Summoner), Is.EqualTo($"{Root}{name}/Definition/{name} 소환술사.asset"));
            Assert.That(AssetDatabase.GetAssetPath(loadout.Unit), Is.EqualTo($"{Root}{name}/Definition/{name} 유닛.asset"));
            Assert.That(loadout.Unit.GetAnimatorByStar(1), Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(loadout.Stats), Is.EqualTo("Assets/Game/Content/Units/StatTables/수호자 스탯.asset"));
        }

        [Test]
        public void BattleScene_Formation_ReferencesFourSummonersAndBattlefield()
        {
            string[] dependencies = AssetDatabase.GetDependencies(ScenePath, false);

            // 테스트 소환술사가 편성에 섞이지 않아야 한다.
            Assert.That(dependencies.Where(path => path.StartsWith(Root)), Is.EquivalentTo(Names.Select(GetLoadoutPath)));
            Assert.That(dependencies, Does.Contain(BattlefieldPath));
        }

        [Test]
        public void Battlefield_SpawnEntries_ReferenceMovedInvader()
        {
            BattlefieldAsset battlefield = AssetDatabase.LoadAssetAtPath<BattlefieldAsset>(BattlefieldPath);
            IReadOnlyDictionary<int, UnitLoadoutAsset> loadouts = battlefield.CreateInvaderLoadouts();
            string[] invaders = battlefield.CreateDefinition().Rounds
                .SelectMany(round => round.Spawns)
                .Select(spawn => AssetDatabase.GetAssetPath(loadouts[spawn.Invader.Id]))
                .ToArray();

            Assert.That(invaders, Is.Not.Empty);
            Assert.That(invaders, Is.All.EqualTo(InvaderPath));
        }

        private static string GetLoadoutPath(string name)
        {
            return $"{Root}{name}/Definition/{name} 출전구성.asset";
        }
    }
}
