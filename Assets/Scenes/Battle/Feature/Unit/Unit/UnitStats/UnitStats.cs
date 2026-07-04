using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scenes.Battle.Feature.Units.UnitStats
{
    public class UnitStat
    {
        private readonly UnitStatMetadata _metadata;
        private float _baseValue;
        private float _currentValue;
        private readonly List<StatModifier> _modifiers = new();

        public event Action<float> OnChange;

        /// <summary>능력치 종류의 단위·범위·기본값·합산 방식 정의.</summary>
        public UnitStatMetadata Metadata => _metadata;

        public UnitStat(UnitStatMetadata metadata)
        {
            _metadata = metadata;
        }

        public float BaseValue => _baseValue;
        public float CurrentValue => _currentValue;

        public void SetBaseValue(float value)
        {
            _baseValue = value;
            Recalculate();
        }

        public void AddModifier(StatModifier modifier)
        {
            _modifiers.Add(modifier);
            Recalculate();
        }

        public void RemoveModifier(StatModifier modifier)
        {
            _modifiers.Remove(modifier);
            Recalculate();
        }

        public void RemoveModifiersBySource(object source)
        {
            _modifiers.RemoveAll(m => m.Source == source);
            Recalculate();
        }

        public void ClearModifiers()
        {
            _modifiers.Clear();
            Recalculate();
        }

        private void Recalculate()
        {
            float rawValue = CalculateAdditive();

            // 단위·범위 정의에 맞게 최종값을 강제한다(범위 클램프 + 정수 단위면 정수화).
            float newValue = _metadata.Normalize(rawValue);

            if (Mathf.Approximately(_currentValue, newValue))
            {
                return;
            }

            _currentValue = newValue;
            OnChange?.Invoke(_currentValue);
        }

        private float CalculateAdditive()
        {
            float flatSum = 0f;
            float percentSum = 0f;

            foreach (var mod in _modifiers)
            {
                if (mod.Type == StatModifierType.Flat)
                    flatSum += mod.Value;
                else
                    percentSum += mod.Value;
            }

            // 최종값 = (기본값 + 고정값형 수정자 합) × (1 + 비율형 수정자 합) (Req-23)
            return (_baseValue + flatSum) * (1f + percentSum);
        }

    }
}
