using System.Collections.Generic;
using System.Reflection;
using Common.Scripts.StateBase;
using NUnit.Framework;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Rounds;
using Tatica.Battle.Rounds.Domain.Contracts;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>
    /// DoD-S4: 남은 침략자 수 관측 표면(RemainingWaveAggressorCount)이 처치 이벤트로 정확히 단조 감소한다.
    /// </summary>
    public class WaveSpawnerRemainingCountTests
    {
        private readonly List<Object> _spawned = new List<Object>();
        private GameObject _waveSpawnerGo;
        private WaveSpawner _waveSpawner;

        [SetUp]
        public void SetUp()
        {
            // Awake()가 RoundCoordinator.Instance를 참조하므로, 비활성 GO로 Awake를 회피한다.
            _waveSpawnerGo = new GameObject("WaveSpawner(Test)");
            _waveSpawnerGo.SetActive(false);
            _waveSpawner = _waveSpawnerGo.AddComponent<WaveSpawner>();
            _spawned.Add(_waveSpawnerGo);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _spawned)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }
            _spawned.Clear();
        }

        // TC-S4-101: 처치 이벤트 1회 수신 시 남은 침략자 수가 총량 - 1 이 된다.
        [Test]
        public void Test_TC401_OneDefeatedEvent_DecreasesRemainingCountByOne()
        {
            const int waveTotal = 5;
            SetPrivateField(_waveSpawner, "_waveTotal", waveTotal);
            SetPrivateField(_waveSpawner, "_defeatedCount", 0);
            _waveSpawner.RemainingWaveAggressorCount.Value = waveTotal;

            InvokeOnAggressorDefeated(_waveSpawner);

            Assert.That(
                _waveSpawner.RemainingWaveAggressorCount.Value,
                Is.EqualTo(4),
                "처치 이벤트 1회 후 남은 침략자 수는 waveTotal - 1 이어야 한다."
            );
        }

        // TC-S4-102: 처치 이벤트 연속 수신 시 값이 단조 감소한다(OnChange 발행 순서 검증).
        [Test]
        public void Test_TC402_MultipleDefeatedEvents_MonotonicallyDecreasingViaOnChange()
        {
            const int waveTotal = 3;
            SetPrivateField(_waveSpawner, "_waveTotal", waveTotal);
            SetPrivateField(_waveSpawner, "_defeatedCount", 0);
            _waveSpawner.RemainingWaveAggressorCount.Value = waveTotal;

            var observedValues = new List<int>();
            _waveSpawner.RemainingWaveAggressorCount.OnChange += v => observedValues.Add(v);

            InvokeOnAggressorDefeated(_waveSpawner);
            InvokeOnAggressorDefeated(_waveSpawner);
            InvokeOnAggressorDefeated(_waveSpawner);

            Assert.That(
                observedValues,
                Is.EqualTo(new[] { 2, 1, 0 }),
                "처치 이벤트마다 OnChange 가 정확히 1씩 감소하는 값으로 발행되어야 한다(단조 감소)."
            );
        }

        // TC-S4-103: 처치 수가 웨이브 총량에 도달하면 값이 0 이 된다(전멸 경계값).
        [Test]
        public void Test_TC403_AllDefeated_RemainingCountBecomesZero()
        {
            const int waveTotal = 2;
            SetPrivateField(_waveSpawner, "_waveTotal", waveTotal);
            SetPrivateField(_waveSpawner, "_defeatedCount", 0);
            _waveSpawner.RemainingWaveAggressorCount.Value = waveTotal;

            InvokeOnAggressorDefeated(_waveSpawner);
            InvokeOnAggressorDefeated(_waveSpawner);

            Assert.That(
                _waveSpawner.RemainingWaveAggressorCount.Value,
                Is.EqualTo(0),
                "처치 수가 웨이브 총량과 같아지면 남은 침략자 수는 0 이어야 한다(전멸 표시)."
            );
        }

        // TC-S4-104: 라운드 종료(전투 페이즈 이탈) 시 남은 침략자 수가 0 으로 리셋된다.
        [Test]
        public void Test_TC404_CombatPhaseExit_ResetsRemainingCountToZero()
        {
            _waveSpawner.RemainingWaveAggressorCount.Value = 3;
            Assume.That(_waveSpawner.RemainingWaveAggressorCount.Value, Is.EqualTo(3),
                "사전 조건: 리셋 전 값이 0 이 아니어야 한다.");

            ((IStateListener<RoundPhase>)_waveSpawner).OnStateExit(RoundPhase.Combat);

            Assert.That(
                _waveSpawner.RemainingWaveAggressorCount.Value,
                Is.EqualTo(0),
                "라운드 종료(전투 페이즈 이탈) 시 남은 침략자 수가 0 으로 리셋되어야 한다."
            );
        }

        // ── helpers ──

        private static void InvokeOnAggressorDefeated(WaveSpawner waveSpawner)
        {
            MethodInfo method = typeof(WaveSpawner).GetMethod(
                "OnAggressorDefeated",
                BindingFlags.Instance | BindingFlags.NonPublic
            );
            Assert.That(method, Is.Not.Null,
                "WaveSpawner.OnAggressorDefeated 를 찾지 못했다. 메서드명이 변경됐을 수 있다.");
            method.Invoke(waveSpawner, new object[] { new AggressorDefeatedEventDto() });
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType()
                .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(field, Is.Not.Null,
                $"리플렉션 픽스처: {target.GetType().Name}.{fieldName} 필드를 찾지 못했다. 필드명이 변경됐을 수 있다.");
            field.SetValue(target, value);
        }
    }
}
