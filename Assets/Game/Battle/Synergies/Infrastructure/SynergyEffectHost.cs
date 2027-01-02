using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Effects.Infrastructure;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>시너지 효과 하나가 걸린 유닛과 전장의 소환수를 순수 효과 구현에 연결한다.</summary>
    public sealed class SynergyEffectHost : ISynergyEffectHost
    {
        private readonly StatModifierSource _modifierSource = new();
        private readonly SynergyAsset _synergy;
        private readonly StatusEffectAsset _definition;
        private readonly Unit _unit;
        private readonly SpawnedUnits _units;
        private readonly SummonedUnitRoster _roster;
        private readonly BubbleMessageSpawner _messages;

        /// <param name="definition">이 효과가 다른 유닛에 남기는 상태 효과의 표시 정보.</param>
        /// <param name="roster">같은 시너지를 가진 소환수를 찾는 명단.</param>
        /// <param name="messages">효과 문구를 띄울 곳. 화면이 없으면 null이고 문구를 표시하지 않는다.</param>
        public SynergyEffectHost(
            SynergyAsset synergy, StatusEffectAsset definition, Unit unit,
            SpawnedUnits units, SummonedUnitRoster roster, BubbleMessageSpawner messages)
        {
            _messages = messages;
            _synergy = synergy;
            _definition = definition;
            _unit = unit;
            _units = units;
            _roster = roster;
            Key = new EffectKey($"Synergy/{(int)synergy.Id}", unit.SpawnId);
        }

        public EffectKey Key { get; }

        public IUnitStats Stats => _unit.Stats;

        public void SetModifier(UnitStatKind kind, StatModifierType type, float value)
        {
            _unit.SetStatModifier(kind, _modifierSource, type, value);
        }

        public void RemoveModifiers()
        {
            _unit.RemoveStatModifiers(_modifierSource);
        }

        /// <summary>시너지는 판마다 배정하므로 유닛 에셋이 아닌 소환수의 배정을 본다.</summary>
        public IReadOnlyList<ISynergyHolder> GetOtherHolders()
        {
            if (_roster == null)
            {
                throw new InvalidOperationException($"시너지 '{_synergy.DisplayName}'의 보유 소환수를 찾을 명단이 없다.");
            }

            return _roster.GetDeployedUnits()
                .Where(unit => !ReferenceEquals(unit, _unit) && unit.HasSynergy(_synergy))
                .Select(unit => new Holder(unit))
                .ToArray();
        }

        public IEffectAction CreateAction(UnitSpawnId target, Action<IEffectTarget> execute, bool isIndependent = false)
        {
            return new UnitEffectAction(_units, _messages, _definition, target, execute, isIndependent);
        }

        private sealed class Holder : ISynergyHolder
        {
            public Holder(Unit unit)
            {
                Id = unit.SpawnId;
                Stats = unit.Stats;
            }

            public UnitSpawnId Id { get; }

            public IUnitStats Stats { get; }
        }
    }
}
