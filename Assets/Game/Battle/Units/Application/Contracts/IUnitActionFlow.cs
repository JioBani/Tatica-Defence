using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Application.Contracts
{
    /// <summary>유닛 하나의 행동 상태를 바꾸는 입력. 통지 중에 들어온 변경도 즉시 처리한다.</summary>
    public interface IUnitActionFlow
    {
        UnitActionState CurrentState { get; }

        /// <summary>스폰할 때마다 처음 상태로 되돌린다. 이전 스폰의 상태에는 Exit를 알리지 않는다.</summary>
        void Start();

        /// <summary>현재 상태의 Run을 알린 뒤, 그 결과까지 반영된 체력과 공격 대상으로 전이를 판정한다.</summary>
        void Tick();

        /// <summary>라운드 단계에 맞춰 상태를 바꾼다. 이미 같은 상태여도 Exit와 Enter를 다시 알린다.</summary>
        void HandlePhaseEntered(RoundPhase phase);

        /// <summary>다음 웨이브 미리보기로 세워 둘 유닛을 멈춘다.</summary>
        void FreezeForPreview();
    }
}
