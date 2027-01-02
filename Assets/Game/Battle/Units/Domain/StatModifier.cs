using System;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Domain
{
    /// <summary>한 출처가 능력치 하나에 준 수정.</summary>
    public readonly struct StatModifier
    {
        public StatModifier(StatModifierSource source, StatModifierType type, float value)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Type = type;
            Value = value;
        }

        public StatModifierSource Source { get; }

        public StatModifierType Type { get; }

        public float Value { get; }
    }
}
