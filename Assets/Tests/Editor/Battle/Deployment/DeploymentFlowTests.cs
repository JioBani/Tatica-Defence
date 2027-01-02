using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Deployment.Application;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Fusion.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Deployment
{
    /// <summary>배치의 거절 조건과, 이동과 교환이 모두 확정된 뒤 한 번만 알려지는지를 검사한다.</summary>
    public class DeploymentFlowTests : IDeployedUnits, IDeploymentConditions, IUnitFusion
    {
        private static readonly CellId Bench0 = new CellId(Placement.Bench, 0);
        private static readonly CellId Bench1 = new CellId(Placement.Bench, 1);
        private static readonly CellId Field0 = new CellId(Placement.Battlefield, 0);
        private static readonly CellId Field1 = new CellId(Placement.Battlefield, 1);
        private static readonly UnitSpawnId First = new UnitSpawnId(1);
        private static readonly UnitSpawnId Second = new UnitSpawnId(2);

        private readonly List<string> _log = new List<string>();

        private DeploymentFlow _flow;
        private Action _onNotice;
        private bool _canEnhance;

        public bool IsMaintenance { get; private set; }

        public int DeploymentLimit { get; private set; }

        public bool IsProcessing { get; private set; }

        [SetUp]
        public void SetUp()
        {
            IsMaintenance = true;
            DeploymentLimit = 1;
            IsProcessing = false;
            _canEnhance = false;
            _onNotice = null;
            _flow = new DeploymentFlow(new[] { Field0, Field1, Bench0, Bench1 }, this, this, this);
            _flow.AddToBench(First);
            _flow.AddToBench(Second);
            _log.Clear();
        }

        public Action Show(IReadOnlyList<UnitPlacement> placements)
        {
            string text = string.Join(", ", placements.Select(placement => $"{placement.Unit} {placement.Cell}"));
            _log.Add("표시 " + text);
            return () =>
            {
                _log.Add("알림 " + text);
                _onNotice?.Invoke();
            };
        }

        public bool TryEnhance(UnitSpawnId material, UnitSpawnId target)
        {
            _log.Add($"강화 {material} {target}");
            return _canEnhance;
        }

        [Test]
        public void TryPlace_EmptyField_ShowsThenNotifies()
        {
            Assert.That(_flow.TryPlace(First, Field0, out DeploymentFailure failure), Is.True);

            Assert.That(failure, Is.EqualTo(DeploymentFailure.None));
            Assert.That(_log, Is.EqualTo(new[] { "표시 생성 1 Battlefield 0", "알림 생성 1 Battlefield 0" }));
            Assert.That(_flow.GetCount(Placement.Battlefield), Is.EqualTo(1));
        }

        [Test]
        public void TryPlace_LimitReached_RejectsNewUnitButAllowsSwap()
        {
            _flow.TryPlace(First, Field0, out _);
            _log.Clear();

            Assert.That(_flow.TryPlace(Second, Field1, out DeploymentFailure failure), Is.False);
            Assert.That(failure, Is.EqualTo(DeploymentFailure.LimitReached));
            Assert.That(_log, Is.Empty);

            Assert.That(_flow.TryPlace(Second, Field0, out failure), Is.True);
            Assert.That(_flow.FindCell(First), Is.EqualTo(Bench1));
            Assert.That(_log, Is.EqualTo(new[]
            {
                "강화 생성 2 생성 1",
                "표시 생성 2 Battlefield 0, 생성 1 Bench 1",
                "알림 생성 2 Battlefield 0, 생성 1 Bench 1",
            }));
        }

        [Test]
        public void TryPlace_LimitReached_AllowsMoveInsideField()
        {
            _flow.TryPlace(First, Field0, out _);

            Assert.That(_flow.TryPlace(First, Field1, out _), Is.True);
            Assert.That(_flow.FindOccupant(Field0), Is.EqualTo(UnitSpawnId.None));
        }

        [Test]
        public void TryPlace_RejectedConditions_ChangeNothing()
        {
            Assert.That(Fail(First, Bench0), Is.EqualTo(DeploymentFailure.SameCell));
            Assert.That(Fail(new UnitSpawnId(9), Field0), Is.EqualTo(DeploymentFailure.UnitNotFound));
            Assert.That(Fail(UnitSpawnId.None, Field0), Is.EqualTo(DeploymentFailure.UnitNotFound));
            Assert.That(Fail(First, new CellId(Placement.Battlefield, 9)), Is.EqualTo(DeploymentFailure.CellNotFound));

            IsMaintenance = false;
            Assert.That(Fail(First, Field0), Is.EqualTo(DeploymentFailure.NotInMaintenance));
            Assert.That(Fail(First, Bench1), Is.EqualTo(DeploymentFailure.NotInMaintenance));

            IsMaintenance = true;
            IsProcessing = true;
            Assert.That(Fail(First, Field0), Is.EqualTo(DeploymentFailure.InProgress));

            Assert.That(_log, Is.Empty);
            Assert.That(_flow.FindCell(First), Is.EqualTo(Bench0));
        }

        [Test]
        public void TryPlace_Enhanced_DoesNotMove()
        {
            _flow.TryPlace(First, Field0, out _);
            _log.Clear();
            _canEnhance = true;

            Assert.That(_flow.TryPlace(Second, Field0, out _), Is.True);

            Assert.That(_log, Is.EqualTo(new[] { "강화 생성 2 생성 1" }));
            Assert.That(_flow.FindCell(First), Is.EqualTo(Field0));
        }

        [Test]
        public void TryPlace_OccupiedBench_SwapsWithoutEnhancing()
        {
            _canEnhance = true;

            Assert.That(_flow.TryPlace(First, Bench1, out _), Is.True);

            Assert.That(_log, Has.None.StartsWith("강화"));
            Assert.That(_flow.FindCell(Second), Is.EqualTo(Bench0));
        }

        [Test]
        public void TryPlace_FromNotice_IsRejectedUntilNoticeEnds()
        {
            DeploymentFailure nested = DeploymentFailure.None;
            _onNotice = () => _flow.TryPlace(Second, Field0, out nested);
            _flow.TryPlace(First, Field0, out _);

            Assert.That(nested, Is.EqualTo(DeploymentFailure.InProgress));
            _onNotice = null;
            Assert.That(_flow.TryPlace(Second, Field0, out _), Is.True);
        }

        [Test]
        public void TryPlace_NoticeThrows_KeepsPlacementAndAllowsNext()
        {
            _onNotice = () => throw new ArgumentException();
            Assert.That(() => _flow.TryPlace(First, Field0, out _), Throws.ArgumentException);
            _onNotice = null;

            Assert.That(_flow.FindCell(First), Is.EqualTo(Field0));
            Assert.That(_flow.TryPlace(First, Field1, out _), Is.True);
        }

        [Test]
        public void AddToBench_Full_ThrowsAndRemoveFreesSlot()
        {
            Assert.That(_flow.HasBenchSpace, Is.False);
            Assert.That(() => _flow.AddToBench(new UnitSpawnId(3)), Throws.InvalidOperationException);

            _flow.Remove(First);
            _flow.AddToBench(new UnitSpawnId(3));

            Assert.That(_flow.FindOccupant(Bench0), Is.EqualTo(new UnitSpawnId(3)));
        }

        private DeploymentFailure Fail(UnitSpawnId unit, CellId cell)
        {
            Assert.That(_flow.TryPlace(unit, cell, out DeploymentFailure failure), Is.False);
            return failure;
        }
    }
}
