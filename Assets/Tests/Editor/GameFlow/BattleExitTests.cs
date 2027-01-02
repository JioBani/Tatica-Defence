using System;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.GameFlow.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Tatica.Tests.Editor.GameFlow
{
    /// <summary>전장을 떠나는 조건과 대상 씬의 빌드 등록을 확인한다. 실제 씬 이동은 전장 실측에서 본다.</summary>
    public class BattleExitTests
    {
        [Test]
        public void Leave_BattleWithoutResult_Throws()
        {
            var created = new GameObject("BattleExit(Test)");
            try
            {
                IBattleExit exit = created.AddComponent<BattleExit>();

                Assert.That(() => exit.Restart(null), Throws.InstanceOf<ArgumentNullException>());
                Assert.That(() => exit.ReturnToBattleFront(null), Throws.InstanceOf<ArgumentNullException>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
        }

        [Test]
        public void BuildSettings_Scenes_StartWithBattleAndExist()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;

            string[] enabled = scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            Assert.That(enabled, Has.Length.GreaterThan(0));
            Assert.That(enabled[0], Is.EqualTo("Assets/Scenes/Battle/Battle.unity"), "처음 여는 씬");
            Assert.That(enabled, Has.Member("Assets/Scenes/BattleFront/BattleFront.unity"), "복귀할 씬");
            Assert.That(scenes.Where(scene => AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path) == null)
                .Select(scene => scene.path), Is.Empty, "없는 씬을 가리키는 항목");
        }
    }
}
