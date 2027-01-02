using System.Collections.Generic;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>등록된 시너지 동작과 판정 구현을 씬의 시너지 연결부에 제공한다. 동작 목록은 BattleSynergies에 있다.</summary>
    public sealed class SynergyFactory : ISynergyFactory
    {
        private readonly SynergyRegistry _registry = new SynergyRegistry(BattleSynergies.Registrations);

        public ISynergySession CreateSession(IEnumerable<SynergyDefinition> synergies, ISynergyHost host)
        {
            return new SynergySession(synergies, host);
        }

        public ISynergyBehavior CreateBehavior(SynergyDefinition definition)
        {
            return _registry.Create(definition);
        }

        public void Validate(SynergyDefinition definition)
        {
            _registry.Validate(definition);
        }
    }
}
