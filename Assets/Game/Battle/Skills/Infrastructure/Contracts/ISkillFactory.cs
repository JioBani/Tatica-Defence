using Common.Data.Skills.SkillDefinitions;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;

namespace Tatica.Battle.Skills.Infrastructure.Contracts
{
    /// <summary>스킬 정의에 맞는 시전 구현을 만든다.</summary>
    public interface ISkillFactory
    {
        /// <summary>지원하지 않는 정의면 예외를 던진다.</summary>
        SkillCast CreateSkill(SkillAsset data, AttackSource attacker);
    }
}
