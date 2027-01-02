using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Waves.Infrastructure;
using Tatica.Shared;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>라운드 진행을 조립하고, 단계마다 움직일 웨이브와 소환 기능을 잇는다.</summary>
    internal sealed class RoundComposition
    {
        private readonly RoundCoordinator _rounds;
        private readonly RoundFlow _flow;

        public RoundComposition(BattleSceneParts parts, EventBus events, SummoningComposition summoning)
        {
            _rounds = parts.GetSingle<RoundCoordinator>();
            var waves = parts.GetSingle<WaveSpawner>();
            _flow = new RoundFlow(
                _rounds, new BattlePhaseSteps(summoning.Terminal, summoning.Fusion, summoning.Synergies, waves));

            waves.SetDependencies(_rounds, events);
            _rounds.SetDependencies(_flow, events, parts.GetSingle<IBattleExit>());
        }

        /// <summary>결과와 대기 완료를 입력하는 IRoundControl은 씬 연결부만 쓰므로 제공하지 않는다.</summary>
        public void Provide(DependencyConnections connections)
        {
            connections.Provide<IRoundFlow>(_flow);
            connections.Provide<IStateSource<RoundPhase>>(_rounds);
            connections.Provide<IRoundContent>(_rounds);
        }
    }
}
