using NUnit.Framework;
using Scenes.Battle.Feature.Events.RoundEvents;

namespace Tests.Editor
{
    public class OnMissionCompletedEventDtoTests
    {
        // TC-001 (Req-177 확정 보상 스냅샷): ctor 인자가 ConfirmedMana·ConfirmedExperience에 정확히 저장된다
        [TestCase(100, 50, TestName = "일반_보상값")]
        [TestCase(0, 0, TestName = "보상_0_경계값")]
        [TestCase(500, 200, TestName = "비대칭_보상값")]
        public void Test_TC001_Ctor_PreservesConfirmedRewardSnapshot(
            int confirmedMana, int confirmedExperience)
        {
            var dto = new OnMissionCompletedEventDto(confirmedMana, confirmedExperience);

            Assert.That(dto.ConfirmedMana, Is.EqualTo(confirmedMana),
                "ConfirmedMana가 ctor 인자와 일치해야 한다");
            Assert.That(dto.ConfirmedExperience, Is.EqualTo(confirmedExperience),
                "ConfirmedExperience가 ctor 인자와 일치해야 한다");
        }

        // TC-002 (Req-177 인자 독립성): mana≠experience일 때 두 값이 뒤바뀌지 않고 독립 저장된다
        [Test]
        public void Test_TC002_Ctor_ManaAndExperienceAreStoredIndependently()
        {
            const int confirmedMana = 300;
            const int confirmedExperience = 150;

            var dto = new OnMissionCompletedEventDto(confirmedMana, confirmedExperience);

            Assert.That(dto.ConfirmedMana, Is.EqualTo(confirmedMana),
                "ConfirmedMana가 confirmedExperience 값과 혼동되어서는 안 된다");
            Assert.That(dto.ConfirmedExperience, Is.EqualTo(confirmedExperience),
                "ConfirmedExperience가 confirmedMana 값과 혼동되어서는 안 된다");
        }
    }
}
