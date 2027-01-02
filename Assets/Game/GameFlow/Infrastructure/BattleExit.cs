using System;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tatica.GameFlow.Infrastructure
{
    /// <summary>
    /// 전장의 결과를 받아 다음 씬을 연다. 씬을 새로 불러오면 이전 전장의 객체가 모두 파괴되므로 넘겨줄 상태를 두지 않는다.
    /// </summary>
    public class BattleExit : MonoBehaviour, IBattleExit
    {
        private const string BattleScene = "Battle";
        private const string BattleFrontScene = "BattleFront";

        public void Restart(BattleResult result)
        {
            Load(BattleScene, result);
        }

        public void ReturnToBattleFront(BattleResult result)
        {
            Load(BattleFrontScene, result);
        }

        private static void Load(string scene, BattleResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result), "[BattleExit] 끝나지 않은 전장에서는 떠날 수 없다.");
            }

            Debug.Log($"[BattleExit] {scene} 씬으로 이동(승리={result.IsVictory}, 도달 회차={result.RoundNumber}, 이긴 회차={result.ClearedRoundCount})");
            SceneManager.LoadScene(scene);
        }
    }
}
