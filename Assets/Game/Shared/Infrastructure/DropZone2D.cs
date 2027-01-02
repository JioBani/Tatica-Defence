using UnityEngine;

namespace Tatica.Shared.Infrastructure
{
    /// <summary>끌어온 객체를 놓는 영역. 놓을 수 있는지와 놓은 결과는 파생 클래스가 정한다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class DropZone2D : MonoBehaviour
    {
        [Tooltip("이 존이 받는 태그. 비우면 아무나 수용.")]
        public string requiredTag = "";
        public bool snapToCenter = true;

        /// <summary>끌어온 객체를 놓는다. 받지 않으면 아무것도 바꾸지 않고 false를 돌려준다.</summary>
        public bool TryDrop(Draggable2D item)
        {
            return (requiredTag == "" || item.CompareTag(requiredTag)) && Accept(item);
        }

        protected abstract bool Accept(Draggable2D item);
    }
}
