using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Application.Contracts
{
    /// <summary>행동 상태 판정에 필요한 값을 읽고, 정해진 순서대로 상태 변화를 게임에 알리는 연결부의 계약.</summary>
    public interface IUnitActionHost
    {
        float Health { get; }

        /// <summary>공격할 대상을 잡고 있는지 나타낸다.</summary>
        bool HasTarget { get; }

        /// <summary>상태를 떠나기 직전에 알린다. 이때 조회한 상태는 떠나는 상태다.</summary>
        void NotifyStateExited(UnitActionState state);

        /// <summary>새 상태가 확정된 뒤 알린다.</summary>
        void NotifyStateEntered(UnitActionState state);

        /// <summary>매 프레임 전이를 판정하기 전에 알린다.</summary>
        void NotifyStateRunning(UnitActionState state);
    }
}
