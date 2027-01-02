using System.Collections.Generic;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>전장의 시너지 판정과 시너지마다 등록된 동작을 만든다.</summary>
    public interface ISynergyFactory
    {
        ISynergySession CreateSession(IEnumerable<SynergyDefinition> synergies, ISynergyHost host);

        /// <summary>정의의 동작 키에 등록된 구현을 만든다. 등록된 구현이 없으면 예외를 던진다.</summary>
        ISynergyBehavior CreateBehavior(SynergyDefinition definition);

        /// <summary>시너지를 쓸 수 있는지 전장을 시작할 때 확인한다. 아니면 CreateBehavior와 같은 예외를 던진다.</summary>
        void Validate(SynergyDefinition definition);
    }
}
