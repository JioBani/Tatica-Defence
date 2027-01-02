using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Application;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.Synergies
{
    /// <summary>
    /// Unity 객체 없이 시너지 효과 하나를 시험하는 창구. 능력치와 체력은 실제 규칙으로 계산한다.
    /// 배치·배정으로 대상을 고르는 일과 시간 경과는 실제 연결부의 시험에서 확인한다.
    /// </summary>
    public sealed class FakeSynergyHost : ISynergyEffectHost
    {
        private readonly StatModifierSource _source = new StatModifierSource();
        private readonly UnitStatTable _stats;
        private readonly List<FakeSynergyUnit> _others = new List<FakeSynergyUnit>();

        /// <param name="stats">이 창구에서 만드는 모든 유닛의 능력치.</param>
        public FakeSynergyHost(UnitStatTable stats)
        {
            _stats = stats;
            Owner = new FakeSynergyUnit(new UnitSpawnId(1), stats);
            Key = new EffectKey("시험 시너지", Owner.Id);
        }

        public FakeSynergyUnit Owner { get; }

        public EffectKey Key { get; }

        public IUnitStats Stats => Owner.Stats;

        /// <summary>같은 시너지를 가진 소환수를 전장에 더한다.</summary>
        public FakeSynergyUnit AddHolder()
        {
            var holder = new FakeSynergyUnit(new UnitSpawnId(_others.Count + 2), _stats);
            _others.Add(holder);
            return holder;
        }

        public void SetModifier(UnitStatKind kind, StatModifierType type, float value)
        {
            Owner.Sheet.SetModifier(kind, _source, type, value);
        }

        public void RemoveModifiers()
        {
            Owner.Sheet.RemoveModifiers(_source);
        }

        public IReadOnlyList<ISynergyHolder> GetOtherHolders()
        {
            return _others.Where(unit => unit.IsOnField).ToArray();
        }

        public IEffectAction CreateAction(UnitSpawnId target, Action<IEffectTarget> execute, bool isIndependent = false)
        {
            FakeSynergyUnit unit = _others.Append(Owner).Single(each => each.Id.Equals(target));
            return new EffectAction(unit, execute, isIndependent);
        }

        private sealed class EffectAction : IEffectAction
        {
            private readonly FakeSynergyUnit _target;
            private readonly Action<IEffectTarget> _execute;

            public EffectAction(FakeSynergyUnit target, Action<IEffectTarget> execute, bool isIndependent)
            {
                _target = target;
                _execute = execute;
                IsIndependent = isIndependent;
            }

            public bool IsIndependent { get; }

            public bool HasValidTarget => _target.IsOnField;

            public void Execute()
            {
                _execute(_target);
            }
        }
    }

    /// <summary>효과를 받는 가짜 소환수. 받은 적중과 문구를 기록한다.</summary>
    public sealed class FakeSynergyUnit : ISynergyHolder, IEffectTarget
    {
        private readonly List<AttackHit> _hits = new List<AttackHit>();
        private readonly List<string> _messages = new List<string>();

        public FakeSynergyUnit(UnitSpawnId id, UnitStatTable stats)
        {
            Id = id;
            Sheet.Initialize(stats);
        }

        public UnitSpawnId Id { get; }

        public UnitStatSheet Sheet { get; } = new UnitStatSheet();

        public IUnitStats Stats => Sheet;

        /// <summary>false면 전장을 떠나 행동을 받지 않는다.</summary>
        public bool IsOnField { get; set; } = true;

        public IReadOnlyList<AttackHit> Hits => _hits;

        public IReadOnlyList<string> Messages => _messages;

        public void TakeHit(AttackHit hit)
        {
            _hits.Add(hit);
            Sheet.TakeDamage(hit.Damage);
        }

        public void Heal(float amount)
        {
            Sheet.Heal(amount);
        }

        public ITimedStatModifier ApplyTimedModifier(UnitStatKind kind, StatModifierType type, float value, float duration)
        {
            return new TimedModifier(Sheet, kind, type, value);
        }

        public void ShowMessage(string text, EffectMessageTone tone)
        {
            _messages.Add(text);
        }

        /// <summary>시간은 흐르지 않으며 Remove로만 걷힌다.</summary>
        private sealed class TimedModifier : ITimedStatModifier
        {
            private readonly StatModifierSource _source = new StatModifierSource();
            private readonly UnitStatSheet _sheet;
            private readonly UnitStatKind _kind;
            private readonly StatModifierType _type;

            public TimedModifier(UnitStatSheet sheet, UnitStatKind kind, StatModifierType type, float value)
            {
                _sheet = sheet;
                _kind = kind;
                _type = type;
                IsActive = true;
                ChangeValue(value);
            }

            public bool IsActive { get; private set; }

            public void Refresh(float duration)
            {
            }

            public void ChangeValue(float value)
            {
                _sheet.SetModifier(_kind, _source, _type, value);
            }

            public void Remove()
            {
                IsActive = false;
                _sheet.RemoveModifiers(_source);
            }
        }
    }
}
