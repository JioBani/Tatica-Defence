using System;
using UnityEngine;

namespace Tatica.Shared.Infrastructure
{
    /// <summary>포인터를 따라 움직이고, 놓은 자리의 DropZone2D에 자신을 넘긴다. 받아 주지 않으면 원래 자리로 돌아간다.</summary>
    public class Draggable2D : MonoBehaviour
    {
        private bool _isDragging;

        /// <summary>놓는 처리를 이어도 되는지 여부. 놓는 도중 비활성화되면 꺼지고, 풀에서 다시 켜져도 돌아오지 않는다.</summary>
        private bool _isDropPending;

        private Camera _camera;
        private Vector2 _startPosition;

        public Action OnDragStart;
        public Action OnDragEnd;

        /// <summary>놓기 전에 비활성화되어 드래그가 끊겼을 때 호출한다.</summary>
        public Action OnDragCancel;

        private void Awake()
        {
            _camera = Camera.main;
        }

        private void OnDisable()
        {
            CancelDrag();
        }

        private void Update()
        {
            if (_isDragging)
            {
                transform.position = _camera.ScreenToWorldPoint(Input.mousePosition);
            }
        }

        /// <summary>유닛 프리팹의 EventTrigger가 호출한다.</summary>
        public void BeginDrag()
        {
            _startPosition = transform.position;
            _isDragging = true;
            OnDragStart?.Invoke();
        }

        /// <summary>유닛 프리팹의 EventTrigger가 호출한다. 이미 끊긴 드래그의 늦은 입력은 처리하지 않는다.</summary>
        public void EndDrag()
        {
            if (_isDragging)
            {
                _isDragging = false;
                _isDropPending = true;
                OnDragEnd?.Invoke();

                // 드래그를 놓는 순간 환원되어 풀로 돌아갔으면 놓을 칸을 찾지 않는다.
                if (_isDropPending)
                {
                    _isDropPending = false;
                    Drop();
                }
            }
        }

        /// <summary>진행 중인 드래그를 놓지 않고 끝낸다.</summary>
        public void CancelDrag()
        {
            _isDropPending = false;
            if (_isDragging)
            {
                _isDragging = false;
                OnDragCancel?.Invoke();
            }
        }

        /// <summary>깊이는 그대로 두고 옮긴다. 끄는 중에 옮기면 드래그가 거절될 때 돌아갈 자리도 바뀐다.</summary>
        public void MoveTo(Vector3 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _startPosition = transform.position;
        }

        private void Drop()
        {
            Collider2D hit = Physics2D.OverlapPoint(transform.position, LayerMask.GetMask("DropZone"));
            bool isAccepted = hit != null && hit.TryGetComponent(out DropZone2D zone) && zone.TryDrop(this);
            if (!isAccepted)
            {
                transform.position = _startPosition;
            }
        }
    }
}
