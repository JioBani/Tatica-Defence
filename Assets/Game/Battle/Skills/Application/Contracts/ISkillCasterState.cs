namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>스킬이 시전 여부를 정할 때 읽는 시전자의 상태.</summary>
    public interface ISkillCasterState
    {
        /// <summary>사거리 안에 노리는 대상이 있으면 true다.</summary>
        bool HasTarget { get; }
    }
}
