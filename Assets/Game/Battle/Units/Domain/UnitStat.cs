using System.Collections.Generic;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Domain
{
    /// <summary>능력치 하나의 기준값과 수정자. 최종값 = (기준값 + 고정값 합) × (1 + 비율 합)을 종류별 범위로 맞춘 값이다.</summary>
    public sealed class UnitStat
    {
        private readonly List<StatModifier> _modifiers = new List<StatModifier>();

        public UnitStat(UnitStatMetadata metadata)
        {
            Metadata = metadata;
        }

        public UnitStatMetadata Metadata { get; }

        public float BaseValue { get; private set; }

        /// <summary>처음 기준값이나 수정자를 받기 전에는 0이다.</summary>
        public float CurrentValue { get; private set; }

        /// <summary>수정자를 모두 지우고 새 기준값으로 시작한다.</summary>
        public void Reset(float baseValue)
        {
            _modifiers.Clear();
            SetBaseValue(baseValue);
        }

        /// <summary>수정자를 유지한 채 기준값만 바꾼다.</summary>
        public void SetBaseValue(float value)
        {
            BaseValue = value;
            Recalculate();
        }

        /// <summary>같은 출처가 준 수정자를 이 수정자로 바꾼다. 없었다면 더한다.</summary>
        public void SetModifier(StatModifier modifier)
        {
            _modifiers.RemoveAll(existing => existing.Source == modifier.Source);
            _modifiers.Add(modifier);
            Recalculate();
        }

        public void RemoveModifier(StatModifierSource source)
        {
            if (_modifiers.RemoveAll(modifier => modifier.Source == source) > 0)
            {
                Recalculate();
            }
        }

        private void Recalculate()
        {
            float flatSum = 0f;
            float percentSum = 0f;
            foreach (StatModifier modifier in _modifiers)
            {
                if (modifier.Type == StatModifierType.Flat)
                {
                    flatSum += modifier.Value;
                }
                else
                {
                    percentSum += modifier.Value;
                }
            }

            CurrentValue = Metadata.Normalize((BaseValue + flatSum) * (1f + percentSum));
        }
    }
}
