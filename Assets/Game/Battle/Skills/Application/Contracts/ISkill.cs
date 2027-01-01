using Tatica.Battle.Combat.Application.Contracts;

namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>스킬별 동작. 스폰마다 새로 만든다. 시전 순서와 대기 시간은 공통 시전 절차가 맡는다.</summary>
    public interface ISkill
    {
        bool CanCast(ISkillCasterState caster);

        /// <summary>이번 시전에 쏠 공격을 만든다. CanCast가 true일 때만 불린다.</summary>
        ShotRequest CreateShot();
    }
}
