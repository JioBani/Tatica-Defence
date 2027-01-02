using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>SynergyStatusEffect가 활성 티어에 맞춰 효과를 켜고 바꾸고 끄는지 호출을 기록해 검증한다.</summary>
    public class SynergyStatusEffectTests
    {
        private SynergyAsset _definition;
        private SynergyActivation _activation;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<SynergyAsset>();
            var tiers = new List<SynergyTier>
            {
                CreateTier(1, 2),
                CreateTier(2, 4),
            };
            SetTiers(_definition, tiers);
            _activation = new SynergyActivation(_definition);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        // ── OnApply 시 현재 티어로 효과를 켬 ──

        [Test]
        public void OnApply_ActivatesEffect_WithCurrentTier()
        {
            _activation.Recalculate(2); // 1티어 활성화
            var effect = new RecordingEffect();

            Apply(effect);

            Assert.That(effect.ActivatedLevels, Is.EqualTo(new[] { 1f }));
        }

        // ── 티어 변경 시 새 티어를 전달함 ──

        [Test]
        public void TierChange_ChangesEffectTier_WithNewTier()
        {
            _activation.Recalculate(2); // 1티어
            var effect = new RecordingEffect();
            Apply(effect);

            _activation.Recalculate(4); // 1티어 → 2티어

            Assert.That(effect.ChangedLevels, Is.EqualTo(new[] { 2f }));
        }

        // ── 비활성화와 제거가 겹쳐도 정리는 한 번 ──

        /// <summary>효과를 걷는 쪽은 SynergyController 하나다. 스스로 만료까지 하면 다시 켜졌을 때 걸린 것으로 기록된 효과가 사라진다.</summary>
        [Test]
        public void DeactivatedThenRemoved_CleansUpOnceWithoutExpiring()
        {
            _activation.Recalculate(2); // 1티어
            var effect = new RecordingEffect();
            SynergyStatusEffect statusEffect = Apply(effect);

            _activation.Recalculate(0); // 비활성화
            bool isExpired = statusEffect.IsExpired;
            statusEffect.OnRemove();

            Assert.AreEqual(1, effect.DeactivatedCount);
            Assert.IsFalse(isExpired);
        }

        [Test]
        public void OnRemove_WhileActive_DeactivatesOnce()
        {
            _activation.Recalculate(2);
            var effect = new RecordingEffect();
            SynergyStatusEffect statusEffect = Apply(effect);

            statusEffect.OnRemove();
            _activation.Recalculate(0);

            Assert.AreEqual(1, effect.DeactivatedCount);
        }

        [Test]
        public void Reactivation_AfterDeactivation_ActivatesAgain()
        {
            _activation.Recalculate(2);
            var effect = new RecordingEffect();
            Apply(effect);

            _activation.Recalculate(0);
            _activation.Recalculate(4);

            Assert.That(effect.ActivatedLevels, Is.EqualTo(new[] { 1f, 2f }));
            Assert.That(effect.ChangedLevels, Is.Empty);
        }

        // ── OnRemove 후 ActiveTier 변경해도 콜백 미호출 ──

        [Test]
        public void AfterRemove_TierChange_DoesNotCallCallbacks()
        {
            _activation.Recalculate(2); // 1티어
            var effect = new RecordingEffect();
            SynergyStatusEffect statusEffect = Apply(effect);

            statusEffect.OnRemove(); // 구독 해제

            _activation.Recalculate(4); // 티어 변경

            Assert.That(effect.ChangedLevels, Is.Empty);
        }

        // ── 비활성 상태에서 Apply 시 효과를 켜지 않음 ──

        [Test]
        public void OnApply_WhenInactive_DoesNotActivateEffect()
        {
            // 시너지 비활성 상태 (Recalculate 안 함, 카운트 0)
            var effect = new RecordingEffect();
            Apply(effect);

            Assert.That(effect.ActivatedLevels, Is.Empty);
        }

        private SynergyStatusEffect Apply(RecordingEffect effect)
        {
            var statusEffect = new SynergyStatusEffect(null, _activation, effect);
            statusEffect.OnApply(new StatusEffectContext());
            return statusEffect;
        }

        /// <summary>리플렉션으로 tier와 requiredCount가 설정된 SynergyTier를 생성한다.</summary>
        private static SynergyTier CreateTier(int tierLevel, int requiredCount)
        {
            var tier = new SynergyTier();
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;

            object boxed = tier;
            typeof(SynergyTier).GetField("tier", flags).SetValue(boxed, tierLevel);
            typeof(SynergyTier).GetField("requiredCount", flags).SetValue(boxed, requiredCount);
            typeof(SynergyTier).GetField("constants", flags).SetValue(
                boxed, new SerializableDictionary<string, float> { ["level"] = tierLevel });
            return (SynergyTier)boxed;
        }

        /// <summary>리플렉션으로 SynergyAsset의 tiers 필드를 설정한다.</summary>
        private static void SetTiers(SynergyAsset definition, List<SynergyTier> tiers)
        {
            var tiersField = typeof(SynergyAsset)
                .GetField("tiers", BindingFlags.NonPublic | BindingFlags.Instance);
            tiersField.SetValue(definition, tiers);
        }

        /// <summary>호출을 기록하는 효과. 단계는 시험용 상수 level로 구분한다.</summary>
        private sealed class RecordingEffect : ISynergyEffect
        {
            public readonly List<float?> ActivatedLevels = new();
            public readonly List<float?> ChangedLevels = new();
            public int DeactivatedCount;

            public void Activate(SynergyTierDefinition tier)
            {
                ActivatedLevels.Add(tier.Find("level"));
            }

            public void ChangeTier(SynergyTierDefinition tier)
            {
                ChangedLevels.Add(tier.Find("level"));
            }

            public void Deactivate()
            {
                DeactivatedCount++;
            }
        }
    }
}
