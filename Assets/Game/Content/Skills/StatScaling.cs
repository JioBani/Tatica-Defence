using System;
using Tatica.Content.Units;

namespace Tatica.Content.Skills
{
    /// <summary>스킬 계수의 능력치 비례분. 기준 능력치와 곱할 비율을 정한다.</summary>
    public readonly struct StatScaling
    {
        /// <param name="ratio">1.5면 기준 능력치의 150%다.</param>
        public StatScaling(UnitStatKind statKind, float ratio)
        {
            // 없앤 번호를 가리키는 스킬이 피해가 줄어든 채로 나가지 않게 한다.
            if (!Enum.IsDefined(typeof(UnitStatKind), statKind))
            {
                throw new ArgumentOutOfRangeException(nameof(statKind), statKind, "정의에 없는 능력치다.");
            }

            StatKind = statKind;
            Ratio = ratio;
        }

        public UnitStatKind StatKind { get; }

        public float Ratio { get; }
    }
}
