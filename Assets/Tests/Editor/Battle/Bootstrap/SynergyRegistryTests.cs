using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Synergies.Infrastructure;
using UnityEditor;

namespace Tatica.Tests.Editor.Battle.Bootstrap
{
    /// <summary>등록 목록과 프로젝트의 시너지 에셋이 맞는지, 잘못된 등록과 설정을 이유와 함께 거절하는지 검사한다.</summary>
    public class SynergyRegistryTests
    {
        private static readonly Dictionary<SynergyId, string> SummonerEffects = new Dictionary<SynergyId, string>
        {
            { SynergyId.Bruiser, "Tatica.Synergies.Bruiser.Application.BruiserSynergy" },
            { SynergyId.Arcanist, "Tatica.Summoners.Shurima.Synergy.Application.ArcanistSynergy" },
            { SynergyId.Freljord, "Tatica.Summoners.Demacia.Synergy.Application.FreljordSynergy" },
            { SynergyId.Warmonger, "Tatica.Summoners.Noxus.Synergy.Application.WarmongerSynergy" },
            { SynergyId.Gunslinger, "Tatica.Summoners.Bilgewater.Synergy.Application.GunslingerSynergy" },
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
                string expected = asset.SynergyType == SynergyType.SummonTrait
                    ? typeof(CountOnlySynergy).FullName
                    : SummonerEffects[asset.Id];

                ISynergyBehavior behavior = registry.Create(asset.CreateDefinition());

                Assert.That(behavior.GetType().FullName, Is.EqualTo(expected), asset.DisplayName);
            }
        }

        [Test]
        public void Registrations_SummonTraits_ShareOneBehavior()
        {
            Assert.That(
                BattleSynergies.Registrations.Count(registration => registration.BehaviorType == typeof(CountOnlySynergy)),
                Is.EqualTo(1));
        }

        [Test]
        public void Constructor_DuplicateBehaviorId_ThrowsWithKey()
        {
            Assert.That(() => new SynergyRegistry(new[] { Register("Plain"), Register("Plain") }),
                Throws.ArgumentException.With.Message.Contains("'Plain'")
                    .And.Message.Contains(nameof(CountOnlySynergy)));
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void Register_EmptyBehaviorId_ThrowsWithImplementation(string behaviorId)
        {
            Assert.That(() => Register(behaviorId),
                Throws.ArgumentException.With.Message.Contains(nameof(CountOnlySynergy)));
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
            return SynergyRegistration.Create(behaviorId, () => new CountOnlySynergy());
        }
    }
}
