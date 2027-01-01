using System;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Units;

namespace Tatica.Battle.Effects.Components
{
    /// <summary>시너지가 켜져 있는 동안 단계별 수치 하나로 능력치를 수정하는 효과. 수치가 없는 단계에서는 수정하지 않는다.</summary>
    public sealed class TierStatModifier : ISynergyEffect
    {
        private readonly ISynergyEffectHost _host;
        private readonly UnitStatKind _kind;
        private readonly StatModifierType _type;
        private readonly string _constantName;

        /// <param name="constantName">단계 설정에서 읽을 수치의 이름.</param>
        public TierStatModifier(ISynergyEffectHost host, UnitStatKind kind, StatModifierType type, string constantName)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _kind = kind;
            _type = type;
            _constantName = constantName;
        }

        public void Activate(SynergyTierDefinition tier)
        {
            Apply(tier);
        }

        public void ChangeTier(SynergyTierDefinition tier)
        {
            Apply(tier);
        }

        public void Deactivate()
        {
            _host.RemoveModifiers();
        }

        /// <summary>이전 수정을 먼저 걷으면 최대 체력이 잠시 줄어 현재 체력이 깎이므로 한 번에 바꾼다.</summary>
        private void Apply(SynergyTierDefinition tier)
        {
            float? value = tier.Find(_constantName);
            if (value.HasValue)
            {
                _host.SetModifier(_kind, _type, value.Value);
            }
            else
            {
                _host.RemoveModifiers();
            }
        }
    }
}
