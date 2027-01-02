using Tatica.Battle.Fusion.Application;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>새로 보유한 소환수에 이어지는 일을 각 기능에 잇는다.</summary>
    internal sealed class SummonedUnitSteps : ISummonedUnitSteps
    {
        private readonly SynergyCoordinator _synergies;
        private readonly FusionFlow _fusion;
        private readonly SummonedUnit _unit;

        public SummonedUnitSteps(SynergyCoordinator synergies, FusionFlow fusion, SummonedUnit unit)
        {
            _synergies = synergies;
            _fusion = fusion;
            _unit = unit;
        }

        public void AssignSynergies()
        {
            _synergies.AssignSynergies(_unit);
        }

        public void Fuse()
        {
            _fusion.HandleSummoned(_unit.SpawnId);
        }
    }
}
