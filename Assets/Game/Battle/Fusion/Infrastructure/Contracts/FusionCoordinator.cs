using Tatica.Battle.Fusion.Application;
using Tatica.Battle.Fusion.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Fusion.Infrastructure.Contracts
{
    /// <summary>씬에서 합성을 찾는 곳. 정비의 시작과 끝, 소환을 합성에 전달한다.</summary>
    public class FusionCoordinator : SceneSingleton<FusionCoordinator>, IStateListener<RoundPhase>
    {
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;

        private FusionFlow _flow;

        /// <summary>다른 컴포넌트의 Awake 순서와 관계없이 쓸 수 있도록 처음 읽을 때 만든다.</summary>
        public IUnitFusion Fusion => Flow;

        private FusionFlow Flow => _flow ??= new FusionFlow(new RosterFusionUnits(summonedUnitRoster));

        private void OnEnable()
        {
            RoundCoordinator.Instance.RegisterListener(this);
            GlobalEventBus.Subscribe<SummonedUnitRosterChanged>(HandleSummonedUnitChanged);
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
            GlobalEventBus.Unsubscribe<SummonedUnitRosterChanged>(HandleSummonedUnitChanged);
        }

        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                Flow.BeginMaintenance();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType) { }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                Flow.EndMaintenance();
            }
        }

        private void HandleSummonedUnitChanged(SummonedUnitRosterChanged dto)
        {
            if (dto.Change == SummonedUnitChanges.Spawn)
            {
                Flow.HandleSummoned(dto.SummonedUnit.SpawnId);
            }
        }
    }
}
