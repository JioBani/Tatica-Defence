using Common.Data.Skills;
using Common.Data.Skills.SkillDefinitions;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Skills.Infrastructure.Contracts;

namespace Tatica.Skills.FireArrow.Infrastructure
{
    /// <summary>불화살 한 발의 피해 처리. 기초 피해를 스킬 계수로 계산한다.</summary>
    public class FireArrowExecutor : SkillExecution
    {
        private readonly AttackStrike _strike;

        public FireArrowExecutor(SkillAsset data, AttackSource attacker, Victim victim)
        {
            SkillCoefficient damage = data.Coefficients["damage"];
            _strike = new AttackStrike(
                attacker, victim, stats => SkillCoefficientCalculator.Calculate(damage, stats));
        }

        protected override void Execute(bool isAttackerPresent)
        {
            _strike.Hit(isAttackerPresent);
        }
    }
}
