using System;
using NUnit.Framework;
using Tatica.Battle.Settlement.Presentation;

namespace Tests.Editor
{
    public class BattleSettlementAssemblerTests
    {
        private BattleSettlementAssembler _assembler;

        [SetUp]
        public void SetUp()
        {
            _assembler = new BattleSettlementAssembler();
        }

        // TC-010: finalReward=null → clearedRounds→TotalClearedRounds, currentExtraOrdinal→ExtraOrdinalReached, HasFinalReward=false
        [Test]
        public void Test_TC010_Assemble_NoFinalReward_MapsCombatInfoAndHasFinalRewardFalse()
        {
            int clearedRounds = 3;
            int currentExtraOrdinal = -1;
            int baseMana = 100;
            int baseExperience = 50;

            BattleSettlementResult result = _assembler.Assemble(clearedRounds, currentExtraOrdinal, baseMana, baseExperience, null);

            Assert.That(result.TotalClearedRounds, Is.EqualTo(clearedRounds));
            Assert.That(result.ExtraOrdinalReached, Is.EqualTo(currentExtraOrdinal));
            Assert.That(result.BaseMana, Is.EqualTo(baseMana));
            Assert.That(result.BaseExperience, Is.EqualTo(baseExperience));
            Assert.That(result.HasFinalReward, Is.False);
        }

        // TC-011: finalReward=non-null → HasFinalReward=true, 배수·최종 필드 매핑
        [Test]
        public void Test_TC011_Assemble_WithFinalReward_MapsAllFieldsAndHasFinalRewardTrue()
        {
            int clearedRounds = 4;
            int currentExtraOrdinal = 1;
            int baseMana = 100;
            int baseExperience = 50;
            var finalReward = new ExtraFinalReward(1.5f, 150, 75);

            BattleSettlementResult result = _assembler.Assemble(clearedRounds, currentExtraOrdinal, baseMana, baseExperience, finalReward);

            Assert.That(result.TotalClearedRounds, Is.EqualTo(clearedRounds));
            Assert.That(result.ExtraOrdinalReached, Is.EqualTo(currentExtraOrdinal));
            Assert.That(result.HasFinalReward, Is.True);
            Assert.That(result.ExtraRewardMultiplier, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(result.FinalMana, Is.EqualTo(150));
            Assert.That(result.FinalExperience, Is.EqualTo(75));
        }

        // TC-012: 엑스트라 미진행(currentExtraOrdinal<0), finalReward=null → ExtraOrdinalReached<0, HasFinalReward=false
        [Test]
        public void Test_TC012_Assemble_NoExtraProgress_ExtraOrdinalNegativeAndNoFinalReward()
        {
            int clearedRounds = 2;
            int noExtraOrdinal = -1;

            BattleSettlementResult result = _assembler.Assemble(clearedRounds, noExtraOrdinal, 100, 50, null);

            Assert.That(result.ExtraOrdinalReached, Is.LessThan(0));
            Assert.That(result.HasFinalReward, Is.False);
        }

        // TC-013: 엑스트라 미진행(currentExtraOrdinal<0) + finalReward≠null → ArgumentOutOfRangeException (DTO 불변식 위반)
        [Test]
        public void Test_TC013_Assemble_NoExtraProgressButFinalRewardGiven_ThrowsArgumentOutOfRange()
        {
            int noExtraOrdinal = -1;
            var finalReward = new ExtraFinalReward(1.5f, 150, 75);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _assembler.Assemble(3, noExtraOrdinal, 100, 50, finalReward));
        }
    }
}
