using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Waves.Application;
using Tatica.Battle.Waves.Infrastructure;
using Tatica.Battle.Waves.Infrastructure.Contracts;
using Tatica.Shared;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>라운드 진행을 조립하고, 단계마다 움직일 웨이브와 소환 기능을 잇는다.</summary>
    internal sealed class RoundComposition
    {
        private readonly RoundCoordinator _rounds;
        private readonly RoundFlow _flow;
        private readonly WaveSpawner _waves;
        private readonly IBattleExit _exit;

        public RoundComposition(BattleSceneParts parts, EventBus events, SummoningComposition summoning)
        {
            _rounds = parts.GetSingle<RoundCoordinator>();
            _waves = parts.GetSingle<WaveSpawner>();
            _exit = parts.GetSingle<IBattleExit>();
            _flow = new RoundFlow(
                _rounds,
                summonTerminal: summoning.Terminal,
                fusion: summoning.Fusion,
                synergies: summoning.Synergies,
                wave: _waves);

            var lanes = new WaveLanes(count => UnityEngine.Random.Range(0, count));
            _waves.SetDependencies(_flow, _rounds, new WaveProgress(), lanes, events);
            _rounds.SetDependencies(_flow, events);
        }

        /// <summary>결과와 대기 완료를 입력하는 IRoundControl은 씬 연결부만 쓰므로 제공하지 않는다.</summary>
        public void Provide(DependencyConnections connections)
        {
            connections.Provide<IRoundStatus>(_flow);
            connections.Provide<IRoundFlow>(_flow);
            connections.Provide<IStateSource<RoundPhase>>(_rounds);
            connections.Provide<IRoundContent>(_rounds);
            connections.Provide<IWaveStatus>(_waves);
            connections.Provide<IBattleExit>(_exit);
        }
    }
}
