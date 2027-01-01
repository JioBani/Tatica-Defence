using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Scenes.Battle.Feature.Ui.StatInfoPanel;
using Tatica.Content.Units;
using Tatica.Content.Units.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Content.Units
{
    /// <summary>능력치 원본이 번호, 누락과 0의 차이, 초과 성급을 유지한 채 정의로 바뀌는지 검사한다.</summary>
    public class UnitStatTableAssetTests
    {
        private static readonly Dictionary<string, UnitStatKind> KindsByField = new Dictionary<string, UnitStatKind>
        {
            ["maxHealth"] = UnitStatKind.MaxHealth,
            ["attack"] = UnitStatKind.Attack,
            ["defense"] = UnitStatKind.Defense,
            ["attackSpeed"] = UnitStatKind.AttackSpeed,
            ["attackRange"] = UnitStatKind.AttackRange,
            ["moveSpeed"] = UnitStatKind.MoveSpeed,
            ["criticalChance"] = UnitStatKind.CriticalChance,
            ["criticalDamageMultiplier"] = UnitStatKind.CriticalDamageMultiplier,
            ["cooldownReduction"] = UnitStatKind.CooldownReduction,
            ["damageDealtIncrease"] = UnitStatKind.DamageDealtIncrease,
        };

        private UnitStatTableAsset _asset;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<UnitStatTableAsset>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_asset);
        }

        [Test]
        public void UnitStatKind_Numbers_KeepSerializedValues()
        {
            IEnumerable<string> numbers = Enum.GetValues(typeof(UnitStatKind)).Cast<UnitStatKind>()
                .Select(kind => $"{kind} {(int)kind}");

            Assert.That(numbers, Is.EqualTo(new[]
            {
                "MaxHealth 0", "Attack 1", "Defense 3", "AttackSpeed 5", "AttackRange 6", "MoveSpeed 7",
                "CriticalChance 8", "CriticalDamageMultiplier 9", "CooldownReduction 10", "DamageDealtIncrease 12",
            }));
        }

        [Test]
        public void GetDisplayName_EveryKind_HasKoreanName()
        {
            foreach (UnitStatKind kind in KindsByField.Values)
            {
                Assert.That(kind.GetDisplayName(), Is.Not.EqualTo(kind.ToString()));
            }
        }

        [Test]
        public void CreateTable_EachField_MapsToItsKind()
        {
            int value = 1;
            foreach (string field in KindsByField.Keys)
            {
                SetValues(field, 0f, value++);
            }

            UnitStatTable table = _asset.CreateTable();

            value = 1;
            foreach (UnitStatKind kind in KindsByField.Values)
            {
                Assert.That(Read(table, kind, 1), Is.EqualTo((float)value++), kind.ToString());
            }
        }

        [Test]
        public void CreateTable_MissingAndZero_AreDistinguished()
        {
            SetValues("criticalDamageMultiplier", 0f, 0f);

            UnitStatTable table = _asset.CreateTable();

            Assert.That(table.TryGetValue(UnitStatKind.CriticalDamageMultiplier, 1, out float zero), Is.True);
            Assert.That(zero, Is.Zero);
            Assert.That(table.TryGetValue(UnitStatKind.Attack, 1, out _), Is.False);
        }

        [TestCase(-1, 100f)]
        [TestCase(0, 100f)]
        [TestCase(1, 100f)]
        [TestCase(3, 300f)]
        [TestCase(4, 340f)]
        [TestCase(6, 420f)]
        public void CreateTable_StarOutsideTable_UsesFirstOrAddsExtra(int star, float expected)
        {
            SetValues("maxHealth", 40f, 100f, 200f, 300f);

            Assert.That(Read(_asset.CreateTable(), UnitStatKind.MaxHealth, star), Is.EqualTo(expected));
        }

        [Test]
        public void CreateTable_AssetChangedLater_KeepsCopiedValues()
        {
            SetValues("maxHealth", 0f, 100f);
            UnitStatTable table = _asset.CreateTable();

            SetValues("maxHealth", 0f, 500f);

            Assert.That(Read(table, UnitStatKind.MaxHealth, 1), Is.EqualTo(100f));
            Assert.That(Read(_asset.CreateTable(), UnitStatKind.MaxHealth, 1), Is.EqualTo(500f));
        }

        [Test]
        public void UnitStatTable_SourceChangedLater_KeepsCopiedValues()
        {
            var numbers = new List<float> { 100f };
            var source = new Dictionary<UnitStatKind, StarValues> { [UnitStatKind.MaxHealth] = new StarValues(numbers, 0f) };
            var table = new UnitStatTable(source);

            numbers[0] = 1f;
            source.Clear();

            Assert.That(Read(table, UnitStatKind.MaxHealth, 1), Is.EqualTo(100f));
        }

        [Test]
        public void StarValues_Empty_Throws()
        {
            Assert.Throws<ArgumentException>(() => new StarValues(new float[0], 0f));
        }

        [Test]
        public void ProjectAssets_EachTable_ConvertsEverySerializedValue()
        {
            UnitStatTableAsset[] assets = AssetDatabase.FindAssets("t:" + nameof(UnitStatTableAsset))
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<UnitStatTableAsset>)
                .ToArray();
            Assert.That(assets, Is.Not.Empty.And.All.Not.Null);

            foreach (UnitStatTableAsset asset in assets)
            {
                var serialized = new SerializedObject(asset);
                UnitStatTable table = asset.CreateTable();
                foreach (KeyValuePair<string, UnitStatKind> entry in KindsByField)
                {
                    SerializedProperty values = serialized.FindProperty(entry.Key).FindPropertyRelative("baseValuesByStar");
                    Assert.That(table.TryGetValue(entry.Value, 1, out _), Is.EqualTo(values.arraySize > 0), $"{asset.name} {entry.Key}");
                    for (int i = 0; i < values.arraySize; i++)
                    {
                        Assert.That(Read(table, entry.Value, i + 1),
                            Is.EqualTo(values.GetArrayElementAtIndex(i).floatValue), $"{asset.name} {entry.Key} {i + 1}성");
                    }
                }
            }
        }

        private static float Read(UnitStatTable table, UnitStatKind kind, int star)
        {
            Assert.That(table.TryGetValue(kind, star, out float value), Is.True, kind.ToString());
            return value;
        }

        private void SetValues(string field, float additionalPerExtraStar, params float[] values)
        {
            var serialized = new SerializedObject(_asset);
            SerializedProperty record = serialized.FindProperty(field);
            SerializedProperty list = record.FindPropertyRelative("baseValuesByStar");
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                list.GetArrayElementAtIndex(i).floatValue = values[i];
            }
            record.FindPropertyRelative("additionalPerExtraStar").floatValue = additionalPerExtraStar;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
