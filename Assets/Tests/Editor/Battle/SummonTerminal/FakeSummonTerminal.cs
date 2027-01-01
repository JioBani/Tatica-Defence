using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Economy.Application;
using Tatica.Battle.SummonTerminal.Application;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Economy;
using Tatica.Content.SummonTerminal;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.SummonTerminal
{
    /// <summary>씬 없이 만든 터미널. 소환수 A, B, C, D가 모두 1마나이고 뽑을 순서를 정할 수 있다.</summary>
    public sealed class FakeSummonTerminal
    {
        public const int A = 1;
        public const int B = 2;
        public const int C = 3;
        public const int D = 4;

        private static readonly UnitPrices Prices = new UnitPrices(new[] { 0, 1, 3, 9 }, new[] { 0, 1, 2, 8 });

        public FakeSummonTerminal()
        {
            Economy = new BattleEconomy(new ManaIncomeDefinition(new[] { 0, 10 }, 10, 1, 3, null, null));
            Flow = new SummonTerminalFlow(
                Economy,
                Units,
                new[] { A, B, C, D }.Select(id => new SummonCandidate(id, 1, Prices)),
                new DeploymentLimitDefinition(3, new[] { new DeploymentLimitStep(4, 4), new DeploymentLimitStep(5, 6) }),
                new StarRateTable(new[] { new StarRate(1, 0f, 0f), new StarRate(2, 1f, 0f) }),
                Random);

            Economy.ManaChanged += _ => Notices.Add("마나");
            Flow.AvailabilityChanged += _ => Notices.Add("이용 가능");
            Flow.ScanLockChanged += _ => Notices.Add("잠금");
            Flow.DeploymentLimitChanged += () => Notices.Add("배치 상한");
            Flow.OffersChanged += () => Notices.Add("카드");
            Flow.ScanCompleted += () => Notices.Add("스캔 완료");
            Units.Announced += notice => Notices.Add(notice);
        }

        public BattleEconomy Economy { get; }

        public SummonTerminalFlow Flow { get; }

        public FakeUnits Units { get; } = new FakeUnits();

        public ScriptedRandom Random { get; } = new ScriptedRandom();

        /// <summary>받은 순서대로 쌓은 알림.</summary>
        public List<string> Notices { get; } = new List<string>();

        /// <summary>다음 스캔의 카드를 정하고 정비를 시작한다.</summary>
        public void BeginMaintenance(params int[] unitDefinitionIds)
        {
            Random.SetNext(unitDefinitionIds);
            Flow.BeginMaintenance(1);
        }

        public bool Summon(int slotIndex)
        {
            return Flow.TrySummon(Flow.Offers[slotIndex].Id, out _);
        }

        /// <summary>거래가 바꿀 수 있는 모든 상태.</summary>
        public string Describe()
        {
            string offers = string.Join(",", Flow.Offers.Select(offer => $"{offer.Id}:{offer.UnitDefinitionId}:{offer.IsSold}"));
            return $"마나 {Economy.Mana}, 카드 [{offers}], 소환수 {string.Join(",", Units.Owned)}, "
                + $"상한 {Flow.DeploymentLimit}, 잠금 {Flow.IsScanLocked}";
        }

        public sealed class ScriptedRandom : ISummonRandom
        {
            private readonly Queue<int> _indexes = new Queue<int>();

            public void SetNext(params int[] unitDefinitionIds)
            {
                _indexes.Clear();
                foreach (int id in unitDefinitionIds)
                {
                    _indexes.Enqueue(id - 1);
                }
            }

            /// <summary>후보를 뽑을 때만 정한 순서를 쓰고, 코스트를 뽑을 때와 순서를 다 썼을 때는 처음 것을 뽑는다.</summary>
            public int PickIndex(int count)
            {
                return count == 4 && _indexes.Count > 0 ? _indexes.Dequeue() : 0;
            }

            public float PickRate()
            {
                return 0.5f;
            }
        }

        /// <summary>씬 대신 보유 목록과 대기석을 흉내 낸다.</summary>
        public sealed class FakeUnits : ISummonedUnits
        {
            private long _lastId;

            public event Action<string> Announced;

            public List<UnitSpawnId> Owned { get; } = new List<UnitSpawnId>();

            public int BenchSize { get; set; } = 9;

            public int DiscardedCount { get; private set; }

            public int Star { get; set; } = 1;

            public int Reinforcement { get; set; }

            /// <summary>소환수를 만드는 동안 실행할 동작.</summary>
            public Action Preparing { get; set; }

            public bool HasBenchSpace => Owned.Count < BenchSize;

            public IPreparedSummon Prepare(int unitDefinitionId, int star)
            {
                Preparing?.Invoke();
                _lastId++;
                return new Prepared(this, new UnitSpawnId(_lastId));
            }

            public RefundableUnit FindRefundable(UnitSpawnId unitId)
            {
                return Owned.Contains(unitId) ? new RefundableUnit(Prices, Star, Reinforcement) : null;
            }

            public Action Release(UnitSpawnId unitId)
            {
                Owned.Remove(unitId);

                // 풀로 돌아간 객체의 값은 금액에 쓰이면 안 된다.
                Star = 1;
                Reinforcement = 0;
                return () => Announced?.Invoke("제거");
            }

            private sealed class Prepared : IPreparedSummon
            {
                private readonly FakeUnits _units;
                private readonly UnitSpawnId _id;

                public Prepared(FakeUnits units, UnitSpawnId id)
                {
                    _units = units;
                    _id = id;
                }

                public Action Commit()
                {
                    _units.Owned.Add(_id);
                    return () => _units.Announced?.Invoke("소환");
                }

                public void Discard()
                {
                    _units.DiscardedCount++;
                }
            }
        }
    }
}
