using Scenes.Battle.Feature.Unit.Skills.Castables;
using Scenes.Battle.Feature.Units.Attackables;
using Scenes.Battle.Feature.Units.Attackers;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Infrastructure;
using UnityEngine;

namespace Scenes.Battle.Feature.Unit.Skills.Executables
{
    public class RangeAttackExecutor : Executable
    {
        private readonly Attacker _attacker;
        private readonly Victim _victim;

        public RangeAttackExecutor(Castable castable, Attacker attacker, Victim victim) : base(castable)
        {
            _attacker = attacker;
            _victim = victim;
        }

        protected override void Executing()
        {
            float damage = CombatResolver.ResolveDamage(
                DamageInputReader.ReadAttack(_attacker.Unit.StatSheet, _victim.Unit.StatSheet),
                Random.value);
            _victim.Hit(new AttackContext(damage, _attacker, _victim));
        }

        protected override void EndExecuting()
        {

        }
    }
}
