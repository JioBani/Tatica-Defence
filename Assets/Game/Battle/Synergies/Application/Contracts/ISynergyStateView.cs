namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>확정된 시너지 상태를 받아 보여 주는 쪽. 상태를 확정하는 쪽만 호출한다.</summary>
    public interface ISynergyStateView
    {
        void Show(ISynergyState state);
    }
}
