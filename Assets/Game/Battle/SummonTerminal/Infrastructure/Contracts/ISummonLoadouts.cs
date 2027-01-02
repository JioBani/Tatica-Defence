using Tatica.Content.Units.Infrastructure;

namespace Tatica.Battle.SummonTerminal.Infrastructure.Contracts
{
    /// <summary>카드에 그릴 소환수의 출전 구성을 찾는다.</summary>
    public interface ISummonLoadouts
    {
        /// <summary>카드의 소환수 종류에 해당하는 출전 구성. 스캔 목록에 없는 종류면 예외를 던진다.</summary>
        UnitLoadoutAsset GetLoadout(int unitDefinitionId);
    }
}
