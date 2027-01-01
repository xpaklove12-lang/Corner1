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
        [Tooltip("연결하면 창 안의 글자 크기를 유지하며 폭과 내용에 맞춰 배치한다")]
        [SerializeField] private ResponsiveWindowLayout _responsive;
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
        private Vector2 _startSmallest;
        private Vector2 _startScale;
        private Rect? _startKept;
        private bool _startReleased;
        private Vector2 _startPoint;
        private Rect _originalFrame;
        private Vector3 _originalScale;
        private Rect? _restoreArea;
        private Vector3 _restoreScale;
        private Vector2 _contentOrigin;
        private Vector2 _contentSize;
        // 사용자가 손으로 크기를 바꾼 창의 보이는 영역. 자동 정렬은 이 값을 바꾸지 않는다.
        private Rect? _keptArea;
        private bool _released;
        private float _heightBeforeComparison;
        private bool _freeColumn;
        private bool _manualHeight;
        private bool _startManualHeight;

        private Vector2 WindowScale => _window.localScale;
        private Rect Frame => new Rect((Vector2)_window.localPosition / WindowScale + _window.rect.min, _window.rect.size);
        private Rect WorkArea => Rect.MinMaxRect(_desktop.rect.xMin, _desktop.rect.yMin + _taskbar.rect.height, _desktop.rect.xMax, _desktop.rect.yMax);
        // 바탕 화면에 보이는 창의 영역
        internal Rect DesktopFrame => new Rect((Vector2)_window.localPosition + Vector2.Scale(_window.rect.min, WindowScale),
            Vector2.Scale(_window.rect.size, WindowScale));
        internal Rect OpeningFrame => Kept ? Inside(_keptArea.Value) : DesktopFrame;
        // 사용자가 크기를 바꿔 그 모양을 지키는 창인지
        internal bool Kept => _keptArea.HasValue && !_released && !Maximized;
        internal bool Maximized => _restoreArea.HasValue;
        internal float? ManualHeight
        {
            get
            {
                if (!_manualHeight) return null;
                if (_released) return _heightBeforeComparison;
                return Maximized ? _restoreArea.Value.height / _restoreScale.y : _window.rect.height;
            }
        }
        internal bool Responsive => _responsive != null;
        internal bool AutoHeight => Responsive && !Maximized && !_manualHeight && (!_released || _freeColumn) && _dragEdge == Vector2Int.zero;
        internal bool ForReading => _forReading;
        internal float OriginalHeight => _originalFrame.height * _originalScale.y;
        internal Vector2 MinimumSize => Vector2.Scale(_originalScale, Smallest);
        // 내용 묶음의 처음 크기. 창을 바꾸면 묶음의 크기도 바뀌므로 처음 쓸 때 기억한다.
        private Vector2 FullSize => _contentSize == Vector2.zero ? _contentSize = _content.rect.size : _contentSize;
        // 처음 크기가 최소 크기보다 작은 창은 잡자마자 커지지 않게 처음 크기를 최소로 삼는다.
        private Vector2 Smallest => _content == null
            ? new Vector2(_minimumSize.x, _responsive?.MinimumHeight ?? _minimumSize.y)
            : ContentSize(Mathf.Min(1f, _minimumSize.x / FullSize.x));

        /// <summary>창의 처음 자리와 크기를 기억하고, 앞서 사용자가 바꿔 저장한 영역이 있으면 불러온다. 입력값은 없으며 복원용 값과 기억한 영역을 바꾼다.</summary>
        internal void LoadFrame()
        {
            RememberFrame();
            if (DesktopFrames.TryLoad(_window.name, out Rect area, out bool autoHeight))
            {
                _keptArea = area;
                _manualHeight = !autoHeight;
            }
        }

        /// <summary>비교를 시작할 때 창의 현재 위치와 크기, 배율을 복원용으로 기억한다. 사용자가 크기를 바꾼 창은 처음 값을 그대로 둔다.</summary>
        internal void RememberFrame()
        {
            if (_keptArea.HasValue) return;
            _originalFrame = Frame;
            _originalScale = _window.localScale;
        }

        /// <summary>maximize가 참이면 현재 영역과 배율을 따로 기억하고 작업 영역을 채운다. 해제하면 이전 창이나 비교 칸으로 돌아간다.</summary>
        internal void SetMaximized(bool maximize)
        {
            if (Maximized == maximize) return;
            if (maximize)
            {
                _restoreArea = DesktopFrame;
                _restoreScale = _window.localScale;
                if (_content != null) _contentOrigin = _content.anchoredPosition;
                Show(WorkArea);
            }
            else
            {
                Rect area = _restoreArea.Value;
                _restoreArea = null;
                _window.localScale = _restoreScale;
                if (_content != null) _content.anchoredPosition = _contentOrigin;
                // 비교 칸은 창의 평소 최소 크기보다 작을 수 있다.
                Place(WindowSpace(ClampToWorkArea(area)));
            }
            // 조절 테두리와 그 자식인 모서리 빗금은 일반 창에서만 쓴다.
            gameObject.SetActive(!maximize);
            if (Responsive) _responsive.InvalidateLayout();
        }

        /// <summary>최대화한 창은 작업 영역을 채우고 나머지는 사용자가 정한 크기나 비교 전의 배치로 되돌린다.</summary>
        internal void RestoreFrame()
        {
            if (Maximized)
            {
                Show(WorkArea);
                return;
            }
            if (Kept)
            {
                Show(Inside(_keptArea.Value));
                return;
            }
            _window.localScale = _originalScale;
            Place(_originalFrame);
        }

        /// <summary>첫 배치 영역 area를 작업 영역 안에 표시하고 복원할 창의 이번 배치를 맞춘다. 저장된 설정은 바꾸지 않는다.</summary>
        internal void PlaceInitialFrame(Rect area)
        {
            area = Inside(area);
            Show(area);
            if (Kept) _keptArea = area;
        }

        /// <summary>저장된 일반 창 배치를 유지한 채 size 크기의 대화 창을 작업 영역 중앙에 여백을 두고 배치한다.</summary>
        internal void PlaceDialog(Vector2 size)
        {
            Rect area = WorkArea;
            size = Vector2.Max(size, _minimumSize);
            float scale = Mathf.Min(1f, area.width * .86f / size.x, area.height * .92f / size.y);
            Vector2 visible = size * scale;
            Release(true);
            FitCell(new Rect(area.center - visible * .5f, visible), scale);
        }

        /// <summary>작업 영역 가운데에 왼쪽 창과 right를 배치한다. leftWidth와 rightSize를 기준으로 폭을 제한하고 아래 작업 표시줄을 남긴다.</summary>
        internal void PlaceBeside(DesktopResizer right, float leftWidth, Vector2 rightSize)
        {
            const float GAP = 16f;
            Rect area = WorkArea;
            float width = area.width - GAP * 3f;
            leftWidth = Mathf.Min(leftWidth, width * .38f);
            float rightWidth = Mathf.Min(rightSize.x, width - leftWidth);
            float height = Mathf.Min(rightSize.y, area.height - GAP * 2f);
            Vector2 start = area.center - new Vector2(leftWidth + GAP + rightWidth, height) * .5f;
            Release(true);
            FitCell(new Rect(start, new Vector2(leftWidth, height)), 1f);
            start.x += leftWidth + GAP;
            right.FitCell(new Rect(start, new Vector2(rightWidth, height)), 1f);
        }

        /// <summary>released가 참이면 비교 전 크기를 보존하고 freeColumn인 경우에만 같은 열 안에서 높이 조절을 허용한다.</summary>
        internal void Release(bool released, bool freeColumn = false)
        {
            if (released) _heightBeforeComparison = _window.rect.height;
            _released = released;
            _freeColumn = freeColumn;
            // 비교 칸과 복원할 창의 크기가 같아도 자동 높이 적용 여부가 달라진다.
            if (Responsive) _responsive.InvalidateLayout();
        }

        /// <summary>제목 줄을 끌어 옮긴 창이 크기를 바꾼 창이면 옮긴 자리도 기억한다. 입력값은 없으며 기억한 영역을 바꾼다.</summary>
        internal void KeepMoved()
        {
            // 화면이 좁아 줄어든 채 옮겼어도 기억한 크기는 그대로 둔다.
            if (Kept) _keptArea = new Rect(DesktopFrame.position, _keptArea.Value.size);
        }

        /// <summary>사용자가 크기를 바꾼 창이면 기억한 영역을 저장한다. 입력값은 없으며 저장된 창 크기를 바꾼다.</summary>
        internal void StoreFrame()
        {
            if (Kept) DesktopFrames.Store(_window.name, _keptArea.Value, Responsive && !_manualHeight);
        }

        /// <summary>기억한 영역 area를 지금 작업 영역 안에 다 들어오게 줄이고 옮겨 반환한다. 비율을 지키는 창은 왼쪽 위를 붙박아 두고 가로와 세로를 함께 줄인다.</summary>
        private Rect Inside(Rect area)
        {
            Rect work = WorkArea;
            if (Responsive) area.size = Vector2.Max(area.size, MinimumSize);
            Vector2 size = Vector2.Min(area.size, work.size);
            if (_keepAspect && _content != null)
            {
                Vector2 inner = size / (Vector2)_originalScale + Vector2.up * _content.anchoredPosition.y;
                size = Vector2.Scale(ContentSize(Mathf.Min(inner.x / FullSize.x, inner.y / FullSize.y)), _originalScale);
                area.y = area.yMax - size.y;
            }
            area.size = size;
            return ClampToWorkArea(area);
        }

        /// <summary>area가 현재 작업 영역을 벗어나는 만큼만 크기와 위치를 보정해 반환한다.</summary>
        private Rect ClampToWorkArea(Rect area)
        {
            Rect work = WorkArea;
            area.size = Vector2.Min(area.size, work.size);
            area.x = Mathf.Clamp(area.x, work.xMin, work.xMax - area.width);
            area.y = Mathf.Clamp(area.y, work.yMin, work.yMax - area.height);
            return area;
        }

        /// <summary>창을 바탕 화면의 영역 area에 맞춘다. 반응형 창은 원래 배율을 유지하고 다른 창은 최소 크기보다 작을 때 배율을 낮춘다.</summary>
        private void Show(Rect area)
        {
            Vector2 minimum = MinimumSize;
            float scale = Responsive ? 1f : Mathf.Min(1f, area.width / minimum.x, area.height / minimum.y);
            _window.localScale = new Vector3(_originalScale.x * scale, _originalScale.y * scale, _originalScale.z);
            Place(WindowSpace(area));
        }

        /// <summary>지도 결과가 열리거나 닫힐 때 기준 지도 높이에서 다시 내용 높이를 따르게 한다.</summary>
        internal void FollowContentHeight() => _manualHeight = false;

        /// <summary>원하는 창 높이 desired를 작업 영역 안으로 제한한다. 비교 또는 수동 조절 중에는 현재 창 높이를 반환한다.</summary>
        internal float ContentHeight(float desired) => AutoHeight
            ? Mathf.Clamp(Mathf.Ceil(desired), Smallest.y, WorkArea.height / WindowScale.y)
            : _window.rect.height;

        /// <summary>내용이 요구하는 전체 높이 desired를 작업 영역 안에 적용하고 창 크기가 바뀌었는지 반환한다.</summary>
        internal bool FitContentHeight(float desired)
        {
            if (!AutoHeight) return false;
            Rect area = DesktopFrame;
            Rect work = WorkArea;
            if (work.height <= 0f || work.width <= 0f) return false;
            float height = ContentHeight(desired) * WindowScale.y;
            if (Mathf.Abs(area.height - height) < 0.5f && area.yMin >= work.yMin && area.yMax <= work.yMax) return false;

            // 높이가 늘어날 때 제목 줄을 제자리에 두고 작업 표시줄과 닿으면 위로 민다.
            area.yMin = area.yMax - height;
            area = Inside(area);
            Place(WindowSpace(area));
            if (Kept) _keptArea = area;
            return true;
        }

        /// <summary>바탕 화면의 영역 area를 창의 현재 배율로 나눠 크기 조절에 쓰는 좌표로 반환한다.</summary>
        private Rect WindowSpace(Rect area) => new Rect(area.position / WindowScale, area.size / WindowScale);

        /// <summary>내용 배율 scale에 고정 제목 줄 높이를 더한 창 크기를 반환한다.</summary>
        private Vector2 ContentSize(float scale) => FullSize * scale - Vector2.up * _content.anchoredPosition.y;

        /// <summary>칸 cell에 맞춰 반응형 창은 재배치하고 고정 배치 창에는 비교 배율 scale과 위쪽 정렬 alignTop을 적용한다.</summary>
        internal void FitCell(Rect cell, float scale, bool alignTop = false)
        {
            if (Responsive) scale = 1f;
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
            _startFrame = DesktopFrame;
            _startScale = WindowScale;
            _startSmallest = Vector2.Scale(Smallest, _startScale);
            _startKept = _keptArea;
            _startManualHeight = _manualHeight;
            _startReleased = _released;
        }

        /// <summary>포인터 data가 움직인 만큼 잡은 가장자리를 옮기고 반대쪽 가장자리는 그대로 둔다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || _dragEdge == Vector2Int.zero) return;
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_desktop, pixel, data.pressEventCamera, out Vector2 point)) return;
            Vector2 moved = point - _startPoint;
            Rect area = _keepAspect && _content != null ? Scaled(moved, WorkArea) : Stretched(moved, WorkArea);
            Show(area);
            // 누르기만 했거나 끌었다가 처음 크기로 되돌렸으면 끌기 전에 기억한 것을 그대로 둔다.
            bool changed = (area.size - _startFrame.size).sqrMagnitude >= 1f;
            _manualHeight = _startManualHeight || Mathf.Abs(area.height - _startFrame.height) >= 1f;
            _keptArea = changed ? area : _startKept;
            _released = !changed && _startReleased;
        }

        /// <summary>끌기가 끝난 포인터 data를 받아 잡은 가장자리를 놓는다.</summary>
        public void OnEndDrag(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) EndResize();
        }

        void OnDisable()
        {
            // 끄는 도중에 창이 닫혀도 그때까지 바꾼 크기를 남긴다.
            EndResize();
        }

        /// <summary>잡은 가장자리를 놓고 바꾼 크기를 저장한다. 잡고 있지 않으면 아무것도 하지 않는다. 입력값은 없다.</summary>
        private void EndResize()
        {
            if (_dragEdge == Vector2Int.zero) return;
            _dragEdge = Vector2Int.zero;
            if (Responsive) _responsive.InvalidateLayout();
            StoreFrame();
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

        /// <summary>끌기 전의 보이는 영역에서 잡은 가장자리만 moved만큼 옮긴 영역을 최소 크기와 작업 영역 area로 제한해 반환한다.</summary>
        private Rect Stretched(Vector2 moved, Rect area)
        {
            Rect frame = _startFrame;
            Vector2 smallest = _startSmallest;
            if (_dragEdge.x > 0) frame.xMax = Mathf.Clamp(frame.xMax + moved.x, frame.xMin + smallest.x, area.xMax);
            if (_dragEdge.x < 0) frame.xMin = Mathf.Clamp(frame.xMin + moved.x, area.xMin, frame.xMax - smallest.x);
            if (_dragEdge.y > 0) frame.yMax = Mathf.Clamp(frame.yMax + moved.y, frame.yMin + smallest.y, area.yMax);
            if (_dragEdge.y < 0) frame.yMin = Mathf.Clamp(frame.yMin + moved.y, area.yMin, frame.yMax - smallest.y);
            return frame;
        }

        /// <summary>잡은 가장자리를 moved만큼 옮긴 너비나 높이에 내용 배율을 맞추고 작업 영역 area 안에 든 자리를 반환한다.</summary>
        private Rect Scaled(Vector2 moved, Rect area)
        {
            // 내용과 제목 줄의 크기를 끌기 시작했을 때 화면에 보이던 크기로 바꿔 계산한다.
            Vector2 full = Vector2.Scale(FullSize, _startScale);
            float head = -_content.anchoredPosition.y * _startScale.y;
            Rect start = _startFrame;
            float wide = (start.width + moved.x * _dragEdge.x) / full.x;
            float tall = (start.height + moved.y * _dragEdge.y - head) / full.y;
            float scale = _dragEdge.y == 0 ? wide : _dragEdge.x == 0 ? tall : Mathf.Max(wide, tall);
            float roomWide = _dragEdge.x > 0 ? area.xMax - start.xMin : _dragEdge.x < 0 ? start.xMax - area.xMin : area.width;
            float roomTall = _dragEdge.y > 0 ? area.yMax - start.yMin : _dragEdge.y < 0 ? start.yMax - area.yMin : area.height;
            float largest = Mathf.Min(roomWide / full.x, (roomTall - head) / full.y);
            scale = Mathf.Clamp(scale, Mathf.Min(_minimumSize.x * _startScale.x / full.x, largest), largest);

            // 잡은 변의 맞은편은 붙박아 둔다. 끌지 않은 방향으로 함께 커지다 화면을 넘을 때만 안으로 민다.
            Vector2 size = Vector2.Scale(ContentSize(scale), _startScale);
            float left = _dragEdge.x < 0 ? start.xMax - size.x : start.xMin;
            float bottom = _dragEdge.y > 0 ? start.yMin : start.yMax - size.y;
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
            Vector2 origin = Maximized ? _contentOrigin : _content.anchoredPosition;
            Vector2 inner = frame.size + Vector2.up * origin.y;
            float scale = Mathf.Min(inner.x / FullSize.x, inner.y / FullSize.y);
            _content.localScale = new Vector3(scale, scale, 1f);
            if (Maximized)
            {
                // 고정 배치의 전화번호부와 전단은 비율을 유지하고 남는 여백을 양쪽으로 나눈다.
                _content.sizeDelta = FullSize;
                Vector2 spare = (inner - FullSize * scale) * .5f;
                _content.anchoredPosition = origin + new Vector2(spare.x, -spare.y);
                return;
            }
            if (_keepAspect) return;
            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, inner.x / scale);
            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, inner.y / scale);
        }
    }
}
