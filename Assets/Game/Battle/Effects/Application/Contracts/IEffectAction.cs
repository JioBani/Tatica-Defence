namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>효과가 사건에 반응해 요청한 행동 하나. 필요한 값은 요청할 때 모두 정해 둔다.</summary>
    public interface IEffectAction
    {
        /// <summary>요청한 효과가 그 사이에 걷혀도 실행할지 나타낸다. 이미 확정된 사망에 반응한 행동이 여기에 해당한다.</summary>
        bool IsIndependent { get; }

        /// <summary>요청할 때의 대상이 아직 전장에 있는지 나타낸다. 실행 직전에 읽는다.</summary>
        bool HasValidTarget { get; }

        void Execute();
    }
}
