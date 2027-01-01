using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.Synergies;
using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;
using UnityEngine;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>소환수의 배치와 제거를 시너지 판정에 전달하고, 판정 결과를 시너지별 동작과 화면 상태에 반영한다.</summary>
    public sealed class SynergyBinder : ISynergyHost, IDisposable
    {
        private readonly Dictionary<SynergyAsset, SynergyDefinition> _definitions = new();
        private readonly Dictionary<SynergyDefinition, SynergyController> _controllers = new();
        private readonly Dictionary<UnitSpawnId, Defender> _deployed = new();
        private readonly SynergySession _session;
        private readonly IDisposable _placementSubscription;
        private readonly IDisposable _unitSubscription;

        public SynergyBinder(IEnumerable<SynergyController> controllers)
        {
            foreach (SynergyController controller in controllers)
            {
                SynergyDefinition definition = controller.Activation.Definition.CreateDefinition();
                _definitions.Add(controller.Activation.Definition, definition);
                _controllers.Add(definition, controller);
            }

            _session = new SynergySession(_controllers.Keys, this);
            _placementSubscription = GlobalEventBus.Subscribe<OnDefenderPlacementChangedEventDto>(HandlePlacementChanged);
            _unitSubscription = GlobalEventBus.Subscribe<OnDefenderChangedEventDto>(HandleDefenderChanged);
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
            GlobalEventBus.Publish(new OnSynergyRecalculatedEventDto(
                changed.Select(synergy => _controllers[synergy].Activation).ToArray()));
        }

        private void HandlePlacementChanged(OnDefenderPlacementChangedEventDto dto)
        {
            if (dto.placement == Placement.BattleArea)
            {
                Deploy(dto.defender);
            }
            else
            {
                Withdraw(dto.defender);
            }

            // 교환은 상대의 이동까지 끝나야 한 번의 변경이다. 중간 구성으로 티어가 꺼졌다 켜지지 않게 한다.
            if (!dto.isSwapPending)
            {
                _session.ApplyChanges();
            }
        }

        private void HandleDefenderChanged(OnDefenderChangedEventDto dto)
        {
            if (dto.Change == DefenderChanges.Despawn)
            {
                Withdraw(dto.Defender);
                _session.ApplyChanges();
            }
        }

        private void Deploy(Defender defender)
        {
            WarnIfInCombat(defender, "배치");
            _session.Deploy(defender.SpawnId, defender.Loadout.Unit.ID, defender.Synergies.Select(GetDefinition));
            _deployed[defender.SpawnId] = defender;
        }

        private void Withdraw(Defender defender)
        {
            if (_deployed.Remove(defender.SpawnId))
            {
                WarnIfInCombat(defender, "제거");
                _session.Withdraw(defender.SpawnId);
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
        private void WarnIfInCombat(Defender defender, string change)
        {
            if (_session.IsInCombat)
            {
                Debug.LogError($"[SynergyBinder] 전투 중에 '{defender.name}'의 전장 {change}가 일어났다. 시너지는 전투가 끝난 뒤 다시 계산한다.");
            }
        }
    }
}
