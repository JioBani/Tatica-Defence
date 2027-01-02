namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>풀이 새로 만든 유닛에 전장의 반응 대기열을 전달하는 창구.</summary>
    public interface IEffectReactionReceiver
    {
        /// <summary>유닛을 새로 만들 때 Awake보다 먼저 한 번 호출한다. 다시 꺼낸 유닛은 처음 받은 값을 그대로 쓴다. 한 전장의 유닛은 같은 대기열을 쓴다.</summary>
        void SetDependencies(IEffectReactionQueue reactions);
    }
}
