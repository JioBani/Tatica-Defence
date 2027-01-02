using System;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Battle.Units.Application.Contracts
{
    /// <summary>유닛의 성급, 능력치와 체력을 읽는 창구. 변경은 IUnitStatSheet의 행동으로만 한다.</summary>
    public interface IUnitStats
    {
        int Star { get; }

        int Reinforcement { get; }

        IUnitHealth Health { get; }

        IUnitStat MaxHealth { get; }

        IUnitStat Attack { get; }

        IUnitStat Defense { get; }

        IUnitStat AttackSpeed { get; }

        IUnitStat AttackRange { get; }

        IUnitStat MoveSpeed { get; }

        IUnitStat CriticalChance { get; }

        IUnitStat CriticalDamageMultiplier { get; }

        IUnitStat CooldownReduction { get; }

        IUnitStat DamageDealtIncrease { get; }

        /// <summary>승급과 강화를 알린다. 능력치와 체력 변경을 모두 알린 뒤에 온다. 초기화는 알리지 않는다.</summary>
        event Action<GradeChangedInfo> OnGradeChanged;

        /// <summary>정의하지 않은 종류면 예외를 던진다.</summary>
        IUnitStat Get(UnitStatKind kind);
    }
}
