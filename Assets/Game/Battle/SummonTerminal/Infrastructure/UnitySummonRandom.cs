using Tatica.Battle.SummonTerminal.Domain.Contracts;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Infrastructure
{
    /// <summary>스캔 난수를 Unity 난수로 제공한다.</summary>
    public sealed class UnitySummonRandom : ISummonRandom
    {
        public int PickIndex(int count)
        {
            return Random.Range(0, count);
        }

        public float PickRate()
        {
            return Random.value;
        }
    }
}
