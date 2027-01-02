using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tatica.Battle.Deployment.Presentation;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Deployment
{
    /// <summary>이관한 칸의 프리팹과 씬 연결이 유지되는지 검사한다.</summary>
    public class DeploymentCellTests
    {
        private const string ScriptGuid = "5f703d7802b5024489f4779094b49bf7";
        private const string PrefabGuid = "f3d23af669e0a8940a90a61a92697b67";
        private const string BenchScriptGuid = "8b02fb6bb503c1f4d8ea09aa6f338349";
        private const string BenchPrefabGuid = "6967831589a0c9f469b2d9511edb572b";
        private const string Folder = "Assets/Game/Battle/Deployment/Presentation/";
        private const string BattleScenePath = "Assets/Scenes/Battle/Battle.unity";

        [Test]
        public void Prefab_AfterMove_KeepsGuidScriptAndSerializedValues()
        {
            CheckPrefab(typeof(DeploymentCell), ScriptGuid, PrefabGuid);
        }

        [Test]
        public void BenchPrefab_AfterMove_KeepsGuidScriptAndSerializedValues()
        {
            CheckPrefab(typeof(BenchSlot), BenchScriptGuid, BenchPrefabGuid);
        }

        [TestCase(PrefabGuid, 32, TestName = "BattleScene_AfterMove_KeepsAllCellPrefabInstances")]
        [TestCase(BenchPrefabGuid, 8, TestName = "BattleScene_AfterMove_KeepsAllBenchPrefabInstances")]
        public void BattleScene_AfterMove_KeepsPrefabInstances(string prefabGuid, int expected)
        {
            // 씬을 열면 전장 객체가 초기화되므로 저장된 연결만 센다.
            int instanceCount = Regex.Matches(
                File.ReadAllText(BattleScenePath), $"m_SourcePrefab: .*guid: {prefabGuid}").Count;

            Assert.That(instanceCount, Is.EqualTo(expected));
        }

        private static void CheckPrefab(Type type, string scriptGuid, string prefabGuid)
        {
            string scriptPath = $"{Folder}{type.Name}.cs";
            string prefabPath = $"{Folder}Prefabs/{type.Name}.prefab";
            Assert.That(AssetDatabase.AssetPathToGUID(scriptPath), Is.EqualTo(scriptGuid));
            Assert.That(AssetDatabase.AssetPathToGUID(prefabPath), Is.EqualTo(prefabGuid));

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab), Is.Zero);
            UnitCell[] cells = prefab.GetComponents<UnitCell>();
            Assert.That(cells, Has.Length.EqualTo(1), "한 객체에 칸이 둘이면 어느 쪽에 놓이는지 알 수 없다.");
            Assert.That(cells[0], Is.TypeOf(type));
            Assert.That(AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(cells[0])), Is.EqualTo(scriptPath));

            using (var serialized = new SerializedObject(cells[0]))
            {
                Assert.That(serialized.FindProperty("snapToCenter").boolValue, Is.True);
                Assert.That(serialized.FindProperty("requiredTag").stringValue, Is.Empty);
            }
        }
    }
}
