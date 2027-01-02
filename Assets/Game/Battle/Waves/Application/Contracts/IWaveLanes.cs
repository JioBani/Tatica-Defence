using System.Collections.Generic;

namespace Tatica.Battle.Waves.Application.Contracts
{
    /// <summary>함께 나오는 침략자들이 설 레인을 고른다.</summary>
    public interface IWaveLanes
    {
        /// <summary>서로 다른 레인 번호를 무작위 순서로 고른다. 레인보다 많이 요청하면 난수를 쓰기 전에 예외를 던진다.</summary>
        IReadOnlyList<int> Pick(int laneCount, int count);
    }
}
