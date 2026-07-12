using Common.Scripts.GlobalEventBus;

namespace Scenes.Battle.Feature.Events.RoundEvents
{
    /// <summary>정규 라운드를 모두 클리어해 임무가 완수(승리 확정)되었을 때 발행되는 비-종료 신호. 종료 전용 OnBattleWinEventDto와 달리 전투를 끝내지 않는다.</summary>
    public struct OnMissionCompletedEventDto : IGameEvent
    {
        /// <summary>발행 순간 확정된 클리어 보상 마나(값 스냅샷).</summary>
        public readonly int ConfirmedMana;

        /// <summary>발행 순간 확정된 클리어 보상 경험치(값 스냅샷).</summary>
        public readonly int ConfirmedExperience;

        public OnMissionCompletedEventDto(int confirmedMana, int confirmedExperience)
        {
            ConfirmedMana = confirmedMana;
            ConfirmedExperience = confirmedExperience;
        }
    }
}
