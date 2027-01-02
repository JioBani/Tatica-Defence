using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>효과의 행동을 받는 유닛. 행동을 실행하는 동안에만 쓰고 보관하지 않는다.</summary>
    public interface IEffectTarget : IEffectMessageView
    {
        /// <summary>계산을 마친 피해를 입히고, 공격자가 아직 전장에 있으면 적중을 알린다.</summary>
        void TakeHit(AttackHit hit);

        void Heal(float amount);

        /// <summary>정한 시간이 지나거나 대상이 전장을 떠나면 걷히는 수정을 준다.</summary>
        /// <param name="duration">유지할 시간(초).</param>
        ITimedStatModifier ApplyTimedModifier(UnitStatKind kind, StatModifierType type, float value, float duration);
    }
}
