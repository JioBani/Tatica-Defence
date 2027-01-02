namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>스킬별 연출. 스폰마다 새로 만든다.</summary>
    public interface ISkillPresentation
    {
        /// <summary>발사한 직후에 불린다. 발사하지 못했으면 불리지 않는다.</summary>
        void ShowCast();
    }
}
