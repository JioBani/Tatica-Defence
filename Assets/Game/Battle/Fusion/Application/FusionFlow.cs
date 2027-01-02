using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using Tatica.Battle.Fusion.Application.Contracts;
using Tatica.Battle.Fusion.Domain;
using Tatica.Battle.Fusion.Domain.Contracts;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Fusion.Application
{
    /// <summary>
    /// 합성의 순서를 정한다. 재료를 모두 뺀 뒤 대상을 올리고, 제거와 완료는 그 다음에 알린다.
    /// </summary>
    public sealed class FusionFlow : IUnitFusion, IMaintenanceStep
    {
        private readonly IFusionUnits _units;
        private readonly BasicFusionRule _basicRule = new BasicFusionRule();
        private readonly EnhancementRule _enhancementRule = new EnhancementRule();

        private bool _isMaintenance;

        public FusionFlow(IFusionUnits units)
        {
            _units = units ?? throw new ArgumentNullException(nameof(units));
        }

        public bool IsProcessing { get; private set; }

        /// <summary>정비를 시작하고, 전투 중에 모인 소환수를 합성한다.</summary>
        public void BeginMaintenance()
        {
            _isMaintenance = true;
            FuseAll();
        }

        /// <summary>합성은 회차와 관계없다.</summary>
        void IMaintenanceStep.BeginMaintenance(int roundNumber)
        {
            BeginMaintenance();
        }

        public void EndMaintenance()
        {
            _isMaintenance = false;
        }

        /// <summary>소환수가 늘었을 때 부른다. 전투 중이면 합성하지 않고 이유를 알린다.</summary>
        public void HandleSummoned(UnitSpawnId unit)
        {
            if (_isMaintenance)
            {
                FuseAll();
            }
            else if (_basicRule.FindGroup(_units.GetCandidates()) != null)
            {
                _units.NotifyBlocked(unit);
            }
        }

        public bool TryEnhance(UnitSpawnId material, UnitSpawnId target)
        {
            int amount = _isMaintenance && !IsProcessing ? FindEnhancement(material, target) : 0;
            if (amount > 0)
            {
                IsProcessing = true;
                try
                {
                    Consume(new[] { material }, () => _units.Reinforce(target, amount));
                }
                finally
                {
                    IsProcessing = false;
                }
            }
            return amount > 0;
        }

        /// <summary>합성할 것이 없을 때까지 되풀이한다. 알리는 중에 다시 불리면 바깥 반복이 이어서 확인한다.</summary>
        private void FuseAll()
        {
            if (!IsProcessing)
            {
                IsProcessing = true;
                try
                {
                    IReadOnlyList<UnitSpawnId> group = FindGroup();
                    while (group != null)
                    {
                        UnitSpawnId survivor = group[0];
                        Consume(group.Skip(1).ToArray(), () => _units.UpgradeStar(survivor));
                        group = FindGroup();
                    }
                }
                finally
                {
                    IsProcessing = false;
                }
            }
        }

        private IReadOnlyList<UnitSpawnId> FindGroup()
        {
            return _isMaintenance ? _basicRule.FindGroup(_units.GetCandidates()) : null;
        }

        /// <returns>강화량. 강화할 수 없으면 0이다.</returns>
        private int FindEnhancement(UnitSpawnId material, UnitSpawnId target)
        {
            IReadOnlyList<FusionCandidate> candidates = _units.GetCandidates();
            FusionCandidate[] materials = candidates.Where(candidate => candidate.Unit.Equals(material)).ToArray();
            FusionCandidate[] targets = candidates.Where(candidate => candidate.Unit.Equals(target)).ToArray();
            return materials.Length == 1 && targets.Length == 1 ? _enhancementRule.GetAmount(materials[0], targets[0]) : 0;
        }

        /// <param name="complete">대상을 바꾸고 완료 알림을 돌려주는 동작.</param>
        private void Consume(IEnumerable<UnitSpawnId> materials, Func<Action> complete)
        {
            var notices = new List<Action>();
            try
            {
                foreach (UnitSpawnId material in materials)
                {
                    notices.Add(_units.Release(material));
                }
                notices.Add(complete());
            }
            finally
            {
                // 중간에 실패해도 이미 뺀 재료는 알리고 풀로 돌려보낸다.
                Send(notices);
            }
        }

        /// <summary>구독자 하나가 예외를 던져도 나머지를 모두 알린 뒤 예외를 다시 던진다.</summary>
        private static void Send(IEnumerable<Action> notices)
        {
            var exceptions = new List<Exception>();
            foreach (Action notice in notices)
            {
                try
                {
                    notice();
                }
                catch (Exception exception)
                {
                    exceptions.Add(exception);
                }
            }

            if (exceptions.Count == 1)
            {
                ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
            }
            else if (exceptions.Count > 1)
            {
                throw new AggregateException(exceptions);
            }
        }
    }
}
