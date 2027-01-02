using System;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Skills.FireArrow.Domain;

namespace Tatica.Skills.FireArrow.Application
{
    /// <summary>현재 대상에게 불화살 한 발을 쏜다. 기초 피해는 피해 계수로 계산한다.</summary>
    public sealed class FireArrowSkill : ISkill
    {
        private readonly FireArrowDefinition _definition;

        public FireArrowSkill(FireArrowDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        public bool CanCast(ISkillCasterState caster)
        {
            return caster.HasTarget;
        }

        public ShotRequest CreateShot()
        {
            return new ShotRequest(AttackCause.Skill, ReadBaseDamage);
        }

        private float ReadBaseDamage(IUnitStats attacker)
        {
            return _definition.Damage.Evaluate(kind => attacker.Get(kind).CurrentValue);
        }
    }
}
