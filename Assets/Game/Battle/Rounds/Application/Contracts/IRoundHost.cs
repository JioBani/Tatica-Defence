using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>라운드 진행에 필요한 전장 설정, 현재 단계와 통지를 제공하는 연결부의 계약.</summary>
    public interface IRoundHost
    {
        int NormalRoundCount { get; }

        bool IsExtraEnabled { get; }

        RoundPhase CurrentPhase { get; }

        /// <summary>이전 단계의 Exit 없이 첫 단계에 들어간다. Enter 처리 의무는 ChangePhase와 같다.</summary>
        void StartPhase(RoundPhase phase);

        /// <summary>
        /// 현재 단계의 Exit와 새 단계의 Enter를 차례로 알린 뒤 돌아온다.
        /// 구현은 Enter를 알리는 동안 <see cref="IRoundDriver.HandlePhaseEntered"/>를 새 단계로 정확히 한 번 동기 호출해야 한다.
        /// 빠지면 패배 기록과 전장 종료 통지가 누락되고, 두 번 호출하면 중복된다.
        /// </summary>
        void ChangePhase(RoundPhase phase);

        void PublishMissionCompleted();

        void PublishBattleWon();

        void PublishBattleLost();
    }
}
