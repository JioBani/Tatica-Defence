using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Summoners;
using Tatica.Content.Summoners.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>씬에 지정한 전장과 편성이 시작 정보로 옮겨지는지 실제 에셋으로 확인한다.</summary>
    public class BattleEntryTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        private BattlefieldAsset _battlefield;
        private SummonerLoadoutAsset[] _summoners;

        [SetUp]
        public void SetUp()
        {
            _battlefield = AssetDatabase.LoadAssetAtPath<BattlefieldAsset>("Assets/Game/Content/Battlefields/Battlefield.asset");
            _summoners = new[] { "슈리마", "녹서스", "빌지워터", "데마시아" }
                .Select(name => AssetDatabase.LoadAssetAtPath<SummonerLoadoutAsset>($"Assets/Game/Summoners/{name}/Definition/{name} 출전구성.asset"))
                .ToArray();
            Assert.That(_battlefield, Is.Not.Null);
            Assert.That(_summoners, Has.All.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
            {
                Object.DestroyImmediate(created);
            }
            _created.Clear();
        }

        [Test]
        public void BattleStart_AssignedAssets_KeepsBattlefieldAndFormationOrder()
        {
            BattleEntry entry = CreateEntry(_battlefield, _summoners);

            BattleStart start = entry.BattleStart;

            Assert.That(start.Battlefield.Id, Is.EqualTo(_battlefield.BattlefieldId));
            Assert.That(start.Battlefield.Rounds, Has.Count.EqualTo(_battlefield.CreateDefinition().Rounds.Count));
            SummonerDefinition[] expected = _summoners.Select(loadout => loadout.Summoner.CreateDefinition()).ToArray();
            Assert.That(start.Summoners.Select(summoner => summoner.Id), Is.EqualTo(expected.Select(summoner => summoner.Id)));
            Assert.That(start.Summoners.SelectMany(summoner => summoner.SummonIds),
                Is.EqualTo(expected.SelectMany(summoner => summoner.SummonIds)));
            Assert.That(entry.SummonerLoadouts, Is.EqualTo(_summoners), "에셋 목록도 같은 순서여야 한다.");
        }

        [Test]
        public void BattleStart_ReadAgain_ReturnsSameValueOnlyWithinOneEntry()
        {
            BattleEntry first = CreateEntry(_battlefield, _summoners);
            BattleEntry second = CreateEntry(_battlefield, _summoners);

            Assert.That(first.BattleStart, Is.SameAs(first.BattleStart));
            Assert.That(second.BattleStart, Is.Not.SameAs(first.BattleStart), "새 전장은 이전 시작 정보를 이어받지 않는다.");
        }

        [Test]
        public void BattleStart_SourceArrayChangedLater_KeepsFormation()
        {
            SummonerDefinition[] source = _summoners.Select(loadout => loadout.Summoner.CreateDefinition()).ToArray();
            var start = new BattleStart(_battlefield.CreateDefinition(), source);
            SummonerDefinition first = source[0];

            source[0] = null;

            Assert.That(start.Summoners[0], Is.SameAs(first));
        }

        [Test]
        public void BattleStart_MissingBattlefield_Throws()
        {
            BattleEntry entry = CreateEntry(null, _summoners);

            Assert.That(() => entry.BattleStart, Throws.InvalidOperationException.With.Message.Contains("전장 에셋"));
        }

        [Test]
        public void BattleStart_EmptyFormationSlot_ThrowsWithPosition()
        {
            _summoners[1] = null;
            BattleEntry entry = CreateEntry(_battlefield, _summoners);

            Assert.That(() => entry.BattleStart, Throws.InvalidOperationException.With.Message.Contains("2번째 소환술사"));
        }

        private BattleEntry CreateEntry(BattlefieldAsset battlefield, SummonerLoadoutAsset[] summoners)
        {
            var created = new GameObject("BattleEntry(Test)");
            _created.Add(created);
            BattleEntry entry = created.AddComponent<BattleEntry>();
            SetField(entry, "battlefield", battlefield);
            SetField(entry, "summoners", summoners);
            return entry;
        }

        private static void SetField(BattleEntry entry, string name, object value)
        {
            FieldInfo field = typeof(BattleEntry).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"BattleEntry.{name} 필드를 찾지 못했다.");
            field.SetValue(entry, value);
        }
    }
}
