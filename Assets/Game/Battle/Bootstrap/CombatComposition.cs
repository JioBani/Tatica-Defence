using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.SummonTerminal.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared.Infrastructure;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>유닛이 싸우는 데 쓰는 스킬, 피해 계산, 투사체와 효과 반응을 조립한다.</summary>
    internal sealed class CombatComposition
    {
        private readonly ISkillFactory _skills;
        private readonly ICombatResolver _combat;
        private readonly IEffectReactionQueue _reactions;
        private readonly ProjectileGenerator _projectiles;
        private readonly TimerScheduler _timers;

        public CombatComposition(BattleSceneParts parts)
        {
            var rounds = parts.GetSingle<RoundCoordinator>();
            _skills = new SkillRegistry(BattleSkills.Registrations);
            _combat = new CombatResolver();
            _reactions = new EffectReactionQueue(() => rounds.CurrentBattle);
            _projectiles = parts.GetSingle<ProjectileGenerator>();
            _timers = parts.GetSingle<TimerScheduler>();

            _projectiles.SetDependencies(_combat);

            // 구현이 없는 스킬은 소환할 때가 아니라 전장을 시작하기 전에 드러낸다.
            var units = parts.GetSingle<UnitGenerator>();
            units.SetDependencies(_skills);
            units.ValidateSkills(parts.GetSingle<SummonCoordinator>().AppearUnits);
        }

        public void Provide(DependencyConnections connections)
        {
            connections.Provide<ISkillFactory>(_skills);
            connections.Provide<ICombatResolver>(_combat);
            connections.Provide<IEffectReactionQueue>(_reactions);
            connections.Provide<ProjectileGenerator>(_projectiles);
            connections.Provide<TimerScheduler>(_timers);
        }
    }
}
