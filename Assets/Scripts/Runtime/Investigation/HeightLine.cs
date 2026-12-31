using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>확대한 사진 위에서 위아래로 끄는 가로선 하나. 맞는 높이에 가까워지면 달라붙어 멈춘다.</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class HeightLine : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IPointerClickHandler
    {
        [Header("가로선")]
        [Tooltip("재기 시작할 때의 높이. 사진 맨 아래가 0, 맨 위가 1이다")]
        [SerializeField, Range(0f, 1f)] private float _start = 0.5f;
        [Tooltip("맞는 높이에 이만큼 가까워지면 달라붙는다")]
        [SerializeField, Range(0f, 0.1f)] private float _snap = 0.02f;
        private float _target;

        internal event Action Snapped;

        /// <summary>맞는 높이에 달라붙어 멈췄는지</summary>
        internal bool Fixed { get; private set; }

        /// <summary>맞는 높이 target을 받아 선을 처음 자리로 되돌리고 다시 끌 수 있게 한다.</summary>
        internal void Begin(float target)
        {
            _target = target;
            Fixed = false;
            Move(_start);
        }

        /// <summary>선을 맞는 높이 target에 바로 놓고 끌 수 없게 한다.</summary>
        internal void Settle(float target)
        {
            Fixed = true;
            Move(target);
        }

        /// <summary>선을 누른 것이 뒤의 사진을 닫는 클릭으로 넘어가지 않게 받아 둔다.</summary>
        public void OnPointerDown(PointerEventData data) { }

        /// <summary>선을 클릭해도 확대한 사진이 닫히지 않게 받아 둔다.</summary>
        public void OnPointerClick(PointerEventData data) { }

        /// <summary>포인터 data로 끌기를 시작한다.</summary>
        public void OnBeginDrag(PointerEventData data) => CrtPointer.BeginDrag(data);

        /// <summary>선을 포인터 data의 높이로 옮기고, 맞는 높이에 가까우면 달라붙인 뒤 알린다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (Fixed || data.button != PointerEventData.InputButton.Left || !CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            RectTransform area = (RectTransform)transform.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pixel, data.pressEventCamera, out Vector2 point)) return;
            float height = Mathf.Clamp01(Mathf.InverseLerp(area.rect.yMin, area.rect.yMax, point.y));
            if (Mathf.Abs(height - _target) > _snap)
            {
                Move(height);
                return;
            }
            Settle(_target);
            Snapped?.Invoke();
        }

        /// <summary>선을 사진 안의 높이 height로 옮긴다.</summary>
        private void Move(float height)
        {
            RectTransform line = (RectTransform)transform;
            line.anchorMin = new Vector2(0f, height);
            line.anchorMax = new Vector2(1f, height);
            line.anchoredPosition = Vector2.zero;
        }
    }
}
