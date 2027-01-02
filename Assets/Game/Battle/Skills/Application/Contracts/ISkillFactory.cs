using Tatica.Content.Skills;

namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>스킬 정의의 동작 키에 등록된 구현으로 시전 절차를 만든다.</summary>
    public interface ISkillFactory
    {
        /// <summary>등록되지 않았거나 등록과 형식이 다른 정의면 예외를 던진다.</summary>
        ISkillCasting Create(SkillDefinition definition, ISkillHost host);

        /// <summary>정의에 맞는 구현이 등록됐는지 미리 확인한다. 아니면 예외를 던진다.</summary>
        void Validate(SkillDefinition definition);
    }
}
