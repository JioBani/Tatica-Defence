using System;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Battle.Units.Domain
{
    /// <summary>능력치 종류별 단위, 범위와 기본값. 비율은 1을 100%로 적는다.</summary>
    public static class UnitStatMetadataCatalog
    {
        public static UnitStatMetadata Get(UnitStatKind kind)
        {
            return kind switch
            {
                UnitStatKind.MaxHealth                => new UnitStatMetadata(StatUnit.Integer, 1f, float.PositiveInfinity, 1f),
                UnitStatKind.Attack                   => new UnitStatMetadata(StatUnit.Integer, 0f, float.PositiveInfinity, 0f),
                UnitStatKind.Defense                  => new UnitStatMetadata(StatUnit.Percent, 0f, 0.95f, 0f),
                UnitStatKind.AttackSpeed              => new UnitStatMetadata(StatUnit.Float, 0.1f, float.PositiveInfinity, 0.1f),
                UnitStatKind.AttackRange              => new UnitStatMetadata(StatUnit.Float, 0f, float.PositiveInfinity, 0f),
                UnitStatKind.MoveSpeed                => new UnitStatMetadata(StatUnit.Float, 0f, float.PositiveInfinity, 0f),
                UnitStatKind.CriticalChance           => new UnitStatMetadata(StatUnit.Percent, 0f, 1f, 0f),
                UnitStatKind.CriticalDamageMultiplier => new UnitStatMetadata(StatUnit.Multiplier, 1f, float.PositiveInfinity, 1.5f),
                UnitStatKind.CooldownReduction        => new UnitStatMetadata(StatUnit.Percent, 0f, 0.9f, 0f),
                UnitStatKind.DamageDealtIncrease      => new UnitStatMetadata(StatUnit.Percent, 0f, float.PositiveInfinity, 0f),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "단위와 범위를 정의하지 않은 능력치다.")
            };
        }
    }
}
