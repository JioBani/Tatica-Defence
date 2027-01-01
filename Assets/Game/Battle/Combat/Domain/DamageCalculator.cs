using System;
using Tatica.Battle.Combat.Domain.Contracts;

namespace Tatica.Battle.Combat.Domain
{
    /// <summary>
    /// 일반 공격과 스킬이 함께 쓰는 피해 계산. 기획서 1.3의 순서를 따른다.
    /// 기초 피해 × 계수 → 치명타 → 방어력 → 피해 증가 → 소수점 버림(최소 0)
    /// </summary>
    public static class DamageCalculator
    {
        public static float Calculate(DamageInput input, bool isCritical)
        {
            // 경계값의 버림 결과가 중간 반올림 시점에 따라 달라지므로 단계마다 나누어 곱한다.
            float damage = input.BaseDamage;
            damage *= input.Coefficient;

            if (isCritical)
            {
                damage *= input.CriticalDamageMultiplier;
            }

            damage *= (1f - input.Defense);
            damage *= (1f + input.DamageDealtIncrease);

            // Math.Floor는 double을 받으므로 float로 맞춘 뒤 버린다.
            float floored = (float)Math.Floor((float)damage);
            return 0f > floored ? 0f : floored;
        }
    }
}
