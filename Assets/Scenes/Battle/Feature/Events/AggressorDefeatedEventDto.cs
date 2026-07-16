using Common.Scripts.GlobalEventBus;

namespace Scenes.Battle.Feature.Events
{
    /// <summary>침략자 하나가 처치(Downed)될 때 1회 발행된다. 남은 침략자 수 카운트다운이 처치를 누적 집계하는 원천이다.</summary>
    public struct AggressorDefeatedEventDto : IGameEvent
    {

    }
}
