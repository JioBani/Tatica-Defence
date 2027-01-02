namespace Tatica.Battle.Units.Domain.Contracts
{
    public enum StatModifierType
    {
        /// <summary>기준값에 더한다.</summary>
        Flat,

        /// <summary>고정값을 더한 뒤 적용하는 비율. 0.25면 25% 늘린다.</summary>
        Percent,
    }
}
