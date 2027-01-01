using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.Units
{
    /// <summary>한 소환수의 성급별 소환 비용과 환원 마나. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class UnitPrices
    {
        /// <summary>두 목록 모두 성급을 번호로 쓴다. 0번 칸은 쓰지 않고, 표에 없는 성급은 1성 값을 따르므로 1번 칸이 필요하다.</summary>
        public UnitPrices(IEnumerable<int> costByStar, IEnumerable<int> refundByStar)
        {
            CostByStar = Copy(costByStar, nameof(costByStar));
            RefundByStar = Copy(refundByStar, nameof(refundByStar));
        }

        public IReadOnlyList<int> CostByStar { get; }

        public IReadOnlyList<int> RefundByStar { get; }

        private static IReadOnlyList<int> Copy(IEnumerable<int> source, string name)
        {
            int[] values = source?.ToArray() ?? throw new ArgumentNullException(name);
            if (values.Length < 2)
            {
                throw new ArgumentException("1성 값까지 입력해야 한다.", name);
            }
            if (values.Any(value => value < 0))
            {
                throw new ArgumentException("마나는 0 이상이어야 한다.", name);
            }
            return Array.AsReadOnly(values);
        }
    }
}
