using UnityEngine;
using UnityEngine.EventSystems;

namespace EyeMaze
{
    /// <summary>제목 표시줄을 끌어 바탕 화면의 작업 영역 안에서 창을 옮긴다.</summary>
    public sealed class DesktopTitleBar : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("바탕 화면과 창")]
        [SerializeField] private RectTransform _desktop;
        [SerializeField] private RectTransform _taskbar;
        [SerializeField] private RectTransform _window;
        private Vector2 _offset;
        private DesktopResizer _resizer;

        void Awake()
        {
            _resizer = _window.GetComponentInChildren<DesktopResizer>(true);
        }

        void OnEnable()
        {
            KeepVisible(_window.localPosition);
        }

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && Application.isPlaying) KeepVisible(_window.localPosition);
        }

        /// <summary>누른 위치 data를 바탕 화면 좌표로 바꾸고 창 기준점과의 거리를 저장한다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            CrtPointer.BeginDrag(data);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_desktop, data.pointerPressRaycast.screenPosition,
                data.pressEventCamera, out Vector2 start);
            _offset = (Vector2)_window.localPosition - start;
        }

        /// <summary>포인터 data의 이동에 따라 창을 옮기고 화면 가장자리와 작업 표시줄에서 멈춘다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_desktop, pixel,
                    data.pressEventCamera, out Vector2 point)) return;
            KeepVisible(point + _offset);
            // 크기를 바꾼 창은 옮긴 자리도 함께 기억한다.
            _resizer.KeepMoved();
        }

        /// <summary>끌기가 끝난 포인터 data를 받아 크기를 바꾼 창의 옮긴 자리를 저장한다.</summary>
        public void OnEndDrag(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) _resizer.StoreFrame();
        }

        /// <summary>표시 배율을 반영한 창과 작업 표시줄 크기로 바탕 화면 좌표 pos를 제한하고 창 위치를 바로잡는다.</summary>
        private void KeepVisible(Vector2 pos)
        {
            Rect area = _desktop.rect;
            Rect frame = new Rect(Vector2.Scale(_window.rect.min, _window.localScale),
                Vector2.Scale(_window.rect.size, _window.localScale));
            float bottom = area.yMin + _taskbar.rect.height;
            if (area.width < frame.width || area.yMax - bottom < frame.height) return;
            Vector3 position = new Vector3(
                Mathf.Clamp(pos.x, area.xMin - frame.xMin, area.xMax - frame.xMax),
                Mathf.Clamp(pos.y, bottom - frame.yMin, area.yMax - frame.yMax),
                _window.localPosition.z);
            if (position != _window.localPosition) _window.localPosition = position;
        }
    }
}
