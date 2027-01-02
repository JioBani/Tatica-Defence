using Tatica.Content.Battlefields;
using Tatica.Content.Units.Infrastructure;

namespace Tatica.Battle.Rounds.Infrastructure.Contracts
{
    /// <summary>이번 전장과 현재 회차의 구성. 진행 상태는 IRoundStatus에서 읽는다.</summary>
    public interface IRoundContent
    {
        /// <summary>이번 전장의 정의. 전장이 끝날 때까지 같은 값을 쓴다.</summary>
        BattlefieldDefinition Battlefield { get; }

        /// <summary>현재 회차의 라운드 구성. 엑스트라 구간이면 엑스트라 기본 구성이다. 전장을 시작하기 전이면 예외를 던진다.</summary>
        RoundDefinition GetCurrentRoundDefinition();

        /// <summary>침략자의 프리팹과 이미지를 찾을 출전 구성. 전장을 시작한 뒤에 쓰며, 이 전장에 나오지 않는 유닛이면 예외를 던진다.</summary>
        UnitLoadoutAsset GetInvaderLoadout(int unitDefinitionId);
    }
}
