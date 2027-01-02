using System;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application
{
    /// <summary>페이즈가 바뀔 때 기능들이 움직이는 순서. 순서가 결과를 바꾸는 단계는 모두 여기서 정한다.</summary>
    internal sealed class BattlePhaseSequence
    {
        private readonly IMaintenanceStep _summonTerminal;
        private readonly IMaintenanceStep _fusion;
        private readonly ICombatStep _synergies;
        private readonly ICombatStep _wave;

        public BattlePhaseSequence(
            IMaintenanceStep summonTerminal, IMaintenanceStep fusion, ICombatStep synergies, ICombatStep wave)
        {
            _summonTerminal = summonTerminal ?? throw new ArgumentNullException(nameof(summonTerminal));
            _fusion = fusion ?? throw new ArgumentNullException(nameof(fusion));
            _synergies = synergies ?? throw new ArgumentNullException(nameof(synergies));
            _wave = wave ?? throw new ArgumentNullException(nameof(wave));
        }

        public void Enter(RoundPhase phase, int roundNumber)
        {
            if (phase == RoundPhase.Maintenance)
            {
                // 수입을 지급하고 카드를 스캔한 뒤, 전투 동안 미룬 합성을 처리한다.
                _summonTerminal.BeginMaintenance(roundNumber);
                _fusion.BeginMaintenance(roundNumber);
            }
            else if (phase == RoundPhase.Combat)
            {
                // 첫 침략자가 나오기 전에 이번 전투의 시너지를 확정한다.
                _synergies.BeginCombat();
                _wave.BeginCombat();
            }
        }

        public void Exit(RoundPhase phase)
        {
            if (phase == RoundPhase.Maintenance)
            {
                _summonTerminal.EndMaintenance();
                _fusion.EndMaintenance();
            }
            else if (phase == RoundPhase.Combat)
            {
                // 남은 침략자를 치운 뒤, 전투 동안 미룬 시너지 변화를 반영한다.
                _wave.EndCombat();
                _synergies.EndCombat();
            }
        }
    }
}
