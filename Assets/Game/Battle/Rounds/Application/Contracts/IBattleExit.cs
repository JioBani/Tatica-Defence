using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>끝난 전장을 떠나는 요청. 다음에 열 화면은 전장 밖에서 정한다. 결과가 없으면 예외를 던진다.</summary>
    public interface IBattleExit
    {
        /// <summary>같은 설정으로 새 전장을 시작한다.</summary>
        void Restart(BattleResult result);

        /// <summary>전장을 떠나 전선 화면으로 돌아간다.</summary>
        void ReturnToBattleFront(BattleResult result);
    }
}
