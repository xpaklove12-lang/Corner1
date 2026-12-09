using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 플레이어가 판에 대는 손길을 받는다. 층을 잡아 끌거나 휠과 키로 돌리고, 길 위의 열린 자리를 눌러 벽을 세우고, 길을 막는 벽을 눌러 틈을 낸다.
    /// 손길을 댈 수 있는 자리와 댄 자리, 깜빡일 때 뒤바뀌는 자리, 지금 돌릴 층을 화면에 표시한다.
    /// </summary>
    // 벽 세우기만 받던 입력을 층 돌리기와 틈 내기까지 받도록 넓힘
    public class WallGuidePlacer : MonoBehaviour
    {
        private const float FLIP_FLASH_SECONDS = 0.6f;
        private const int ARC_POINTS = 9;
        private const int CIRCLE_POINTS = 96;

        [Header("연결")]
        [SerializeField] private IrisMaze _maze;
        [SerializeField] private Camera _camera;

        [Header("벽과 틈")]
        [Tooltip("마우스에서 이 거리(고리 너비의 배수) 안에 있는 자리 가운데 가장 가까운 자리를 고른다")]
        [SerializeField, Min(0.1f)] private float _pickRadius = 0.7f;
        [Tooltip("세운 벽 위에 덧그리는 선의 색")]
        [SerializeField] private Color _wallColor = new Color(0.45f, 0.85f, 1f, 0.9f);
        [Tooltip("낸 틈의 양 끝에 그리는 선의 색")]
        [SerializeField] private Color _openColor = new Color(1f, 0.75f, 0.35f, 0.9f);
        [Tooltip("벽을 세울 수 있는 자리에 마우스를 올렸을 때의 색")]
        [SerializeField] private Color _ghostColor = new Color(0.4f, 0.8f, 1f, 0.5f);
        [Tooltip("틈을 낼 수 있는 자리에 마우스를 올렸을 때의 색")]
        [SerializeField] private Color _openGhostColor = new Color(1f, 0.75f, 0.35f, 0.5f);
        [Tooltip("손을 댈 수 없거나 치울 자리에 마우스를 올렸을 때의 색")]
        [SerializeField] private Color _blockedGhostColor = new Color(1f, 0.3f, 0.3f, 0.45f);
        [Tooltip("미리보기와 손댄 자리 선의 굵기(미로 벽 굵기의 배수)")]
        [SerializeField, Min(0.1f)] private float _lineWidthScale = 1.5f;

        [Header("층 돌리기")]
        [Tooltip("돌릴 수 있는 층에 마우스를 올리거나 키로 골랐을 때 테두리 색")]
        [SerializeField] private Color _bandColor = new Color(1f, 0.95f, 0.8f, 0.35f);
        [Tooltip("돌릴 수 없는 층에 마우스를 올렸을 때 테두리 색")]
        [SerializeField] private Color _frozenBandColor = new Color(1f, 0.3f, 0.3f, 0.3f);
        [Tooltip("굳어서 돌아가지 않는 층의 안팎에 늘 그어 두는 테두리 색")]
        [SerializeField] private Color _frozenMarkColor = new Color(0.55f, 0.75f, 1f, 0.3f);
        [Tooltip("층 테두리 선의 굵기")]
        [SerializeField, Min(0.001f)] private float _bandLineWidth = 0.035f;
        [Tooltip("돌리는 키를 누르고 있을 때 한 칸씩 더 도는 간격(초)")]
        [SerializeField, Min(0.02f)] private float _turnRepeatSeconds = 0.13f;
        [Tooltip("돌린 층이 화면에서 따라오는 빠르기(초당 각도)")]
        [SerializeField, Min(1f)] private float _turnFollowSpeed = 240f;

        [Tooltip("층을 돌리는 동안 다른 층의 벽을 옅게 하는 정도. 1이면 그대로 둔다")]
        [SerializeField, Range(0.1f, 1f)] private float _otherBandAlpha = 0.45f;
        [Tooltip("층을 한 칸 돌릴 때 내는 소리의 크기")]
        [SerializeField, Range(0f, 1f)] private float _turnVolume = 0.35f;
        [Tooltip("벽을 세우거나 틈을 낼 때 내는 소리의 크기")]
        [SerializeField, Range(0f, 1f)] private float _touchVolume = 0.6f;

        [Header("남은 손길")]
        [Tooltip("남은 손길을 나타내는 점의 색")]
        [SerializeField] private Color _touchDotColor = new Color(1f, 0.93f, 0.7f, 1f);
        [Tooltip("이미 쓴 손길을 나타내는 점의 색")]
        [SerializeField] private Color _spentDotColor = new Color(1f, 1f, 1f, 0.13f);
        [Tooltip("남은 손길 점을 늘어놓는 자리의 가운데 각도(도). 0이 오른쪽, 90이 위")]
        [SerializeField] private float _touchDotAngle = 270f;
        [Tooltip("남은 손길 점 사이의 각도(도)")]
        [SerializeField, Min(1f)] private float _touchDotSpacing = 26f;
        [Tooltip("동공 가운데에서 남은 손길 점까지의 거리. 가장 안쪽 고리 안쪽 반지름의 배수")]
        [SerializeField, Range(0.1f, 1f)] private float _touchDotRadius = 0.7f;
        [Tooltip("남은 손길 점의 지름(고리 너비의 배수)")]
        [SerializeField, Min(0.05f)] private float _touchDotSize = 0.4f;

        [Header("뒤바뀌는 자리")]
        [Tooltip("눈을 깜빡일 때마다 열림과 닫힘이 뒤바뀌는 자리에 긋는 겹선의 색")]
        [SerializeField] private Color _flipColor = new Color(0.8f, 0.6f, 1f, 0.85f);
        [Tooltip("겹선을 경계에서 안쪽으로 들여 긋는 거리(고리 너비의 배수)")]
        [SerializeField, Range(0.05f, 0.45f)] private float _flipInset = 0.2f;

        private LineRenderer _ghost;
        private LineRenderer _bandOuter;
        private LineRenderer _bandInner;
        private readonly List<LineRenderer> _marks = new List<LineRenderer>();
        private readonly List<LineRenderer> _flipMarks = new List<LineRenderer>();
        private readonly List<LineRenderer> _frozenMarks = new List<LineRenderer>();
        private readonly List<Vector2Int> _hoverPath = new List<Vector2Int>();
        private int _placingFrame = -1;
        // 표시를 그렸을 때의 판과 번호. 판이 바뀔 때만 다시 그린다.
        private WallGuideRoute _markedRoute;
        private int _markedVersion = -1;
        // 가리키는 자리나 판이 바뀔 때만 미리보기 길을 다시 계산한다.
        private bool _hasHovered;
        private WallGuideBoard.Edge _hovered;
        private int _hoveredVersion;
        private bool _hoverAllowed;
        // 마우스를 누른 순간의 층과 각도, 자리. 끌면 층을 돌리고 끌지 않고 떼면 자리에 손을 댄다.
        private bool _pressed;
        private int _pressBand = -1;
        private float _pressAngle;
        private int _dragged;
        private bool _dragging;
        private bool _pressHasEdge;
        private WallGuideBoard.Edge _pressEdge;
        // 키로 고른 층. 마우스가 다른 층으로 옮겨 가면 마우스가 가리키는 층을 따른다.
        private int _selected = -1;
        private int _lastHoverBand = -1;
        private float _repeatIn;
        // 방금 돌린 층과 그 뒤로 흐른 시간. 돌리는 동안에는 그 층만 또렷이 보인다.
        private int _turnedBand = -1;
        private float _turnedAgo;
        private WallGuideRoute _litRoute;
        // 아직 손을 떼지 않은 돌리기. 손을 떼는 순간 손길 하나로 센다.
        private int _pendingBand = -1;
        private int _pendingDelta;
        private bool _frozenCounted;
        // 남은 손길을 보이는 점들과, 마지막으로 그렸을 때의 값
        private Transform _dotRoot;
        private readonly List<LineRenderer> _dots = new List<LineRenderer>();
        private int _dotBudget = -2;
        private int _dotLeft = -2;
        private bool _dotPending;
        // 뒤바뀌는 자리의 표시가 밝게 빛나고 남은 시간
        private float _flipFlash;

        /// <summary>층을 돌리는 중이라 아직 손을 떼지 않았는지</summary>
        public bool Pending => _pendingBand >= 0;
        /// <summary>지금 돌리고 있는 층. 돌리는 중이 아니면 -1이다.</summary>
        public int PendingBand => _pendingBand;
        /// <summary>남은 손길이 없어 손길을 받아들이지 못한 횟수</summary>
        public int Refusals { get; private set; }
        /// <summary>굳어서 돌아가지 않는 층을 돌리려 한 횟수</summary>
        public int FrozenTries { get; private set; }
        /// <summary>마우스로 층을 잡아 끌고 있는지</summary>
        public bool Dragging => _pressed && _dragging;
        public IReadOnlyList<Vector2Int> HoverPath { get; private set; }
        public int HoverVersion { get; private set; }
        // 플레이어가 이번에 판에 손을 댄 횟수. 층을 한 칸 돌리거나 벽과 틈을 바꿀 때마다 는다.
        public int Touches { get; private set; }

        void Awake()
        {
            _ghost = MakeLine("손댈 자리 미리보기", _maze.transform, 3);
            _bandOuter = MakeLine("돌릴 층 바깥 테두리", _maze.transform, 0);
            _bandInner = MakeLine("돌릴 층 안쪽 테두리", _maze.transform, 0);
        }

        void LateUpdate()
        {
            TickFlipFlash();
            // 걷는 중이거나 입력이 막혀 손을 댈 수 없는 프레임에는 미리보기와 층 테두리를 감추고 끌던 것을 놓는다.
            if (_placingFrame == Time.frameCount) return;
            ClearHover();
            _bandOuter.enabled = false;
            _bandInner.enabled = false;
            _pressed = false;
            if (_litRoute == null) return;
            _litRoute.Spotlight(-1, 1f);
            _litRoute = null;
        }

        /// <summary>
        /// 이번 프레임의 손길을 받아 판에 옮기고 표시를 그린다. 층 끌기, 휠, 키로 층을 돌리고, 끌지 않은 누름은 자리에 대는 손길로 본다.
        /// route(이 깊이의 판과 길)와 마우스, 키보드 입력을 사용하며, 판의 층 회전과 벽, 틈, 미리보기 길, 화면 표시를 바꾼다.
        /// </summary>
        public void TickPlacing(WallGuideRoute route)
        {
            _placingFrame = Time.frameCount;
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            route.TickVisual(_turnFollowSpeed * Time.deltaTime);
            bool pointing = TryPointerLocal(out Vector3 local);
            int hoverBand = pointing ? route.BandAt(local.magnitude) : -1;
            if (hoverBand != _lastHoverBand)
            {
                _lastHoverBand = hoverBand;
                if (hoverBand >= 0) _selected = -1;
            }

            TickKeys(route, keyboard, hoverBand);
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f && hoverBand >= 0) TryTurn(route, hoverBand, wheel > 0f ? 1 : -1);
            TickPointer(route, mouse, pointing, local, hoverBand);
            if (mouse.rightButton.wasPressedThisFrame && route.Board.Walls.Count + route.Board.Opens.Count > 0)
            {
                Commit(route);
                if (route.UndoHand()) Touches++;
                else Refusals++;
            }
            // 키나 휠로 돌리던 층은 고른 층이나 마우스가 다른 층으로 옮겨 가면 손을 뗀 것으로 본다. 시간이 흘렀다고 떼지는 않는다.
            int holding = _selected >= 0 ? _selected : hoverBand;
            if (_pendingBand >= 0 && !_pressed && holding != _pendingBand) Commit(route);
            DrawTouches(route);

            DrawMarks(route);
            int band = _pressed && _pressBand >= 0 ? _pressBand : _selected >= 0 ? _selected : hoverBand;
            DrawBand(route, band);
            // 끌고 있거나 방금 돌린 층만 또렷이 남겨 무엇이 함께 도는지 보이게 한다.
            _turnedAgo += Time.deltaTime;
            bool turning = (_pressed && _dragging) || _turnedAgo < 0.35f;
            route.Spotlight(turning ? _turnedBand : -1, _otherBandAlpha);
            _litRoute = route;
            if (_pressed || !pointing || !TryFindEdge(route, local, out WallGuideBoard.Edge edge))
            {
                ClearHover();
                return;
            }
            DrawHover(route, edge);
        }

        /// <summary>
        /// 손댄 자리와 뒤바뀌는 자리의 표시를 감춘다. 판을 새로 지었거나 문 앞에 닿았을 때 부른다.
        /// 입력값은 없으며, 표시 선들의 표시 상태와 고른 층을 바꾼다.
        /// </summary>
        public void HideMarks()
        {
            // 층 아래에 두었던 표시를 미로 아래로 되돌려, 미로가 층을 새로 만들어도 표시가 남게 한다.
            foreach (LineRenderer mark in _marks) Park(mark);
            foreach (LineRenderer mark in _flipMarks) Park(mark);
            Park(_ghost);
            foreach (LineRenderer dot in _dots) dot.enabled = false;
            foreach (LineRenderer edge in _frozenMarks) edge.enabled = false;
            _dotBudget = -2;
            _markedRoute = null;
            _selected = -1;
            _pendingBand = -1;
            _pendingDelta = 0;
        }

        /// <summary>
        /// 뒤바뀌는 자리의 표시를 잠깐 밝게 빛낸다. 눈을 깜빡여 자리가 뒤집힌 순간에 부른다.
        /// 입력값은 없으며, _flipFlash를 바꾼다.
        /// </summary>
        public void FlashFlips() => _flipFlash = FLIP_FLASH_SECONDS;

        /// <summary>
        /// 밝게 빛나던 뒤바뀌는 자리의 표시를 제 색과 굵기로 서서히 되돌린다.
        /// 흐른 시간과 _flipColor를 사용하며, _flipFlash와 표시 선의 색, 굵기를 바꾼다.
        /// </summary>
        private void TickFlipFlash()
        {
            if (_flipFlash <= 0f) return;
            _flipFlash = Mathf.Max(0f, _flipFlash - Time.deltaTime);
            float boost = _flipFlash / FLIP_FLASH_SECONDS;
            Color color = Color.Lerp(_flipColor, Color.white, boost);
            foreach (LineRenderer mark in _flipMarks)
            {
                if (!mark.enabled) continue;
                Shapes.SetColor(mark, color);
                mark.widthMultiplier = _maze.WallWidthNow * (0.8f + boost * 1.4f);
            }
        }

        /// <summary>
        /// 돌리던 층에서 손을 뗀 것으로 친다. 층이 돌리기 전 자리에서 벗어났으면 손길 하나를 쓴다.
        /// route를 사용하며, _pendingBand, _pendingDelta, 남은 손길을 바꾸고 손길을 썼으면 true를 반환한다.
        /// </summary>
        public bool Commit(WallGuideRoute route)
        {
            if (_pendingBand < 0) return false;
            bool moved = route.Board.Mod(_pendingDelta) != 0;
            _pendingBand = -1;
            _pendingDelta = 0;
            if (!moved) return false;
            route.Spend();
            GameSound.Play(SoundCue.FingerTap, _touchVolume);
            return true;
        }

        /// <summary>
        /// 층을 돌린다. 굳은 층은 돌리지 않고, 다른 층을 돌리던 중이면 그 층에서 손을 뗀 것으로 치며, 남은 손길이 없으면 돌리지 않는다.
        /// route, band, delta(칸 수)를 사용하며, 판의 층 회전과 _pendingBand, _pendingDelta, Refusals, FrozenTries를 바꾸고 돌렸으면 true를 반환한다.
        /// </summary>
        private bool TryTurn(WallGuideRoute route, int band, int delta)
        {
            // 굳은 층을 돌리려 한 것은 다른 층에서 손을 뗀 것으로 치지 않는다.
            if (!route.Rule.CanTurn(band))
            {
                FrozenTries++;
                return false;
            }
            if (_pendingBand >= 0 && _pendingBand != band) Commit(route);
            if (_pendingBand < 0 && !route.CanSpend)
            {
                if (route.Rule.CanTurn(band)) Refusals++;
                return false;
            }
            if (!route.Turn(band, delta)) return false;
            if (_pendingBand < 0) _pendingDelta = 0;
            _pendingBand = band;
            _pendingDelta += delta;
            Turned(band);
            return true;
        }

        /// <summary>
        /// 남은 손길을 동공 둘레의 점으로 보인다. 쓴 손길은 옅은 점으로 남고, 층을 돌리는 중이면 곧 쓰일 점이 먼저 옅어진다.
        /// route의 손길 수와 층을 돌리는 중인지를 사용하며, _dots, _dotRoot와 마지막으로 그린 값을 바꾼다.
        /// </summary>
        private void DrawTouches(WallGuideRoute route)
        {
            if (_dotRoot == null)
            {
                // 미로가 깜빡임에 돌아가도 점은 제자리에 있도록 미로 옆의 다른 오브젝트 아래에 둔다.
                var root = new GameObject("남은 손길");
                _dotRoot = root.transform;
                _dotRoot.SetParent(_maze.transform.parent, false);
            }
            _dotRoot.localPosition = _maze.transform.localPosition;
            _dotRoot.localScale = _maze.transform.localScale;
            bool pending = _pendingBand >= 0 && route.Board.Mod(_pendingDelta) != 0;
            int count = Mathf.Max(0, route.Budget);
            int lit = pending ? route.TouchesLeft - 1 : route.TouchesLeft;
            if (_dotBudget != route.Budget || _dotLeft != route.TouchesLeft || _dotPending != pending)
            {
                _dotBudget = route.Budget;
                _dotLeft = route.TouchesLeft;
                _dotPending = pending;
                while (_dots.Count < count) _dots.Add(MakeLine("남은 손길 점", _dotRoot, 6));
                float radius = _maze.RingInner(_maze.DepthLastRing) * _touchDotRadius;
                for (int i = 0; i < _dots.Count; i++)
                {
                    _dots[i].enabled = i < count;
                    if (i >= count) continue;
                    float angle = _touchDotAngle + (i - (count - 1) * 0.5f) * _touchDotSpacing;
                    _dots[i].transform.localPosition = Shapes.Polar(radius, angle);
                    Shapes.SetBlob(_dots[i], _maze.RingWidth * _touchDotSize);
                    Shapes.SetColor(_dots[i], i < lit ? _touchDotColor : _spentDotColor);
                }
            }
            // 마지막 남은 손길은 숨 쉬듯 커졌다 작아져, 이번이 마지막임을 알린다.
            if (lit == 1 && count > 0) Shapes.SetBlob(_dots[0], _maze.RingWidth * _touchDotSize * (1.15f + 0.35f * Mathf.Sin(Time.time * 7f)));
        }

        /// <summary>
        /// 표시 선 하나를 감추고 미로 바로 아래로 옮긴다.
        /// line을 사용하며, 선의 표시 상태와 부모를 바꾼다.
        /// </summary>
        private void Park(LineRenderer line)
        {
            line.enabled = false;
            line.transform.SetParent(_maze.transform, false);
        }

        /// <summary>
        /// 키로 층을 고르고 돌린다. W와 S로 바깥과 안쪽 층을 고르고, A와 D로 돌린다. 누르고 있으면 일정한 간격으로 더 돈다.
        /// route, keyboard, hoverBand(마우스가 가리키는 층)를 사용하며, _selected, _repeatIn, 판의 층 회전을 바꾼다.
        /// </summary>
        private void TickKeys(WallGuideRoute route, Keyboard keyboard, int hoverBand)
        {
            int step = (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0)
                - (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame ? 1 : 0);
            if (step != 0)
            {
                int from = _selected >= 0 ? _selected : hoverBand >= 0 ? hoverBand : step > 0 ? -1 : route.Board.Bands;
                _selected = Mathf.Clamp(from + step, 0, route.Board.Bands - 1);
            }

            bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            if (left == right)
            {
                _repeatIn = 0f;
                return;
            }
            _repeatIn -= Time.deltaTime;
            if (_repeatIn > 0f) return;
            _repeatIn = _turnRepeatSeconds;
            int band = _selected >= 0 ? _selected : hoverBand;
            if (band < 0)
            {
                // 고른 층이 없으면 돌릴 수 있는 가장 바깥 층부터 고른다.
                for (int i = 0; i < route.Board.Bands && band < 0; i++)
                {
                    if (route.Rule.CanTurn(i)) band = i;
                }
                _selected = band;
            }
            TryTurn(route, band, left ? 1 : -1);
        }

        /// <summary>
        /// 마우스 누름을 층 끌기와 자리 누름으로 가른다. 누른 채 한 칸 넘게 돌아가면 층을 돌리고, 돌리지 않고 떼면 누른 자리에 손을 댄다.
        /// route, mouse, pointing(마우스가 미로 위에 있는지), local(미로 기준 좌표), hoverBand를 사용하며, 누름 상태와 판을 바꾼다.
        /// </summary>
        private void TickPointer(WallGuideRoute route, Mouse mouse, bool pointing, Vector3 local, int hoverBand)
        {
            if (mouse.leftButton.wasPressedThisFrame && pointing)
            {
                _pressed = true;
                _pressBand = route.Rule.CanTurn(hoverBand) ? hoverBand : -1;
                _pressAngle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
                _dragged = 0;
                _dragging = false;
                _frozenCounted = hoverBand < 0 || _pressBand >= 0;
                _pressHasEdge = TryFindEdge(route, local, out _pressEdge);
            }
            if (!_pressed) return;

            // 굳은 층을 잡고 한 칸 넘게 끌면 돌리려 한 것으로 한 번만 센다.
            if (mouse.leftButton.isPressed && pointing && !_frozenCounted)
            {
                float pulled = Mathf.DeltaAngle(_pressAngle, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg);
                if (Mathf.Abs(pulled) >= _maze.SectorDeg)
                {
                    _frozenCounted = true;
                    _pressHasEdge = false;
                    FrozenTries++;
                }
            }

            if (mouse.leftButton.isPressed && pointing && _pressBand >= 0)
            {
                float angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
                int notches = Mathf.RoundToInt(Mathf.DeltaAngle(_pressAngle, angle) / _maze.SectorDeg);
                if (notches != _dragged && TryTurn(route, _pressBand, notches - _dragged))
                {
                    _dragged = notches;
                    _dragging = true;
                }
            }
            if (mouse.leftButton.isPressed) return;
            _pressed = false;
            // 끌던 층을 놓으면 그 자리에서 손을 뗀 것으로 친다.
            if (_dragging)
            {
                Commit(route);
                return;
            }
            if (!_pressHasEdge) return;
            Commit(route);
            if (!route.Touch(_pressEdge))
            {
                if (!route.CanSpend) Refusals++;
                return;
            }
            Touches++;
            GameSound.Play(SoundCue.FingerTap, _touchVolume);
            ClearHover();
        }

        /// <summary>
        /// 층을 한 칸 돌린 것을 세고 도는 소리를 낸다. 돌린 층은 잠깐 동안 혼자 또렷이 보인다.
        /// band와 _turnVolume을 사용하며, Touches, _turnedBand, _turnedAgo를 바꾼다.
        /// </summary>
        private void Turned(int band)
        {
            _turnedBand = band;
            _turnedAgo = 0f;
            Touches++;
            GameSound.Play(SoundCue.RingTurn, _turnVolume);
        }

        /// <summary>
        /// 마우스가 가리키는 자리에 손을 댔을 때의 모습을 미리 보인다. 벽을 세울 자리, 틈을 낼 자리, 치울 자리를 색으로 가르고 그때의 길을 계산한다.
        /// route와 edge를 사용하며, 미리보기 선과 미리보기 길을 바꾼다.
        /// </summary>
        private void DrawHover(WallGuideRoute route, WallGuideBoard.Edge edge)
        {
            bool standing = route.Board.HasHand(edge);
            if (!_hasHovered || !edge.Equals(_hovered) || _hoveredVersion != route.Board.Version)
            {
                _hasHovered = true;
                _hovered = edge;
                _hoveredVersion = route.Board.Version;
                _hoverAllowed = route.CanTouch(edge);
                // 길을 끝까지 보이는 규칙이 아니면, 손대기 전의 미리보기는 손댄 자리 다음에 시선이 처음 떨어지는 데까지만 보인다.
                WallGuidePreview mode = route.Rule.Preview;
                bool preview = _hoverAllowed;
                if (preview)
                {
                    route.Trial(edge, _hoverPath);
                    if (mode != WallGuidePreview.Full) route.CutAfterFirstDrop(_hoverPath);
                }
                HoverPath = preview ? _hoverPath : null;
                HoverVersion++;
            }
            _ghost.transform.SetParent(route.BandRoot(edge), false);
            Shapes.SetPoints(_ghost, route.EdgePoints(edge, ARC_POINTS), false);
            Color color = !_hoverAllowed || standing ? _blockedGhostColor : route.Board.IsOpenNow(edge) ? _ghostColor : _openGhostColor;
            Shapes.SetColor(_ghost, color);
            _ghost.widthMultiplier = _maze.WallWidthNow * _lineWidthScale;
            _ghost.enabled = true;
        }

        /// <summary>
        /// 미리보기 선과 미리보기 길을 지운다.
        /// 입력값은 없으며, _ghost, _hasHovered, HoverPath, HoverVersion을 바꾼다.
        /// </summary>
        private void ClearHover()
        {
            _ghost.enabled = false;
            _hasHovered = false;
            if (HoverPath == null) return;
            HoverPath = null;
            HoverVersion++;
        }

        /// <summary>
        /// 지금 돌릴 층의 바깥과 안쪽 테두리를 그린다. 돌릴 수 없는 층은 다른 색으로 그린다.
        /// route와 band(-1이면 감춘다)를 사용하며, 테두리 선 둘을 바꾼다.
        /// </summary>
        private void DrawBand(WallGuideRoute route, int band)
        {
            _bandOuter.enabled = band >= 0;
            _bandInner.enabled = band >= 0;
            if (band < 0) return;
            route.BandRadii(band, out float outer, out float inner);
            Color color = route.Rule.CanTurn(band) ? _bandColor : _frozenBandColor;
            Shapes.SetCircle(_bandOuter, outer, CIRCLE_POINTS);
            Shapes.SetCircle(_bandInner, inner, CIRCLE_POINTS);
            Shapes.SetColor(_bandOuter, color);
            Shapes.SetColor(_bandInner, color);
            _bandOuter.widthMultiplier = _bandLineWidth;
            _bandInner.widthMultiplier = _bandLineWidth;
        }

        /// <summary>
        /// 세운 벽과 낸 틈, 깜빡일 때 뒤바뀌는 자리, 굳은 층의 테두리에 표시 선을 긋는다. 자리에 긋는 선은 그 자리가 붙은 층 아래에 두어 층과 함께 돈다.
        /// route의 판을 사용하며, _marks, _flipMarks, _frozenMarks, _markedRoute, _markedVersion을 바꾼다.
        /// </summary>
        private void DrawMarks(WallGuideRoute route)
        {
            if (_markedRoute == route && _markedVersion == route.Board.Version) return;
            if (_markedRoute != route)
            {
                IReadOnlyList<WallGuideBoard.Edge> flips = route.Flips;
                while (_flipMarks.Count < flips.Count) _flipMarks.Add(MakeLine("깜빡이면 뒤바뀌는 자리", _maze.transform, 2));
                for (int i = 0; i < _flipMarks.Count; i++)
                {
                    _flipMarks[i].enabled = i < flips.Count;
                    if (i >= flips.Count) continue;
                    _flipMarks[i].transform.SetParent(route.BandRoot(flips[i]), false);
                    Shapes.SetPoints(_flipMarks[i], route.EdgePoints(flips[i], ARC_POINTS, _maze.RingWidth * _flipInset), false);
                    Shapes.SetColor(_flipMarks[i], _flipColor);
                    _flipMarks[i].widthMultiplier = _maze.WallWidthNow * 0.8f;
                }
            }
            _markedRoute = route;
            _markedVersion = route.Board.Version;

            // 굳어서 돌아가지 않는 층은 안팎 테두리를 늘 옅게 그어 둔다. 벽의 틈을 메운 것처럼 보이지 않게 층 안쪽으로 조금 들여 긋는다.
            float inset = _maze.RingWidth * 0.14f;
            int frozen = 0;
            for (int band = 0; band < route.Board.Bands; band++)
            {
                if (route.Rule.CanTurn(band)) continue;
                route.BandRadii(band, out float outer, out float inner);
                for (int side = 0; side < 2; side++)
                {
                    if (_frozenMarks.Count <= frozen) _frozenMarks.Add(MakeLine("굳은 층 테두리", _maze.transform, 0));
                    LineRenderer edge = _frozenMarks[frozen++];
                    Shapes.SetCircle(edge, side == 0 ? outer - inset : inner + inset, CIRCLE_POINTS);
                    Shapes.SetColor(edge, _frozenMarkColor);
                    edge.widthMultiplier = _bandLineWidth * 1.6f;
                    edge.enabled = true;
                }
            }
            for (int i = frozen; i < _frozenMarks.Count; i++) _frozenMarks[i].enabled = false;

            IReadOnlyList<WallGuideBoard.Edge> walls = route.Board.Walls;
            IReadOnlyList<WallGuideBoard.Edge> opens = route.Board.Opens;
            int count = walls.Count + opens.Count;
            while (_marks.Count < count) _marks.Add(MakeLine("손댄 자리", _maze.transform, 3));
            for (int i = 0; i < _marks.Count; i++)
            {
                LineRenderer mark = _marks[i];
                mark.enabled = i < count;
                if (!mark.enabled) continue;
                bool wall = i < walls.Count;
                WallGuideBoard.Edge edge = wall ? walls[i] : opens[i - walls.Count];
                mark.transform.SetParent(route.BandRoot(edge), false);
                // 낸 틈은 뚫린 자리가 보이게 경계에서 조금 들여 그린다.
                Shapes.SetPoints(mark, route.EdgePoints(edge, ARC_POINTS, wall || !edge.Arc ? 0f : -_maze.RingWidth * 0.12f), false);
                Shapes.SetColor(mark, wall ? _wallColor : _openColor);
                mark.widthMultiplier = _maze.WallWidthNow * (wall ? _lineWidthScale : _lineWidthScale * 0.6f);
            }
        }

        /// <summary>
        /// 표시용 선 하나를 만들어 감춰 둔다.
        /// name, parent(선을 둘 Transform), caps(선 끝을 둥글리는 점 수)를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer MakeLine(string name, Transform parent, int caps)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            LineRenderer line = Shapes.Ensure(holder, _maze.LineMaterial, caps);
            line.enabled = false;
            return line;
        }

        /// <summary>
        /// 마우스가 가리키는 곳을 미로 기준 좌표로 바꾼다.
        /// 마우스 위치와 _camera, 미로의 평면을 사용하며, local에 좌표를 채우고 미로 평면을 가리키면 true를 반환한다.
        /// </summary>
        private bool TryPointerLocal(out Vector3 local)
        {
            local = default;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(Mouse.current.position.ReadValue());
            Ray ray = _camera.ViewportPointToRay(frame);
            var plane = new Plane(_maze.transform.forward, _maze.transform.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            local = _maze.transform.InverseTransformPoint(ray.GetPoint(distance));
            local.z = 0f;
            return true;
        }

        /// <summary>
        /// 가리키는 곳에서 가장 가까운, 손을 댈 수 있는 자리를 찾는다. 손댄 자리, 벽을 세울 수 있는 길 위의 열린 자리, 틈을 낼 수 있는 길을 막는 벽이 후보다.
        /// route와 local(미로 기준 좌표)을 사용하며, edge에 찾은 자리를 채우고 찾았으면 true를 반환한다.
        /// </summary>
        private bool TryFindEdge(WallGuideRoute route, Vector3 local, out WallGuideBoard.Edge edge)
        {
            edge = default;
            float nearest = _maze.RingWidth * _pickRadius;
            bool found = Nearest(route, route.Board.Walls, local, ref nearest, ref edge);
            found |= Nearest(route, route.Board.Opens, local, ref nearest, ref edge);
            if (route.Rule.Walls > 0) found |= Nearest(route, route.Crossed, local, ref nearest, ref edge);
            if (route.Rule.Opens > 0) found |= Nearest(route, route.Blockers, local, ref nearest, ref edge);
            return found;
        }

        /// <summary>
        /// 후보 자리 가운데 가리키는 곳에 지금까지보다 더 가까운 자리를 찾는다.
        /// route, candidates, local을 사용하며, nearest와 edge를 더 가까운 자리로 바꾸고 바꿨으면 true를 반환한다.
        /// </summary>
        private bool Nearest(WallGuideRoute route, IReadOnlyList<WallGuideBoard.Edge> candidates, Vector3 local, ref float nearest,
            ref WallGuideBoard.Edge edge)
        {
            bool found = false;
            for (int i = 0; i < candidates.Count; i++)
            {
                float distance = Vector3.Distance(local, route.EdgeLocal(candidates[i]));
                if (distance >= nearest) continue;
                nearest = distance;
                edge = candidates[i];
                found = true;
            }
            return found;
        }
    }
}
