namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>한 스폰이 가진 스킬의 시전 절차.</summary>
    public interface ISkillCasting
    {
        bool CanCast { get; }

        void Cast();

        /// <summary>진행 중인 시전의 끝을 더 기다리지 않는다. 이미 쏜 공격은 그대로 날아간다.</summary>
        void Abandon();
    }
}
