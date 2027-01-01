using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Units.Application;
using Tatica.Content.Skills;
using Tatica.Content.Skills.Infrastructure;
using Tatica.Content.Units;
using Tatica.Tests.Editor.Battle.Units;
using UnityEditor;

namespace Tatica.Tests.Editor.Skills.FireArrow
{
    /// <summary>불화살 에셋의 저장값과, 등록 목록으로 만든 실제 시전이 쏘는 내용을 검사한다.</summary>
    public class FireArrowTests
    {
        private SkillAsset _asset;

        [SetUp]
        public void SetUp()
        {
            // 에셋을 옮겨도 유닛 설정이 쓰는 GUID는 그대로여야 한다.
            string path = AssetDatabase.GUIDToAssetPath("fe77c4cf241c97646a93f81ff353165b");
            _asset = AssetDatabase.LoadAssetAtPath<SkillAsset>(path);
            Assert.That(_asset, Is.Not.Null, path);
        }

        [Test]
        public void CreateDefinition_StoredAsset_KeepsEveryValue()
        {
            SkillDefinition definition = _asset.CreateDefinition();

            Assert.That(definition.Id, Is.EqualTo(0));
            Assert.That(definition.BehaviorId, Is.EqualTo("FireArrow"));
            Assert.That(definition.DisplayName, Is.EqualTo("불화살"));
            Assert.That(definition.CoolTimeSeconds, Is.EqualTo(1f));
            Assert.That(definition.Coefficients.Keys, Is.EquivalentTo(new[] { "damage", "attackSpeed" }));
            AssertCoefficient(definition.Coefficients["damage"], 50f, UnitStatKind.Attack, 1.5f);
            AssertCoefficient(definition.Coefficients["attackSpeed"], 0f, UnitStatKind.AttackSpeed, 1.5f);
            Assert.That(_asset.Description, Is.EqualTo("불화살"));
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_asset.Icon)),
                Is.EqualTo("4166e8a5a9a994e448c99b24f2e0757a"));
        }

        [Test]
        public void Cast_HasTarget_LaunchesWithCurrentAttackThenShowsName()
        {
            var host = new RecordingHost();
            ISkillCasting casting = new SkillRegistry(BattleSkills.Registrations).Create(_asset.CreateDefinition(), host);
            Assert.That(casting.CanCast, Is.False, "대상이 없을 때");

            host.HasTarget = true;
            Assert.That(casting.CanCast, Is.True);
            casting.Cast();

            Assert.That(host.Calls, Is.EqualTo(new[] { "발사", "불화살" }));
            Assert.That(host.Request.Cause, Is.EqualTo(AttackCause.Skill));
            Assert.That(host.Request.ReadBaseDamage(CreateStats(attack: 100f)), Is.EqualTo(200f));
            Assert.That(host.Request.ReadBaseDamage(CreateStats(attack: 10f)), Is.EqualTo(65f));
        }

        [Test]
        public void Cast_AssetWithOtherName_ShowsThatName()
        {
            SkillAsset variant = CopyAsset("displayName", name => name.stringValue = "강화 불화살");
            try
            {
                var host = new RecordingHost { HasTarget = true };

                new SkillRegistry(BattleSkills.Registrations).Create(variant.CreateDefinition(), host).Cast();

                Assert.That(host.Calls, Is.EqualTo(new[] { "발사", "강화 불화살" }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(variant);
            }
        }

        [Test]
        public void CreateDefinition_WithoutDamageCoefficient_ThrowsWithAssetAndKey()
        {
            SkillAsset broken = CopyAsset("coefficients.keys.Array.data[0]",key => key.stringValue = "power");
            try
            {
                Assert.That(() => broken.CreateDefinition(), Throws.InvalidOperationException
                    .With.Message.Contains(broken.name).And.Message.Contains("'damage'"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(broken);
            }
        }

        [Test]
        public void CreateDefinition_RemovedStatKind_ThrowsWithAsset()
        {
            SkillAsset broken = CopyAsset(
                "coefficients.values.Array.data[0].scalings.Array.data[0].statKind", kind => kind.intValue = 2);
            try
            {
                Assert.That(() => broken.CreateDefinition(),
                    Throws.InvalidOperationException.With.Message.Contains(broken.name));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(broken);
            }
        }

        /// <summary>원본은 두고 메모리에만 만든 복사본의 값 한 곳을 바꾼다.</summary>
        private SkillAsset CopyAsset(string propertyPath,Action<SerializedProperty> change)
        {
            SkillAsset copy = UnityEngine.Object.Instantiate(_asset);
            using (var serialized = new SerializedObject(copy))
            {
                SerializedProperty property = serialized.FindProperty(propertyPath);
                Assert.That(property, Is.Not.Null, propertyPath);
                change(property);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            return copy;
        }

        private static UnitStatSheet CreateStats(float attack)
        {
            var stats = new UnitStatSheet();
            stats.Initialize(TestStatTables.Create((UnitStatKind.Attack, attack)));
            return stats;
        }

        private static void AssertCoefficient(SkillCoefficient coefficient, float baseValue, UnitStatKind statKind, float ratio)
        {
            Assert.That(coefficient.BaseValue, Is.EqualTo(baseValue));
            StatScaling scaling = coefficient.Scalings.Single();
            Assert.That(scaling.StatKind, Is.EqualTo(statKind));
            Assert.That(scaling.Ratio, Is.EqualTo(ratio));
        }

        private sealed class RecordingHost : ISkillHost
        {
            public readonly List<string> Calls = new List<string>();

            public ShotRequest Request { get; private set; }

            public bool HasTarget { get; set; }

            public void ShowMessage(string text)
            {
                Calls.Add(text);
            }

            public void Launch(ShotRequest request, Action onEnded)
            {
                Calls.Add("발사");
                Request = request;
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
