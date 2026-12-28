using UnityEngine;
using UnityEngine.EventSystems;

using Shape = EyeMaze.CrtCursorSet.Shape;

namespace EyeMaze
{
    /// <summary>창의 가장자리와 모서리를 끌어 창 크기를 바꾸고 안의 내용을 새 크기에 맞춘다.</summary>
    public sealed class DesktopResizer : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, ICanvasRaycastFilter
    {
        [Header("바탕 화면과 창")]
        [SerializeField] private RectTransform _desktop;
        [SerializeField] private RectTransform _taskbar;
        [SerializeField] private RectTransform _window;

        [Header("크기")]
        [Tooltip("이보다 작게 줄어들지 않는다. 내용 묶음이 있으면 가로만 쓴다")]
        [SerializeField] private Vector2 _minimumSize = new Vector2(480f, 360f);
        [Tooltip("창이 처음 크기보다 작아지면 글씨까지 함께 줄고, 한쪽만 늘리면 그쪽 칸이 넓어질 내용. 비우면 안의 요소가 앵커대로만 늘어난다")]
        [SerializeField] private RectTransform _content;
        [Tooltip("내용 배치를 고정한 창은 크기를 조절할 때 가로세로 비율을 유지한다")]
        [SerializeField] private bool _keepAspect;
        // 여러 창을 놓을 때 자리를 정하는 데 쓴다.
        [Tooltip("글을 읽는 창이면 켠다. 창 세 개를 나란히 놓을 때 오른쪽에 길게 놓는다")]
        [SerializeField] private bool _forReading;

        [Header("잡는 자리")]
        [Tooltip("창 테두리에서 안쪽으로 잡히는 너비")]
        [SerializeField, Min(0f)] private float _inside = 5f;
        [Tooltip("모서리로 여기는 길이")]
        [SerializeField, Min(0f)] private float _corner = 18f;
        [Tooltip("오른쪽 아래 빗금을 잡는 세모의 한 변 길이")]
        [SerializeField, Min(0f)] private float _grip = 22f;

        private Vector2Int _dragEdge;
        private Rect _startFrame;
        private Vector2 _startPoint;
        private Rect _originalFrame;
        private Vector3 _originalScale;
        private Vector2 _contentSize;

        private Vector2 WindowScale => _window.localScale;
        private Rect Frame => new Rect((Vector2)_window.localPosition / WindowScale + _window.rect.min, _window.rect.size);
        internal Rect DesktopFrame => new Rect((Vector2)_window.localPosition + Vector2.Scale(_window.rect.min, WindowScale),
            Vector2.Scale(_window.rect.size, WindowScale));
        internal bool ForReading => _forReading;
        internal float OriginalHeight => _originalFrame.height * _originalScale.y;
        internal Vector2 MinimumSize => Vector2.Scale(_originalScale, Smallest);
        // 내용 묶음의 처음 크기. 창을 바꾸면 묶음의 크기도 바뀌므로 처음 쓸 때 기억한다.
        private Vector2 FullSize => _contentSize == Vector2.zero ? _contentSize = _content.rect.size : _contentSize;
        private Vector2 Smallest => _content == null ? _minimumSize : ContentSize(_minimumSize.x / FullSize.x);

        /// <summary>비교를 시작할 때 창의 현재 위치와 크기, 배율을 복원용으로 기억한다.</summary>
        internal void RememberFrame()
        {
            _originalFrame = Frame;
            _originalScale = _window.localScale;
        }

        /// <summary>비교 전에 기억한 배율을 적용하고 창의 위치와 크기를 되돌린다.</summary>
        internal void RestoreFrame()
        {
            _window.localScale = _originalScale;
            Place(_originalFrame);
        }

        /// <summary>바탕 화면의 영역 area를 창의 현재 배율로 나눠 크기 조절에 쓰는 좌표로 반환한다.</summary>
        private Rect WindowSpace(Rect area) => new Rect(area.position / WindowScale, area.size / WindowScale);

        /// <summary>내용 배율 scale에 고정 제목 줄 높이를 더한 창 크기를 반환한다.</summary>
        private Vector2 ContentSize(float scale) => FullSize * scale - Vector2.up * _content.anchoredPosition.y;

