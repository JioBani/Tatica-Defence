using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Battle.Waves.Application;
using Tatica.Battle.Waves.Infrastructure;
using Tatica.Content.Battlefields;
using Tatica.Content.Units;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.Editor
{
    /// <summary>
    /// 전투의 시작·끝과 처치 사건이 화면이 읽는 남은 침략자 수로 이어지는지 확인한다.
    /// 시험 중에는 침략자가 나오지 않도록 등장 시간을 멀리 둔다.
    /// </summary>
    public class WaveSpawnerRemainingCountTests
    {
        private const int LaneCount = 3;

        private GameObject _root;
        private WaveSpawner _waves;
        private EventBus _events;
        private FakeContent _content;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("WaveSpawner(Test)");
            _root.SetActive(false);
            _waves = _root.AddComponent<WaveSpawner>();
            var serialized = new SerializedObject(_waves);
            serialized.FindProperty("spawnPoints").arraySize = LaneCount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _events = new EventBus();
            _content = new FakeContent();
            _waves.SetDependencies(round: null, _content, new WaveProgress(), new WaveLanes(_ => 0), _events);
        }

        [TearDown]
        public void TearDown()
        {
            // 켜진 적 없는 객체에는 OnDestroy가 오지 않으므로 등장 예약을 직접 취소한다.
            _waves.EndCombat();
            UnityEngine.Object.DestroyImmediate(_root);
        }

        [Test]
        public void BeginCombat_SeveralSpawns_StartsFromTotalCount()
        {
            _content.Round = CreateRound(2, 3);

            _waves.BeginCombat();

            Assert.That(_waves.RemainingWaveInvaderCount.Value, Is.EqualTo(5));
        }

        [Test]
        public void InvaderDefeated_EachEvent_DecreasesByOneToZero()
        {
            _content.Round = CreateRound(3);
            _waves.BeginCombat();
            var observed = new List<int>();
            _waves.RemainingWaveInvaderCount.OnChange += value => observed.Add(value);

            for (int count = 0; count < 3; count++)
            {
                _events.Publish(new InvaderDefeated());
            }

            Assert.That(observed, Is.EqualTo(new[] { 2, 1, 0 }));
        }

        [Test]
        public void InvaderDefeated_MoreThanTotal_ReportsAndStaysZero()
        {
            _content.Round = CreateRound(1);
            _waves.BeginCombat();
            _events.Publish(new InvaderDefeated());

            LogAssert.Expect(LogType.Error, new Regex("많은 처치"));
            _events.Publish(new InvaderDefeated());

            Assert.That(_waves.RemainingWaveInvaderCount.Value, Is.Zero);
        }

        [Test]
        public void ValidateLanes_LaterRoundExceedsLanes_Throws()
        {
            BattlefieldDefinition battlefield = CreateBattlefield(
                isExtraEnabled: false, CreateRound(1), CreateRound(1), CreateRound(1, LaneCount + 1));

            Assert.That(() => _waves.ValidateLanes(battlefield), Throws.InvalidOperationException.With.Message.Contains("레인"));
        }

        [Test]
        public void ValidateLanes_ExtraRoundExceedsLanes_ThrowsOnlyWhenEnabled()
        {
            RoundDefinition extra = CreateRound(LaneCount + 1);

            Assert.That(() => _waves.ValidateLanes(CreateBattlefield(isExtraEnabled: true, extra, CreateRound(1))),
                Throws.InvalidOperationException.With.Message.Contains("레인"));
            Assert.That(() => _waves.ValidateLanes(CreateBattlefield(isExtraEnabled: false, extra, CreateRound(1))), Throws.Nothing);
        }

        [Test]
        public void ValidateLanes_SpawnFillsEveryLane_Accepts()
        {
            RoundDefinition full = CreateRound(LaneCount, LaneCount);

            Assert.That(() => _waves.ValidateLanes(CreateBattlefield(isExtraEnabled: true, full, full)), Throws.Nothing);
        }

        [Test]
        public void EndCombat_InvadersRemaining_ResetsAndStopsCounting()
        {
            _content.Round = CreateRound(3);
            _waves.BeginCombat();

            _waves.EndCombat();
            _events.Publish(new InvaderDefeated());

            Assert.That(_waves.RemainingWaveInvaderCount.Value, Is.Zero);
        }

        [Test]
        public void BeginCombat_AfterEnd_CountsNewWaveOncePerDefeat()
        {
            _content.Round = CreateRound(3);
            _waves.BeginCombat();
            _events.Publish(new InvaderDefeated());
            _waves.EndCombat();
            _content.Round = CreateRound(2);

            _waves.BeginCombat();
            Assert.That(_waves.RemainingWaveInvaderCount.Value, Is.EqualTo(2));

            _events.Publish(new InvaderDefeated());
            Assert.That(_waves.RemainingWaveInvaderCount.Value, Is.EqualTo(1));
        }

        private static RoundDefinition CreateRound(params int[] counts)
        {
            var invader = new UnitDefinition(1, "침략자", cost: 0);
            return new RoundDefinition(
                counts.Select(count => new SpawnDefinition(invader, 1, count, TimeSpan.FromHours(1))).ToArray());
        }

        private static BattlefieldDefinition CreateBattlefield(
            bool isExtraEnabled, RoundDefinition extraRound, params RoundDefinition[] rounds)
        {
            var extraRounds = new ExtraRoundDefinition(
                isExtraEnabled, extraRound, baseDifficultyPercent: 0f, difficultyGrowthPerRound: 1f);
            return new BattlefieldDefinition(1, "시험 전장", rounds, extraRounds, reward: null);
        }

        private sealed class FakeContent : IRoundContent
        {
            public RoundDefinition Round;

            public BattlefieldDefinition Battlefield => throw new NotSupportedException();

            public RoundDefinition GetCurrentRoundDefinition()
            {
                return Round;
            }

            public UnitLoadoutAsset GetInvaderLoadout(int unitDefinitionId)
            {
                throw new NotSupportedException();
            }
        }
    }
}
