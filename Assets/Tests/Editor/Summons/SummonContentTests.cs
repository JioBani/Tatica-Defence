using System.Collections.Generic;
using System.Linq;
using Common.Data.Units.UnitDefinitions;
using Common.Data.Units.UnitLoadOuts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Summons
{
    /// <summary>소환수 32종의 전용 자료가 자기 폴더에 있고, 공유 참조와 애니메이션 연결이 유지되는지 검사한다.</summary>
    public class SummonContentTests
    {
        private const string Root = "Assets/Game/Summons";
        private const string SharedStatsPath = "Assets/Game/Content/Units/StatTables/Blue/소환수 스탯.asset";
        private const string SharedSkillPath = "Assets/Game/Skills/불화살/불화살.asset";
        private const string BaseControllerGuid = "c95acee8ea7d69242b282d7366213b5e";

        private static readonly (string DisplayName, string ArtName)[] Roles =
        {
            ("중갑전사", "01_heavy_tank"), ("창술사", "02_light_tank"), ("궁수", "03_archer"), ("석궁병", "04_crossbow"),
            ("대마법사", "05_archmage"), ("원소술사", "06_young_mage"), ("치료사", "07_healer"), ("결투가", "08_warrior")
        };

        private static IEnumerable<int> Ids => Enumerable.Range(1, 4)
            .SelectMany(group => Enumerable.Range(1, Roles.Length).Select(number => group * 100 + number));

        [Test]
        public void Folders_AllSummons_MatchIdAndDisplayName()
        {
            Assert.That(AssetDatabase.GetSubFolders(Root), Is.EquivalentTo(Ids.Select(GetFolder)));
        }

        [TestCaseSource(nameof(Ids))]
        public void Definition_EachSummon_KeepsIdentityAndReferences(int id)
        {
            string path = GetDefinitionPath(id, "유닛");
            UnitAsset unit = AssetDatabase.LoadAssetAtPath<UnitAsset>(path);

            Assert.That(unit, Is.Not.Null, path);
            Assert.That(unit.name, Is.EqualTo($"{id}_{GetRole(id).DisplayName} 유닛"));
            Assert.That(unit.ID, Is.EqualTo(id));
            Assert.That(unit.DisplayName, Is.EqualTo(GetRole(id).DisplayName));
            Assert.That(unit.Icon, Is.Not.Null);
            Assert.That(unit.RoleGroup, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(unit.Illustration),
                Is.EqualTo($"{GetFolder(id)}/Visuals/Portraits/{GetRole(id).ArtName}.png"));
            // 1번대 8종은 전용 오버라이드가 있어도 중갑전사의 것을 공유한다. 이관하면서 바꾸지 않는다.
            int animatorOwner = id < 200 ? 101 : id;
            for (int star = 0; star < 4; star++)
            {
                Assert.That(AssetDatabase.GetAssetPath(unit.GetAnimatorByStar(star)),
                    Is.EqualTo(GetAnimationPath(animatorOwner, ".overrideController")), $"{star}성");
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Loadout_EachSummon_KeepsIdentityAndReferences(int id)
        {
            string path = GetDefinitionPath(id, "출전구성");
            UnitLoadoutAsset loadout = AssetDatabase.LoadAssetAtPath<UnitLoadoutAsset>(path);

            Assert.That(loadout, Is.Not.Null, path);
            Assert.That(loadout.name, Is.EqualTo($"{id}_{GetRole(id).DisplayName} 출전구성"));
            Assert.That(loadout.ID, Is.EqualTo(id));
            Assert.That(AssetDatabase.GetAssetPath(loadout.Unit), Is.EqualTo(GetDefinitionPath(id, "유닛")));
            Assert.That(AssetDatabase.GetAssetPath(loadout.Stats), Is.EqualTo(SharedStatsPath));
            Assert.That(AssetDatabase.GetAssetPath(loadout.Skill), Is.EqualTo(SharedSkillPath));
        }

        [TestCaseSource(nameof(Ids))]
        public void Animation_EachSummon_UsesOwnClipsAndSheet(int id)
        {
            string idle = GetAnimationPath(id, "_idle.anim");
            string attack = GetAnimationPath(id, "_attack.anim");
            string downed = GetAnimationPath(id, "_downed.anim");
            AnimatorOverrideController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(GetAnimationPath(id, ".overrideController"));
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            controller.GetOverrides(overrides);

            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(controller.runtimeAnimatorController)),
                Is.EqualTo(BaseControllerGuid));
            Assert.That(overrides.ToDictionary(pair => pair.Key.name, pair => AssetDatabase.GetAssetPath(pair.Value)),
                Is.EquivalentTo(new Dictionary<string, string>
                {
                    ["placeholder_idle"] = idle,
                    ["placeholder_move"] = idle,
                    ["placeholder_attack"] = attack,
                    ["placeholder_downed"] = downed,
                    ["placeholder_freeze"] = idle,
                    ["placeholder_waiting"] = idle
                }));
            foreach (string path in new[] { idle, attack, downed })
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single();
                ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, binding);

                Assert.That(frames, Is.Not.Empty, path);
                Assert.That(frames.Select(frame => frame.value), Is.All.InstanceOf<Sprite>(), path);
                Assert.That(frames.Select(frame => AssetDatabase.GetAssetPath(frame.value)),
                    Is.All.EqualTo(GetSheetPath(id)), path);
            }
        }

        [Test]
        public void AnimationSetup_AllSummons_ReadsOneSheetEach()
        {
            string[] sheets = AnimationFrameworkSetup.SpriteFolders
                .SelectMany(AnimationFrameworkSetup.FindSpriteSheets)
                .ToArray();

            // 초상화가 섞이거나 시트를 빠뜨리면 목록이 달라진다.
            Assert.That(sheets, Is.EquivalentTo(Ids.Select(GetSheetPath)));
        }

        [Test]
        public void AnimationSetup_OutputFolder_IsExistingAnimationFolder()
        {
            string[] outputs = AnimationFrameworkSetup.SpriteFolders
                .Select(AnimationFrameworkSetup.GetAnimationFolder)
                .ToArray();

            Assert.That(outputs, Is.EquivalentTo(Ids.Select(id => $"{GetFolder(id)}/Visuals/Animation")));
            Assert.That(outputs.Where(folder => !AssetDatabase.IsValidFolder(folder)), Is.Empty);
        }

        private static (string DisplayName, string ArtName) GetRole(int id)
        {
            return Roles[id % 100 - 1];
        }

        private static string GetFolder(int id)
        {
            return $"{Root}/{id}_{GetRole(id).DisplayName}";
        }

        private static string GetDefinitionPath(int id, string kind)
        {
            return $"{GetFolder(id)}/Definition/{id}_{GetRole(id).DisplayName} {kind}.asset";
        }

        private static string GetAnimationPath(int id, string suffix)
        {
            return $"{GetFolder(id)}/Visuals/Animation/{GetRole(id).ArtName}{suffix}";
        }

        private static string GetSheetPath(int id)
        {
            return $"{GetFolder(id)}/Visuals/Sprites/{GetRole(id).ArtName}.png";
        }
    }
}
