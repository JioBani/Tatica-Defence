using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using Tatica.Battle.Economy.Application.Contracts;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Domain;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.SummonTerminal;

namespace Tatica.Battle.SummonTerminal.Application
{
    /// <summary>
    /// 스캔, 소환, 배치 상한 증가와 환원의 순서를 정한다.
    /// 어느 행동이든 검사, 확정, 알림 순서로 진행한다. 알림은 모아 두었다가 확정이 모두 끝난 뒤 보내므로
    /// 구독자는 마나만 줄고 소환수는 아직 없는 것 같은 중간 상태를 읽지 않는다.
    /// </summary>
    public sealed class SummonTerminalFlow : ISummonTerminal, IMaintenanceStep
    {
        private const int SlotCount = 4;
        private const int CostPerScan = 2;

        private readonly IEconomyLedger _economy;
        private readonly ISummonedUnits _units;
        private readonly StarRateTable _starRates;
        private readonly SummonDraw _draw;
        private readonly DeploymentLimit _deploymentLimit;
        private readonly SummonOffers _offers = new SummonOffers();

        /// <summary>확정했지만 아직 알리지 않은 변경.</summary>
        private readonly Queue<Action> _notices = new Queue<Action>();

        private bool _isProcessing;

        public SummonTerminalFlow(
            IEconomyLedger economy, ISummonedUnits units, IEnumerable<SummonCandidate> candidates,
            DeploymentLimitDefinition deploymentLimit, StarRateTable starRates, ISummonRandom random)
        {
            _economy = economy ?? throw new ArgumentNullException(nameof(economy));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _starRates = starRates ?? throw new ArgumentNullException(nameof(starRates));
            _draw = new SummonDraw(candidates, starRates, random);
            _deploymentLimit = new DeploymentLimit(deploymentLimit);
        }

        public event Action<bool> AvailabilityChanged;

        public event Action<bool> ScanLockChanged;

        public event Action DeploymentLimitChanged;

        public event Action OffersChanged;

        public event Action ScanCompleted;

        /// <summary>첫 정비가 시작되기 전에도 false다.</summary>
        public bool IsAvailable { get; private set; }

        public bool IsScanLocked { get; private set; }

        public int DeploymentLimit => _deploymentLimit.Limit;

        public int DeploymentLimitCost => _deploymentLimit.NextCost;

        public bool IsMaxDeploymentLimit => _deploymentLimit.IsMax;

        public StarRate? StarRate => _starRates.Find(_deploymentLimit.Level);

        public IReadOnlyList<SummonOffer> Offers => _offers.Current;

        /// <summary>정비를 시작한다. 수입을 지급하고 카드를 새로 스캔하며, 잠겨 있으면 카드는 두고 잠금만 푼다.</summary>
        /// <param name="roundNumber">1부터 세는 회차. 재도전이면 같은 회차로 다시 부른다.</param>
        public void BeginMaintenance(int roundNumber)
        {
            Process(() =>
            {
                SetAvailable(true);
                _economy.PayRoundIncome(roundNumber);
                _notices.Enqueue(_economy.NotifyChanges);
                if (IsScanLocked)
                {
                    SetScanLocked(false);
                }
                else
                {
                    Scan();
                }
            });
        }

        public void EndMaintenance()
        {
            Process(() => SetAvailable(false));
        }

        public bool TrySummon(SummonOfferId offerId, out SummonFailure failure)
        {
            return TryTrade(() => Summon(offerId), out failure);
        }

        public bool TryScan(out SummonFailure failure)
        {
            return TryTrade(() =>
            {
                SummonFailure result = CheckAvailable();
                if (result == SummonFailure.None)
                {
                    result = CheckCost(CostPerScan);
                }
                if (result == SummonFailure.None)
                {
                    Spend(CostPerScan);
                    Scan();
                }
                return result;
            }, out failure);
        }

        public bool TryToggleScanLock(out SummonFailure failure)
        {
            return TryTrade(() =>
            {
                SummonFailure result = CheckAvailable();
                if (result == SummonFailure.None)
                {
                    SetScanLocked(!IsScanLocked);
                }
                return result;
            }, out failure);
        }

        public bool TryIncreaseDeploymentLimit(out SummonFailure failure)
        {
            return TryTrade(() =>
            {
                SummonFailure result = CheckAvailable();
                if (result == SummonFailure.None && _deploymentLimit.IsMax)
                {
                    result = SummonFailure.MaxDeploymentLimit;
                }
                if (result == SummonFailure.None)
                {
                    result = CheckCost(_deploymentLimit.NextCost);
                }
                if (result == SummonFailure.None)
                {
                    Spend(_deploymentLimit.NextCost);
                    _deploymentLimit.Increase();
                    _notices.Enqueue(() => DeploymentLimitChanged?.Invoke());
                }
                return result;
            }, out failure);
        }