        /// <summary>원래 배율에 비교 배율 scale을 적용해 창을 칸 cell에 맞추고 비율을 유지하는 내용은 가운데에 놓는다.</summary>
        internal void FitCell(Rect cell, float scale, bool alignTop = false)
        {
            _window.localScale = new Vector3(_originalScale.x * scale, _originalScale.y * scale, _originalScale.z);
            cell = WindowSpace(cell);
            if (_content != null)
            {
                float contentScale = Mathf.Min(cell.width / FullSize.x,
                    (cell.height + _content.anchoredPosition.y) / FullSize.y);
                Vector2 size = ContentSize(contentScale);
                Vector2 origin = cell.center - size * 0.5f;
                if (alignTop) origin.y = cell.yMax - size.y;
                cell = new Rect(origin, size);
            }
            Place(cell);
        }

        /// <summary>포인터 data가 누른 가장자리와 그때의 창 자리를 기억하고 크기 바꾸기를 시작한다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            Vector2 pressed = data.pointerPressRaycast.screenPosition;
            _dragEdge = EdgeAt(pressed, data.pressEventCamera);
            if (_dragEdge == Vector2Int.zero) return;
            CrtPointer.BeginDrag(data);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_desktop, pressed, data.pressEventCamera, out _startPoint);
            _startFrame = Frame;
        }

        /// <summary>포인터 data가 움직인 만큼 잡은 가장자리를 옮기고 반대쪽 가장자리는 그대로 둔다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || _dragEdge == Vector2Int.zero) return;
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_desktop, pixel, data.pressEventCamera, out Vector2 point)) return;
            Rect area = _desktop.rect;
            area.yMin += _taskbar.rect.height;
            Vector2 moved = (point - _startPoint) / WindowScale;
            area = WindowSpace(area);
            Place(_keepAspect && _content != null ? Scaled(moved, area) : Stretched(moved, area));
        }

        /// <summary>끌기가 끝난 포인터 data를 받아 잡은 가장자리를 놓는다.</summary>
        public void OnEndDrag(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) _dragEdge = Vector2Int.zero;
        }

        void OnDisable()
        {
            _dragEdge = Vector2Int.zero;
        }

        /// <summary>화면 좌표 point가 창 가장자리에 있을 때만 카메라 camera의 입력을 받는다.</summary>
        public bool IsRaycastLocationValid(Vector2 point, Camera camera) => EdgeAt(point, camera) != Vector2Int.zero;

        /// <summary>끄는 중이면 잡은 가장자리, 아니면 화면 좌표 point의 가장자리에 맞는 커서 모양을 반환한다.</summary>
        internal Shape CursorAt(Vector2 point, Camera camera)
        {
            Vector2Int edge = _dragEdge != Vector2Int.zero ? _dragEdge : EdgeAt(point, camera);
            if (edge == Vector2Int.zero) return Shape.Arrow;
            if (edge.y == 0) return Shape.SizeWide;
            if (edge.x == 0) return Shape.SizeTall;
            return edge.x == edge.y ? Shape.SizeRising : Shape.SizeFalling;
        }

        /// <summary>화면 좌표 point가 닿은 가장자리를 왼쪽과 아래는 -1, 오른쪽과 위는 1로 반환한다. 닿지 않았으면 0이다.</summary>
        private Vector2Int EdgeAt(Vector2 point, Camera camera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_window, point, camera, out Vector2 local)) return Vector2Int.zero;
            Rect frame = _window.rect;
            // 오른쪽 아래의 빗금은 보이는 모양 전체가 잡힌다.
            if (frame.xMax - local.x + local.y - frame.yMin <= _grip) return new Vector2Int(1, -1);
            Vector2Int edge = new Vector2Int(Side(local.x, frame.xMin, frame.xMax, _inside), Side(local.y, frame.yMin, frame.yMax, _inside));
            if (edge == Vector2Int.zero) return edge;

            // 한쪽 테두리에 닿은 채 끝에 가까우면 모서리로 본다.
            if (edge.x == 0) edge.x = Side(local.x, frame.xMin, frame.xMax, _corner);
            if (edge.y == 0) edge.y = Side(local.y, frame.yMin, frame.yMax, _corner);
            return edge;
        }

        /// <summary>value가 low나 high에서 reach 안에 있으면 -1이나 1을, 아니면 0을 반환한다.</summary>
        private static int Side(float value, float low, float high, float reach) =>
            value <= low + reach ? -1 : value >= high - reach ? 1 : 0;

        /// <summary>처음 창에서 잡은 가장자리만 moved만큼 옮긴 자리를 최소 크기와 작업 영역 area로 제한해 반환한다.</summary>
        private Rect Stretched(Vector2 moved, Rect area)
        {
            Rect frame = _startFrame;
            Vector2 smallest = Smallest;
            if (_dragEdge.x > 0) frame.xMax = Mathf.Clamp(frame.xMax + moved.x, frame.xMin + smallest.x, area.xMax);
            if (_dragEdge.x < 0) frame.xMin = Mathf.Clamp(frame.xMin + moved.x, area.xMin, frame.xMax - smallest.x);
            if (_dragEdge.y > 0) frame.yMax = Mathf.Clamp(frame.yMax + moved.y, frame.yMin + smallest.y, area.yMax);
            if (_dragEdge.y < 0) frame.yMin = Mathf.Clamp(frame.yMin + moved.y, area.yMin, frame.yMax - smallest.y);
            return frame;
        }

        /// <summary>잡은 가장자리를 moved만큼 옮긴 너비나 높이에 내용 배율을 맞추고 작업 영역 area 안에 든 자리를 반환한다.</summary>
        private Rect Scaled(Vector2 moved, Rect area)
        {
            Vector2 full = FullSize;
            float head = -_content.anchoredPosition.y;
            float wide = (_startFrame.width + moved.x * _dragEdge.x) / full.x;
            float tall = (_startFrame.height + moved.y * _dragEdge.y - head) / full.y;
            float scale = _dragEdge.y == 0 ? wide : _dragEdge.x == 0 ? tall : Mathf.Max(wide, tall);
            float roomWide = _dragEdge.x > 0 ? area.xMax - _startFrame.xMin : _dragEdge.x < 0 ? _startFrame.xMax - area.xMin : area.width;
            float roomTall = _dragEdge.y > 0 ? area.yMax - _startFrame.yMin : _dragEdge.y < 0 ? _startFrame.yMax - area.yMin : area.height;
            float largest = Mathf.Min(roomWide / full.x, (roomTall - head) / full.y);
            scale = Mathf.Clamp(scale, Mathf.Min(_minimumSize.x / full.x, largest), largest);

            // 잡은 변의 맞은편은 붙박아 둔다. 끌지 않은 방향으로 함께 커지다 화면을 넘을 때만 안으로 민다.
            Vector2 size = ContentSize(scale);
            float left = _dragEdge.x < 0 ? _startFrame.xMax - size.x : _startFrame.xMin;
            float bottom = _dragEdge.y > 0 ? _startFrame.yMin : _startFrame.yMax - size.y;
            return new Rect(Mathf.Clamp(left, area.xMin, area.xMax - size.x), Mathf.Clamp(bottom, area.yMin, area.yMax - size.y), size.x, size.y);
        }

        /// <summary>창 배율을 적용하기 전의 영역 frame을 바탕 화면에 배치하고, 내용 묶음은 다 들어가는 배율로 줄이거나 키운 뒤 남는 쪽으로 넓힌다.</summary>
        private void Place(Rect frame)
        {
            _window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, frame.width);
            _window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, frame.height);
            Vector2 position = Vector2.Scale(frame.min - _window.rect.min, WindowScale);
            _window.localPosition = new Vector3(position.x, position.y, _window.localPosition.z);
            if (_content == null) return;
            Vector2 inner = frame.size + Vector2.up * _content.anchoredPosition.y;
            float scale = Mathf.Min(inner.x / FullSize.x, inner.y / FullSize.y);
            _content.localScale = new Vector3(scale, scale, 1f);
            if (_keepAspect) return;
            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, inner.x / scale);
            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, inner.y / scale);
        }
    }
}
