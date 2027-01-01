using System;
using System.Collections.Generic;
using Tatica.Battle.Combat.Domain.Contracts;

namespace Tatica.Battle.Combat.Domain
{
    /// <summary>공격자에게 가장 가까운 후보를 고르는 규칙.</summary>
    public static class NearestTargetRule
    {
        /// <summary>가장 가까운 후보의 위치 번호를 반환한다. 거리가 같으면 앞선 후보를 고르고, 후보가 없으면 -1을 반환한다.</summary>
        public static int FindIndex(CombatPosition origin, IReadOnlyList<CombatPosition> candidates)
        {
            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            int nearest = -1;
            float nearestSqrDistance = float.PositiveInfinity;

            for (int i = 0; i < candidates.Count; i++)
            {
                CombatPosition candidate = candidates[i];
                float x = candidate.X - origin.X;
                float y = candidate.Y - origin.Y;

                // 대소 순서만 필요하므로 제곱거리로 비교한다.
                float sqrDistance = (float)(x * x + y * y);

                // 앞선 후보를 엄격 비교로 유지해 같은 거리에서도 결과가 일정하다.
                if (sqrDistance < nearestSqrDistance)
                {
                    nearestSqrDistance = sqrDistance;
                    nearest = i;
                }
            }

            return nearest;
        }
    }
}
