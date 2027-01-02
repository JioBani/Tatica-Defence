using System;
using NUnit.Framework;
using Scenes.Battle.Feature.Rounds;
using Tatica.Content.Battlefields;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Units;
using Tatica.Content.Units.Infrastructure;
using UnityEngine;

namespace Tests.Editor
{
    public class NextWaveCompositionAssemblerTests
    {
        private NextWaveCompositionAssembler _assembler;

        [SetUp]
        public void SetUp()
        {
            _assembler = new NextWaveCompositionAssembler();
        }

        private static UnitDefinition CreateAggressor(int unitDefId)
        {
            return new UnitDefinition(unitDefId, "침략자", cost: 0);
        }

        private static SpawnDefinition CreateSpawn(UnitDefinition aggressor, int star, int count)
        {
            return new SpawnDefinition(aggressor, star, count, TimeSpan.Zero);
        }

        private static RoundDefinition CreateRound(params SpawnDefinition[] spawns)
        {
            return new RoundDefinition(spawns);
        }

        // TC-001: 빈 스폰 목록 → Groups 비어 있음, TotalCount=0
        [Test]
        public void Test_TC001_EmptySpawnEntries_ReturnsEmptyGroupsAndZeroTotalCount()
        {
            NextWaveComposition result = _assembler.Assemble(CreateRound());

            Assert.That(result.Groups.Count, Is.EqualTo(0));
            Assert.That(result.TotalCount, Is.EqualTo(0));
        }

        // TC-002: 단일 스폰 항목 → Groups.Count=1, Aggressor·Star·Count 보존, TotalCount=count
        [Test]
        public void Test_TC002_SingleEntry_ProducesOneGroupWithCorrectFieldsAndTotalCount()
        {
            UnitDefinition aggressor = CreateAggressor(1);
            int spawnStar = 2;
            int spawnCount = 3;
            RoundDefinition round = CreateRound(CreateSpawn(aggressor, spawnStar, spawnCount));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(1));
            Assert.That(result.Groups[0].Aggressor, Is.SameAs(aggressor));
            Assert.That(result.Groups[0].Star, Is.EqualTo(spawnStar));
            Assert.That(result.Groups[0].Count, Is.EqualTo(spawnCount));
            Assert.That(result.TotalCount, Is.EqualTo(spawnCount));
        }

        // TC-003: 같은 종류+성급 스폰 2개 → Groups.Count=1(그룹핑), count 합산, TotalCount=합산
        // 에셋에서는 항목마다 정의를 따로 만들므로 같은 객체가 아니라 같은 Id로 묶어야 한다.
        [Test]
        public void Test_TC003_SameKindAndStar_GroupsIntoOneAndSumsCounts()
        {
            int countA = 2;
            int countB = 3;
            RoundDefinition round = CreateRound(
                CreateSpawn(CreateAggressor(1), 1, countA),
                CreateSpawn(CreateAggressor(1), 1, countB));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(1));
            Assert.That(result.Groups[0].Count, Is.EqualTo(countA + countB));
            Assert.That(result.TotalCount, Is.EqualTo(countA + countB));
        }

        // TC-004: 같은 종류 다른 성급 → Groups.Count=2 (성급별 분리)
        [Test]
        public void Test_TC004_SameKindDifferentStar_SeparatesIntoTwoGroups()
        {
            UnitDefinition aggressor = CreateAggressor(1);
            RoundDefinition round = CreateRound(
                CreateSpawn(aggressor, 1, 2),
                CreateSpawn(aggressor, 2, 3));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(2));
        }

        // TC-005: 다른 종류 같은 성급 → Groups.Count=2 (종류별 분리)
        [Test]
        public void Test_TC005_DifferentKindSameStar_SeparatesIntoTwoGroups()
        {
            RoundDefinition round = CreateRound(
                CreateSpawn(CreateAggressor(1), 1, 2),
                CreateSpawn(CreateAggressor(2), 1, 3));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups.Count, Is.EqualTo(2));
        }

        // TC-006: 여러 종류·성급 혼합 → TotalCount=전체 count 합 (총 마릿수 집계)
        [Test]
        public void Test_TC006_MixedKindsAndStars_TotalCountMatchesAllSpawnCounts()
        {
            UnitDefinition aggressorA = CreateAggressor(1);
            UnitDefinition aggressorB = CreateAggressor(2);
            int totalExpected = 2 + 3 + 4 + 1;
            RoundDefinition round = CreateRound(
                CreateSpawn(aggressorA, 1, 2),
                CreateSpawn(aggressorA, 2, 3),
                CreateSpawn(aggressorB, 1, 4),
                CreateSpawn(aggressorA, 1, 1));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.TotalCount, Is.EqualTo(totalExpected));
        }

        [Test]
        public void Assemble_EntryOverSpawnLimit_CapsEachEntryBeforeSumming()
        {
            UnitDefinition aggressor = CreateAggressor(1);
            RoundDefinition round = CreateRound(
                CreateSpawn(aggressor, 1, SpawnDefinition.MaxCount + 1),
                CreateSpawn(aggressor, 1, 2));

            NextWaveComposition result = _assembler.Assemble(round);

            Assert.That(result.Groups[0].Count, Is.EqualTo(SpawnDefinition.MaxCount + 2));
            Assert.That(result.TotalCount, Is.EqualTo(SpawnDefinition.MaxCount + 2));
        }

        // TC-007: nextWaveRound=null → ArgumentNullException
        [Test]
        public void Test_TC007_NullRoundDefinition_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _assembler.Assemble(null));
        }

        // 빠진 값은 조립하기 전에, 입력값으로 라운드 정의를 만들 때 드러난다.
        // TC-008: spawnEntries=null → ArgumentException
        [Test]
        public void Test_TC008_NullSpawnEntries_ThrowsArgumentException()
        {
            var round = new RoundRecord { spawnEntries = null };

            Assert.Throws<ArgumentException>(() => round.CreateDefinition());
        }

        // TC-009: entry.aggressor=null → ArgumentException (조용한 실패 금지)
        [Test]
        public void Test_TC009_NullAggressor_ThrowsArgumentException()
        {
            var round = new RoundRecord { spawnEntries = { new SpawnEntryRecord { aggressor = null } } };

            Assert.Throws<ArgumentException>(() => round.CreateDefinition());
        }

        // TC-010: entry.aggressor.Unit=null → ArgumentException (조용한 실패 금지)
        [Test]
        public void Test_TC010_NullAggressorUnit_ThrowsArgumentException()
        {
            var loadoutWithNullUnit = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            try
            {
                var round = new RoundRecord { spawnEntries = { new SpawnEntryRecord { aggressor = loadoutWithNullUnit } } };

                Assert.Throws<ArgumentException>(() => round.CreateDefinition());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(loadoutWithNullUnit);
            }
        }
    }
}
