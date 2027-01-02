using System;
using NUnit.Framework;
using Tatica.Battle.Settlement.Presentation;

namespace Tests.Editor
{
    public class BattleSettlementResultTests
    {
        // TC-001: 기본 ctor — 전투 정보·기본 보상 필드 보존 & HasFinalReward=false
        [TestCase(3, -1, 100, 50, TestName = "정규클리어_엑스트라미진행")]
        [TestCase(5, 2, 200, 80, TestName = "엑스트라진행")]
        [TestCase(0, -1, 0, 0, TestName = "최소값_경계")]
        public void Test_TC001_BasicCtor_PreservesFieldsAndHasFinalRewardFalse(
            int totalClearedRounds, int extraOrdinalReached, int baseMana, int baseExperience)
        {
            var data = new BattleSettlementResult(totalClearedRounds, extraOrdinalReached, baseMana, baseExperience);

            Assert.That(data.TotalClearedRounds, Is.EqualTo(totalClearedRounds));
            Assert.That(data.ExtraOrdinalReached, Is.EqualTo(extraOrdinalReached));
            Assert.That(data.BaseMana, Is.EqualTo(baseMana));
            Assert.That(data.BaseExperience, Is.EqualTo(baseExperience));
            Assert.That(data.HasFinalReward, Is.False);
        }

        // TC-002: 완전 ctor — 배수·최종 포함 전체 필드 보존 & HasFinalReward=true
        [Test]
        public void Test_TC002_FullCtor_PreservesAllFieldsAndHasFinalRewardTrue()
        {
            int totalClearedRounds = 4;
            int extraOrdinalReached = 1;
            int baseMana = 100;
            int baseExperience = 50;
            float multiplier = 1.5f;
            int finalMana = 150;
            int finalExperience = 75;

            var data = new BattleSettlementResult(totalClearedRounds, extraOrdinalReached, baseMana, baseExperience,
                multiplier, finalMana, finalExperience);

            Assert.That(data.TotalClearedRounds, Is.EqualTo(totalClearedRounds));
            Assert.That(data.ExtraOrdinalReached, Is.EqualTo(extraOrdinalReached));
            Assert.That(data.BaseMana, Is.EqualTo(baseMana));
            Assert.That(data.BaseExperience, Is.EqualTo(baseExperience));
            Assert.That(data.HasFinalReward, Is.True);
            Assert.That(data.ExtraRewardMultiplier, Is.EqualTo(multiplier).Within(0.001f));
            Assert.That(data.FinalMana, Is.EqualTo(finalMana));
            Assert.That(data.FinalExperience, Is.EqualTo(finalExperience));
        }

        // TC-003: totalClearedRounds < 0 → ArgumentOutOfRangeException
        [Test]
        public void Test_TC003_NegativeTotalClearedRounds_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BattleSettlementResult(-1, -1, 100, 50));
        }

        // TC-004: baseMana < 0 → ArgumentOutOfRangeException
        [Test]
        public void Test_TC004_NegativeBaseMana_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BattleSettlementResult(3, -1, -1, 50));
        }

        // TC-005: baseExperience < 0 → ArgumentOutOfRangeException
        [Test]
        public void Test_TC005_NegativeBaseExperience_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BattleSettlementResult(3, -1, 100, -1));
        }

        // TC-006: 완전 ctor, extraOrdinalReached < 0 → ArgumentOutOfRangeException
        [Test]
        public void Test_TC006_FullCtor_NegativeExtraOrdinal_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BattleSettlementResult(3, -1, 100, 50, 1.5f, 150, 75));
        }

        // TC-007: 완전 ctor, extraRewardMultiplier 비정상(0·음수·NaN·Inf) → ArgumentOutOfRangeException
        [TestCase(0f, TestName = "배수_0")]
        [TestCase(-1f, TestName = "배수_음수")]
        [TestCase(float.NaN, TestName = "배수_NaN")]
        [TestCase(float.PositiveInfinity, TestName = "배수_양의무한대")]
        [TestCase(float.NegativeInfinity, TestName = "배수_음의무한대")]
        public void Test_TC007_FullCtor_InvalidMultiplier_ThrowsArgumentOutOfRange(float invalidMultiplier)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BattleSettlementResult(3, 0, 100, 50, invalidMultiplier, 150, 75));
        }

        // TC-008: 완전 ctor, finalMana < 0 → ArgumentOutOfRangeException
        [Test]
        public void Test_TC008_FullCtor_NegativeFinalMana_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BattleSettlementResult(3, 0, 100, 50, 1.5f, -1, 75));
        }

        // TC-009: 완전 ctor, finalExperience < 0 → ArgumentOutOfRangeException
        [Test]
        public void Test_TC009_FullCtor_NegativeFinalExperience_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BattleSettlementResult(3, 0, 100, 50, 1.5f, 150, -1));
        }
    }
}
