using System;
using System.Collections.Generic;
using System.Reflection;
using Common.Data.Battlefields;
using Common.Data.Units.UnitDefinitions;
using Common.Data.Units.UnitLoadOuts;
using NUnit.Framework;
using Scenes.Battle.Feature.Rounds;
using UnityEngine;

namespace Tests.Editor
{
    public class NextWaveCompositionAssemblerTests
    {
        private NextWaveCompositionAssembler _assembler;
        private readonly List<UnityEngine.Object> _toDestroy = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            _assembler = new NextWaveCompositionAssembler();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object obj in _toDestroy)
            {
                if (obj != null)
                {
                    UnityEngine.Object.DestroyImmediate(obj);
                }
            }
            _toDestroy.Clear();
        }

        private UnitLoadoutAsset CreateAggressor(int unitDefId)
        {
            var unitDef = ScriptableObject.CreateInstance<UnitAsset>();
            _toDestroy.Add(unitDef);
            typeof(UnitAsset)
                .GetField("id", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(unitDef, unitDefId);

            var loadOut = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            _toDestroy.Add(loadOut);
            typeof(UnitLoadoutAsset)
                .GetField("unit", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(loadOut, unitDef);

            return loadOut;
        }

        private static SpawnEntry CreateEntry(UnitLoadoutAsset aggressor, int star, int count)
        {
            return new SpawnEntry { aggressor = aggressor, star = star, count = count };
        }

        private static RoundDefinition CreateRound(params SpawnEntry[] entries)
        {
            var round = new RoundDefinition();
            round.spawnEntries.AddRange(entries);
            return round;
        }

        // TC-001: 빈 스폰 목록 → Groups 비어 있음, TotalCount=0
        [Test]
        public void Test_TC001_EmptySpawnEntries_ReturnsEmptyGroupsAndZeroTotalCount()
        {
            RoundDefinition emptyRound = new RoundDefinition();

            NextWaveComposition result = _assembler.Assemble(emptyRound);

            Assert.That(result.Groups.Count, Is.EqualTo(0));
            Assert.That(result.TotalCount, Is.EqualTo(0));
        }

        // TC-002: 단일 스폰 항목 → Groups.Count=1, Aggressor·Star·Count 보존, TotalCount=count
        [Test]
        public void Test_TC002_SingleEntry_ProducesOneGroupWithCorrectFieldsAndTotalCount()
        {
            UnitLoadoutAsset aggressor = CreateAggressor(1);
            int spawnStar = 2;
            int spawnCount = 3;
            RoundDefinition round = CreateRound(CreateEntry(aggressor, spawnStar, spawnCount));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(1));
            Assert.That(result.Groups[0].Aggressor, Is.SameAs(aggressor));
            Assert.That(result.Groups[0].Star, Is.EqualTo(spawnStar));
            Assert.That(result.Groups[0].Count, Is.EqualTo(spawnCount));
            Assert.That(result.TotalCount, Is.EqualTo(spawnCount));
        }

        // TC-003: 같은 종류+성급 스폰 2개 → Groups.Count=1(그룹핑), count 합산, TotalCount=합산
        [Test]
        public void Test_TC003_SameKindAndStar_GroupsIntoOneAndSumsCounts()
        {
            UnitLoadoutAsset aggressor = CreateAggressor(1);
            int countA = 2;
            int countB = 3;
            RoundDefinition round = CreateRound(
                CreateEntry(aggressor, 1, countA),
                CreateEntry(aggressor, 1, countB));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(1));
            Assert.That(result.Groups[0].Count, Is.EqualTo(countA + countB));
            Assert.That(result.TotalCount, Is.EqualTo(countA + countB));
        }

        // TC-004: 같은 종류 다른 성급 → Groups.Count=2 (성급별 분리)
        [Test]
        public void Test_TC004_SameKindDifferentStar_SeparatesIntoTwoGroups()
        {
            UnitLoadoutAsset aggressor = CreateAggressor(1);
            RoundDefinition round = CreateRound(
                CreateEntry(aggressor, 1, 2),
                CreateEntry(aggressor, 2, 3));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(2));
        }

        // TC-005: 다른 종류 같은 성급 → Groups.Count=2 (종류별 분리)
        [Test]
        public void Test_TC005_DifferentKindSameStar_SeparatesIntoTwoGroups()
        {
            UnitLoadoutAsset aggressorA = CreateAggressor(1);
            UnitLoadoutAsset aggressorB = CreateAggressor(2);
            RoundDefinition round = CreateRound(
                CreateEntry(aggressorA, 1, 2),
                CreateEntry(aggressorB, 1, 3));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(2));
        }

        // TC-006: 여러 종류·성급 혼합 → TotalCount=전체 count 합 (총 마릿수 집계)
        [Test]
        public void Test_TC006_MixedKindsAndStars_TotalCountMatchesAllSpawnCounts()
        {
            UnitLoadoutAsset aggressorA = CreateAggressor(1);
            UnitLoadoutAsset aggressorB = CreateAggressor(2);
            int totalExpected = 2 + 3 + 4 + 1;
            RoundDefinition round = CreateRound(
                CreateEntry(aggressorA, 1, 2),
                CreateEntry(aggressorA, 2, 3),
                CreateEntry(aggressorB, 1, 4),
                CreateEntry(aggressorA, 1, 1));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.TotalCount, Is.EqualTo(totalExpected));
        }

        [Test]
        public void Assemble_EntryOverSpawnLimit_CapsEachEntryBeforeSumming()
        {
            UnitLoadoutAsset aggressor = CreateAggressor(1);
            RoundDefinition round = CreateRound(
                CreateEntry(aggressor, 1, SpawnEntry.MaxSpawnCount + 1),
                CreateEntry(aggressor, 1, 2));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups[0].Count, Is.EqualTo(SpawnEntry.MaxSpawnCount + 2));
            Assert.That(result.TotalCount, Is.EqualTo(SpawnEntry.MaxSpawnCount + 2));
        }

        // TC-007: nextWaveRound=null → ArgumentNullException
        [Test]
        public void Test_TC007_NullRoundDefinition_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _assembler.Assemble(null));
        }

        // TC-008: spawnEntries=null → ArgumentException
        [Test]
        public void Test_TC008_NullSpawnEntries_ThrowsArgumentException()
        {
            var round = new RoundDefinition { spawnEntries = null };

            Assert.Throws<ArgumentException>(() => _assembler.Assemble(round));
        }

        // TC-009: entry.aggressor=null → ArgumentException (조용한 실패 금지)
        [Test]
        public void Test_TC009_NullAggressor_ThrowsArgumentException()
        {
            RoundDefinition round = CreateRound(new SpawnEntry { aggressor = null, star = 1, count = 1 });

            Assert.Throws<ArgumentException>(() => _assembler.Assemble(round));
        }

        // TC-010: entry.aggressor.Unit=null → ArgumentException (조용한 실패 금지)
        [Test]
        public void Test_TC010_NullAggressorUnit_ThrowsArgumentException()
        {
            var loadOutWithNullUnit = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            _toDestroy.Add(loadOutWithNullUnit);
            RoundDefinition round = CreateRound(new SpawnEntry { aggressor = loadOutWithNullUnit, star = 1, count = 1 });

            Assert.Throws<ArgumentException>(() => _assembler.Assemble(round));
        }
    }
}
