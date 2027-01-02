using System;

namespace Tatica.Content.Units
{
    /// <summary>한 유닛 종류의 출전 구성. 능력치와 스킬은 각 에셋이 만드는 UnitStatTable과 SkillDefinition으로 읽는다.</summary>
    public sealed class UnitLoadoutDefinition
    {
        public UnitLoadoutDefinition(int id, UnitDefinition unit, UnitPrices prices)
        {
            Id = id;
            Unit = unit ?? throw new ArgumentNullException(nameof(unit));
            Prices = prices ?? throw new ArgumentNullException(nameof(prices));
        }

        public int Id { get; }

        public UnitDefinition Unit { get; }

        public UnitPrices Prices { get; }
    }
}
