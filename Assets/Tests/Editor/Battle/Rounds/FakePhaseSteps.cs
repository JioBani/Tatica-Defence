using System;
using System.Collections.Generic;
using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>기능을 움직이지 않고 불린 단계만 기록하는 라운드 진행을 만든다.</summary>
    public static class FakePhaseSteps
    {
        public static RoundFlow CreateFlow(IRoundHost host, List<string> trace = null)
        {
            List<string> steps = trace ?? new List<string>();
            return new RoundFlow(
                host,
                summonTerminal: new MaintenanceStep(steps, roundNumber => $"OpenSummonTerminal {roundNumber}", "CloseSummonTerminal"),
                fusion: new MaintenanceStep(steps, _ => "ResumeFusion", "PauseFusion"),
                synergies: new CombatStep(steps, "LockSynergies", "UnlockSynergies"),
                wave: new CombatStep(steps, "StartWave", "ClearWave"));
        }

        private sealed class MaintenanceStep : IMaintenanceStep
        {
            private readonly List<string> _trace;
            private readonly Func<int, string> _describeBegin;
            private readonly string _end;

            public MaintenanceStep(List<string> trace, Func<int, string> describeBegin, string end)
            {
                _trace = trace;
                _describeBegin = describeBegin;
                _end = end;
            }

            public void BeginMaintenance(int roundNumber)
            {
                _trace.Add(_describeBegin(roundNumber));
            }

            public void EndMaintenance()
            {
                _trace.Add(_end);
            }
        }

        private sealed class CombatStep : ICombatStep
        {
            private readonly List<string> _trace;
            private readonly string _begin;
            private readonly string _end;

            public CombatStep(List<string> trace, string begin, string end)
            {
                _trace = trace;
                _begin = begin;
                _end = end;
            }

            public void BeginCombat()
            {
                _trace.Add(_begin);
            }

            public void EndCombat()
            {
                _trace.Add(_end);
            }
        }
    }
}
