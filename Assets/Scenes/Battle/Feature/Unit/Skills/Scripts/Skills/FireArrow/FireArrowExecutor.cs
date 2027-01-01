using Common.Data.Skills.SkillDefinitions;
using Scenes.Battle.Feature.Unit.Skills.Castables;
using Scenes.Battle.Feature.Units.Attackables;
using Scenes.Battle.Feature.Units.Attackers;
using Scenes.Battle.Feature.Units.Damage;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Infrastructure;
using UnityEngine;

namespace Scenes.Battle.Feature.Unit.Skills.Executables
{
    public class FireArrowExecutor : Executable
    {
        /// <summary>스킬 정의 데이터 (계수 조회용)</summary>
        private readonly SkillAsset _data;
        private readonly Attacker _attacker;
        private readonly Victim _victim;

        public FireArrowExecutor(Castable castable, SkillAsset data, Attacker attacker, Victim victim)
            : base(castable)
        {
            _data = data;
            _attacker = attacker;
            _victim = victim;
        }

        protected override void Executing()
        {
            var damageCoefficient = _data.Coefficients["damage"];
            float baseDamage = SkillCoefficientCalculator.Calculate(damageCoefficient, _attacker.Unit.StatSheet);

            float damage = CombatResolver.ResolveDamage(
                DamageInputReader.ReadSkill(_attacker.Unit.StatSheet, _victim.Unit.StatSheet, baseDamage),
                Random.value);

            _victim.Hit(new AttackContext(damage, _attacker, _victim));
            EndExecute();
        }

        protected override void EndExecuting()
        {
        }
    }
}
