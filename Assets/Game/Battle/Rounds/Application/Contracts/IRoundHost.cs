using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>라운드 진행이 정한 순서대로 단계 전환과 전장 결과를 게임에 알리는 연결부의 계약.</summary>
    public interface IRoundHost
    {
        /// <summary>전장 설정의 기본 보상을 읽는다. 설정이 없거나 잘못되었으면 예외를 던진다.</summary>
        BattleReward ReadReward();

        /// <summary>단계를 떠나기 직전에 알린다. 이때 조회한 값은 모두 떠나는 단계의 것이다.</summary>
        void NotifyPhaseExited(RoundPhase phase);

        /// <summary>단계, 회차, 시도와 패배 수가 모두 확정된 뒤 알린다.</summary>
        void NotifyPhaseEntered(RoundPhase phase);

        /// <summary>마지막 정규 회차를 이겼을 때 확정한 보상으로 한 번 호출된다.</summary>
        void PublishMissionCompleted(BattleReward reward);

        /// <summary>전장 승리 단계의 진입 통지가 끝난 뒤 호출된다.</summary>
        void PublishBattleWon();

        /// <summary>전장 패배 단계의 진입 통지가 끝난 뒤 호출된다.</summary>
        void PublishBattleLost();
    }
}
