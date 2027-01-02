using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>프로젝트의 콘텐츠와 관계없이 임의의 전장과 편성 에셋을 메모리에 만들고, Dispose에서 모두 지운다.</summary>
    public sealed class TestFormationAssets : IDisposable
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        public BattlefieldAsset CreateBattlefield(int id, int roundCount)
        {
            BattlefieldAsset battlefield = Create<BattlefieldAsset>();
            SetField(battlefield, "battlefieldId", id);
            SetField(battlefield, "rounds", Enumerable.Range(0, roundCount).Select(_ => new RoundRecord()).ToList());
            return battlefield;
        }

        public SummonerLoadoutAsset CreateSummoner(int id, params int[] summonIds)
        {
            SummonerAsset summoner = Create<SummonerAsset>();
            SetField(summoner, "id", id);
            SetField(summoner, "summonPool", summonIds.Select(CreateSummon).ToArray());
            SetField(summoner, "summonerEffect", Create<SynergyAsset>());

            SummonerLoadoutAsset loadout = Create<SummonerLoadoutAsset>();
            SetField(loadout, "summoner", summoner);
            return loadout;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object created in _created)
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
            _created.Clear();
        }

        private UnitLoadoutAsset CreateSummon(int id)
        {
            UnitAsset unit = Create<UnitAsset>();
            SetField(unit, "id", id);
            UnitLoadoutAsset loadout = Create<UnitLoadoutAsset>();
            SetField(loadout, "unit", unit);
            return loadout;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T created = ScriptableObject.CreateInstance<T>();
            _created.Add(created);
            return created;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{target.GetType().Name}.{name} 필드를 찾지 못했다.");
            field.SetValue(target, value);
        }
    }
}
