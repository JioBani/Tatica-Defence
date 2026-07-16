using System.Collections.Generic;
using System.Reflection;
using Common.Scripts.StateBase;
using NUnit.Framework;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Rounds.Phases;
using Scenes.Battle.Feature.Ui.RoundInfos;
using TMPro;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>
    /// DoD-S5: 남은 침략자 수 텍스트 갱신.
    /// DoD-S6: 전투 페이즈 진입 노출·이탈 미노출 생명주기.
    /// </summary>
    public class RemainingAggressorCountUiManagerTests
    {
        private readonly List<Object> _spawned = new List<Object>();

        private RemainingAggressorCountUiManager _uiManager;
        private RoundAggressorManager _aggressorManager;
        private GameObject _displayRoot;
        private TextMeshProUGUI _remainingCountText;

        [SetUp]
        public void SetUp()
        {
            // Awake()가 RoundManager.Instance를 참조하므로, 두 MonoBehaviour 모두 비활성 GO로 Awake를 회피한다.
            var uiManagerGo = new GameObject("RemainingAggressorCountUiManager(Test)");
            uiManagerGo.SetActive(false);
            _uiManager = uiManagerGo.AddComponent<RemainingAggressorCountUiManager>();
            _spawned.Add(uiManagerGo);

            var aggressorManagerGo = new GameObject("RoundAggressorManager(Test)");
            aggressorManagerGo.SetActive(false);
            _aggressorManager = aggressorManagerGo.AddComponent<RoundAggressorManager>();
            _spawned.Add(aggressorManagerGo);

            _displayRoot = new GameObject("DisplayRoot");
            // Awake가 회피되었으므로, Awake가 했을 초기 비활성화를 여기서 수동으로 수행한다.
            _displayRoot.SetActive(false);
            _spawned.Add(_displayRoot);

            var textGo = new GameObject("RemainingCountText");
            _remainingCountText = textGo.AddComponent<TextMeshProUGUI>();
            _spawned.Add(textGo);

            SetPrivateField(_uiManager, "aggressorManager", _aggressorManager);
            SetPrivateField(_uiManager, "displayRoot", _displayRoot);
            SetPrivateField(_uiManager, "remainingCountText", _remainingCountText);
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

        // TC-S6-601: 전투 페이즈 진입 시 표시 패널이 활성화(노출)된다.
        [Test]
        public void Test_TC601_CombatEnter_ActivatesDisplayRoot()
        {
            Assume.That(_displayRoot.activeSelf, Is.False,
                "사전 조건: 전투 진입 전 표시 패널은 비활성 상태이어야 한다.");

            ((IStateListener<PhaseType>)_uiManager).OnStateEnter(PhaseType.Combat);

            Assert.That(
                _displayRoot.activeSelf,
                Is.True,
                "전투 페이즈 진입 시 표시 패널이 활성화(노출)되어야 한다."
            );
        }

        // TC-S5-501: 전투 페이즈 진입 시 현재 남은 침략자 수로 텍스트가 초기화된다.
        [Test]
        public void Test_TC501_CombatEnter_InitializesTextWithCurrentCount()
        {
            // 구독 전에 값을 설정해도 UpdateText()가 진입 시점에 현재 값으로 초기화한다.
            _aggressorManager.RemainingWaveAggressorCount.Value = 5;

            ((IStateListener<PhaseType>)_uiManager).OnStateEnter(PhaseType.Combat);

            Assert.That(
                _remainingCountText.text,
                Is.EqualTo("남은 침략자 수: 5"),
                "전투 진입 시 텍스트가 현재 남은 침략자 수를 '남은 침략자 수: n' 형식으로 표시해야 한다."
            );
        }

        // TC-S5-502: 전투 진입 후 관측 표면 값이 바뀌면 텍스트가 즉시 갱신된다.
        [Test]
        public void Test_TC502_RemainingCountChange_UpdatesText()
        {
            ((IStateListener<PhaseType>)_uiManager).OnStateEnter(PhaseType.Combat);

            _aggressorManager.RemainingWaveAggressorCount.Value = 3;

            Assert.That(
                _remainingCountText.text,
                Is.EqualTo("남은 침략자 수: 3"),
                "관측 표면 값이 변경되면 텍스트가 즉시 갱신되어야 한다."
            );
        }

        // TC-S6-602: 전투 페이즈 이탈 시 표시 패널이 비활성화(미노출)된다.
        [Test]
        public void Test_TC602_CombatExit_DeactivatesDisplayRoot()
        {
            ((IStateListener<PhaseType>)_uiManager).OnStateEnter(PhaseType.Combat);
            Assume.That(_displayRoot.activeSelf, Is.True,
                "사전 조건: 전투 진입 후 표시 패널이 활성 상태이어야 한다.");

            ((IStateListener<PhaseType>)_uiManager).OnStateExit(PhaseType.Combat);

            Assert.That(
                _displayRoot.activeSelf,
                Is.False,
                "전투 페이즈 이탈 시 표시 패널이 비활성화(미노출)되어야 한다."
            );
        }

        // TC-S5-503: 전투 페이즈 이탈 후 값이 변경되어도 구독이 해제되어 텍스트가 갱신되지 않는다.
        [Test]
        public void Test_TC503_AfterCombatExit_ValueChangedDoesNotUpdateText()
        {
            ((IStateListener<PhaseType>)_uiManager).OnStateEnter(PhaseType.Combat);
            ((IStateListener<PhaseType>)_uiManager).OnStateExit(PhaseType.Combat);

            string textAfterExit = _remainingCountText.text;
            _aggressorManager.RemainingWaveAggressorCount.Value = 7;

            Assert.That(
                _remainingCountText.text,
                Is.EqualTo(textAfterExit),
                "전투 이탈 후에는 구독이 해제되어 값이 바뀌어도 텍스트가 갱신되지 않아야 한다."
            );
        }

        // TC-S6-603: 전투 외 페이즈 진입·이탈 시 표시 패널 상태가 변하지 않는다.
        [Test]
        public void Test_TC603_NonCombatPhase_DisplayStateUnchanged()
        {
            Assume.That(_displayRoot.activeSelf, Is.False,
                "사전 조건: 비전투 페이즈 진입 전 표시 패널은 비활성 상태이어야 한다.");

            ((IStateListener<PhaseType>)_uiManager).OnStateEnter(PhaseType.Maintenance);
            ((IStateListener<PhaseType>)_uiManager).OnStateExit(PhaseType.Maintenance);

            Assert.That(
                _displayRoot.activeSelf,
                Is.False,
                "전투 외 페이즈(Maintenance 등) 진입·이탈은 표시 패널 상태를 변경해선 안 된다."
            );
        }

        // ── helpers ──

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
