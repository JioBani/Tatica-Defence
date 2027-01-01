using System.IO;
using System.Text.RegularExpressions;
using Common.Scripts.Draggable;
using NUnit.Framework;
using Tatica.Battle.Deployment.Presentation;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.Deployment
{
    public class DeploymentCellTests
    {
        private const string ScriptGuid = "5f703d7802b5024489f4779094b49bf7";
        private const string PrefabGuid = "f3d23af669e0a8940a90a61a92697b67";
        private const string ScriptPath = "Assets/Game/Battle/Deployment/Presentation/DeploymentCell.cs";
        private const string PrefabPath = "Assets/Game/Battle/Deployment/Presentation/Prefabs/DeploymentCell.prefab";
        private const string BattleScenePath = "Assets/Scenes/Battle/Battle.unity";

        private GameObject _waitingZoneGo;
        private GameObject _battleCellGo;
        private GameObject _draggableGo;

        private ExclusiveDropZone2D _waitingZone;
        private DeploymentCell _battleCell;
        private Draggable2D _draggable;

        [SetUp]
        public void SetUp()
        {
            _waitingZoneGo = new GameObject("WaitingZone");
            _waitingZoneGo.AddComponent<BoxCollider2D>();
            _waitingZone = _waitingZoneGo.AddComponent<ExclusiveDropZone2D>();

            _battleCellGo = new GameObject("BattleCell");
            _battleCellGo.AddComponent<BoxCollider2D>();
            _battleCell = _battleCellGo.AddComponent<DeploymentCell>();

            _draggableGo = new GameObject("Draggable");
            _draggable = _draggableGo.AddComponent<Draggable2D>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_waitingZoneGo);
            Object.DestroyImmediate(_battleCellGo);
            Object.DestroyImmediate(_draggableGo);
        }

        // ── WouldIncreaseBattleCount ──

        [Test]
        public void WouldIncrease_FromWaitingArea_ToEmptyCell_ReturnsTrue()
        {
            bool result = DeploymentCell.WouldIncreaseBattleCount(_waitingZone, null);
            Assert.IsTrue(result);
        }

        [Test]
        public void WouldIncrease_FromWaitingArea_ToOccupiedCell_ReturnsFalse()
        {
            bool result = DeploymentCell.WouldIncreaseBattleCount(_waitingZone, _draggable);
            Assert.IsFalse(result);
        }

        [Test]
        public void WouldIncrease_FromBattleArea_ToEmptyCell_ReturnsFalse()
        {
            bool result = DeploymentCell.WouldIncreaseBattleCount(_battleCell, null);
            Assert.IsFalse(result);
        }

        [Test]
        public void WouldIncrease_FromBattleArea_ToOccupiedCell_ReturnsFalse()
        {
            bool result = DeploymentCell.WouldIncreaseBattleCount(_battleCell, _draggable);
            Assert.IsFalse(result);
        }

        // ── 이관한 프리팹과 씬 연결 ──

        [Test]
        public void Prefab_AfterMove_KeepsGuidScriptAndSerializedValues()
        {
            Assert.That(AssetDatabase.AssetPathToGUID(ScriptPath), Is.EqualTo(ScriptGuid));
            Assert.That(AssetDatabase.AssetPathToGUID(PrefabPath), Is.EqualTo(PrefabGuid));

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab), Is.Zero);
            DeploymentCell cell = prefab.GetComponent<DeploymentCell>();
            Assert.That(cell, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(cell)), Is.EqualTo(ScriptPath));

            using (var serialized = new SerializedObject(cell))
            {
                Assert.That(serialized.FindProperty("snapToCenter").boolValue, Is.True);
                Assert.That(serialized.FindProperty("requiredTag").stringValue, Is.Empty);
                Assert.That(serialized.FindProperty("occupant").objectReferenceValue, Is.Null);
            }
        }

        [Test]
        public void BattleScene_AfterMove_KeepsAllCellPrefabInstances()
        {
            // 씬을 열면 전장 객체가 초기화되므로 저장된 연결만 센다.
            int instanceCount = Regex.Matches(
                File.ReadAllText(BattleScenePath), $"m_SourcePrefab: .*guid: {PrefabGuid}").Count;

            Assert.That(instanceCount, Is.EqualTo(32), "4개 레인과 8개 열의 배치 칸");
        }
    }
}
