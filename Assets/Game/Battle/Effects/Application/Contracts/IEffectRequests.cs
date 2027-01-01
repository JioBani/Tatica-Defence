namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>사건에 반응한 효과가 추가 행동을 맡기는 곳.</summary>
    public interface IEffectRequests
    {
        /// <summary>같은 사건의 판정이 모두 끝난 뒤, 먼저 요청한 행동부터 실행한다.</summary>
        void Add(IEffectAction action);
    }
}
