using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Summoners;
using Tatica.Content.Summoners.Infrastructure;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>씬에 지정한 전장과 편성이 시작 정보로 옮겨지는지 임의의 편성으로 확인한다.</summary>
    public class BattleEntryTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        private TestFormationAssets _assets;
        private BattlefieldAsset _battlefield;
        private SummonerLoadoutAsset[] _summoners;

        [SetUp]
        public void SetUp()
        {
            _assets = new TestFormationAssets();
            _battlefield = _assets.CreateBattlefield(id: 6, roundCount: 2);

            // 편성 순서와 ID 순서를 어긋나게 두어 어느 쪽을 따르는지 구분한다.
            _summoners = new[]
            {
                _assets.CreateSummoner(40, 9, 8),
                _assets.CreateSummoner(10, 3),
                _assets.CreateSummoner(70, 5, 12, 4),
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
            {
                Object.DestroyImmediate(created);
            }
            _created.Clear();
            _assets.Dispose();
        }

        [Test]
        public void BattleStart_AssignedAssets_KeepsBattlefieldAndFormationOrder()
        {
            BattleEntry entry = CreateEntry(_battlefield, _summoners);

            BattleStart start = entry.BattleStart;

            Assert.That(start.Battlefield.Id, Is.EqualTo(_battlefield.BattlefieldId));
            Assert.That(start.Battlefield.Rounds, Has.Count.EqualTo(_battlefield.CreateDefinition().Rounds.Count));
            SummonerDefinition[] expected = _summoners.Select(loadout => loadout.Summoner.CreateDefinition()).ToArray();
            Assert.That(start.Formation.Summoners.Select(summoner => summoner.Id), Is.EqualTo(expected.Select(summoner => summoner.Id)));
            Assert.That(start.Formation.Summoners.SelectMany(summoner => summoner.SummonIds),
                Is.EqualTo(expected.SelectMany(summoner => summoner.SummonIds)));
            Assert.That(entry.Loadouts.Formation, Is.SameAs(start.Formation), "규칙과 에셋 연결은 같은 편성을 써야 한다.");
            Assert.That(entry.Loadouts.Summoners, Is.EqualTo(_summoners), "에셋 목록도 같은 순서여야 한다.");
            Assert.That(entry.Loadouts.Summons.Select(loadout => loadout.Unit.ID), Is.EqualTo(start.Formation.SummonIds));
            Assert.That(entry.Loadouts.Summons, Is.EquivalentTo(_summoners.SelectMany(loadout => loadout.Summoner.SummonPool)));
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
            BattleEntry entry = CreateEntry(_battlefield, _summoners);
            SummonerLoadoutAsset first = _summoners[0];
            BattleLoadouts loadouts = entry.Loadouts;

            _summoners[0] = _summoners[1];

            Assert.That(entry.Loadouts, Is.SameAs(loadouts));
            Assert.That(loadouts.Summoners[0], Is.SameAs(first));
            Assert.That(entry.BattleStart.Formation.Summoners[0].Id, Is.EqualTo(first.Summoner.CreateDefinition().Id));
        }

        [Test]
        public void BattleStart_SameSummonerTwice_Throws()
        {
            _summoners[1] = _summoners[0];
            BattleEntry entry = CreateEntry(_battlefield, _summoners);

            Assert.That(() => entry.BattleStart, Throws.ArgumentException.With.Message.Contains("소환술사 ID"));
            Assert.That(() => entry.Loadouts, Throws.ArgumentException, "실패한 편성의 에셋도 내주지 않는다.");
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
