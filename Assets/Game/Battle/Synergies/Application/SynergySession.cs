using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Domain;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Application
{
    /// <summary>
    /// 한 전장의 시너지를 관리한다. 배치 변화를 모아 두었다가 ApplyChanges에서 이미 반영한 상태와의 차이만 적용한다.
    /// 모든 시너지의 수와 단계를 먼저 확정하므로 어느 구독자도 일부만 바뀐 수를 기준으로 효과를 받지 않는다.
    /// </summary>
    public sealed class SynergySession
    {
        private readonly SynergyComposition _composition = new SynergyComposition();
        private readonly List<Track> _tracks;
        private readonly ISynergyHost _host;

        private bool _hasRequest;
        private bool _isApplying;

        public SynergySession(IEnumerable<SynergyDefinition> synergies, ISynergyHost host)
        {
            if (synergies == null)
            {
                throw new ArgumentNullException(nameof(synergies));
            }

            _host = host ?? throw new ArgumentNullException(nameof(host));
            _tracks = synergies.Select(synergy => new Track(synergy)).ToList();
        }

        /// <summary>전투 시작 때의 구성을 유지하는 중인지 나타낸다.</summary>
        public bool IsInCombat { get; private set; }

        /// <summary>전장에 놓인 소환수를 기록한다. 효과는 ApplyChanges에서 반영한다.</summary>
        public void Deploy(UnitSpawnId unit, int unitId, IEnumerable<SynergyDefinition> synergies)
        {
            _composition.Deploy(unit, unitId, synergies);
        }

        /// <summary>전장을 떠난 소환수를 기록한다. 효과는 ApplyChanges에서 반영한다.</summary>
        public void Withdraw(UnitSpawnId unit)
        {
            _composition.Withdraw(unit);
        }

        /// <summary>지금까지의 배치를 반영하고 전투가 끝날 때까지 그 구성을 유지한다.</summary>
        public void BeginCombat()
        {
            ApplyChanges();
            _composition.HoldForCombat();
            IsInCombat = true;
        }

        /// <summary>전투 동안 미룬 배치 변화를 반영한다.</summary>
        public void EndCombat()
        {
            _composition.ReleaseAfterCombat();
            IsInCombat = false;
            ApplyChanges();
        }

        /// <summary>기록한 배치와 반영한 상태의 차이를 적용한다. 적용 중에 다시 요청하면 현재 처리가 끝난 뒤 이어서 실행한다.</summary>
        public void ApplyChanges()
        {
            _hasRequest = true;
            if (!_isApplying)
            {
                _isApplying = true;
                try
                {
                    while (_hasRequest)
                    {
                        _hasRequest = false;
                        ApplyDifference();
                    }
                }
                finally
                {
                    _isApplying = false;
                }
            }
        }

        private void ApplyDifference()
        {
            foreach (Track track in _tracks)
            {
                track.Update(_composition);
            }

            foreach (Track track in _tracks)
            {
                foreach (UnitSpawnId unit in track.FindObsolete())
                {
                    _host.Remove(track.State.Definition, unit);
                    track.Applied.Remove(unit);
                }
            }

            foreach (Track track in _tracks.Where(track => track.NeedsShow))
            {
                _host.Show(track.State);
                track.NeedsShow = false;
            }

            foreach (Track track in _tracks)
            {
                foreach (KeyValuePair<UnitSpawnId, bool> target in track.FindMissing())
                {
                    _host.Apply(track.State.Definition, target.Key, target.Value);
                    track.Applied.Add(target.Key);
                }
            }

            // 중간에 예외가 나도 통지할 변경을 잃지 않도록 모두 반영한 뒤에 표시를 지운다.
            List<Track> changed = _tracks.Where(track => track.NeedsNotice).ToList();
            if (changed.Count > 0)
            {
                changed.ForEach(track => track.NeedsNotice = false);
                _host.PublishRecalculated(changed.Select(track => track.State.Definition).ToList());
            }
        }

        /// <summary>시너지 하나의 확정 상태와 이미 반영한 효과.</summary>
        private sealed class Track
        {
            private HashSet<UnitSpawnId> _holders = new HashSet<UnitSpawnId>();

            /// <summary>효과가 걸려 있어야 하는 소환수와 보유 여부.</summary>
            private Dictionary<UnitSpawnId, bool> _targets = new Dictionary<UnitSpawnId, bool>();

            public Track(SynergyDefinition definition)
            {
                State = new SynergyState(definition);
            }

            public SynergyState State { get; }

            /// <summary>효과를 건 소환수. 시너지는 스폰할 때 정해지므로 걸려 있는 동안 보유 여부는 바뀌지 않는다.</summary>
            public HashSet<UnitSpawnId> Applied { get; } = new HashSet<UnitSpawnId>();

            /// <summary>수가 바뀌었지만 아직 보여 주지 않았는지 나타낸다.</summary>
            public bool NeedsShow { get; set; }

            /// <summary>보유한 소환수가 바뀌었지만 아직 통지하지 않았는지 나타낸다.</summary>
            public bool NeedsNotice { get; set; }

            /// <summary>구성에서 상태와 대상을 다시 정한다.</summary>
            public void Update(SynergyComposition composition)
            {
                NeedsShow |= State.Recalculate(composition.CountUnitTypes(State.Definition));

                var units = composition.Units.ToDictionary(
                    unit => unit, unit => composition.HasSynergy(unit, State.Definition));
                _targets = State.IsActive ? units : new Dictionary<UnitSpawnId, bool>();

                var holders = new HashSet<UnitSpawnId>(units.Where(unit => unit.Value).Select(unit => unit.Key));
                NeedsNotice |= !holders.SetEquals(_holders);
                _holders = holders;
            }

            public List<UnitSpawnId> FindObsolete()
            {
                return Applied.Where(unit => !_targets.ContainsKey(unit)).ToList();
            }

            public List<KeyValuePair<UnitSpawnId, bool>> FindMissing()
            {
                return _targets.Where(target => !Applied.Contains(target.Key)).ToList();
            }
        }
    }
}
