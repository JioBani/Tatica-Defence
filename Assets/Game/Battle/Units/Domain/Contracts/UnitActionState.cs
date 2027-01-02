namespace Tatica.Battle.Units.Domain.Contracts
{
    /// <summary>
    /// 유닛의 행동 상태. 프리팹에 숫자로 저장되므로 기존 값을 바꾸지 않는다.
    /// 애니메이터와 QA가 이름으로 찾으므로 이름을 바꿀 때는 애니메이터 상태와 QA 명세도 함께 바꾼다.
    /// </summary>
    public enum UnitActionState
    {
        Idle = 0,
        Move = 1,
        Attack = 2,
        Downed = 3,

        /// <summary>전투 종료 후 결과 표시 중 정지 상태. 다운 외형/HP바를 유지한다.</summary>
        Freeze = 4,

        /// <summary>정비 중 대기 상태. 무적이며 HP 회복 후 다음 전투를 준비한다.</summary>
        Waiting = 5,
    }
}
