using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scenes.Battle.Feature.Units.Attackers
{
    /// <summary>원점에서 가장 가까운 후보를 고르는 순수 선정 서비스. Unity 콜백 없이 new 로 생성·테스트한다.</summary>
    public class NearestTargetSelector
    {
        /// <summary>후보 목록에서 원점과 가장 가까운 대상을 선정할 때 호출된다. 후보가 없으면 null 을 반환한다.</summary>
        /// <param name="origin">거리 비교의 기준이 되는 공격 주체 위치.</param>
        /// <param name="candidates">선정 대상 후보. 널일 수 없으며, 호출자가 사전에 정리한(널 원소 없는) 유효 후보만 전달해야 한다.</param>
        /// <param name="positionOf">각 후보의 2D 위치를 얻는 접근자. 널일 수 없다.</param>
        /// <exception cref="ArgumentNullException"><paramref name="candidates"/> 또는 <paramref name="positionOf"/> 가 널일 때.</exception>
        /// <exception cref="ArgumentException"><paramref name="candidates"/> 에 널 원소가 섞여 있을 때.</exception>
        public T SelectNearest<T>(Vector2 origin, IReadOnlyList<T> candidates, Func<T, Vector2> positionOf)
            where T : class
        {
            // 인자 계약: candidates·positionOf 는 널일 수 없다. 널이면 어느 계약이 깨졌는지 즉시 드러낸다(NRE 간접 노출 방지).
            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }
            if (positionOf == null)
            {
                throw new ArgumentNullException(nameof(positionOf));
            }

            T nearest = null;
            float nearestSqrDistance = float.PositiveInfinity;

            for (int i = 0; i < candidates.Count; i++)
            {
                T candidate = candidates[i];

                // 후보 정리는 호출자 계약이다. 널이 섞이면 조용히 건너뛰지 않고 계약 위반을 드러낸다.
                if (candidate == null)
                {
                    throw new ArgumentException(
                        $"[NearestTargetSelector] 후보 목록에 널 원소가 있다(index {i}). 호출자가 사전 정리를 보장해야 한다.",
                        nameof(candidates));
                }

                // 대소 순서만 필요하므로 제곱거리로 비교한다(제곱근 불필요).
                float sqrDistance = (positionOf(candidate) - origin).sqrMagnitude;

                // 앞선 후보를 엄격 비교로 유지하므로, 동거리 동점이면 먼저 놓인 후보가 선택된다(결정적 tie-break).
                if (sqrDistance < nearestSqrDistance)
                {
                    nearestSqrDistance = sqrDistance;
                    nearest = candidate;
                }
            }

            return nearest;
        }
    }
}
