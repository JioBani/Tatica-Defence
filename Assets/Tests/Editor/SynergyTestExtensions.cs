using System.Reflection;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Infrastructure;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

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

        /// <summary>피해가 없는 적중 한 번을 실제 반응 순서로 효과에 알린다. 효과가 준 추가 피해는 다시 알리지 않는다.</summary>
        public static void PublishHit(this EffectReactionQueue reactions, AttackTarget victim, IOnAttackHitHook effect)
        {
            var hit = new AttackHit(UnitSpawnId.None, victim.Unit.SpawnId, 0f, AttackCause.BasicAttack);
            reactions.Publish<AttackContext>(new[] { effect }, new AttackContext(hit, null, victim));
        }
    }
}
