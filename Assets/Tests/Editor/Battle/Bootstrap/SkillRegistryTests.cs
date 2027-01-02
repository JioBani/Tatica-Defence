using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Skills;
using Tatica.Content.Skills.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Bootstrap
{
    /// <summary>등록 목록과 프로젝트의 스킬 에셋이 맞는지, 잘못된 등록과 설정을 이유와 함께 거절하는지 검사한다.</summary>
    public class SkillRegistryTests
    {
        [Test]
        public void Registrations_Battle_ListImplementationWithoutCreatingIt()
        {
            SkillRegistration fireArrow = BattleSkills.Registrations.Single(registration => registration.BehaviorId == "FireArrow");

            Assert.That(fireArrow.SkillType.FullName, Is.EqualTo("Tatica.Skills.FireArrow.Application.FireArrowSkill"));
            Assert.That(fireArrow.DefinitionType.FullName, Is.EqualTo("Tatica.Skills.FireArrow.Domain.FireArrowDefinition"));
        }

        [Test]
        public void Validate_EverySkillAssetInProject_HasImplementation()
        {
            var registry = new SkillRegistry(BattleSkills.Registrations);
            SkillAsset[] assets = AssetDatabase.FindAssets("t:" + nameof(SkillAsset))
                .Select(guid => AssetDatabase.LoadAssetAtPath<SkillAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
            Assert.That(assets, Is.Not.Empty);

            foreach (SkillAsset asset in assets)
            {
                Assert.That(() => registry.Validate(asset.CreateDefinition()), Throws.Nothing, asset.name);
            }
        }

        [Test]
        public void Create_TwoDefinitionsWithSameBehavior_UseSameImplementationWithOwnSettings()
        {
            var created = new List<SkillDefinition>();
            var registry = new SkillRegistry(new[] { Register("Plain", created.Add) });
            var first = new PlainDefinition(1, "첫째", "Plain");
            var second = new PlainDefinition(2, "둘째", "Plain");

            registry.Create(first, new EmptyHost());
            registry.Create(second, new EmptyHost());

            Assert.That(created, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void Constructor_DuplicateBehaviorId_ThrowsWithKey()
        {
            Assert.That(() => new SkillRegistry(new[] { Register("Plain"), Register("Plain") }),
                Throws.ArgumentException.With.Message.Contains("'Plain'").And.Message.Contains(nameof(PlainSkill)));
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void Register_EmptyBehaviorId_ThrowsWithImplementation(string behaviorId)
        {
            Assert.That(() => Register(behaviorId), Throws.ArgumentException.With.Message.Contains(nameof(PlainSkill)));
        }

        [TestCase("Unknown", "'Unknown'")]
        [TestCase("", "비어 있다")]
        public void Validate_UnregisteredBehavior_ThrowsWithSkillAndReason(string behaviorId, string reason)
        {
            var registry = new SkillRegistry(new[] { Register("Plain") });
            var definition = new PlainDefinition(7, "시험 스킬", behaviorId);

            Assert.That(() => registry.Validate(definition), Throws.InvalidOperationException
                .With.Message.Contains("시험 스킬").And.Message.Contains("ID 7").And.Message.Contains(reason));
            Assert.That(() => registry.Create(definition, new EmptyHost()), Throws.InvalidOperationException);
        }

        [Test]
        public void Validate_OtherDefinitionType_ThrowsWithBothTypes()
        {
            var registry = new SkillRegistry(new[] { Register("Plain") });

            Assert.That(() => registry.Validate(new OtherDefinition("Plain")), Throws.InvalidOperationException
                .With.Message.Contains(nameof(PlainDefinition)).And.Message.Contains(nameof(OtherDefinition)));
        }

        [Test]
        public void ValidateSkills_EmptySlot_ThrowsWithPosition()
        {
            var root = new GameObject("UnitGenerator(Test)");
            UnitLoadoutAsset withoutSkill = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            try
            {
                UnitGenerator generator = root.AddComponent<UnitGenerator>();

                Assert.That(() => generator.ValidateSkills(new[] { withoutSkill, null }),
                    Throws.InvalidOperationException.With.Message.Contains("1번"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(withoutSkill);
            }
        }

        private static SkillRegistration Register(string behaviorId, Action<SkillDefinition> onCreated = null)
        {
            return SkillRegistration.Create<PlainDefinition, PlainSkill>(
                behaviorId,
                definition =>
                {
                    onCreated?.Invoke(definition);
                    return new PlainSkill();
                },
                (_, _) => new EmptyPresentation());
        }

        private sealed class PlainDefinition : SkillDefinition
        {
            public PlainDefinition(int id, string displayName, string behaviorId)
                : base(id, displayName, 1f, new Dictionary<string, SkillCoefficient>())
            {
                BehaviorId = behaviorId;
            }

            public override string BehaviorId { get; }
        }

        private sealed class OtherDefinition : SkillDefinition
        {
            public OtherDefinition(string behaviorId)
                : base(0, "다른 형식", 1f, new Dictionary<string, SkillCoefficient>())
            {
                BehaviorId = behaviorId;
            }

            public override string BehaviorId { get; }
        }

        private sealed class PlainSkill : ISkill
        {
            public bool CanCast(ISkillCasterState caster)
            {
                return false;
            }

            public ShotRequest CreateShot()
            {
                throw new NotSupportedException();
            }
        }

        private sealed class EmptyPresentation : ISkillPresentation
        {
            public void ShowCast()
            {
            }
        }

        private sealed class EmptyHost : ISkillHost
        {
            public bool HasTarget => false;

            public void ShowMessage(string text)
            {
            }

            public void Launch(ShotRequest request, Action onEnded)
            {
            }

            public void HandleCastStarted()
            {
            }

            public void HandleCastEnded()
            {
            }
        }
    }
}
