using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Scenes.Battle.Feature.Synergy;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Presentation;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using Tests.Editor;
using UnityEngine;
using UnityEngine.UI;

namespace Tatica.Tests.Editor.Battle.Hud
{
    /// <summary>패널의 배선 검사와 구독 수명을 확인한다. 편집 모드에서는 Unity 메시지를 직접 호출한다.</summary>
    public class SynergyListPanelTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        private FieldInfo _coordinatorInstance;
        private object _originalCoordinator;
        private SynergyListPanel _panel;
        private SynergyIndicator[] _indicators;
        private SynergyActivation[] _activations;

        [SetUp]
        public void SetUp()
        {
            _coordinatorInstance = GetField(typeof(SceneSingleton<SynergyCoordinator>), "_instance");
            _originalCoordinator = _coordinatorInstance.GetValue(null);

            SynergyCoordinator coordinator = CreateObject("SynergyCoordinator").AddComponent<SynergyCoordinator>();
            _coordinatorInstance.SetValue(null, coordinator);

            _activations = new[] { CreateActivation(), CreateActivation() };
            var registered = (Dictionary<SynergyAsset, SynergyActivation>)
                GetField(typeof(SynergyCoordinator), "_synergyActivations").GetValue(coordinator);
            foreach (SynergyActivation activation in _activations)
            {
                registered.Add(activation.Definition, activation);
            }

            _panel = CreateObject("SynergyListPanel").AddComponent<SynergyListPanel>();
            _indicators = new[] { CreateIndicator("A"), CreateIndicator("B"), CreateIndicator("남는 칸") };
        }

        [TearDown]
        public void TearDown()
        {
            Invoke(_panel, "OnDisable");
            _coordinatorInstance.SetValue(null, _originalCoordinator);
            foreach (UnityEngine.Object created in _created)
            {
                // 인디케이터는 부모 패널과 함께 이미 파괴되었을 수 있다.
                if (created != null)
                {
                    UnityEngine.Object.DestroyImmediate(created);
                }
            }
            _created.Clear();
        }

        [Test]
        public void Start_InvalidIndicators_ThrowsBeforeBinding([Values("null", "duplicate", "shortage")] string problem)
        {
            SynergyIndicator[] wired = problem switch
            {
                "null" => new[] { _indicators[0], null, _indicators[1] },
                "duplicate" => new[] { _indicators[0], _indicators[1], _indicators[0] },
                _ => new[] { _indicators[0] },
            };
            SetField(_panel, "indicators", wired);

            var error = Assert.Throws<TargetInvocationException>(() => Invoke(_panel, "Start"));

            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(_indicators.Select(indicator => indicator.BoundActivation), Is.All.Null);
        }

        [Test]
        public void Recalculated_BoundPanel_UpdatesIndicatorWithSingleSubscription()
        {
            int before = CountSubscriptions();
            StartPanel();
            Assert.That(CountSubscriptions(), Is.EqualTo(before + 1), "인디케이터는 따로 구독하지 않는다.");
            Assert.That(_indicators.Select(indicator => indicator.gameObject.activeSelf), Is.All.False);

            Recalculate(_activations[1]);

            Assert.That(_indicators[0].gameObject.activeSelf, Is.False);
            Assert.That(_indicators[1].gameObject.activeSelf, Is.True);
            Assert.That(ReadFill(_indicators[1]), Is.GreaterThan(0f));

            Invoke(_panel, "OnDisable");
            Assert.That(CountSubscriptions(), Is.EqualTo(before));
        }

        [Test]
        public void OnEnable_AfterDisable_RestoresStateAndForwardsClickOnce()
        {
            int clicks = 0;
            _panel.OnIndicatorClicked += _ => clicks++;
            StartPanel();

            Invoke(_panel, "OnDisable");
            Invoke(_indicators[0], "HandleClick");
            Recalculate(_activations[0]);
            Assert.That(clicks, Is.Zero);
            Assert.That(_indicators[0].gameObject.activeSelf, Is.False);

            Invoke(_panel, "OnEnable");
            Invoke(_panel, "LateUpdate");
            Invoke(_indicators[0], "HandleClick");

            Assert.That(clicks, Is.EqualTo(1));
            Assert.That(_indicators[0].gameObject.activeSelf, Is.True);
            Assert.That(ReadFill(_indicators[0]), Is.GreaterThan(0f));
        }

        private void StartPanel()
        {
            SetField(_panel, "indicators", _indicators);
            Invoke(_panel, "OnEnable");
            Invoke(_panel, "Start");
        }

        private static void Recalculate(SynergyActivation activation)
        {
            activation.Recalculate(1);
            GlobalEventBus.Publish(new SynergiesRecalculated(activation));
        }

        private static int CountSubscriptions()
        {
            var handlers = (Dictionary<Type, Delegate>)GetField(typeof(GlobalEventBus), "Handlers").GetValue(null);
            return handlers.TryGetValue(typeof(SynergiesRecalculated), out Delegate handler)
                ? handler.GetInvocationList().Length
                : 0;
        }

        private static float ReadFill(SynergyIndicator indicator)
        {
            return ((RectTransform[])GetField(typeof(SynergyIndicator), "_innerRects").GetValue(indicator))[0].anchorMax.x;
        }

        private SynergyActivation CreateActivation()
        {
            object tier = new SynergyTier();
            SetField(tier, "tier", 1);
            SetField(tier, "requiredCount", 2);

            SynergyAsset definition = ScriptableObject.CreateInstance<SynergyAsset>();
            _created.Add(definition);
            SetField(definition, "tiers", new List<SynergyTier> { (SynergyTier)tier });
            return new SynergyActivation(definition);
        }

        private SynergyIndicator CreateIndicator(string name)
        {
            GameObject root = CreateObject(name);
            Image icon = root.AddComponent<Image>();
            root.transform.SetParent(_panel.transform);
            var dot = new GameObject("Dot", typeof(RectTransform));
            dot.transform.SetParent(root.transform);
            var inner = new GameObject("Inner", typeof(RectTransform));
            inner.transform.SetParent(dot.transform);
            inner.GetComponent<RectTransform>().anchorMax = Vector2.zero;

            SynergyIndicator indicator = root.AddComponent<SynergyIndicator>();
            SetField(indicator, "icon", icon);
            SetField(indicator, "tierDots", new[] { dot });
            return indicator;
        }

        private GameObject CreateObject(string name)
        {
            var created = new GameObject(name + "(Test)");
            _created.Add(created);
            return created;
        }

        private static void Invoke(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"{target.GetType().Name}.{methodName}을 찾지 못했다.");
            method.Invoke(target, null);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            GetField(target.GetType(), fieldName).SetValue(target, value);
        }

        private static FieldInfo GetField(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(
                fieldName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{type.Name}.{fieldName} 필드를 찾지 못했다.");
            return field;
        }
    }
}
