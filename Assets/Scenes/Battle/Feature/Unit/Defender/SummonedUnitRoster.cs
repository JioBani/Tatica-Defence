using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.Draggable;
using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Units;
using Scenes.Battle.Feature.WaitingAreas;
using Tatica.Battle.Units.Domain.Contracts;
using UnityEngine;

namespace Scenes.Battle.Feature.Unit.Defenders
{
    public enum DefenderChanges
    {
        Spawn,
        Despawn,
    }
    
    public class SummonedUnitRoster : MonoBehaviour
    {
        [SerializeField] private UnitGenerator unitGenerator;
        private List<Defender> units = new List<Defender>();

        /// <summary>현재 존재하는 모든 디펜더 목록. 합성 탐지 등 외부 조회용.</summary>
        public IReadOnlyList<Defender> Defenders => units;

        /// <summary>소환할 수 있는 유닛의 스킬을 전장을 시작할 때 확인한다. 잘못된 스킬이 있으면 예외를 던진다.</summary>
        public void ValidateSkills(IReadOnlyList<UnitLoadoutAsset> loadouts)
        {
            unitGenerator.ValidateSkills(loadouts);
        }

        public int GetPlacementCount(Placement placement)
        {
            return units.Count(defender => defender.Placement == placement);
        }

        /// <summary>BattleArea에 배치된 디펜더만 필터링하여 반환한다.</summary>
        public List<Defender> GetBattleAreaDefenders()
        {
            var result = new List<Defender>();

            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].Placement == Placement.BattleArea)
                    result.Add(units[i]);
            }

            return result;
        }

        public bool HasBenchSpace => FindEmptyBench() != null;

        /// <summary>소환수를 만든다. 아직 보유한 것이 아니므로 이어서 AddToBench나 Discard를 호출한다.</summary>
        /// <param name="unitLoadout">유닛 설정 데이터.</param>
        /// <param name="star">초기 성급. 소환 카드에서 정해진다.</param>
        public Defender CreateDefender(UnitLoadoutAsset unitLoadout, int star)
        {
            return unitGenerator.GenerateDefender(unitLoadout, star).GetComponent<Defender>();
        }

        /// <summary>
        /// 만든 소환수를 첫 번째 빈 대기석에 놓고 목록에 등록한다. 돌려준 동작을 호출해야 배치와 소환이 알려진다.
        /// 함께 바뀌는 마나와 카드까지 확정한 뒤 알리기 위해 나눈다.
        /// </summary>
        public Action AddToBench(Defender defender)
        {
            ExclusiveDropZone2D bench = FindEmptyBench();
            if (bench == null)
            {
                throw new InvalidOperationException("[SummonedUnitRoster] 빈 대기석이 없다.");
            }

            defender.PlaceOnBench(bench);
            units.Add(defender);
            return () =>
            {
                try
                {
                    defender.NotifyPlacement();
                }
                finally
                {
                    GlobalEventBus.Publish(new OnDefenderChangedEventDto(defender, DefenderChanges.Spawn));
                }
            };
        }

        /// <summary>AddToBench로 등록하지 않은 소환수를 알리지 않고 풀로 돌려보낸다.</summary>
        public void Discard(Defender defender)
        {
            unitGenerator.RemoveUnit(defender);
        }

        /// <summary>소환수를 목록과 칸에서 뺀다. 돌려준 동작을 호출해야 제거가 알려지고 객체가 풀로 돌아간다.</summary>
        public Action Release(Defender defender)
        {
            if (!units.Remove(defender))
            {
                throw new InvalidOperationException($"[SummonedUnitRoster] '{defender.name}'은 보유 목록에 없다.");
            }

            defender.LeaveBoard();
            return () =>
            {
                // 제거를 듣는 쪽이 생성 번호로 소환수를 찾으므로 알린 뒤에 풀로 돌려보낸다.
                try
                {
                    GlobalEventBus.Publish(new OnDefenderChangedEventDto(defender, DefenderChanges.Despawn));
                }
                finally
                {
                    unitGenerator.RemoveUnit(defender);
                }
            };
        }

        public void RemoveDefender(Defender defender)
        {
            Release(defender)();
        }

        private static ExclusiveDropZone2D FindEmptyBench()
        {
            return WaitingAreaReferences.Instance.waitingAreas.Find(zone => zone.occupant == null);
        }

        public bool IsAllDefenderDowned()
        {
            return units.All((unit) => unit.ActionStateController.CurrentState == UnitActionState.Downed);
        }

    }
}