        public bool TryRefund(UnitSpawnId unitId, out SummonFailure failure)
        {
            return TryTrade(() =>
            {
                // 전투 중에는 시작할 때의 시너지 구성이 고정되므로 보유 소환수를 줄이지 않는다.
                SummonFailure result = CheckAvailable();
                RefundableUnit unit = result == SummonFailure.None ? _units.FindRefundable(unitId) : null;
                if (result == SummonFailure.None && unit == null)
                {
                    result = SummonFailure.UnitNotFound;
                }
                if (result == SummonFailure.None)
                {
                    // 풀로 돌아간 객체의 성급은 믿을 수 없으므로 먼저 금액을 정한다.
                    int refund = _economy.GetRefund(unit.Prices, unit.Star, unit.Reinforcement);
                    _notices.Enqueue(_units.Release(unitId));
                    _economy.Earn(refund);
                    _notices.Enqueue(_economy.NotifyChanges);
                }
                return result;
            }, out failure);
        }

        private SummonFailure Summon(SummonOfferId offerId)
        {
            SummonFailure result = CheckSummon(offerId);
            if (result == SummonFailure.None)
            {
                SummonOffer offer = _offers.Current[offerId.SlotIndex];
                IPreparedSummon summon = _units.Prepare(offer.UnitDefinitionId, offer.Star);
                bool isCommitted = false;
                try
                {
                    // 소환수를 만드는 동안 실행된 코드가 정비를 끝내거나 자리를 채웠을 수 있다.
                    result = CheckSummon(offerId);
                    if (result == SummonFailure.None)
                    {
                        Action announce = summon.Commit();
                        isCommitted = true;
                        Spend(offer.Cost);
                        _offers.MarkSold(offerId);
                        _notices.Enqueue(announce);
                        _notices.Enqueue(() => OffersChanged?.Invoke());
                    }
                }
                finally
                {
                    if (!isCommitted)
                    {
                        summon.Discard();
                    }
                }
            }
            return result;
        }

        private SummonFailure CheckSummon(SummonOfferId offerId)
        {
            SummonFailure result = CheckAvailable();
            if (result == SummonFailure.None)
            {
                result = _offers.Check(offerId);
            }
            if (result == SummonFailure.None)
            {
                result = CheckCost(_offers.Current[offerId.SlotIndex].Cost);
            }
            if (result == SummonFailure.None && !_units.HasBenchSpace)
            {
                result = SummonFailure.BenchFull;
            }
            return result;
        }

        private SummonFailure CheckCost(int cost)
        {
            return _economy.CanAfford(cost) ? SummonFailure.None : SummonFailure.NotEnoughMana;
        }

        private SummonFailure CheckAvailable()
        {
            return IsAvailable ? SummonFailure.None : SummonFailure.NotInMaintenance;
        }

        private void Spend(int cost)
        {
            _economy.Spend(cost);
            _notices.Enqueue(_economy.NotifyChanges);
        }

        private void Scan()
        {
            _offers.Replace(SlotCount, DrawOffer);
            _notices.Enqueue(() => OffersChanged?.Invoke());
            _notices.Enqueue(() => ScanCompleted?.Invoke());
        }

        private SummonOffer DrawOffer(SummonOfferId id)
        {
            (SummonCandidate candidate, int star) = _draw.Draw(_deploymentLimit.Level);
            return new SummonOffer(id, candidate.UnitDefinitionId, star, _economy.GetSummonCost(candidate.Prices, star));
        }

        private void SetAvailable(bool isAvailable)
        {
            if (IsAvailable != isAvailable)
            {
                IsAvailable = isAvailable;
                _notices.Enqueue(() => AvailabilityChanged?.Invoke(isAvailable));
            }
        }

        private void SetScanLocked(bool isLocked)
        {
            IsScanLocked = isLocked;
            _notices.Enqueue(() => ScanLockChanged?.Invoke(isLocked));
        }

        private bool TryTrade(Func<SummonFailure> trade, out SummonFailure failure)
        {
            SummonFailure result = SummonFailure.TradeInProgress;
            if (!_isProcessing)
            {
                Process(() => result = trade());
            }
            failure = result;
            return result == SummonFailure.None;
        }

        /// <summary>변경을 확정하고 알린다. 알리는 중에 정비가 바뀌면 그 변경도 바로 확정하고, 알림은 앞선 것 다음에 보낸다.</summary>
        private void Process(Action change)
        {
            if (_isProcessing)
            {
                change();
            }
            else
            {
                _isProcessing = true;
                try
                {
                    change();
                }
                finally
                {
                    try
                    {
                        SendNotices();
                    }
                    finally
                    {
                        _isProcessing = false;
                    }
                }
            }
        }

        /// <summary>구독자 하나가 예외를 던져도 나머지 변경은 모두 알린 뒤 예외를 다시 던진다.</summary>
        private void SendNotices()
        {
            var exceptions = new List<Exception>();
            while (_notices.Count > 0)
            {
                try
                {
                    _notices.Dequeue()();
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
