using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>제목 표시줄을 끌어 바탕 화면의 작업 영역 안에서 창을 옮긴다.</summary>
    public sealed class DesktopTitleBar : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("바탕 화면과 창")]
        [SerializeField] private RectTransform _desktop;
        [SerializeField] private RectTransform _taskbar;
        [SerializeField] private RectTransform _window;

        [Header("제목 표시줄")]
        [Tooltip("뒤에 놓인 창에만 사용한다. 앞 창은 이 오브젝트의 Image 그림을 쓴다.")]
        [SerializeField] private Sprite _backTitle;
        [SerializeField] private Button _minimize;
        [SerializeField] private Button _maximize;
        [SerializeField] private Image _sizeIcon;
        [SerializeField] private Sprite _restoreIcon;
        [SerializeField] private Button _close;
        private Vector2 _offset;
        private DesktopResizer _resizer;

        internal Sprite BackTitle => _backTitle;

        /// <summary>단말 desktop의 최소화·닫기와 이 창의 최대화·복원 동작을 제목 표시줄에 연결한다.</summary>
        internal void Bind(CaseDesktop desktop)
        {
            _resizer = _window.GetComponentInChildren<DesktopResizer>(true);
            _minimize.onClick.AddListener(desktop.MinimizeWindow);
            _maximize.onClick.AddListener(ToggleMaximize);
            _close.onClick.AddListener(desktop.CloseWindow);
        }

        /// <summary>현재 창의 최대화 상태를 반전하고 가운데 단추의 그림을 다음 동작에 맞춘다.</summary>
        private void ToggleMaximize()
        {
            _resizer.SetMaximized(!_resizer.Maximized);
            _sizeIcon.overrideSprite = _resizer.Maximized ? _restoreIcon : null;
        }

        /// <summary>닫기 또는 비교 배치 전에 최대화된 창만 이전 위치와 크기로 되돌린다.</summary>
        internal void RestoreSize()
        {
            if (_resizer.Maximized) ToggleMaximize();
        }

        void OnEnable()
        {
            KeepVisible(_window.localPosition);
        }

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && Application.isPlaying) KeepVisible(_window.localPosition);
        }

        /// <summary>data의 왼쪽 누름이 제목 표시줄 배경에서 시작했는지 반환한다.</summary>
        private bool IsTitleDrag(PointerEventData data) =>
            !_resizer.Maximized && data.button == PointerEventData.InputButton.Left && data.pointerPressRaycast.gameObject == gameObject;

        /// <summary>누른 위치 data를 바탕 화면 좌표로 바꾸고 창 기준점과의 거리를 저장한다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (!IsTitleDrag(data)) return;
            CrtPointer.BeginDrag(data);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_desktop, data.pointerPressRaycast.screenPosition,
                data.pressEventCamera, out Vector2 start);
            _offset = (Vector2)_window.localPosition - start;
        }

        /// <summary>포인터 data의 이동에 따라 창을 옮기고 화면 가장자리와 작업 표시줄에서 멈춘다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (!IsTitleDrag(data)) return;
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
            if (IsTitleDrag(data)) _resizer.StoreFrame();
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
