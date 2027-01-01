using System.Reflection;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies;

namespace Tests.Editor
{
    /// <summary>씬 없이 시너지를 시험할 때 쓰는 사전 조건 설정.</summary>
    public static class SynergyTestExtensions
    {
        /// <summary>실제 판정 규칙으로 계산한 상태를 보여 준다. 배치를 거치지 않고 티어 변화만 시험할 때 쓴다.</summary>
        public static void Recalculate(this SynergyActivation activation, int count)
        {
            var state = new SynergyState(activation.Definition.CreateDefinition());
            state.Recalculate(count);
            ((ISynergyStateView)activation).Show(state);
        }

        /// <summary>풀에서 꺼낸 것처럼 스폰 번호를 준다.</summary>
        public static void AssignSpawnId(this Unit unit, long value)
        {
            PropertyInfo property = typeof(Unit).GetProperty(nameof(Unit.SpawnId));
            property.SetValue(unit, new UnitSpawnId(value));
        }

        /// <summary>전장과 같은 등록 목록에서 동작 키로 구현을 찾는다.</summary>
        public static ISynergyBehavior CreateBehavior(string behaviorId)
        {
            var definition = new SynergyDefinition(1, "시험 시너지", behaviorId, new[] { 1 });
            return new SynergyRegistry(BattleSynergies.Registrations).Create(definition);
        }

        /// <summary>등록된 구현으로 유닛 하나의 효과를 만든다. 아직 걸지는 않는다.</summary>
        /// <param name="units">효과가 가리킬 다른 유닛. 이 유닛에게만 작용하는 효과면 생략한다.</param>
        public static SynergyStatusEffect CreateEffect(
            this SynergyActivation activation, string behaviorId, Unit unit, bool isHolder = true,
            SpawnedUnits units = null, SummonedUnitRoster roster = null)
        {
            var host = new SynergyEffectHost(
                activation.Definition, definition: null, unit, units ?? new SpawnedUnits(), roster);
            bool isCreated = CreateBehavior(behaviorId).TryCreateEffect(host, isHolder, out ISynergyEffect effect);
            NUnit.Framework.Assert.That(isCreated, $"'{behaviorId}'가 효과를 만들지 않았다.");
            return new SynergyStatusEffect(null, activation, effect);
        }

        /// <summary>등록된 구현으로 컨트롤러를 만든다. 다른 유닛을 찾는 효과는 시험할 수 없다.</summary>
        public static SynergyController CreateController(this SynergyActivation activation, string behaviorId)
        {
            return new SynergyController(activation, CreateBehavior(behaviorId), new SpawnedUnits(), roster: null);
        }

        /// <summary>피해가 없는 적중 한 번을 실제 반응 순서로 효과에 알린다. 효과가 준 추가 피해는 다시 알리지 않는다.</summary>
        public static void PublishHit(this EffectReactionQueue reactions, AttackTarget victim, SynergyStatusEffect effect)
        {
            var hit = new AttackHit(UnitSpawnId.None, victim.Unit.SpawnId, 0f, AttackCause.BasicAttack);
            reactions.Publish<AttackHit>(new[] { effect.FindReaction<AttackHit>() }, hit);
        }
    }
}
