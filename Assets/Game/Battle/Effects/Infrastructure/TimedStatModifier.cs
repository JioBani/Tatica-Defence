using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Effects.Infrastructure;
using Tatica.Content.Units;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>대상 유닛에 걸려 정한 시간 동안 능력치 하나를 수정하는 상태 효과.</summary>
    public sealed class TimedStatModifier : StatusEffect, ITimedStatModifier
    {
        private readonly StatModifierSource _source = new();
        private readonly Unit _unit;
        private readonly UnitStatKind _kind;
        private readonly StatModifierType _type;

        private float _value;
        private float _remainingTime;

        public TimedStatModifier(
            StatusEffectAsset definition, Unit unit, UnitStatKind kind, StatModifierType type, float value, float duration)
            : base(definition)
        {
            _unit = unit;
            _kind = kind;
            _type = type;
            _value = value;
            _remainingTime = duration;
        }

        /// <summary>대상이 풀로 돌아가면 만료 전에도 걷히므로 적용 중인 컨트롤러가 있는지 함께 본다.</summary>
        public bool IsActive => !IsExpired && Controller != null;

        public void Refresh(float duration)
        {
            _remainingTime = duration;
        }

        public void ChangeValue(float value)
        {
            _value = value;
            ApplyModifier();
        }

        public void Remove()
        {
            if (IsActive)
            {
                Controller.RemoveImmediate(this);
            }
        }

        public override void OnApply(StatusEffectContext context)
        {
            ApplyModifier();
        }

        public override void OnUpdate()
        {
            _remainingTime -= Time.deltaTime;
            if (_remainingTime <= 0f)
            {
                RequestRemove();
            }
        }

        public override void OnRemove()
        {
            _unit.RemoveStatModifiers(_source);
        }

        private void ApplyModifier()
        {
            _unit.SetStatModifier(_kind, _source, _type, _value);
        }
    }
}
