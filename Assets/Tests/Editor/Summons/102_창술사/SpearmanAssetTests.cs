using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.Units.UnitDefinitions;
using Common.Data.Units.UnitLoadOuts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Summons.Spearman
{
    /// <summary>102번 창술사의 전용 에셋이 이관 뒤에도 같은 GUID, 값과 참조를 유지하는지 검사한다.</summary>
    public class SpearmanAssetTests
    {
        private const string Root = "Assets/Game/Summons/102_창술사/";
        private const string DefinitionPath = Root + "Definition/02_blue_light_tank_UDD.asset";
        private const string LoadoutPath = Root + "Definition/02_blue_light_tank_ULD.asset";
        private const string PortraitPath = Root + "Visuals/Portraits/02_light_tank.png";
        private const string SheetPath = Root + "Visuals/Sprites/02_light_tank.png";
        private const string AnimationFolder = Root + "Visuals/Animation";
        private const string OverridePath = AnimationFolder + "/02_light_tank.overrideController";
        private const string IdlePath = AnimationFolder + "/02_light_tank_idle.anim";
        private const string AttackPath = AnimationFolder + "/02_light_tank_attack.anim";
        private const string DownedPath = AnimationFolder + "/02_light_tank_downed.anim";

        private const string LegacySpriteFolder = "Assets/Common/Sprites/Temp/Units/summons/Blue/";
        private const string HeavyTankOverridePath = LegacySpriteFolder + "01_heavy_tank/01_heavy_tank.overrideController";

        [TestCase(DefinitionPath, "09abe8b99e28eef41bb233cd8118ddc4", typeof(UnitAsset))]
        [TestCase(LoadoutPath, "1ee05083858a38c4ba4dddc58f6876df", typeof(UnitLoadoutAsset))]
        [TestCase(PortraitPath, "f8df1049ad006e54398e96e1bb04f0ab", typeof(Sprite))]
        [TestCase(SheetPath, "c730737011d8f9b44947c5497e1dbef1", typeof(Texture2D))]
        [TestCase(OverridePath, "57e17201a23f5d44b8eac63d6ff60f62", typeof(AnimatorOverrideController))]
        [TestCase(IdlePath, "958db630815b6db4bbf1e2471ed8c518", typeof(AnimationClip))]
        [TestCase(AttackPath, "41d3efce58c63924f8132dbd396d5d80", typeof(AnimationClip))]
        [TestCase(DownedPath, "cc68f18719b7d474d8a27d1dd268a992", typeof(AnimationClip))]
        public void Asset_AfterMove_LoadsWithOriginalGuid(string path, string guid, Type type)
        {
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            Assert.That(AssetDatabase.LoadAssetAtPath(path, type), Is.Not.Null);
        }

        [Test]
        public void Definition_AfterMove_KeepsValuesAndSharedReferences()
        {
            UnitAsset unit = AssetDatabase.LoadAssetAtPath<UnitAsset>(DefinitionPath);

            Assert.That(unit.ID, Is.EqualTo(102));
            Assert.That(unit.DisplayName, Is.EqualTo("창술사"));
            Assert.That(unit.Cost, Is.EqualTo(1));
            Assert.That(AssetDatabase.GetAssetPath(unit.Illustration), Is.EqualTo(PortraitPath));
            AssertGuid(unit.Icon, "52151cbc97142654f8b269e69bbddfd2");
            AssertGuid(unit.SummonerEffect, "9729aa2bf590a684dabb79e72b2f53e1");
            AssertGuid(unit.RoleGroup, "fec9d818fbf047841bd62fe0751592ea");
            for (int star = 0; star < 4; star++)
            {
                // 창술사 전용 오버라이드가 있어도 정의는 중갑전사의 것을 공유한다. 이관하면서 바꾸지 않는다.
                Assert.That(AssetDatabase.GetAssetPath(unit.GetAnimatorByStar(star)),
                    Is.EqualTo(HeavyTankOverridePath), $"{star}성");
            }
        }

        [Test]
        public void Loadout_AfterMove_KeepsValuesAndSharedReferences()
        {
            UnitLoadoutAsset loadout = AssetDatabase.LoadAssetAtPath<UnitLoadoutAsset>(LoadoutPath);

            Assert.That(loadout.ID, Is.EqualTo(102));
            Assert.That(AssetDatabase.GetAssetPath(loadout.Unit), Is.EqualTo(DefinitionPath));
            AssertGuid(loadout.Skill, "fe77c4cf241c97646a93f81ff353165b");
            AssertGuid(loadout.Stats, "1ec2092ffbdfd914292f8011b5e8e536");
            Assert.That(Enumerable.Range(0, 4).Select(loadout.GetCostByStar), Is.EqualTo(new[] { 0, 1, 3, 9 }));
            Assert.That(Enumerable.Range(0, 4).Select(star => loadout.GetRefundMana(star)),
                Is.EqualTo(new[] { 0, 1, 2, 8 }));
        }

        [Test]
        public void Summoner_AfterMove_StillReferencesLoadout()
        {
            string[] dependencies = AssetDatabase.GetDependencies(
                "Assets/Common/Data/Summoners/데마시아/데마시아 SDD.asset", false);

            Assert.That(dependencies, Does.Contain(LoadoutPath));
        }

        [TestCase(IdlePath, 1, true)]
        [TestCase(AttackPath, 8, true)]
        [TestCase(DownedPath, 6, false)]
        public void Clip_AfterMove_UsesSlicesFromMovedSheet(string path, int frameCount, bool isLooping)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single();
            ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, binding);

            Assert.That(frames, Has.Length.EqualTo(frameCount));
            foreach (ObjectReferenceKeyframe frame in frames)
            {
                Assert.That(frame.value, Is.InstanceOf<Sprite>());
                Assert.That(AssetDatabase.GetAssetPath(frame.value), Is.EqualTo(SheetPath));
                Assert.That(frame.value.name, Does.StartWith("02_light_tank_"));
            }
            Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime, Is.EqualTo(isLooping));
        }

        [Test]
        public void OverrideController_AfterMove_KeepsClipMapping()
        {
            AnimatorOverrideController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OverridePath);
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            controller.GetOverrides(overrides);

            AssertGuid(controller.runtimeAnimatorController, "c95acee8ea7d69242b282d7366213b5e");
            Dictionary<string, string> paths = overrides.ToDictionary(
                pair => pair.Key.name, pair => AssetDatabase.GetAssetPath(pair.Value));
            Assert.That(paths, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["placeholder_idle"] = IdlePath,
                ["placeholder_move"] = IdlePath,
                ["placeholder_attack"] = AttackPath,
                ["placeholder_downed"] = DownedPath,
                ["placeholder_freeze"] = IdlePath,
                ["placeholder_waiting"] = IdlePath,
            }));
        }

        [Test]
        public void AnimationSetup_MigratedSummon_ReadsSheetsAndExcludesPortraits()
        {
            string[] sheets = AnimationFrameworkSetup.SpriteFolders
                .SelectMany(AnimationFrameworkSetup.FindSpriteSheets)
                .ToArray();

            Assert.That(sheets.Count(path => path == SheetPath), Is.EqualTo(1));
            Assert.That(sheets.Where(path => path.StartsWith(Root, StringComparison.Ordinal)),
                Is.EqualTo(new[] { SheetPath }));
            Assert.That(sheets.Where(path => path.Contains("/Profiles/") || path.Contains("/Portraits/")), Is.Empty);
        }

        [Test]
        public void AnimationSetup_OutputFolder_SeparatesMigratedAndLegacySheets()
        {
            Assert.That(AnimationFrameworkSetup.GetAnimationFolder(SheetPath), Is.EqualTo(AnimationFolder));
            Assert.That(AssetDatabase.IsValidFolder(AnimationFolder), Is.True);
            Assert.That(AnimationFrameworkSetup.GetAnimationFolder(LegacySpriteFolder + "01_heavy_tank/01_heavy_tank.png"),
                Is.EqualTo(LegacySpriteFolder + "01_heavy_tank"));
        }

        private static void AssertGuid(UnityEngine.Object asset, string expected)
        {
            Assert.That(asset, Is.Not.Null);
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)), Is.EqualTo(expected));
        }
    }
}
