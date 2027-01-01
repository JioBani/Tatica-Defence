using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.Synergies;
using NUnit.Framework;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Synergy.SynergyControllers;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Content.Synergies;
using UnityEditor;

namespace Tatica.Tests.Editor.Battle.Synergies
{
    /// <summary>등록 목록과 프로젝트의 시너지 에셋이 맞는지, 잘못된 등록과 설정을 이유와 함께 거절하는지 검사한다.</summary>
    public class SynergyRegistryTests
    {
        private static readonly Dictionary<SynergyId, Type> SummonerEffects = new Dictionary<SynergyId, Type>
        {
            { SynergyId.Bruiser, typeof(BruiserSynergyController) },
            { SynergyId.Arcanist, typeof(ArcanistSynergyController) },
            { SynergyId.Freljord, typeof(FreljordSynergyController) },
            { SynergyId.Warmonger, typeof(WarmongerSynergyController) },
            { SynergyId.Gunslinger, typeof(GunslingerSynergyController) },
        };

        [Test]
        public void Create_EverySynergyAssetInProject_UsesExpectedImplementation()
        {
            var registry = new SynergyRegistry(BattleSynergies.Registrations);
            SynergyAsset[] assets = AssetDatabase.FindAssets("t:" + nameof(SynergyAsset))
                .Select(guid => AssetDatabase.LoadAssetAtPath<SynergyAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
            Assert.That(assets, Has.Length.EqualTo(13));

            foreach (SynergyAsset asset in assets)
            {
                Type expected = asset.SynergyType == SynergyType.SummonTrait
                    ? typeof(SummonTraitSynergyController)
                    : SummonerEffects[asset.Id];

                SynergyController controller =
                    registry.Create(new SynergyActivation(asset), new SynergyDependencies(roster: null, arcanistSpellPower: null));

                Assert.That(controller, Is.TypeOf(expected), asset.DisplayName);
            }
        }

        [Test]
        public void Registrations_SummonTraits_ShareOneBehavior()
        {
            Assert.That(
                BattleSynergies.Registrations.Count(registration => registration.ControllerType == typeof(SummonTraitSynergyController)),
                Is.EqualTo(1));
        }

        [Test]
        public void Constructor_DuplicateBehaviorId_ThrowsWithKey()
        {
            Assert.That(() => new SynergyRegistry(new[] { Register("Plain"), Register("Plain") }),
                Throws.ArgumentException.With.Message.Contains("'Plain'")
                    .And.Message.Contains(nameof(SummonTraitSynergyController)));
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void Register_EmptyBehaviorId_ThrowsWithImplementation(string behaviorId)
        {
            Assert.That(() => Register(behaviorId),
                Throws.ArgumentException.With.Message.Contains(nameof(SummonTraitSynergyController)));
        }

        [TestCase("Unknown", "'Unknown'")]
        [TestCase("", "비어 있다")]
        public void Validate_UnregisteredBehavior_ThrowsWithSynergyAndReason(string behaviorId, string reason)
        {
            var registry = new SynergyRegistry(new[] { Register("Plain") });
            var definition = new SynergyDefinition(7, "시험 시너지", behaviorId, new[] { 2 });

            Assert.That(() => registry.Validate(definition), Throws.InvalidOperationException
                .With.Message.Contains("시험 시너지").And.Message.Contains("ID 7").And.Message.Contains(reason));
        }

        private static SynergyRegistration Register(string behaviorId)
        {
            return SynergyRegistration.Create(behaviorId, (activation, _) => new SummonTraitSynergyController(activation));
        }
    }
}
