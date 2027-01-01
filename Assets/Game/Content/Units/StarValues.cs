using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.Units
{
    /// <summary>한 능력치의 성급별 수치. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class StarValues
    {
        private readonly float[] _values;
        private readonly float _additionalPerExtraStar;

        /// <param name="valuesByStar">1성부터 순서대로 적은 수치. 비어 있으면 안 된다.</param>
        /// <param name="additionalPerExtraStar">마지막 성급을 넘은 단계마다 더하는 수치.</param>
        public StarValues(IEnumerable<float> valuesByStar, float additionalPerExtraStar)
        {
            if (valuesByStar == null)
            {
                throw new ArgumentNullException(nameof(valuesByStar));
            }

            _values = valuesByStar.ToArray();
            if (_values.Length == 0)
            {
                throw new ArgumentException("수치가 없는 능력치는 표에 넣지 않는다.", nameof(valuesByStar));
            }

            _additionalPerExtraStar = additionalPerExtraStar;
        }

        /// <summary>1보다 작은 성급은 1성으로 본다.</summary>
        public float GetValue(int star)
        {
            int count = _values.Length;
            if (star <= count)
            {
                return _values[Math.Max(star, 1) - 1];
            }

            int extra = star - count;
            return _values[count - 1] + _additionalPerExtraStar * extra;
        }
    }
}
