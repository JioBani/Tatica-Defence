using System;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Effects.Infrastructure;
using Tatica.Content.Units;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>효과가 요청한 행동을 실제 유닛의 피해, 회복, 상태 효과와 말풍선으로 옮긴다.</summary>
    public sealed class UnitEffectTarget : IEffectTarget
    {
        private readonly Unit _unit;
        private readonly SpawnedUnits _units;
        private readonly BubbleMessageSpawner _messages;
        private readonly StatusEffectAsset _definition;

        /// <param name="units">적중을 알릴 공격자를 찾는 곳.</param>
        /// <param name="messages">문구를 띄울 곳. 화면이 없으면 null이고 문구를 표시하지 않는다.</param>
        /// <param name="definition">이 유닛에 남길 상태 효과의 표시 정보.</param>
        public UnitEffectTarget(Unit unit, SpawnedUnits units, BubbleMessageSpawner messages, StatusEffectAsset definition)
        {
            _unit = unit;
            _units = units;
            _messages = messages;
            _definition = definition;
        }

        public void TakeHit(AttackHit hit)
        {
            AttackTarget victim = _unit.GetComponentInChildren<AttackTarget>(true);
            if (victim == null)
            {
                throw new InvalidOperationException($"'{_unit.name}'에 피해를 받을 AttackTarget이 없다.");
            }

            // 공격자가 먼저 전장을 떠났으면 피해만 주고 적중은 알리지 않는다.
            Unit attacker = _units.Find(hit.Attacker);
            AttackSource source = attacker != null ? attacker.GetComponentInChildren<AttackSource>(true) : null;
            victim.Hit(new AttackContext(hit, source, victim));
        }

        public void Heal(float amount)
        {
            _unit.Heal(amount);
        }

        public ITimedStatModifier ApplyTimedModifier(UnitStatKind kind, StatModifierType type, float value, float duration)
        {
            var modifier = new TimedStatModifier(_definition, _unit, kind, type, value, duration);
            _unit.StatusEffectController.Apply(modifier, new StatusEffectContext());
            return modifier;
        }

        public void ShowMessage(string text, EffectMessageTone tone)
        {
            if (_messages != null)
            {
                _messages.SpawnAtWorld(text, _unit.transform.position, new BubbleMessageParams(color: GetColor(tone)));
            }
        }

        private static Color GetColor(EffectMessageTone tone)
        {
            switch (tone)
            {
                case EffectMessageTone.Damage:
                    return Color.yellow;
                case EffectMessageTone.Heal:
                    return Color.green;
                default:
                    throw new ArgumentOutOfRangeException(nameof(tone), tone, "색을 정하지 않은 문구다.");
            }
        }
    }
}
