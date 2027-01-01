using System;
using System.Collections.Generic;

namespace Tatica.Content.Skills
{
    /// <summary>모든 스킬이 공유하는 설정. 전용 설정이 있는 스킬은 상속해서 더한다. 만든 뒤에는 바뀌지 않는다.</summary>
    public abstract class SkillDefinition
    {
        private readonly Dictionary<string, SkillCoefficient> _coefficients;

        protected SkillDefinition(
            int id, string displayName, float coolTimeSeconds, IReadOnlyDictionary<string, SkillCoefficient> coefficients)
        {
            if (coefficients == null)
            {
                throw new ArgumentNullException(nameof(coefficients));
            }
            if (float.IsNaN(coolTimeSeconds) || coolTimeSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(coolTimeSeconds), coolTimeSeconds, "대기 시간은 0 이상이어야 한다.");
            }

            Id = id;
            DisplayName = displayName;
            CoolTimeSeconds = coolTimeSeconds;
            _coefficients = new Dictionary<string, SkillCoefficient>(coefficients.Count);
            foreach (KeyValuePair<string, SkillCoefficient> entry in coefficients)
            {
                _coefficients.Add(entry.Key, entry.Value
                    ?? throw new ArgumentException($"계수 '{entry.Key}'의 값이 null이다.", nameof(coefficients)));
            }
        }

        /// <summary>어떤 정의인지 나타낸다. 실행 구현은 BehaviorId로 찾는다.</summary>
        public int Id { get; }

        /// <summary>실행 구현을 찾는 키. 수치만 다른 정의끼리는 같은 키를 쓴다.</summary>
        public abstract string BehaviorId { get; }

        public string DisplayName { get; }

        public float CoolTimeSeconds { get; }

        public IReadOnlyDictionary<string, SkillCoefficient> Coefficients => _coefficients;

        /// <summary>스킬이 반드시 써야 하는 계수를 찾는다. 없으면 예외를 던진다.</summary>
        protected SkillCoefficient GetCoefficient(string key)
        {
            if (!_coefficients.TryGetValue(key, out SkillCoefficient coefficient))
            {
                throw new ArgumentException($"필요한 계수 '{key}'가 없다. 입력된 계수: {string.Join(", ", _coefficients.Keys)}");
            }
            return coefficient;
        }
    }
}
