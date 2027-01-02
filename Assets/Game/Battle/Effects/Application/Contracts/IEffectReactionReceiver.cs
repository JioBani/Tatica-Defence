namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>유닛을 스폰하는 쪽이 전장의 반응 대기열을 전달하는 창구.</summary>
    public interface IEffectReactionReceiver
    {
        /// <summary>스폰할 때마다 Unit.SetSpawn보다 먼저 호출한다. 한 전장의 유닛은 같은 대기열을 쓴다.</summary>
        void SetDependencies(IEffectReactionQueue reactions);
    }
}
