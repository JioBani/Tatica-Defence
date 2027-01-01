using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Content.Skills;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>스킬 동작 등록 목록을 씬의 유닛 생성기에 연결한다.</summary>
    public class SkillFactory : MonoBehaviour, ISkillFactory
    {
        private SkillRegistry _registry;

        // 다른 컴포넌트가 이 컴포넌트의 Awake보다 먼저 확인을 요청할 수 있어 처음 쓸 때 만든다.
        private SkillRegistry Registry => _registry ??= new SkillRegistry(BattleSkills.Registrations);

        public ISkillCasting Create(SkillDefinition definition, ISkillHost host)
        {
            return Registry.Create(definition, host);
        }

        /// <summary>정의에 맞는 구현이 등록됐는지 미리 확인한다. 아니면 예외를 던진다.</summary>
        public void Validate(SkillDefinition definition)
        {
            Registry.Validate(definition);
        }
    }
}
