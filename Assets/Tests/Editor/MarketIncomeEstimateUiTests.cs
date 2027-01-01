using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.SummonTerminal.Presentation;
using TMPro;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>
    /// DoD-S2: 소환 터미널 UI의 '다음 수입 +{n}' 텍스트 형식 확인.
    /// Awake 회피(비활성 GO)로 씬 의존(Canvas·SummonCoordinator 배선)을 격리한다.
    /// </summary>
    public class MarketIncomeEstimateUiTests
    {
        private readonly List<Object> _spawned = new List<Object>();
        private SummonTerminalView _terminalView;
        private TextMeshProUGUI _incomeEstimateText;

        [SetUp]
        public void SetUp()
        {
            // Awake가 marketPanel.anchoredPosition 등 씬 RectTransform에 의존하므로 비활성 GO로 회피한다.
            var terminalViewGo = new GameObject("SummonTerminalView(Test)");
            terminalViewGo.SetActive(false);
            _terminalView = terminalViewGo.AddComponent<SummonTerminalView>();
            _spawned.Add(terminalViewGo);

            var textGo = new GameObject("IncomeEstimateText");
            _incomeEstimateText = textGo.AddComponent<TextMeshProUGUI>();
            _spawned.Add(textGo);

            SetPrivateField(_terminalView, "incomeEstimateText", _incomeEstimateText);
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

        // TC-S2-201: 예상치 수신 시 텍스트가 '다음 수입 +{n}' 형식으로 렌더된다.
        [TestCase(0, "다음 수입 +0", TestName = "예상치 0: '다음 수입 +0'")]
        [TestCase(5, "다음 수입 +5", TestName = "예상치 5: '다음 수입 +5'")]
        [TestCase(12, "다음 수입 +12", TestName = "예상치 12: '다음 수입 +12'")]
        public void Test_TC201_OnIncomeEstimateChange_SetsTextInExpectedFormat(int estimate, string expectedText)
        {
            InvokeOnIncomeEstimateChange(_terminalView, estimate);

            Assert.That(_incomeEstimateText.text, Is.EqualTo(expectedText),
                $"예상치={estimate} 수신 시 텍스트는 '다음 수입 +{{n}}' 형식이어야 한다.");
        }

        // ── helpers ──

        private static void InvokeOnIncomeEstimateChange(SummonTerminalView terminalView, int estimate)
        {
            MethodInfo method = typeof(SummonTerminalView).GetMethod(
                "HandleNextRoundIncomeChanged",
                BindingFlags.Instance | BindingFlags.NonPublic
            );
            Assert.That(method, Is.Not.Null,
                "SummonTerminalView.HandleNextRoundIncomeChanged 를 찾지 못했다. 메서드명이 변경됐을 수 있다.");
            method.Invoke(terminalView, new object[] { estimate });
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
