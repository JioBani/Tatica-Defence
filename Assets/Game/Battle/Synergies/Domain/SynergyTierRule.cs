using System.Collections.Generic;

namespace Tatica.Battle.Synergies.Domain
{
    /// <summary>모인 소환수 종류 수로 켜지는 단계를 판정한다.</summary>
    public static class SynergyTierRule
    {
        /// <summary>어느 단계도 켜지지 않은 상태.</summary>
        public const int InactiveIndex = -1;

        /// <summary>필요 수를 채운 가장 높은 단계의 위치를 돌려준다. 없으면 InactiveIndex다.</summary>
        /// <param name="requiredCounts">낮은 단계부터 커지는 순서의 필요 수.</param>
        public static int FindActiveIndex(IReadOnlyList<int> requiredCounts, int count)
        {
            int active = InactiveIndex;
            while (active + 1 < requiredCounts.Count && requiredCounts[active + 1] <= count)
            {
                active++;
            }
            return active;
        }
    }
}
