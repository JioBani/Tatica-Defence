using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>터미널이 요청을 거절한 이유를 알린다. 플레이어에게 보일 문구가 정해지지 않은 이유는 로그로 남긴다.</summary>
    public static class SummonFailureMessage
    {
        public static void Show(SummonFailure failure, BubbleMessageSpawner messages)
        {
            switch (failure)
            {
                case SummonFailure.NotEnoughMana:
                    messages.SpawnAtScreen("마나가 부족합니다.", Vector2.zero, new BubbleMessageParams(fontSize: 20));
                    break;
                case SummonFailure.BenchFull:
                    Debug.Log("대기석이 가득찼습니다.");
                    break;
                default:
                    Debug.Log($"소환 터미널 요청이 거절되었습니다: {failure}");
                    break;
            }
        }
    }
}
