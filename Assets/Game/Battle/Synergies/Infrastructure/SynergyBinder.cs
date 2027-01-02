using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>소환수의 배치와 제거를 시너지 판정에 전달하고, 판정 결과를 시너지별 동작과 화면 상태에 반영한다.</summary>
    public sealed class SynergyBinder : ISynergyHost, IDisposable
    {
        private readonly Dictionary<SynergyAsset, SynergyDefinition> _definitions = new();
        private readonly Dictionary<SynergyDefinition, SynergyController> _controllers = new();
        private readonly Dictionary<UnitSpawnId, SummonedUnit> _deployed = new();
        private readonly ISynergySession _session;
        private readonly EventBus _events;
        private readonly IDisposable _placementSubscription;
        private readonly IDisposable _unitSubscription;

        public SynergyBinder(IEnumerable<SynergyController> controllers, ISynergyFactory factory, EventBus events)
        {
            _events = events;
            foreach (SynergyController controller in controllers)
            {
                SynergyDefinition definition = controller.Activation.Definition.CreateDefinition();
                _definitions.Add(controller.Activation.Definition, definition);
                _controllers.Add(definition, controller);
            }

            _session = factory.CreateSession(_controllers.Keys, this);
            _placementSubscription = _events.Subscribe<SummonedUnitPlacementChanged>(HandlePlacementChanged);
            _unitSubscription = _events.Subscribe<SummonedUnitRosterChanged>(HandleSummonedUnitChanged);
        }

        public void Dispose()
        {
            _placementSubscription.Dispose();
            _unitSubscription.Dispose();
        }

        /// <summary>현재 배치의 시너지를 전투가 끝날 때까지 유지한다.</summary>
        public void BeginCombat()
        {
            _session.BeginCombat();
        }

        public void EndCombat()
        {
            _session.EndCombat();
        }

        void ISynergyHost.Remove(SynergyDefinition synergy, UnitSpawnId unit)
        {
            _controllers[synergy].Remove(unit);
        }

        void ISynergyHost.Show(ISynergyState state)
        {
            ISynergyStateView view = _controllers[state.Definition].Activation;
            view.Show(state);
        }

        void ISynergyHost.Apply(SynergyDefinition synergy, UnitSpawnId unit, bool isHolder)
        {
            _controllers[synergy].Apply(_deployed[unit], isHolder);
        }

        void ISynergyHost.PublishRecalculated(IReadOnlyList<SynergyDefinition> changed)
        {
            _events.Publish(new SynergiesRecalculated(
                changed.Select(synergy => _controllers[synergy].Activation).ToArray()));
        }

        private void HandlePlacementChanged(SummonedUnitPlacementChanged dto)
        {
            foreach ((SummonedUnit unit, Placement placement) in dto.Changes)
            {
                if (placement == Placement.Battlefield)
                {
                    Deploy(unit);
                }
                else
                {
                    Withdraw(unit);
                }
            }

            // 교환은 두 소환수를 모두 반영한 뒤 한 번만 계산한다. 중간 구성으로 티어가 꺼졌다 켜지지 않게 한다.
            _session.ApplyChanges();
        }

        private void HandleSummonedUnitChanged(SummonedUnitRosterChanged dto)
        {
            if (dto.Change == SummonedUnitChanges.Despawn)
            {
                Withdraw(dto.SummonedUnit);
                _session.ApplyChanges();
            }
        }

        private void Deploy(SummonedUnit summonedUnit)
        {
            WarnIfInCombat(summonedUnit, "배치");
            _session.Deploy(summonedUnit.SpawnId, summonedUnit.Definition.Id, summonedUnit.Synergies.Select(GetDefinition));
            _deployed[summonedUnit.SpawnId] = summonedUnit;
        }

        private void Withdraw(SummonedUnit summonedUnit)
        {
            if (_deployed.Remove(summonedUnit.SpawnId))
            {
                WarnIfInCombat(summonedUnit, "제거");
                _session.Withdraw(summonedUnit.SpawnId);
            }
        }

        private SynergyDefinition GetDefinition(SynergyAsset synergy)
        {
            if (!_definitions.TryGetValue(synergy, out SynergyDefinition definition))
            {
                throw new InvalidOperationException($"시너지 '{synergy.DisplayName}'(ID {(int)synergy.Id})이 이 전장에 준비되지 않았다.");
            }
            return definition;
        }

        /// <summary>전투 중에는 배치를 바꿀 수 없다. 그래도 바뀌면 시너지는 전투 시작 구성을 유지하고 원인을 찾을 수 있게 알린다.</summary>
        private void WarnIfInCombat(SummonedUnit summonedUnit, string change)
        {
            if (_session.IsInCombat)
            {
                Debug.LogError($"[SynergyBinder] 전투 중에 '{summonedUnit.name}'의 전장 {change}가 일어났다. 시너지는 전투가 끝난 뒤 다시 계산한다.");
            }
        }
    }
}
