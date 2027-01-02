using System;

namespace Tatica.Battle.Units.Domain.Contracts
{
    /// <summary>한 능력치 종류의 단위, 범위와 기본값. 최종값을 이 정의에 맞춘다.</summary>
    public readonly struct UnitStatMetadata
    {
        public UnitStatMetadata(StatUnit unit, float min, float max, float defaultValue)
        {
            if (max < min)
            {
                throw new ArgumentException($"상한({max})이 하한({min})보다 작다. 단위={unit}");
            }

            Unit = unit;
            Min = min;
            Max = max;
            Default = defaultValue;
        }

        /// <summary>표시 형식과 정수화 여부를 결정한다.</summary>
        public StatUnit Unit { get; }

        /// <summary>최종값 하한 (포함).</summary>
        public float Min { get; }

        /// <summary>최종값 상한 (포함). 무제한이면 float.PositiveInfinity.</summary>
        public float Max { get; }

        /// <summary>성급별 수치를 입력하지 않았을 때 쓰는 값.</summary>
        public float Default { get; }

        /// <summary>범위로 제한하고 정수 단위면 가장 가까운 정수로 맞춘다. 정확히 중간이면 짝수를 고른다.</summary>
        public float Normalize(float rawValue)
        {
            float clamped = Math.Clamp(rawValue, Min, Max);
            return Unit == StatUnit.Integer
                ? (float)Math.Round(clamped, MidpointRounding.ToEven)
                : clamped;
        }
    }
}
