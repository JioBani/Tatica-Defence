using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Skills.Infrastructure;
using Tatica.Battle.Units.Infrastructure;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>풀이 새로 만든 객체에 이 전장의 구현을 연결한다. 풀은 객체마다 Awake보다 먼저 한 번 부른다.</summary>
    internal sealed class PooledObjectConnection
    {
        private readonly RoundCoordinator _rounds;
        private readonly TimerScheduler _timers;
        private readonly ISkillFactory _skills;
        private readonly BubbleMessageSpawner _messages;
        private readonly IEffectReactionQueue _reactions;
        private readonly ProjectileGenerator _projectiles;
        private readonly ICombatResolver _combat;
        private readonly EventBus _events;

        public PooledObjectConnection(
            RoundCoordinator rounds, TimerScheduler timers, ISkillFactory skills, BubbleMessageSpawner messages,
            IEffectReactionQueue reactions, ProjectileGenerator projectiles, ICombatResolver combat, EventBus events)
        {
            _rounds = rounds;
            _timers = timers;
            _skills = skills;
            _messages = messages;
            _reactions = reactions;
            _projectiles = projectiles;
            _combat = combat;
            _events = events;
        }

        public void Connect(GameObject created)
        {
            foreach (ActionStateController target in created.GetComponentsInChildren<ActionStateController>(true))
            {
                target.SetDependencies(_rounds);
            }
            foreach (SkillCaster target in created.GetComponentsInChildren<SkillCaster>(true))
            {
                target.SetDependencies(_timers, _skills, _rounds, _messages);
            }
            foreach (IEffectReactionReceiver target in created.GetComponentsInChildren<IEffectReactionReceiver>(true))
            {
                target.SetDependencies(_reactions);
            }
            foreach (Attacker target in created.GetComponentsInChildren<Attacker>(true))
            {
                target.SetDependencies(_projectiles, _combat);
            }
            foreach (SummonedUnit target in created.GetComponentsInChildren<SummonedUnit>(true))
            {
                target.SetDependencies(_events);
            }
            foreach (Summoner target in created.GetComponentsInChildren<Summoner>(true))
            {
                target.SetDependencies(_events);
            }
            foreach (Invader target in created.GetComponentsInChildren<Invader>(true))
            {
                target.SetDependencies(_events);
            }
            foreach (Selectable2D target in created.GetComponentsInChildren<Selectable2D>(true))
            {
                target.SetDependencies(_events);
            }
        }
    }
}
