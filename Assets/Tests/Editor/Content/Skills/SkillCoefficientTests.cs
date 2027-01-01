using System;
using NUnit.Framework;
using Tatica.Content.Skills;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Content.Skills
{
    public class SkillCoefficientTests
    {
        [Test]
        public void Evaluate_NoScaling_ReturnsBaseValue()
        {
            var coefficient = new SkillCoefficient(50f, Array.Empty<StatScaling>());

            Assert.That(coefficient.Evaluate(ReadStat), Is.EqualTo(50f));
        }

        [Test]
        public void Evaluate_SingleScaling_AddsStatTimesRatio()
        {
            var coefficient = new SkillCoefficient(50f, new[] { new StatScaling(UnitStatKind.Attack, 1.5f) });

            Assert.That(coefficient.Evaluate(ReadStat), Is.EqualTo(200f));
        }

        [Test]
        public void Evaluate_MultipleScalings_SumsAll()
        {
            var coefficient = new SkillCoefficient(10f, new[]
            {
                new StatScaling(UnitStatKind.Attack, 1f), new StatScaling(UnitStatKind.MaxHealth, 0.5f),
            });

            Assert.That(coefficient.Evaluate(ReadStat), Is.EqualTo(135f));
        }

        [Test]
        public void Create_SourceChangedLater_KeepsCopiedScalings()
        {
            var source = new[] { new StatScaling(UnitStatKind.Attack, 1f) };
            var coefficient = new SkillCoefficient(0f, source);

            source[0] = new StatScaling(UnitStatKind.Attack, 2f);

            Assert.That(coefficient.Evaluate(ReadStat), Is.EqualTo(100f));
        }

        [Test]
        public void CreateScaling_UndefinedStatKind_Throws()
        {
            // 없앤 번호(2)를 가리키는 스킬이 피해가 줄어든 채로 나가지 않게 한다.
            Assert.That(() => new StatScaling((UnitStatKind)2, 5f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        private static float ReadStat(UnitStatKind kind)
        {
            return kind == UnitStatKind.Attack ? 100f : 50f;
        }
    }
}
