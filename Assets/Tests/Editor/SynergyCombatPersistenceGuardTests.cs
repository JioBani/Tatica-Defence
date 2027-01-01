using NUnit.Framework;
using Scenes.Battle.Feature.Synergy;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tests.Editor
{
    /// <summary>
    /// 체크리스트 1·2: 전투 페이즈 중 시너지 재계산 불변식 판정 정확성.
    /// SynergyCombatPersistenceGuard 는 순수 C# — 씬·싱글톤 의존 없음.
    /// </summary>
    public class SynergyCombatPersistenceGuardTests
    {
        private SynergyCombatPersistenceGuard _guard;

        [SetUp]
        public void SetUp()
        {
            _guard = new SynergyCombatPersistenceGuard();
        }

        // TC-B-101: 전투 페이즈(Combat) → IsRecalculationForbidden = true.
        // 체크리스트 1(전투 중 시너지 지속 보장) + 체크리스트 2(명시화·검증):
        // 전투 페이즈에서 재계산 트리거가 도달하는 것은 불변식 위반이다.
        [Test]
        public void Test_TC101_IsRecalculationForbidden_CombatPhase_ReturnsTrue()
        {
            bool result = _guard.IsRecalculationForbidden(RoundPhase.Combat);

            Assert.That(result, Is.True,
                "전투 페이즈(Combat)에서 시너지 재계산은 불변식 위반 — IsRecalculationForbidden 이 true 여야 한다 " +
                "(체크리스트 1: 전투 중 시너지 지속 보장, 체크리스트 2: 명시화·검증).");
        }

        // TC-B-102: 비전투 페이즈 6종 → IsRecalculationForbidden = false (오탐 없음).
        // 체크리스트 2(명시화·검증): 판정기가 "전투 지속 구간"을 Combat 단일로 정의하고,
        // 정비·준비·종료·라운드패배·승리·패배에서는 재계산이 허용됨을 보장한다.
        [TestCase(RoundPhase.Maintenance, TestName = "정비(Maintenance): 재계산 허용")]
        [TestCase(RoundPhase.Ready, TestName = "전투 준비(Ready): 재계산 허용")]
        [TestCase(RoundPhase.End, TestName = "전투 종료(End): 재계산 허용")]
        [TestCase(RoundPhase.RoundLose, TestName = "라운드 실패(RoundLose): 재계산 허용")]
        [TestCase(RoundPhase.BattleWin, TestName = "전투 승리(BattleWin): 재계산 허용")]
        [TestCase(RoundPhase.BattleLose, TestName = "전투 패배(BattleLose): 재계산 허용")]
        public void Test_TC102_IsRecalculationForbidden_NonCombatPhase_ReturnsFalse(RoundPhase nonCombatPhase)
        {
            bool result = _guard.IsRecalculationForbidden(nonCombatPhase);

            Assert.That(result, Is.False,
                $"{nonCombatPhase} 페이즈에서 시너지 재계산은 허용 — IsRecalculationForbidden 이 false 여야 한다 " +
                "(오탐 없음: 전투 구간 밖 재계산 차단 금지).");
        }
    }
}
