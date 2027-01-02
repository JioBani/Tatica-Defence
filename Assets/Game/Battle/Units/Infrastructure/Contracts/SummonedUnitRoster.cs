using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    public enum SummonedUnitChanges
    {
        Spawn,
        Despawn,
    }

    /// <summary>보유한 소환수의 목록. 목록과 칸은 함께 바뀌며 칸의 점유는 배치가 관리한다.</summary>
    public class SummonedUnitRoster : MonoBehaviour
    {
        [SerializeField] private UnitGenerator unitGenerator;
        private List<SummonedUnit> units = new List<SummonedUnit>();
        private IDeployment _deployment;
        private EventBus _events;

        /// <summary>대기석과 전장의 모든 소환수. 보유한 순서다.</summary>
        public IReadOnlyList<SummonedUnit> SummonedUnits => units;

        /// <summary>전장을 조립할 때 첫 소환보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(IDeployment deployment, EventBus events)
        {
            _deployment = deployment ?? throw new ArgumentNullException(nameof(deployment));
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        /// <summary>소환할 수 있는 유닛의 스킬을 전장을 시작할 때 확인한다. 잘못된 스킬이 있으면 예외를 던진다.</summary>
        public void ValidateSkills(IReadOnlyList<UnitLoadoutAsset> loadouts)
        {
            unitGenerator.ValidateSkills(loadouts);
        }

        /// <summary>전장에 놓인 소환수.</summary>
        public List<SummonedUnit> GetDeployedUnits()
        {
            return units.Where(unit => unit.Placement == Placement.Battlefield).ToList();
        }

        /// <summary>보유한 소환수를 생성 번호로 찾는다. 없으면 null이다.</summary>
        public SummonedUnit Find(UnitSpawnId id)
        {
            return id.IsValid ? units.Find(unit => unit.SpawnId.Equals(id)) : null;
        }

        /// <summary>보유한 소환수를 생성 번호로 찾는다. 없으면 예외를 던진다.</summary>
        public SummonedUnit Get(UnitSpawnId id)
        {
            SummonedUnit unit = Find(id);
            if (unit == null)
            {
                throw new InvalidOperationException($"[SummonedUnitRoster] 보유하지 않은 소환수다: {id}");
            }
            return unit;
        }

        public bool HasBenchSpace => _deployment.HasBenchSpace;

        /// <summary>놓인 칸의 위치 순서. 합성할 재료와 남길 소환수를 고르는 데 쓴다.</summary>
        public int GetOrder(SummonedUnit unit)
        {
            return _deployment.GetOrder(unit.SpawnId);
        }

        /// <summary>소환수를 만든다. 아직 보유한 것이 아니므로 이어서 AddToBench나 Discard를 호출한다.</summary>
        /// <param name="unitLoadout">유닛 설정 데이터.</param>
        /// <param name="star">초기 성급. 소환 카드에서 정해진다.</param>
        public SummonedUnit CreateSummonedUnit(UnitLoadoutAsset unitLoadout, int star)
        {
            return unitGenerator.GenerateSummonedUnit(unitLoadout, star).GetComponent<SummonedUnit>();
        }

        /// <summary>
        /// 만든 소환수를 첫 번째 빈 대기석에 놓고 목록에 등록한다. 돌려준 동작을 호출해야 배치와 소환이 알려진다.
        /// 함께 바뀌는 마나와 카드까지 확정한 뒤 알리기 위해 나눈다.
        /// </summary>
        public Action AddToBench(SummonedUnit unit)
        {
            if (!HasBenchSpace)
            {
                throw new InvalidOperationException("[SummonedUnitRoster] 빈 대기석이 없다.");
            }

            units.Add(unit);
            Action announcePlacement = _deployment.AddToBench(unit.SpawnId);
            return () =>
            {
                try
                {
                    announcePlacement();
                }
                finally
                {
                    _events.Publish(new SummonedUnitRosterChanged(unit, SummonedUnitChanges.Spawn));
                }
            };
        }

        /// <summary>AddToBench로 등록하지 않은 소환수를 알리지 않고 풀로 돌려보낸다.</summary>
        public void Discard(SummonedUnit unit)
        {
            unitGenerator.RemoveUnit(unit);
        }

        /// <summary>소환수를 목록과 칸에서 뺀다. 돌려준 동작을 호출해야 제거가 알려지고 객체가 풀로 돌아간다.</summary>
        public Action Release(SummonedUnit unit)
        {
            if (!units.Remove(unit))
            {
                throw new InvalidOperationException($"[SummonedUnitRoster] '{unit.name}'은 보유 목록에 없다.");
            }

            _deployment.Remove(unit.SpawnId);
            return () =>
            {
                // 제거를 듣는 쪽이 생성 번호로 소환수를 찾으므로 알린 뒤에 풀로 돌려보낸다.
                try
                {
                    _events.Publish(new SummonedUnitRosterChanged(unit, SummonedUnitChanges.Despawn));
                }
                finally
                {
                    unitGenerator.RemoveUnit(unit);
                }
            };
        }
    }
}
