using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 층 맞추기 퍼즐. 눈 안의 원을 여러 층으로 나눠 그림을 그리고, 층마다 어긋난 채로 시작한다.
    /// 플레이어가 층을 골라 한 칸씩 돌려 선을 모두 이으면 풀린다. 열리면 흰자와 눈꺼풀은 그대로 두고 눈동자 안만 파편 쪽으로 확대되어,
    /// 파편 속에 있던 퍼즐이 눈동자를 가득 채운다. 확대된 미로와 퍼즐은 눈동자 원 밖으로 넘치지 않게 잘라 보인다.
    /// 풀리거나 그만두면 같은 연출을 거꾸로 하고, Open에 넘긴 콜백으로 결과를 알린다.
    /// </summary>
    [ExecuteAlways]
    // 파편 퍼즐 공통 바탕(FragmentPuzzle)을 잇도록 바꿈
    public class RingPuzzle : FragmentPuzzle
    {
        private const float MAX_START_SCALE = 0.9f;

        public enum LineKind { Radial, Arc, Line }
        public enum LineTone { White, Black }

        /// <summary>퍼즐 그림의 선 하나. 한 층에 속하고 그 층과 함께 돈다.</summary>
        [Serializable]
        public class Segment
        {
            [Tooltip("이 선이 있는 층 (0이 바깥)")]
            [SerializeField] private int _layer;
            [Tooltip("Radial: 중심에서 바깥으로 뻗는 선 / Arc: 원호 / Line: 두 점을 잇는 곧은 선")]
            [SerializeField] private LineKind _kind;
            [Tooltip("White: 일정한 두께의 선 / Black: Radial이면 바깥으로 갈수록 넓어지는 건반 모양, Arc면 검은 선")]
            [SerializeField] private LineTone _tone;
            [Tooltip("Radial: 선의 각도 / Arc: 시작 각도 / Line: 첫 점의 각도 (도, 반시계)")]
            [SerializeField] private float _angle;
            [Tooltip("Arc: 끝 각도 / Line: 둘째 점의 각도 (도). Radial에서는 쓰지 않는다")]
            [SerializeField] private float _angleEnd;
            [Tooltip("Radial: 안쪽 끝 / Arc: 반지름 / Line: 첫 점의 반지름 (퍼즐 반지름에 대한 비율 0~1)")]
            [SerializeField] private float _radiusFrom;
            [Tooltip("Radial: 바깥 끝 / Line: 둘째 점의 반지름 (비율 0~1). Arc에서는 쓰지 않는다")]
            [SerializeField] private float _radiusTo;

            public int Layer => _layer;
            public LineKind Kind => _kind;
            public LineTone Tone => _tone;
            public float Angle => _angle;
            public float AngleEnd => _angleEnd;
            public float RadiusFrom => _radiusFrom;
            public float RadiusTo => _radiusTo;

            /// <summary>
            /// 선 하나를 만든다.
            /// layer, kind, tone, angle, angleEnd, radiusFrom, radiusTo를 사용하며, 각 필드를 채운다.
            /// </summary>
            public Segment(int layer, LineKind kind, LineTone tone, float angle, float angleEnd, float radiusFrom, float radiusTo)
            {
                _layer = layer;
                _kind = kind;
                _tone = tone;
                _angle = angle;
                _angleEnd = angleEnd;
                _radiusFrom = radiusFrom;
                _radiusTo = radiusTo;
            }
        }

        private enum Preview { Off, Solved, Scrambled }
        private enum Phase { Closed, ZoomIn, Playing, Solved, Waiting, ZoomOut }

        [Header("연결")]
        [Tooltip("선 재질을 가져오고, 열 때 함께 확대할 미로")]
        [SerializeField] private IrisMaze _maze;
        [Tooltip("미로와 함께 확대할 눈동자 속 다른 오브젝트 (동공 등). 위치와 선 두께가 같은 배율로 커진다")]
        [SerializeField] private Transform[] _zoomWith = new Transform[0];
        [Tooltip("퍼즐을 푸는 동안만 켜 둘 조작 안내. 비워도 된다")]
        [SerializeField] private GameObject _hint;

        [Header("모양")]
        [Tooltip("퍼즐 바깥 반지름 (부모 기준 단위)")]
        [SerializeField] private float _radius = 3f;
        [Tooltip("확대된 미로와 퍼즐을 잘라 보일 눈동자 원의 반지름 (부모 기준 단위)")]
        [SerializeField] private float _clipRadius = 3.2f;
        [Tooltip("층 경계 반지름 비율. 바깥부터 안쪽 순서로 적는다. 층 수는 이 개수보다 하나 적다")]
        [SerializeField] private float[] _layerEdges = { 1f, 0.68f, 0.38f, 0f };
        [Tooltip("한 바퀴를 몇 칸으로 나눠 돌리는지")]
        [SerializeField, Range(2, 32)] private int _steps = 8;
        [Tooltip("층마다 처음에 어긋나 있는 칸 수 (바깥 층부터, 반시계 +)")]
        [SerializeField] private int[] _startOffsets = { 2, 5, 7 };
        [Tooltip("그림을 이루는 선들. 우클릭 메뉴로 피아노 그림을 채울 수 있다")]
        [SerializeField] private List<Segment> _segments = new List<Segment>();

        [Header("그림")]
        [SerializeField] private Color _whiteColor = new Color(0.96f, 0.94f, 0.9f, 1f);
        [SerializeField] private Color _blackColor = new Color(0.06f, 0.05f, 0.07f, 1f);
        [Tooltip("퍼즐 뒤에 까는 원의 색. 파편 색을 쓰지 않을 때와 에디트 모드 미리보기에 쓴다")]
        [SerializeField] private Color _backdropColor = Color.black;
        [Tooltip("켜면 뒤 원을 퍼즐을 연 파편 색의 어두운 톤으로 칠한다")]
        [SerializeField] private bool _useFragmentColor = true;
        [Tooltip("뒤 원에 섞을 파편 색의 양. 0이면 검정, 1이면 파편 색 그대로")]
        [SerializeField, Range(0f, 1f)] private float _fragmentColorAmount = 0.22f;
        [Tooltip("층 경계 원의 색")]
        [SerializeField] private Color _edgeColor = new Color(1f, 1f, 1f, 0.15f);
        [Tooltip("고른 층을 감싸는 원의 색")]
        [SerializeField] private Color _selectColor = new Color(1f, 1f, 1f, 0.5f);
        [Tooltip("다 맞췄을 때 흰 선과 경계 원이 빛나는 색")]
        [SerializeField] private Color _solvedColor = new Color(1f, 0.88f, 0.5f, 1f);
        [SerializeField] private float _whiteWidth = 0.05f;
        [Tooltip("검은 건반이 차지하는 각도(도)")]
        [SerializeField] private float _blackDegrees = 12f;
        [SerializeField] private float _edgeWidth = 0.02f;
        [SerializeField] private float _selectWidth = 0.05f;
        [Tooltip("고르지 않은 층의 선 밝기 배율")]
        [SerializeField, Range(0f, 1f)] private float _unselectedAlpha = 0.6f;
        [Tooltip("뒤 원의 정렬 순서. 선은 이보다 1~4 위에 그린다")]
        [SerializeField] private int _sortingOrder = 20;
        [Tooltip("에디트 모드에서 그림을 보여 줄지. Solved는 정답, Scrambled는 처음 어긋난 모양")]
        [SerializeField] private Preview _preview = Preview.Off;

        [Header("확대와 시간")]
        [Tooltip("눈동자 안이 파편 쪽으로 확대되는 시간, 빠져나오는 시간(초)")]
        [SerializeField] private float _zoomSeconds = 0.8f;
        [Tooltip("한 칸 도는 데 걸리는 시간(초)")]
        [SerializeField] private float _turnSeconds = 0.15f;
        [Tooltip("다 맞춘 뒤 빛나며 머무는 시간(초)")]
        [SerializeField] private float _solvedHoldSeconds = 1.2f;
        [Tooltip("파편 속 퍼즐의 크기 배율. 작을수록 더 깊이 확대해 들어간다")]
        [SerializeField, Range(0.01f, MAX_START_SCALE)] private float _startScale = 0.05f;

        private Phase _phase;
        private int _selected;
        private float _t;
        private float _alpha;
        private float _glow;
        private int _openFrame;
        private bool _solvedResult;
        private Action<bool> _onClosed;
        private Action _onSolved;
        // 층 상태, 눈동자 안 확대와 가림, 선 그리기
        private readonly RingAlignment _rings = new RingAlignment();
        private RingPuzzleZoom _zoomFx;
        private RingPuzzleView _lines;
        private float[] _layerDegs = new float[0];
        private float _zoom;
        // 이번에 연 파편 색으로 정한 뒤 원 색
        private Color _openBackdrop = Color.black;
        // 퍼즐 기준 좌표의 파편 자리와, 화면에 고정한 채 확대하는 중심
        private Vector3 _originLocal;
        private Vector3 _pivotLocal;

        /// <summary>퍼즐이 열려 있는지 (확대, 푸는 중, 풀린 뒤 머묾, 빠져나옴 모두)</summary>
        public override bool IsOpen => _phase != Phase.Closed;
        // 다 맞췄는지(IsSolved)는 공통 바탕 FragmentPuzzle로 옮김
        /// <summary>미로 벽에 곱할 투명도. 퍼즐이 나타날수록 미로가 흐려진다</summary>
        public float MazeAlpha => 1f - _alpha;
        /// <summary>층 수</summary>
        public int LayerCount => _layerEdges != null ? Mathf.Max(0, _layerEdges.Length - 1) : 0;

        private RingPuzzleZoom ZoomFx => _zoomFx ??= new RingPuzzleZoom(transform);
        private RingPuzzleView Lines => _lines ??= new RingPuzzleView(transform);

        void OnValidate()
        {
            _steps = Mathf.Max(2, _steps);
            EyeHooks.Repaint();
        }

        void OnDisable()
        {
            // 열린 채 꺼지면 미로를 되돌린다.
            if (Application.isPlaying && IsOpen) RestoreMaze();
            _phase = Phase.Closed;
            _alpha = 0f;
            if (_hint != null) _hint.SetActive(false);
            DestroyLines();
        }

        void Update()
        {
            if (Application.isPlaying)
            {
                float dt = Time.deltaTime;
                switch (_phase)
                {
                    case Phase.ZoomIn: TickZoomIn(dt); break;
                    case Phase.Playing: TickPlaying(dt); break;
                    case Phase.Solved: TickSolved(dt); break;
                    case Phase.Waiting: TurnVisuals(dt); break;
                    case Phase.ZoomOut: TickZoomOut(dt); break;
                }
            }
            Draw();
        }

        /// <summary>
        /// 퍼즐을 열고 눈동자 안을 origin(파편 자리) 쪽으로 확대하기 시작한다. 이미 열렸거나 풀린 퍼즐이면 아무것도 하지 않는다.
        /// 다 맞추면 빛나며 머문 뒤 onSolved를 부르고, 확대된 채 Close가 불릴 때까지 기다린다. onSolved가 없으면 바로 빠져나온다.
        /// onSolved(다 맞춘 뒤 부를 콜백), onClosed(닫힌 뒤 부를 콜백, 풀었으면 true), origin(월드 좌표), tint(파편 색), 미로를 사용하며, 단계, 층 상태, 뒤 원 색, 확대 중심, 미로의 원래 자리와 가림 설정을 바꾼다.
        /// </summary>
        // 공통 바탕의 열기를 재정의하도록 바꿈
        public override void Open(Action onSolved, Action<bool> onClosed, Vector3 origin, Color tint)
        {
            // 파편 색을 검정에 조금 섞어 흰 그림이 잘 보이는 어두운 톤으로 만든다.
            _openBackdrop = _useFragmentColor ? Color.Lerp(Color.black, new Color(tint.r, tint.g, tint.b, 1f), _fragmentColorAmount) : _backdropColor;
            if (IsOpen || IsSolved) return;
            if (!_rings.HasLayers(LayerCount)) InitOffsets();
            _rings.BuildSymmetry(_segments, LayerCount, _steps);
            _onClosed = onClosed;
            _onSolved = onSolved;
            _originLocal = transform.InverseTransformPoint(origin);
            _originLocal.z = 0f;
            // 이 점을 고정한 채 확대하면, 확대가 끝났을 때 파편 속 작은 퍼즐이 눈 가운데에서 원래 크기가 된다.
            _pivotLocal = _originLocal / (1f - Mathf.Min(_startScale, MAX_START_SCALE));
            ZoomFx.Begin(_maze, _zoomWith, _clipRadius);
            _zoom = 0f;
            _selected = 0;
            _glow = 0f;
            _t = 0f;
            _openFrame = Time.frameCount;
            _phase = Phase.ZoomIn;
            PlayMetrics.PuzzleBegin(nameof(RingPuzzle));
        }

        /// <summary>
        /// 퍼즐을 처음 어긋난 상태로 되돌린다. 열려 있으면 콜백 없이 바로 닫고 미로를 되돌린다.
        /// _startOffsets를 사용하며, 층 상태, IsSolved, 단계, 미로의 자리와 가림 설정을 바꾼다.
        /// </summary>
        // 공통 바탕의 되돌리기를 재정의하도록 바꿈
        public override void ResetState()
        {
            if (Application.isPlaying && IsOpen) RestoreMaze();
            _phase = Phase.Closed;
            _alpha = 0f;
            _glow = 0f;
            _onClosed = null;
            _onSolved = null;
            IsSolved = false;
            if (_hint != null) _hint.SetActive(false);
            InitOffsets();
        }

        /// <summary>
        /// 그림을 정면에서 본 업라이트 피아노로 채운다. 피아노를 곧은 선들로 그린 뒤 층 경계에서 잘라 층마다 나눠 담는다.
        /// _layerEdges를 사용하며, _segments를 바꾼다.
        /// </summary>
        [ContextMenu("피아노 그림으로 채우기")]
        public void FillPiano()
        {
            new RingPuzzleArt(_segments, _layerEdges).FillPiano();
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 그림을 성도로 채운다. 별자리 셋이 층 경계를 넘어 가운데로 이어지고, 가운데에는 아무것도 없는 자리를 가리키는 조준선이 있다.
        /// _layerEdges를 사용하며, _segments를 바꾼다.
        /// </summary>
        [ContextMenu("성도 그림으로 채우기")]
        public void FillStarChart()
        {
            new RingPuzzleArt(_segments, _layerEdges).FillStarChart();
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 그림을 캡슐 배치도로 채운다. 바깥 층의 큰 캡슐에서 나온 길이 층 경계를 넘어 가운데 방으로 이어지고, 관리자 구역마다 폭발 자국이 있다.
        /// _layerEdges를 사용하며, _segments를 바꾼다.
        /// </summary>
        [ContextMenu("캡슐 배치도 그림으로 채우기")]
        public void FillCapsuleMap()
        {
            new RingPuzzleArt(_segments, _layerEdges).FillCapsuleMap();
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 퍼즐을 만들 때 연결과 크기를 한 번 정한다.
        /// maze, radius, clipRadius(눈동자 반지름)를 사용하며, _maze, _radius, _clipRadius를 바꾼다.
        /// </summary>
        public void Setup(IrisMaze maze, float radius, float clipRadius)
        {
            _maze = maze;
            _radius = radius;
            _clipRadius = clipRadius;
        }

        /// <summary>
        /// 눈동자 안이 파편 쪽으로 확대되며 미로는 흐려지고 퍼즐이 눈동자를 채운다. 끝나면 미로를 원래 자리로 돌리고 푸는 단계로 넘어간다.
        /// dt와 _zoomSeconds를 사용하며, _t, _zoom, _alpha, 미로 자리, 단계를 바꾼다.
        /// </summary>
        private void TickZoomIn(float dt)
        {
            _t += dt / Mathf.Max(0.01f, _zoomSeconds);
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
            _zoom = e;
            _alpha = e;
            ApplyMazeZoom(e);
            if (_t < 1f) return;
            // 미로가 다 흐려진 뒤라 원래 자리로 돌려도 보이지 않는다.
            ApplyMazeZoom(0f);
            _phase = Phase.Playing;
            if (_hint != null) _hint.SetActive(true);
        }

        /// <summary>
        /// 층 고르기, 돌리기, 그만두기 입력을 받고 층을 돌리는 연출을 진행한다. 선이 모두 이어지면 풀린 단계로 넘어간다.
        /// dt와 키보드, 게임패드 입력을 사용하며, _selected, 층 상태, 단계를 바꾼다.
        /// </summary>
        private void TickPlaying(float dt)
        {
            TurnVisuals(dt);
            // 퍼즐이 열린 프레임의 입력과 다른 창이 막은 입력은 받지 않는다.
            if (_openFrame == Time.frameCount || ModalInput.Blocks(Modal.DialogueLog | Modal.Situation)) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            bool left = (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame);
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);

            if (back)
            {
                BeginClose(false);
                return;
            }
            // 0번이 바깥 층이라 위는 바깥, 아래는 안쪽으로 고른다.
            if (up) _selected = Mathf.Max(0, _selected - 1);
            if (down) _selected = Mathf.Min(LayerCount - 1, _selected + 1);
            if (!left && !right) return;
            _rings.Turn(_selected, left ? 1 : -1);
            PlayMetrics.PuzzleMove(nameof(RingPuzzle));
            if (_rings.FindAlignment(_steps, out int shift)) BeginSolved(shift);
        }

        /// <summary>
        /// 다 맞춘 뒤 층이 원래 방향으로 함께 돌고 선이 빛나며 머문다. 머무는 시간이 지나면 onSolved를 부르고 기다리거나, 없으면 축소를 시작한다.
        /// dt와 _solvedHoldSeconds, _onSolved를 사용하며, 층 각도, _glow, _t, 단계를 바꾸고 _onSolved를 부른다.
        /// </summary>
        private void TickSolved(float dt)
        {
            TurnVisuals(dt);
            _glow = Mathf.MoveTowards(_glow, 1f, dt / Mathf.Max(0.01f, _solvedHoldSeconds * 0.5f));
            _t += dt;
            if (_t < _solvedHoldSeconds) return;
            if (_onSolved == null)
            {
                BeginClose(true);
                return;
            }
            // 다 맞춘 그림을 띄운 채 Close가 불릴 때까지 기다린다.
            _phase = Phase.Waiting;
            Action solved = _onSolved;
            _onSolved = null;
            solved.Invoke();
        }

        /// <summary>
        /// 다 맞춘 뒤 기다리던 퍼즐을 닫는다. 눈동자 안이 파편에서 빠져나온 뒤 onClosed(true)를 부른다. 기다리는 중이 아니면 아무것도 하지 않는다.
        /// 입력값은 없으며, 단계와 _t를 바꾼다.
        /// </summary>
        // 공통 바탕의 닫기를 재정의하도록 바꿈
        public override void Close()
        {
            if (_phase == Phase.Waiting) BeginClose(true);
        }

        /// <summary>
        /// 눈동자 안이 파편에서 빠져나오며 퍼즐은 파편 자리로 작아지고 미로가 다시 보인다. 끝나면 미로를 원래대로 되돌리고 콜백을 부른다.
        /// dt와 _zoomSeconds를 사용하며, _t, _zoom, _alpha, 미로 자리와 가림 설정, 단계를 바꾸고 _onClosed를 부른다.
        /// </summary>
        private void TickZoomOut(float dt)
        {
            _t += dt / Mathf.Max(0.01f, _zoomSeconds);
            float e = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
            _zoom = e;
            _alpha = e;
            ApplyMazeZoom(e);
            if (_t < 1f) return;
            RestoreMaze();
            _alpha = 0f;
            _zoom = 0f;
            _phase = Phase.Closed;
            Action<bool> done = _onClosed;
            _onClosed = null;
            done?.Invoke(_solvedResult);
        }

        /// <summary>
        /// 확대 배율을 구한다. 지수로 키워 확대 속도가 고르게 느껴지게 한다.
        /// e(0이면 확대 전, 1이면 끝까지 확대)와 _startScale을 사용하며, 1부터 1/_startScale까지의 배율을 반환한다.
        /// </summary>
        private float Magnify(float e) => Mathf.Pow(Mathf.Min(_startScale, MAX_START_SCALE), -e);

        /// <summary>
        /// 미로와 함께 확대할 오브젝트들을 확대 중심에 고정한 채 e에 맞는 배율만큼 키운다. 0이면 열기 전 자리와 크기 그대로다.
        /// e와 _pivotLocal을 사용하며, 미로와 함께 확대하는 오브젝트의 위치, 크기, 선 두께를 바꾼다.
        /// </summary>
        private void ApplyMazeZoom(float e) => ZoomFx.Apply(_maze, _zoomWith, _pivotLocal, Magnify(e));

        /// <summary>
        /// 미로를 열기 전 자리, 크기, 가림 설정으로 되돌리고 눈동자 가림을 끈다.
        /// 입력값은 없으며, 미로 Transform, 미로 렌더러의 가림 설정, 가림을 바꾼다.
        /// </summary>
        private void RestoreMaze() => ZoomFx.Restore(_maze, _zoomWith);

        /// <summary>
        /// 다 맞춘 단계로 넘어간다. 모든 층을 shift칸만큼 함께 돌려 그림을 원래 방향으로 되돌린다.
        /// shift(가장 짧은 방향의 칸 수)를 사용하며, 층 상태, IsSolved, _t, 단계를 바꾼다.
        /// </summary>
        private void BeginSolved(int shift)
        {
            _rings.ShiftAll(shift);
            PlayMetrics.PuzzleEnd(nameof(RingPuzzle), true);
            IsSolved = true;
            _t = 0f;
            _phase = Phase.Solved;
            if (_hint != null) _hint.SetActive(false);
        }

        /// <summary>
        /// 닫기를 시작한다. 눈동자 안이 파편에서 빠져나온다.
        /// solved(풀었는지)를 사용하며, _solvedResult, _t, 단계를 바꾼다.
        /// </summary>
        private void BeginClose(bool solved)
        {
            PlayMetrics.PuzzleEnd(nameof(RingPuzzle), solved);
            _solvedResult = solved;
            _t = 0f;
            _phase = Phase.ZoomOut;
            if (_hint != null) _hint.SetActive(false);
        }

        /// <summary>
        /// 화면에 보이는 층 각도를 목표 칸 각도로 한 칸 시간에 맞춰 옮긴다.
        /// dt, _steps, _turnSeconds를 사용하며, 층의 화면 각도를 바꾼다.
        /// </summary>
        private void TurnVisuals(float dt) => _rings.TurnVisuals(dt, _steps, _turnSeconds);

        /// <summary>
        /// 층 상태를 처음 어긋난 칸으로 맞춘다. 적지 않은 층은 0칸이다.
        /// _startOffsets와 층 수를 사용하며, 층 상태를 바꾼다.
        /// </summary>
        private void InitOffsets() => _rings.Init(LayerCount, _steps, _startOffsets);

        /// <summary>
        /// 층의 지금 화면 각도를 구한다. 에디트 모드에서는 미리보기 설정을 따른다.
        /// layer, 층 각도, _preview, _startOffsets를 사용하며, 각도(도)를 반환한다.
        /// </summary>
        private float LayerDeg(int layer)
        {
            if (Application.isPlaying) return _rings.VisualDeg(layer);
            if (_preview != Preview.Scrambled || _startOffsets == null || layer >= _startOffsets.Length) return 0f;
            return _startOffsets[layer] * 360f / _steps;
        }

        /// <summary>
        /// 뒤 원, 층 경계, 선, 고른 층 표시를 그린다. 보이지 않을 때는 모두 끈다.
        /// 지금 단계, _alpha, _glow, 층 각도, 그림 설정을 사용하며, 선 그리기의 표시 상태와 모양을 바꾼다.
        /// </summary>
        private void Draw()
        {
            bool show = Application.isPlaying ? _alpha > 0f : _preview != Preview.Off;
            if (!show)
            {
                Lines.SetEnabled(false);
                return;
            }
            if (_maze == null) return;
            Lines.Ensure(_maze.LineMaterial, _layerEdges != null ? _layerEdges.Length : 0, _segments.Count);
            PlaceView();
            if (_layerDegs.Length != LayerCount) _layerDegs = new float[LayerCount];
            for (int l = 0; l < _layerDegs.Length; l++) _layerDegs[l] = LayerDeg(l);
            var style = new RingPuzzleView.Style
            {
                Radius = _radius,
                LayerEdges = _layerEdges,
                Segments = _segments,
                LayerDegs = _layerDegs,
                LayerCount = LayerCount,
                Backdrop = Application.isPlaying ? _openBackdrop : _backdropColor,
                WhiteColor = _whiteColor,
                BlackColor = _blackColor,
                EdgeColor = _edgeColor,
                SelectColor = _selectColor,
                SolvedColor = _solvedColor,
                WhiteWidth = _whiteWidth,
                BlackDegrees = _blackDegrees,
                EdgeWidth = _edgeWidth,
                SelectWidth = _selectWidth,
                UnselectedAlpha = _unselectedAlpha,
                SortingOrder = _sortingOrder,
                Alpha = Application.isPlaying ? _alpha : 1f,
                Glow = _glow,
                Playing = Application.isPlaying && _phase == Phase.Playing,
                Selected = _selected,
            };
            Lines.Draw(style);
        }

        /// <summary>
        /// 선들을 담은 자식을 놓는다. Play 중에는 파편 자리의 작은 퍼즐을 미로와 같은 확대 중심, 같은 배율로 키워 놓고, 에디트 모드에서는 눈 가운데에 원래 크기로 둔다.
        /// _zoom, _originLocal, _pivotLocal, _startScale을 사용하며, 선 그리기의 위치와 크기를 바꾼다.
        /// </summary>
        private void PlaceView()
        {
            Vector3 local = Vector3.zero;
            float scale = 1f;
            if (Application.isPlaying)
            {
                float m = Magnify(_zoom);
                local = _pivotLocal + (_originLocal - _pivotLocal) * m;
                scale = Mathf.Min(_startScale, MAX_START_SCALE) * m;
            }
            Lines.Place(local, scale);
        }

        /// <summary>
        /// 만들어 둔 선 오브젝트와 눈동자 가림을 모두 지운다.
        /// 입력값은 없으며, 선 그리기와 가림의 자식 오브젝트를 비운다.
        /// </summary>
        private void DestroyLines()
        {
            if (_lines != null) _lines.Destroy();
            if (_zoomFx != null) _zoomFx.DestroyMask();
        }
    }
}
