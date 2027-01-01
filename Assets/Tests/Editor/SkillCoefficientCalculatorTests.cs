using Common.Data.Skills;
using NUnit.Framework;
using Tatica.Battle.Skills.Infrastructure.Contracts;
using Tatica.Battle.Units.Application;
using Tatica.Content.Units;
using Tatica.Tests.Editor.Battle.Units;

namespace Tests.Editor
{
    public class SkillCoefficientCalculatorTests
    {
        private UnitStatSheet _statSheet;

        [SetUp]
        public void SetUp()
        {
            _statSheet = new UnitStatSheet();
            _statSheet.Initialize(TestStatTables.Create(
                (UnitStatKind.Attack, 100f), (UnitStatKind.MaxHealth, 50f), (UnitStatKind.AttackSpeed, 1.2f)));
        }

        [Test]
        public void BaseValueOnly_NullScalings_ReturnsBaseValue()
        {
            // scalings가 null이면 baseValue만 반환
            var coefficient = new SkillCoefficient { baseValue = 30f, scalings = null };

            float result = SkillCoefficientCalculator.Calculate(coefficient, _statSheet);

            Assert.AreEqual(30f, result);
        }

        [Test]
        public void BaseValueOnly_EmptyScalings_ReturnsBaseValue()
        {
            // scalings가 빈 배열이면 baseValue만 반환
            var coefficient = new SkillCoefficient
            {
                baseValue = 50f,
                scalings = new StatScaling[0]
            };

            float result = SkillCoefficientCalculator.Calculate(coefficient, _statSheet);

            Assert.AreEqual(50f, result);
        }

        [Test]
        public void SingleScaling_AddsStatTimesCoefficient()
        {
            // 50 + (100 * 1.5) = 200
            var coefficient = new SkillCoefficient
            {
                baseValue = 50f,
                scalings = new[]
                {
                    new StatScaling { statKind = UnitStatKind.Attack, coefficient = 1.5f }
                }
            };

            float result = SkillCoefficientCalculator.Calculate(coefficient, _statSheet);

            Assert.AreEqual(200f, result);
        }

        [Test]
        public void MultipleScalings_SumsAll()
        {
            // 10 + (Attack 100 * 1.0) + (MaxHealth 50 * 0.5) = 10 + 100 + 25 = 135
            var coefficient = new SkillCoefficient
            {
                baseValue = 10f,
                scalings = new[]
                {
                    new StatScaling { statKind = UnitStatKind.Attack, coefficient = 1.0f },
                    new StatScaling { statKind = UnitStatKind.MaxHealth, coefficient = 0.5f }
                }
            };

            float result = SkillCoefficientCalculator.Calculate(coefficient, _statSheet);

            Assert.AreEqual(135f, result);
        }

        [Test]
        public void InvalidStatKind_Throws()
        {
            // 결번(2)을 가리키는 스킬이 피해가 줄어든 채로 나가지 않게 한다.
            var coefficient = new SkillCoefficient
            {
                baseValue = 20f,
                scalings = new[]
                {
                    new StatScaling { statKind = (UnitStatKind)2,coefficient = 5.0f },
                    new StatScaling { statKind = UnitStatKind.Attack, coefficient = 2.0f }
                }
            };

            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => SkillCoefficientCalculator.Calculate(coefficient, _statSheet));
        }
    }
}
