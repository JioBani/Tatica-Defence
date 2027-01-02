using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Content.Effects.Infrastructure;
using Tatica.Content.Synergies;
using Tatica.Content.Synergies.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Synergies
{
    /// <summary>시너지마다 자기 상태 효과 정의와 표시 수치를 쓰는지, 소유 항목의 폴더에 있는지 검사한다.</summary>
    public class SynergyContentTests
    {
        private const string Items = "Assets/Game/Synergies/";
        private const string Summoners = "Assets/Game/Summoners/";

        [TestCase(SynergyId.Bruiser, Items + "001_난동꾼")]
        [TestCase(SynergyId.Arcanist, Summoners + "슈리마/Synergy")]
        [TestCase(SynergyId.Freljord, Summoners + "데마시아/Synergy")]
        [TestCase(SynergyId.Warmonger, Summoners + "녹서스/Synergy")]
        [TestCase(SynergyId.Gunslinger, Summoners + "빌지워터/Synergy")]
        [TestCase((SynergyId)6, Items + "006_강인함")]
        [TestCase((SynergyId)7, Items + "007_맹습")]
        [TestCase((SynergyId)8, Items + "008_주술")]
        [TestCase((SynergyId)9, Items + "009_신속")]
        [TestCase((SynergyId)10, Items + "010_불굴")]
        [TestCase((SynergyId)11, Items + "011_집중")]
        [TestCase((SynergyId)12, Items + "012_파쇄")]
        [TestCase((SynergyId)13, Items + "013_맹독")]
        public void Synergy_EachItem_OwnsMatchingStatusEffect(SynergyId id, string folder)
        {
            SynergyAsset synergy = LoadAll<SynergyAsset>().Single(asset => asset.Id == id);
            StatusEffectAsset effect = synergy.StatusEffectDefinition;

            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.Id, Is.EqualTo((int)id));
            Assert.That(effect.DisplayName, Is.EqualTo(synergy.DisplayName));
            Assert.That(GetFolder(synergy), Is.EqualTo(folder));
            Assert.That(GetFolder(effect), Is.EqualTo(folder));
        }

        [Test]
        public void OtherStatusEffect_OnlyArcanist_UsesOwnDefinition()
        {
            SynergyAsset synergy = LoadAll<SynergyAsset>().Single(asset => asset.OtherStatusEffectDefinition != null);

            Assert.That(synergy.Id, Is.EqualTo(SynergyId.Arcanist));
            Assert.That(synergy.OtherStatusEffectDefinition.DisplayName, Is.EqualTo("비전 마법사 주문력"));
            Assert.That(GetFolder(synergy.OtherStatusEffectDefinition), Is.EqualTo(GetFolder(synergy)));
        }

        [Test]
        public void StatusEffects_AllAssets_HaveUniqueIds()
        {
            Assert.That(LoadAll<StatusEffectAsset>().Select(effect => effect.Id), Is.Unique);
        }

        /// <summary>설명에 적은 수치 이름이 단계 설정에 없으면 화면에 이름이 그대로 나온다.</summary>
        [Test]
        public void Description_Placeholders_ExistInEveryTier()
        {
            string[] missing = LoadAll<SynergyAsset>()
                .SelectMany(synergy => Regex.Matches(synergy.Description ?? string.Empty, @"@(\w+)(?:\*[\d.]+)?@")
                    .Cast<Match>().Select(match => match.Groups[1].Value)
                    .SelectMany(name => synergy.Tiers.Where(tier => tier.Get(name) == null)
                        .Select(tier => $"{synergy.DisplayName} {tier.Tier}단계: {name}")))
                .ToArray();

            Assert.That(missing, Is.Empty);
        }

        /// <summary>추가 피해는 유닛에서 피격 대상을 찾아 주므로 하나가 아니면 엉뚱한 곳에 들어간다.</summary>
        [Test]
        public void UnitPrefabs_EachUnit_HasOneAttackTarget()
        {
            GameObject[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Scenes/Battle" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(prefab => prefab.GetComponentInChildren<AttackTarget>(true) != null)
                .ToArray();

            Assert.That(prefabs, Is.Not.Empty);
            Assert.That(prefabs.Where(prefab => prefab.GetComponentsInChildren<AttackTarget>(true).Length != 1), Is.Empty);
        }

        private static string GetFolder(Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            return path.Substring(0, path.LastIndexOf('/'));
        }

        private static T[] LoadAll<T>() where T : Object
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
        }
    }
}
