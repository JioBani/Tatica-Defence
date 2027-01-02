using Tatica.Shared;

namespace Tatica.Battle.Waves.Infrastructure.Contracts
{
    /// <summary>이번 전투의 웨이브 진행을 읽고 변화를 듣는 창구.</summary>
    public interface IWaveStatus
    {
        /// <summary>
        /// 이번 웨이브에서 아직 처치하지 않은 침략자 수. 아직 나오지 않은 침략자도 세므로 총량에서 0까지 줄기만 한다. 전투가 아니면 0이다.
        /// </summary>
        IReadOnlyRxValue<int> RemainingWaveInvaderCount { get; }
    }
}
