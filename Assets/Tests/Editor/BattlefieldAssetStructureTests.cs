using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tatica.Content.Battlefields;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tests.Editor
{
    public class BattlefieldAssetStructureTests
    {
        private readonly List<Object> _created = new List<Object>();

        // TC-010 (Req-157): 한 전장은 정규 라운드 목록과 엑스트라 라운드 구성을 함께 보유한다
        [Test]
        public void Test_TC010_BattlefieldAsset_HasBothNormalRoundsAndExtraRoundsConfig()
        {
            var battlefieldAsset = ScriptableObject.CreateInstance<BattlefieldAsset>();

            BattlefieldDefinition battlefield = battlefieldAsset.CreateDefinition();
            Object.DestroyImmediate(battlefieldAsset);

            Assert.That(battlefield.Rounds, Is.Not.Null, "정규 라운드 목록(Rounds)이 null이어서는 안 된다");
            Assert.That(battlefield.ExtraRounds, Is.Not.Null, "엑스트라 라운드 구성(ExtraRounds)이 null이어서는 안 된다");
        }

        // TC-011 (Req-166): 특수 전장에서 엑스트라 라운드를 비활성화할 수 있다
        [Test]
        public void Test_TC011_ExtraRoundConfig_CanBeDisabledForSpecialBattlefields()
        {
            ExtraRoundDefinition extraRounds = new ExtraRoundRecord { enabled = false }.CreateDefinition();

            Assert.That(extraRounds.IsEnabled, Is.False, "엑스트라 라운드 활성 여부를 false로 설정 가능해야 한다");
        }

        [Test]
        public void CreateDefinition_MissingInvader_NamesAssetAndRound()
        {
            BattlefieldAsset asset = CreateBattlefield(new SpawnEntryRecord());

            Assert.That(() => asset.CreateDefinition(),
                Throws.InvalidOperationException.With.Message.Contains("시험 전장").And.Message.Contains("1번째 라운드"));
        }

        [Test]
        public void CreateInvaderLoadouts_TwoLoadoutsWithSameUnitId_ThrowsInvalidOperationException()
        {
            BattlefieldAsset asset = CreateBattlefield(
                new SpawnEntryRecord { aggressor = CreateLoadout(7) }, new SpawnEntryRecord { aggressor = CreateLoadout(7) });

            Assert.That(() => asset.CreateInvaderLoadouts(), Throws.InvalidOperationException.With.Message.Contains("유닛 ID 7"));
        }

        [Test]
        public void CreateDefinition_ValidInput_CopiesInvaderStarCountAndDelay()
        {
            UnitLoadoutAsset invader = CreateLoadout(7);
            BattlefieldAsset asset = CreateBattlefield(new SpawnEntryRecord
            {
                aggressor = invader, star = 2, count = 3, spawnTime = SerializableTime.FromSeconds(1.5)
            });

            SpawnDefinition spawn = asset.CreateDefinition().Rounds[0].Spawns[0];

            Assert.That((spawn.Invader.Id, spawn.Star, spawn.Count), Is.EqualTo((7, 2, 3)));
            Assert.That(spawn.Delay, Is.EqualTo(TimeSpan.FromSeconds(1.5)));
            Assert.That(asset.CreateInvaderLoadouts()[7], Is.SameAs(invader));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }
            _created.Clear();
        }

        private BattlefieldAsset CreateBattlefield(params SpawnEntryRecord[] entries)
        {
            BattlefieldAsset asset = Create<BattlefieldAsset>();
            asset.name = "시험 전장";
            SetField(asset, "rounds", new List<RoundRecord> { new RoundRecord { spawnEntries = entries.ToList() } });
            return asset;
        }

        private UnitLoadoutAsset CreateLoadout(int unitId)
        {
            UnitAsset unit = Create<UnitAsset>();
            SetField(unit, "id", unitId);
            UnitLoadoutAsset loadout = Create<UnitLoadoutAsset>();
            SetField(loadout, "unit", unit);
            return loadout;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
