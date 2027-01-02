using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Shared.Infrastructure;

namespace Common.Scripts.SceneTransfer
{
    /// <summary>
    /// 씬 간 데이터 전달을 관리하는 매니저
    /// DontDestroyOnLoad로 씬 전환 시에도 유지됨
    /// </summary>
    public class SceneTransferStore : SceneSingleton<SceneTransferStore>
    {
        public SceneTransferSlot<BattlefieldAsset> selectedBattlefield = new SceneTransferSlot<BattlefieldAsset>();

        /// <summary>
        /// 모든 씬 데이터 초기화
        /// </summary>
        public void ClearAll()
        {
            selectedBattlefield.Clear();
        }
    }
}
