using System;
using System.Collections.Generic;

namespace Tatica.Content.Units
{
    /// <summary>한 유닛의 능력치별 성급 수치. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class UnitStatTable
    {
        private readonly Dictionary<UnitStatKind, StarValues> _values;

        /// <param name="values">수치를 입력한 능력치만 넣는다.</param>
        public UnitStatTable(IReadOnlyDictionary<UnitStatKind, StarValues> values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            _values = new Dictionary<UnitStatKind, StarValues>(values.Count);
            foreach (KeyValuePair<UnitStatKind, StarValues> entry in values)
            {
                _values.Add(entry.Key, entry.Value ?? throw new ArgumentException($"{entry.Key}의 수치가 null이다.", nameof(values)));
            }
        }

        /// <summary>표에 없는 능력치면 false다. 0으로 입력한 능력치와 구별된다.</summary>
        public bool TryGetValue(UnitStatKind kind, int star, out float value)
        {
            bool hasValue = _values.TryGetValue(kind, out StarValues values);
            value = hasValue ? values.GetValue(star) : 0f;
            return hasValue;
        }
    }
}
