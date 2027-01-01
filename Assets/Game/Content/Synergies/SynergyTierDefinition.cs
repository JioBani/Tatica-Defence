using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.Synergies
{
    /// <summary>시너지 한 단계의 효과 수치. 이름은 시너지마다 다르며 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class SynergyTierDefinition
    {
        private readonly Dictionary<string, float> _constants;

        public SynergyTierDefinition(IEnumerable<KeyValuePair<string, float>> constants)
        {
            if (constants == null)
            {
                throw new ArgumentNullException(nameof(constants));
            }
            _constants = constants.ToDictionary(constant => constant.Key, constant => constant.Value);
        }

        /// <summary>이 단계에 적지 않은 수치면 null이다.</summary>
        public float? Find(string name)
        {
            return _constants.TryGetValue(name, out float value) ? value : (float?)null;
        }
    }
}
