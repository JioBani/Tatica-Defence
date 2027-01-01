namespace Tatica.Battle.Units.Domain.Contracts
{
    /// <summary>
    /// 수정자를 준 쪽을 구별하는 표. 효과마다 하나씩 만들고, 걷을 때 같은 객체를 넘긴다.
    /// 효과 대신 이 표만 보관하므로 유닛이 끝난 효과를 붙잡지 않는다.
    /// </summary>
    public sealed class StatModifierSource
    {
    }
}
