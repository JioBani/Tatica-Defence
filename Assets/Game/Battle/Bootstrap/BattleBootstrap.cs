using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>
    /// 전장 씬을 조립하고 시작한다. 씬의 다른 컴포넌트보다 먼저 실행된다.
    /// 만든 객체와 구독은 모두 이 씬에 속하므로 씬을 다시 열면 처음부터 새로 만든다.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class BattleBootstrap : MonoBehaviour
    {
        private BattleSceneParts _parts;

        private void Awake()
        {
            try
            {
                Assemble();
            }
            catch
            {
                _parts?.Deactivate();
                throw;
            }
        }

        /// <summary>다른 컴포넌트의 Awake가 모두 끝난 뒤, 화면의 Start보다 먼저 전장을 시작한다.</summary>
        private void Start()
        {
            try
            {
                var summoners = _parts.GetSingle<SummonerRoster>();
                summoners.SpawnSummoners();
                _parts.GetSingle<SynergyCoordinator>().PrepareSynergies(summoners.Formation, summoners.Summoners);
                _parts.GetSingle<RoundCoordinator>().StartRound();
            }
            catch
            {
                _parts.Deactivate();
                throw;
            }
        }

        /// <summary>
        /// 기능을 모두 만든 뒤 한 번에 연결한다. 새 화면이나 유닛 컴포넌트는 필요한 계약을 IDependencyReceiver로 선언하면 되고,
        /// 새 계약만 그 기능의 조립에서 제공한다.
        /// </summary>
        private void Assemble()
        {
            _parts = new BattleSceneParts(gameObject.scene);
            var events = new EventBus();
            var pooler = _parts.GetSingle<ObjectPooler>();
            var messages = _parts.GetSingle<BubbleMessageSpawner>();
            messages.SetDependencies(pooler);

            var combat = new CombatComposition(_parts);
            var summoning = new SummoningComposition(_parts, events);
            var round = new RoundComposition(_parts, events, summoning);

            var connections = new DependencyConnections();
            connections.Provide<EventBus>(events);
            connections.Provide<BubbleMessageSpawner>(messages);
            combat.Provide(connections);
            summoning.Provide(connections);
            round.Provide(connections);

            // 씬에 놓인 컴포넌트는 지금, 풀의 객체는 새로 만들 때마다 연결한다.
            foreach (GameObject root in _parts.Roots)
            {
                connections.Connect(root);
            }
            pooler.SetConnection(connections.Connect);
        }
    }
}
