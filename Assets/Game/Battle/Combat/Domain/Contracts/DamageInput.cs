namespace Tatica.Battle.Combat.Domain.Contracts
{
    /// <summary>적중 시점에 읽은 피해 계산 입력. 비율은 모두 1을 100%로 본다.</summary>
    public readonly struct DamageInput
    {
        public DamageInput(
            float baseDamage,
            float criticalChance,
            float criticalDamageMultiplier,
            float defense,
            float damageDealtIncrease)
        {
            BaseDamage = baseDamage;
            CriticalChance = criticalChance;
            CriticalDamageMultiplier = criticalDamageMultiplier;
            Defense = defense;
            DamageDealtIncrease = damageDealtIncrease;
        }

        /// <summary>공격 측 수치는 그대로 두고 피격자의 방어만 바꾼 입력을 만든다.</summary>
        public DamageInput WithDefense(float defense)
        {
            return new DamageInput(BaseDamage, CriticalChance, CriticalDamageMultiplier, defense, DamageDealtIncrease);
        }

        /// <summary>일반 공격은 공격력, 스킬은 스킬이 계산한 기초 피해다.</summary>
        public float BaseDamage { get; }

        public float CriticalChance { get; }

        public float CriticalDamageMultiplier { get; }

        /// <summary>피격자가 줄이는 피해 비율.</summary>
        public float Defense { get; }

        /// <summary>공격자가 늘리는 피해 비율.</summary>
        public float DamageDealtIncrease { get; }
    }
}
