using Tatica.Battle.Fusion.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.SummonTerminal.Application;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Waves.Infrastructure;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>라운드가 부르는 단계를 각 기능에 잇는다.</summary>
    internal sealed class BattlePhaseSteps : IBattlePhaseSteps
    {
        private readonly SummonTerminalFlow _terminal;
        private readonly FusionFlow _fusion;
        private readonly SynergyCoordinator _synergies;
        private readonly WaveSpawner _waves;

        public BattlePhaseSteps(
            SummonTerminalFlow terminal, FusionFlow fusion, SynergyCoordinator synergies, WaveSpawner waves)
        {
            _terminal = terminal;
            _fusion = fusion;
            _synergies = synergies;
            _waves = waves;
        }

        public void OpenSummonTerminal(int roundNumber)
        {
            _terminal.BeginMaintenance(roundNumber);
        }

        public void CloseSummonTerminal()
        {
            _terminal.EndMaintenance();
        }

        public void ResumeFusion()
        {
            _fusion.BeginMaintenance();
        }

        public void PauseFusion()
        {
            _fusion.EndMaintenance();
        }

        public void LockSynergies()
        {
            _synergies.BeginCombat();
        }

        public void UnlockSynergies()
        {
            _synergies.EndCombat();
        }

        public void StartWave()
        {
            _waves.BeginCombat();
        }

        public void ClearWave()
        {
            _waves.EndCombat();
        }
    }
}
