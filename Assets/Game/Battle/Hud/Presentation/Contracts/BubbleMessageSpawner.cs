using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Hud.Presentation.Contracts
{
    /// <summary>전장이나 화면의 한 위치에 잠깐 떠오르는 문구를 띄운다.</summary>
    public class BubbleMessageSpawner : MonoBehaviour
    {
        [SerializeField] private BubbleMessageConfig config;
        [SerializeField] private GameObject bubbleMessagePrefab;

        [SerializeField] private RectTransform screenSpaceParent;
        [SerializeField] private Camera mainCamera;

        private ObjectPooler _pooler;

        /// <summary>전장을 조립할 때 한 번 부른다.</summary>
        public void SetDependencies(ObjectPooler pooler)
        {
            _pooler = pooler;
        }

        public void SpawnAtWorld(string text, Vector3 worldPosition,
            BubbleMessageParams param = default)
        {
            Vector2 screenPoint = mainCamera.WorldToScreenPoint(worldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                screenSpaceParent, screenPoint, null, out var anchoredPosition
            );
            SpawnAtScreen(text, anchoredPosition, param);
        }

        public void SpawnAtScreen(string text, Vector2 anchoredPosition,
            BubbleMessageParams param = default)
        {
            GameObject go = _pooler.SpawnUI(bubbleMessagePrefab, screenSpaceParent, anchoredPosition);
            go.GetComponent<BubbleMessage>().Play(text, config, param);
        }
    }
}
