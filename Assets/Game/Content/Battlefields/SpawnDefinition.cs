using System;
using Tatica.Content.Units;

namespace Tatica.Content.Battlefields
{
    /// <summary>같은 시각에 함께 등장하는 침략자 한 종류.</summary>
    public sealed class SpawnDefinition
    {
        /// <summary>한 항목에서 한 번에 생성하는 침략자 수의 상한.</summary>
        public const int MaxCount = 4;

        /// <param name="count">입력한 등장 수. 상한을 넘으면 상한까지만 등장한다.</param>
        /// <param name="delay">전투를 시작한 뒤 등장할 때까지의 시간.</param>
        public SpawnDefinition(UnitDefinition invader, int star, int count, TimeSpan delay)
        {
            Invader = invader ?? throw new ArgumentNullException(nameof(invader));
            Star = star;
            Count = Math.Min(count, MaxCount);
            Delay = delay;
        }

        public UnitDefinition Invader { get; }

        /// <summary>같은 침략자라도 성급이 다르면 미리보기에서 별도 항목으로 표시한다.</summary>
        public int Star { get; }

        /// <summary>상한을 적용한 실제 등장 수. 미리보기, 남은 수와 생성이 모두 이 값을 쓴다.</summary>
        public int Count { get; }

        public TimeSpan Delay { get; }
    }
}
