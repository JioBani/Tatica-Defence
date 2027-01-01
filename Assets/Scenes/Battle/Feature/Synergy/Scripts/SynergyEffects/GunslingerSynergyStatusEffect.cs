// ─────────────────────────────────────────────
// GunslingerSynergyStatusEffect: 총잡이 시너지 SSE.
// 공격력 % 버프 + IOnAttackHitHook으로 적중 4회마다 추가 물리 피해.
// ─────────────────────────────────────────────
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Common.Scripts.BubbleMessage;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;
using UnityEngine;

namespace Scenes.Battle.Feature.Synergy.SynergyEffects
{
    /// <summary>
    /// 총잡이 시너지 효과. 공격력 % 버프를 적용하고, 적중 4회마다 추가 물리 피해를 입힌다.
    /// 기본 공격, 스킬과 다른 효과의 추가 피해를 모두 세고 이 효과가 준 추가 피해만 세지 않는다.
    /// </summary>
    public class GunslingerSynergyStatusEffect
        : SynergyStatusEffect<SynergyStatusEffectContext>, IOnAttackHitHook
    {
        private const string AttackPercentKey = "attackPercent";
        private const string ExtraDamageKey = "extraDamage";
        private const int HitsPerProc = 4;

        private readonly StatModifierSource _modifierSource = new();

        private float _attackPercent;
        private float _extraDamage;
        private int _attackCount;

        public GunslingerSynergyStatusEffect(StatusEffectAsset definition) : base(definition) { }

        protected override void OnSynergyActivated(SynergyTier tier)
        {
            CacheTierValues(tier);
            _attackCount = 0;
            ApplyModifier();
        }

        protected override void OnSynergyTierChanged(SynergyTier newTier)
        {
            CacheTierValues(newTier);
            ApplyModifier();
        }

        protected override void OnSynergyDeactivated()
        {
            SynergyContext.Unit.StatSheet.RemoveModifiers(_modifierSource);
        }

        // ── IOnAttackHitHook ──

        /// <summary>적중을 세고 4회마다 그 대상에게 줄 추가 피해를 요청한다. 자기 추가 피해는 반응 대기열이 알리지 않는다.</summary>
        public void React(AttackContext context, IEffectRequests requests)
        {
            if (IsActive)
            {
                _attackCount++;
                if (_attackCount >= HitsPerProc)
                {
                    _attackCount = 0;
                    float damage = _extraDamage;
                    requests.Add(new UnitEffectAction(context.Victim.Unit, () => DealExtraDamage(context, damage)));
                }
            }
        }

        // ── 내부 로직 ──

        private void DealExtraDamage(AttackContext cause, float damage)
        {
            AttackTarget victim = cause.Victim;
            var hit = new AttackHit(cause.Hit.Attacker, cause.Hit.Target, damage, AttackCause.ExtraDamage, Key);
            victim.Hit(new AttackContext(hit, cause.Attacker, victim));

            BubbleMessageSpawner.Instance?.SpawnAtWorld(
                $"{damage:F0}!",
                victim.transform.position,
                new BubbleMessageParams(color: Color.yellow));
        }

        /// <summary>공격력에 % 수정자를 적용한다.</summary>
        private void ApplyModifier()
        {
            SynergyContext.Unit.StatSheet.SetModifier(
                UnitStatKind.Attack, _modifierSource, StatModifierType.Percent, _attackPercent);
        }

        /// <summary>티어 상수를 캐싱한다.</summary>
        private void CacheTierValues(SynergyTier tier)
        {
            _attackPercent = tier.Get(AttackPercentKey) ?? 0f;
            _extraDamage = tier.Get(ExtraDamageKey) ?? 0f;
        }
    }
}
