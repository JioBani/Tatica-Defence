using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Deployment.Domain;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Deployment.Domain
{
    /// <summary>칸의 점유와 위치 순서를 검사한다.</summary>
    public class DeploymentBoardTests
    {
        private static readonly CellId Bench0 = new CellId(Placement.Bench, 0);
        private static readonly CellId Bench1 = new CellId(Placement.Bench, 1);
        private static readonly CellId Field0 = new CellId(Placement.Battlefield, 0);
        private static readonly CellId Field1 = new CellId(Placement.Battlefield, 1);
        private static readonly UnitSpawnId First = new UnitSpawnId(1);
        private static readonly UnitSpawnId Second = new UnitSpawnId(2);

        private DeploymentBoard _board;

        [SetUp]
        public void SetUp()
        {
            // 위치 순서는 번호와 다를 수 있다.
            _board = new DeploymentBoard(new[] { Field1, Field0, Bench1, Bench0 });
        }

        [Test]
        public void FindEmptyBenchSlot_SomeOccupied_ReturnsLowestIndex()
        {
            Assert.That(_board.FindEmptyBenchSlot(), Is.EqualTo(Bench0));
            _board.Add(First, Bench0);
            Assert.That(_board.FindEmptyBenchSlot(), Is.EqualTo(Bench1));
            _board.Add(Second, Bench1);
            Assert.That(_board.FindEmptyBenchSlot(), Is.Null);

            _board.Remove(First);
            Assert.That(_board.FindEmptyBenchSlot(), Is.EqualTo(Bench0));
        }

        [Test]
        public void Move_EmptyCell_LeavesPreviousCell()
        {
            _board.Add(First, Bench0);

            UnitPlacement[] moved = _board.Move(First, Field0).ToArray();

            Assert.That(moved.Select(placement => (placement.Unit, placement.Cell)), Is.EqualTo(new[] { (First, Field0) }));
            Assert.That(_board.FindCell(First), Is.EqualTo(Field0));
            Assert.That(_board.FindOccupant(Field0), Is.EqualTo(First));
            Assert.That(_board.FindOccupant(Bench0), Is.EqualTo(UnitSpawnId.None));
        }

        [Test]
        public void Move_OccupiedCell_SwapsBoth()
        {
            _board.Add(First, Bench0);
            _board.Add(Second, Field0);

            UnitPlacement[] moved = _board.Move(First, Field0).ToArray();

            Assert.That(moved.Select(placement => (placement.Unit, placement.Cell)),
                Is.EqualTo(new[] { (First, Field0), (Second, Bench0) }));
            Assert.That(_board.FindOccupant(Field0), Is.EqualTo(First));
            Assert.That(_board.FindOccupant(Bench0), Is.EqualTo(Second));
            Assert.That(_board.GetCount(Placement.Battlefield), Is.EqualTo(1));
        }

        [Test]
        public void Move_SameOrUnknownCell_ThrowsWithoutChange()
        {
            _board.Add(First, Bench0);

            Assert.That(() => _board.Move(First, Bench0), Throws.InvalidOperationException);
            Assert.That(() => _board.Move(First, new CellId(Placement.Bench, 9)), Throws.InvalidOperationException);
            Assert.That(() => _board.Move(Second, Field0), Throws.InvalidOperationException);
            Assert.That(_board.FindOccupant(Bench0), Is.EqualTo(First));
        }

        [Test]
        public void Add_InvalidUnitOrOccupiedCell_ThrowsWithoutChange()
        {
            _board.Add(First, Bench0);

            Assert.That(() => _board.Add(UnitSpawnId.None, Bench1), Throws.InvalidOperationException);
            Assert.That(() => _board.Add(First, Bench1), Throws.InvalidOperationException);
            Assert.That(() => _board.Add(Second, Bench0), Throws.InvalidOperationException);
            Assert.That(_board.GetCount(Placement.Bench), Is.EqualTo(1));
        }

        [Test]
        public void Remove_Unit_FreesCellOnce()
        {
            _board.Add(First, Field0);

            _board.Remove(First);

            Assert.That(_board.FindCell(First), Is.Null);
            Assert.That(_board.FindOccupant(Field0), Is.EqualTo(UnitSpawnId.None));
            Assert.That(() => _board.Remove(First), Throws.InvalidOperationException);
        }

        [Test]
        public void GetOrder_Units_FollowsGivenCellOrder()
        {
            _board.Add(First, Field0);
            _board.Add(Second, Field1);

            Assert.That(_board.GetOrder(Second), Is.LessThan(_board.GetOrder(First)));
        }

        [Test]
        public void WouldIncreaseDeployed_BenchToEmptyField_ReturnsTrue()
        {
            _board.Add(First, Bench0);

            Assert.That(_board.WouldIncreaseDeployed(First, Field0), Is.True);
            Assert.That(_board.WouldIncreaseDeployed(First, Bench1), Is.False);
        }

        [Test]
        public void WouldIncreaseDeployed_SwapOrMoveInsideField_ReturnsFalse()
        {
            _board.Add(First, Bench0);
            _board.Add(Second, Field0);

            Assert.That(_board.WouldIncreaseDeployed(First, Field0), Is.False, "교환");
            Assert.That(_board.WouldIncreaseDeployed(Second, Field1), Is.False, "전장 안의 이동");
            Assert.That(_board.WouldIncreaseDeployed(Second, Bench0), Is.False, "대기석으로 교환");
        }
    }
}
