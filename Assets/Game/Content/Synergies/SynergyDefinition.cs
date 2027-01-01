using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.Synergies
{
    /// <summary>시너지의 식별자와 단계별 필요 수. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class SynergyDefinition
    {
        private readonly int[] _requiredCounts;

        /// <param name="requiredCounts">단계마다 필요한 소환수 종류 수. 낮은 단계부터 커지는 순서로 준다. 단계가 없으면 활성화되지 않는다.</param>
        public SynergyDefinition(int id, string displayName, string behaviorId, IEnumerable<int> requiredCounts)
        {
            if (requiredCounts == null)
            {
                throw new ArgumentNullException(nameof(requiredCounts));
            }

            Id = id;
            DisplayName = displayName;
            BehaviorId = behaviorId;
            _requiredCounts = requiredCounts.ToArray();

            int previous = 0;
            foreach (int count in _requiredCounts)
            {
                if (count <= previous)
                {
                    throw new ArgumentException(
                        $"단계별 필요 수는 1 이상이고 단계마다 커져야 한다. 입력: {string.Join(", ", _requiredCounts)}", nameof(requiredCounts));
                }
                previous = count;
            }
        }

        /// <summary>어떤 시너지인지 나타낸다. 실행 구현은 BehaviorId로 찾는다.</summary>
        public int Id { get; }

        public string DisplayName { get; }

        /// <summary>실행 구현을 찾는 키. 같은 방식으로 동작하는 시너지끼리는 같은 키를 쓴다.</summary>
        public string BehaviorId { get; }

        public IReadOnlyList<int> RequiredCounts => _requiredCounts;
    }
}
