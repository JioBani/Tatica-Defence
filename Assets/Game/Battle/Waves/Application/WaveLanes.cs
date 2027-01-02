using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Waves.Application.Contracts;

namespace Tatica.Battle.Waves.Application
{
    /// <inheritdoc/>
    public sealed class WaveLanes : IWaveLanes
    {
        private readonly Func<int, int> _pickIndex;

        /// <param name="pickIndex">받은 수보다 작은 0 이상의 정수를 고르게 뽑는다.</param>
        public WaveLanes(Func<int, int> pickIndex)
        {
            _pickIndex = pickIndex ?? throw new ArgumentNullException(nameof(pickIndex));
        }

        /// <inheritdoc/>
        public IReadOnlyList<int> Pick(int laneCount, int count)
        {
            if (count > laneCount)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, $"레인이 {laneCount}개라 모두 세울 수 없다.");
            }

            int[] lanes = Enumerable.Range(0, laneCount).ToArray();

            // Fisher-Yates 셔플. 요청 수와 관계없이 전체를 섞어 난수를 쓰는 횟수가 레인 수로만 정해진다.
            for (int i = lanes.Length - 1; i > 0; i--)
            {
                int j = _pickIndex(i + 1);
                (lanes[i], lanes[j]) = (lanes[j], lanes[i]);
            }
            return lanes.Take(count).ToArray();
        }
    }
}
