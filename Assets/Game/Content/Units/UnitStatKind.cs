namespace Tatica.Content.Units
{
    /// <summary>
    /// 능력치 종류. 스킬 에셋이 번호로 저장하므로 번호를 바꾸거나 빈 번호를 다시 쓰지 않는다.
    /// 2, 4, 11, 13은 없앤 종류가 쓰던 번호다.
    /// </summary>
    public enum UnitStatKind
    {
        MaxHealth = 0,
        Attack = 1,
        Defense = 3,
        AttackSpeed = 5,
        AttackRange = 6,
        MoveSpeed = 7,
        CriticalChance = 8,
        CriticalDamageMultiplier = 9,
        CooldownReduction = 10,
        DamageDealtIncrease = 12,
    }
}
