using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Content.Units;

namespace Tatica.Content.Skills
{
    /// <summary>스킬 계수 하나. 고정값에 능력치 비례분을 더해 최종값을 낸다. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class SkillCoefficient
    {
        private readonly StatScaling[] _scalings;

        /// <param name="scalings">능력치 비례분이 없으면 빈 목록을 넘긴다.</param>
        public SkillCoefficient(float baseValue, IEnumerable<StatScaling> scalings)
        {
            if (scalings == null)
            {
                throw new ArgumentNullException(nameof(scalings));
            }

            BaseValue = baseValue;
            _scalings = scalings.ToArray();
        }

        public float BaseValue { get; }

        public IReadOnlyList<StatScaling> Scalings => _scalings;

        /// <summary>최종값 = 고정값 + Σ(능력치 × 비율).</summary>
        /// <param name="readStat">능력치의 현재 값을 읽는 함수.</param>
        public float Evaluate(Func<UnitStatKind, float> readStat)
        {
            float total = BaseValue;
            foreach (StatScaling scaling in _scalings)
            {
                total += readStat(scaling.StatKind) * scaling.Ratio;
            }
            return total;
        }
    }
}
