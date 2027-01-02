using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>레인 끝에 고정 배치되는 소환술사 유닛.</summary>
    public class Summoner : Unit, IStateListener<UnitActionState>
    {
        /// <summary>소환술사 정의 데이터. OnSpawn 이후 접근 가능.</summary>
        public SummonerAsset SummonerDefinition { get; private set; }

        private EventBus _events;

        /// <summary>풀이 객체를 만들 때 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(EventBus events)
        {
            _events = events;
        }

        protected override void Awake()
        {
            // 공통 유닛 라이프사이클 배선(체력 변화→체력바 갱신·성급 변경 구독)을 먼저 적용한다.
            base.Awake();
            ActionStateController.RegisterListener(this);
        }

        private void OnDestroy()
        {
            ActionStateController.UnregisterListener(this);
        }

        protected override void OnSpawn(UnitLoadoutAsset unitLoadout)
        {
            // SummonerLoadoutAsset로 캐스팅하여 소환술사 고유 데이터를 보관한다.
            if (unitLoadout is SummonerLoadoutAsset summonerLoadout)
            {
                SummonerDefinition = summonerLoadout.Summoner;
            }
            else
            {
                Debug.LogError($"[Summoner] UnitLoadoutAsset가 SummonerLoadoutAsset 타입이 아닙니다: {unitLoadout.name}");
            }
        }

        // ── IStateListener<UnitActionState> ──

        /// <summary>소환술사의 ActionState가 변경될 때 호출된다.</summary>
        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Downed)
            {
                _events.Publish(new SummonerDowned());
            }
            else if (stateType == UnitActionState.Waiting)
            {
                StatSheet.RecoverFullHealth();
            }
        }

        void IStateListener<UnitActionState>.OnStateRun(UnitActionState stateType) { }

        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType) { }
    }
}
