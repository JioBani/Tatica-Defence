namespace Tatica.Battle.Combat.Domain.Contracts
{
    /// <summary>피해를 준 행동의 종류. 정하지 않은 공격이 기본 공격으로 보이지 않도록 0은 비워 둔다.</summary>
    public enum AttackCause
    {
        BasicAttack = 1,
        Skill = 2,

        /// <summary>효과가 사건에 반응해 더한 피해.</summary>
        ExtraDamage = 3,
    }
}
