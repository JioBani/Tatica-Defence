using Tatica.Battle.Rounds.Domain.Contracts;

namespace Scenes.Battle.Feature.Synergy
{
    /// <summary>전투 페이즈 중 시너지 지속 불변식의 위반 여부를 판정한다.</summary>
    /// <remarks>
    /// 불변식: "전투 페이즈 동안 시너지 활성 티어는 정비에서 확정된 값으로 유지된다."
    /// 정상 흐름에서 배치·판매·합성은 정비 전용 게이팅이라 전투 중 재계산이 유발되지 않으므로,
    /// 전투 페이즈에서 재계산이 일어나는 것 자체가 불변식 위반이다. 판정만 수행하며 로깅·페이즈 조회는 호출자 책임.
    /// </remarks>
    public class SynergyCombatPersistenceGuard
    {
        /// <summary>주어진 현재 페이즈에서 시너지 재계산이 "전투 중 지속" 불변식 위반인지 판정한다.</summary>
        /// <param name="currentPhase">재계산이 유발된 시점의 라운드 페이즈.</param>
        public bool IsRecalculationForbidden(RoundPhase currentPhase)
        {
            return currentPhase == RoundPhase.Combat;
        }
    }
}
