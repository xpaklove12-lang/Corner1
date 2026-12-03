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
        private const float ANGLE_EPS = 0.01f;
        private const float RADIUS_EPS = 0.001f;
        private const int CIRCLE_SEGMENTS = 96;
        private const int MASK_TEXTURE_SIZE = 256;
        private const float MAX_START_SCALE = 0.9f;
        private const float MIN_PIECE = 0.0001f;
        private const int PIANO_KEYS = 14;
        private const float STAR_SIZE = 0.035f;
        private const int RETICLE_ARCS = 8;
        private const float RETICLE_RADIUS = 0.09f;
        private const float RETICLE_TICK_FROM = 0.13f;
        private const float RETICLE_TICK_TO = 0.22f;

        private static readonly AnimationCurve CONSTANT_WIDTH = AnimationCurve.Constant(0f, 1f, 1f);
        private static Sprite _circleSprite;

        public enum LineKind { Radial, Arc, Line }
        public enum LineTone { White, Black }
        private enum Preview { Off, Solved, Scrambled }
        private enum Phase { Closed, ZoomIn, Playing, Solved, Waiting, ZoomOut }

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
        private int[] _offsets;
        private float[] _visualDeg;
        private List<int>[] _symmetry;
        private int _selected;
        private float _t;
        private float _alpha;
        private float _glow;
        private int _openFrame;
        private bool _solvedResult;
        private Action<bool> _onClosed;
        private Action _onSolved;
        private LineRenderer _backdrop;
        private readonly List<LineRenderer> _edgeLines = new List<LineRenderer>();
        private readonly List<LineRenderer> _segmentLines = new List<LineRenderer>();
        private readonly List<float> _segmentCurveRatio = new List<float>();
        private LineRenderer _selectOuter;
        private LineRenderer _selectInner;
        // 선들을 담는 숨은 자식. 확대 정도에 맞춰 파편 자리의 작은 퍼즐에서 눈 가운데의 원래 크기로 옮긴다.
        private Transform _view;
        private float _viewScale = 1f;
        private float _zoom;
        // 이번에 연 파편 색으로 정한 뒤 원 색
        private Color _openBackdrop = Color.black;
        // 퍼즐 기준 좌표의 파편 자리와, 화면에 고정한 채 확대하는 중심
        private Vector3 _originLocal;
        private Vector3 _pivotLocal;
        private Vector3 _mazePosBefore;
        private Vector3 _mazeScaleBefore;
        private SpriteMask _mask;
        private readonly List<LineRenderer> _mazeLines = new List<LineRenderer>();
        private readonly List<SpriteMaskInteraction> _mazeLineMasks = new List<SpriteMaskInteraction>();
        private readonly List<SpriteRenderer> _mazeSprites = new List<SpriteRenderer>();
        private readonly List<SpriteMaskInteraction> _mazeSpriteMasks = new List<SpriteMaskInteraction>();
        // 함께 확대하는 오브젝트의 원래 위치와 그 선들의 원래 두께
        private readonly List<Vector3> _extraPosBefore = new List<Vector3>();
        private readonly List<LineRenderer> _extraLines = new List<LineRenderer>();
        private readonly List<float> _extraWidthBefore = new List<float>();

        /// <summary>퍼즐이 열려 있는지 (확대, 푸는 중, 풀린 뒤 머묾, 빠져나옴 모두)</summary>
        public override bool IsOpen => _phase != Phase.Closed;
        // 다 맞췄는지(IsSolved)는 공통 바탕 FragmentPuzzle로 옮김
        /// <summary>미로 벽에 곱할 투명도. 퍼즐이 나타날수록 미로가 흐려진다</summary>
        public float MazeAlpha => 1f - _alpha;
        /// <summary>층 수</summary>
        public int LayerCount => _layerEdges != null ? Mathf.Max(0, _layerEdges.Length - 1) : 0;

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
            if (_offsets == null || _offsets.Length != LayerCount) InitOffsets();
            _symmetry = BuildSymmetry();
            _onClosed = onClosed;
            _onSolved = onSolved;
            _originLocal = transform.InverseTransformPoint(origin);
            _originLocal.z = 0f;
            // 이 점을 고정한 채 확대하면, 확대가 끝났을 때 파편 속 작은 퍼즐이 눈 가운데에서 원래 크기가 된다.
            _pivotLocal = _originLocal / (1f - Mathf.Min(_startScale, MAX_START_SCALE));
            _mazePosBefore = _maze.transform.localPosition;
            _mazeScaleBefore = _maze.transform.localScale;
            SaveExtras();
            ClipMaze();
            EnsureMask();
            _mask.enabled = true;
            _zoom = 0f;
            _selected = 0;
            _glow = 0f;
            _t = 0f;
            _openFrame = Time.frameCount;
            _phase = Phase.ZoomIn;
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
            _segments.Clear();
            if (LayerCount == 0) return;
            // 뚜껑, 몸통 옆면, 바닥
            AddRect(-0.66f, 0.56f, 0.66f, 0.64f);
            AddLine(-0.6f, 0.56f, -0.6f, -0.62f);
            AddLine(0.6f, 0.56f, 0.6f, -0.62f);
            AddLine(-0.66f, -0.62f, 0.66f, -0.62f);
            // 악보대 판과 아래 판
            AddRect(-0.46f, 0.18f, 0.46f, 0.46f);
            AddRect(-0.46f, -0.52f, 0.46f, -0.14f);
            // 건반 받침과 건반
            AddRect(-0.68f, -0.04f, 0.68f, 0.1f);
            float keyW = 1.2f / PIANO_KEYS;
            for (int k = 1; k < PIANO_KEYS; k++)
            {
                float x = -0.6f + k * keyW;
                AddLine(x, -0.04f, x, 0.1f);
                // 검은 건반은 미와 시 뒤에는 없다.
                int note = (k - 1) % 7;
                if (note != 2 && note != 6) AddRect(x - 0.022f, 0.035f, x + 0.022f, 0.1f);
            }
            // 페달
            AddLine(-0.12f, -0.58f, -0.06f, -0.58f);
            AddLine(-0.03f, -0.58f, 0.03f, -0.58f);
            AddLine(0.06f, -0.58f, 0.12f, -0.58f);
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 그림을 성도로 채운다. 별자리 셋이 층 경계를 넘어 가운데로 이어지고, 가운데에는 아무것도 없는 자리를 가리키는 조준선이 있다.
        /// _layerEdges를 사용하며, _segments를 바꾼다.
        /// </summary>
        [ContextMenu("성도 그림으로 채우기")]
        public void FillStarChart()
        {
            _segments.Clear();
            if (LayerCount == 0) return;
            // 별자리마다 별 자리와 별을 잇는 선이다. 마지막 별은 안쪽 층에 있어 층을 맞춰야 이어진다.
            Vector2[][] constellations =
            {
                new[] { new Vector2(-0.82f, 0.3f), new Vector2(-0.66f, 0.48f), new Vector2(-0.44f, 0.56f), new Vector2(-0.24f, 0.5f), new Vector2(-0.2f, 0.28f), new Vector2(-0.04f, 0.24f) },
                new[] { new Vector2(0.86f, 0.22f), new Vector2(0.62f, 0.3f), new Vector2(0.44f, 0.14f), new Vector2(0.58f, -0.12f), new Vector2(0.8f, -0.3f) },
                new[] { new Vector2(-0.62f, -0.58f), new Vector2(-0.4f, -0.4f), new Vector2(-0.16f, -0.52f), new Vector2(0.08f, -0.7f) },
            };
            foreach (Vector2[] stars in constellations)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    AddStar(stars[i], STAR_SIZE);
                    if (i > 0) AddLine(stars[i - 1].x, stars[i - 1].y, stars[i].x, stars[i].y);
                }
            }
            // 별자리에서 갈라져 안쪽 층으로 들어가는 가지
            AddBranch(new Vector2(0.44f, 0.14f), new Vector2(0.24f, -0.06f));
            AddBranch(new Vector2(-0.16f, -0.52f), new Vector2(-0.3f, -0.78f));
            AddBranch(new Vector2(-0.4f, -0.4f), new Vector2(-0.22f, -0.18f));
            // 이어지지 않은 외딴 별
            Vector2[] loose = { new Vector2(0.3f, 0.78f), new Vector2(0.7f, 0.62f), new Vector2(-0.1f, 0.86f), new Vector2(0.48f, -0.72f), new Vector2(-0.86f, -0.18f), new Vector2(0.92f, 0f) };
            foreach (Vector2 p in loose) AddStar(p, STAR_SIZE * 0.7f);

            // 가운데 조준선. 원은 층과 같이 돌아도 모양이 같도록 같은 길이의 호로 나눈다.
            int inner = LayerCount - 1;
            for (int k = 0; k < RETICLE_ARCS; k++)
            {
                float a0 = k * 360f / RETICLE_ARCS;
                _segments.Add(new Segment(inner, LineKind.Arc, LineTone.White, a0, a0 + 360f / RETICLE_ARCS, RETICLE_RADIUS, RETICLE_RADIUS));
            }
            AddLine(RETICLE_TICK_FROM, 0f, RETICLE_TICK_TO, 0f);
            AddLine(-RETICLE_TICK_FROM, 0f, -RETICLE_TICK_TO, 0f);
            AddLine(0f, RETICLE_TICK_FROM, 0f, RETICLE_TICK_TO);
            AddLine(0f, -RETICLE_TICK_FROM, 0f, -RETICLE_TICK_TO);
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 그림을 캡슐 배치도로 채운다. 바깥 층의 큰 캡슐에서 나온 길이 층 경계를 넘어 가운데 방으로 이어지고, 관리자 구역마다 폭발 자국이 있다.
        /// _layerEdges를 사용하며, _segments를 바꾼다.
        /// </summary>
        [ContextMenu("캡슐 배치도 그림으로 채우기")]
        public void FillCapsuleMap()
        {
            _segments.Clear();
            if (LayerCount == 0) return;
            // 승객 캡슐 두 줄
            for (int i = 0; i < 7; i++)
            {
                float x = -0.45f + i * 0.15f;
                AddRect(x - 0.04f, 0.7f, x + 0.04f, 0.86f);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -0.3f + i * 0.15f;
                AddRect(x - 0.04f, -0.88f, x + 0.04f, -0.72f);
            }
            // 명단에 없는 큰 캡슐과 그 안의 칸막이
            AddRect(-0.9f, -0.14f, -0.72f, 0.24f);
            AddLine(-0.9f, 0.14f, -0.72f, 0.14f);
            // 큰 캡슐에서 가운데 방까지 이어지는 길
            AddLine(-0.72f, 0.05f, -0.52f, 0.05f);
            AddLine(-0.52f, 0.05f, -0.52f, -0.3f);
            AddLine(-0.52f, -0.3f, -0.22f, -0.3f);
            AddLine(-0.22f, -0.3f, -0.22f, 0f);
            AddLine(-0.22f, 0f, -0.14f, 0f);
            // 가운데 방. 길이 들어오는 왼쪽 벽에 문틈이 있다.
            AddLine(-0.14f, -0.12f, 0.16f, -0.12f);
            AddLine(0.16f, -0.12f, 0.16f, 0.18f);
            AddLine(0.16f, 0.18f, -0.14f, 0.18f);
            AddLine(-0.14f, 0.18f, -0.14f, 0.04f);
            AddLine(-0.14f, -0.04f, -0.14f, -0.12f);
            // 방 안의 책상
            AddLine(0.02f, 0.08f, 0.12f, 0.08f);
            // 폭발 지점 가까이에 놓인 작은 캡슐
            AddRect(0.42f, -0.3f, 0.48f, -0.18f);
            // 관리자 구역마다 남은 폭발 자국
            AddBurst(new Vector2(0.56f, -0.1f), 0.07f);
            AddBurst(new Vector2(0.34f, 0.5f), 0.06f);
            AddBurst(new Vector2(0.05f, -0.56f), 0.06f);
            EyeHooks.Repaint();
        }

        /// <summary>
        /// 폭발 자국 하나를 가운데에서 뻗는 짧은 선 여덟 개로 그림에 더한다.
        /// center(퍼즐 반지름 비율 좌표)와 size(선 끝까지의 거리)를 사용하며, _segments에 선을 더한다.
        /// </summary>
        private void AddBurst(Vector2 center, float size)
        {
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f + 0.2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float from = k % 2 == 0 ? 0.3f : 0.45f;
                Vector2 p = center + dir * size * from;
                Vector2 q = center + dir * size;
                AddLine(p.x, p.y, q.x, q.y);
            }
        }

        /// <summary>
        /// 별 하나를 작은 마름모로 그림에 더한다.
        /// p(퍼즐 반지름 비율 좌표)와 size(중심에서 꼭짓점까지)를 사용하며, _segments에 선을 더한다.
        /// </summary>
        private void AddStar(Vector2 p, float size)
        {
            AddLine(p.x - size, p.y, p.x, p.y + size);
            AddLine(p.x, p.y + size, p.x + size, p.y);
            AddLine(p.x + size, p.y, p.x, p.y - size);
            AddLine(p.x, p.y - size, p.x - size, p.y);
        }

        /// <summary>
        /// 이미 있는 별 from에서 새 별 to로 선을 긋고 to에 별을 더한다.
        /// from, to(퍼즐 반지름 비율 좌표)를 사용하며, _segments에 선을 더한다.
        /// </summary>
        private void AddBranch(Vector2 from, Vector2 to)
        {
            AddLine(from.x, from.y, to.x, to.y);
            AddStar(to, STAR_SIZE);
        }

        /// <summary>
        /// 사각형 테두리를 그림에 더한다.
        /// 두 모서리 (x0, y0), (x1, y1)(퍼즐 반지름 비율 좌표)을 사용하며, _segments에 선 네 개를 더한다.
        /// </summary>
        private void AddRect(float x0, float y0, float x1, float y1)
        {
            AddLine(x0, y0, x1, y0);
            AddLine(x1, y0, x1, y1);
            AddLine(x1, y1, x0, y1);
            AddLine(x0, y1, x0, y0);
        }

        /// <summary>
        /// 곧은 선 하나를 층 경계에서 잘라 그 조각들을 각 층의 선으로 더한다.
        /// 두 점 (x0, y0), (x1, y1)(퍼즐 반지름 비율 좌표)과 _layerEdges를 사용하며, _segments에 조각들을 더한다.
        /// </summary>
        private void AddLine(float x0, float y0, float x1, float y1)
        {
            var a = new Vector2(x0, y0);
            var d = new Vector2(x1 - x0, y1 - y0);
            for (int l = 0; l < LayerCount; l++)
            {
                float outer = _layerEdges[l];
                float inner = _layerEdges[l + 1];
                // 바깥 원 안쪽 구간에서 안쪽 원 안쪽 구간을 빼면 최대 두 조각이 남는다.
                if (!CircleSpan(a, d, outer, out float t0, out float t1)) continue;
                t0 = Mathf.Max(0f, t0);
                t1 = Mathf.Min(1f, t1);
                if (inner > 0f && CircleSpan(a, d, inner, out float s0, out float s1))
                {
                    AddPiece(l, a, d, t0, Mathf.Min(t1, s0));
                    AddPiece(l, a, d, Mathf.Max(t0, s1), t1);
                }
                else AddPiece(l, a, d, t0, t1);
            }
        }

        /// <summary>
        /// 선 a + t·d가 반지름 r인 원 안에 있는 t 구간을 구한다.
        /// a, d, r을 사용하며, 원과 만나면 true와 구간 (t0, t1)을 반환한다.
        /// </summary>
        private static bool CircleSpan(Vector2 a, Vector2 d, float r, out float t0, out float t1)
        {
            float qa = Vector2.Dot(d, d);
            float qb = 2f * Vector2.Dot(a, d);
            float qc = Vector2.Dot(a, a) - r * r;
            float disc = qb * qb - 4f * qa * qc;
            t0 = t1 = 0f;
            if (qa <= 0f || disc <= 0f) return false;
            float root = Mathf.Sqrt(disc);
            t0 = (-qb - root) / (2f * qa);
            t1 = (-qb + root) / (2f * qa);
            return true;
        }

        /// <summary>
        /// 선 a + t·d의 t0~t1 조각을 층 layer의 선으로 더한다. 너무 짧은 조각은 버린다.
        /// layer, a, d, t0, t1을 사용하며, _segments에 극좌표 선 하나를 더한다.
        /// </summary>
        private void AddPiece(int layer, Vector2 a, Vector2 d, float t0, float t1)
        {
            if (t1 - t0 < MIN_PIECE) return;
            Vector2 p = a + d * t0;
            Vector2 q = a + d * t1;
            _segments.Add(new Segment(layer, LineKind.Line, LineTone.White,
                Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg, p.magnitude, q.magnitude));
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
        /// dt와 키보드, 게임패드 입력을 사용하며, _selected, _offsets, _visualDeg, 단계를 바꾼다.
        /// </summary>
        private void TickPlaying(float dt)
        {
            TurnVisuals(dt);
            // 퍼즐이 열린 프레임의 입력과 다른 창이 막은 입력은 받지 않는다.
            if (_openFrame == Time.frameCount || DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput) return;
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
            _offsets[_selected] += left ? 1 : -1;
            if (FindAlignment(out int shift)) BeginSolved(shift);
        }

        /// <summary>
        /// 다 맞춘 뒤 층이 원래 방향으로 함께 돌고 선이 빛나며 머문다. 머무는 시간이 지나면 onSolved를 부르고 기다리거나, 없으면 축소를 시작한다.
        /// dt와 _solvedHoldSeconds, _onSolved를 사용하며, _visualDeg, _glow, _t, 단계를 바꾸고 _onSolved를 부른다.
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
        /// 미로와 함께 확대할 오브젝트들을 확대 중심에 고정한 채 배율만큼 키운다. 배율 1이면 열기 전 자리와 크기 그대로다.
        /// 함께 확대하는 오브젝트는 Transform 크기로 커지지 않는 선 두께도 배율만큼 키운다.
        /// e, _pivotLocal, 열기 전 값들을 사용하며, 미로와 함께 확대하는 오브젝트의 위치, 크기, 선 두께를 바꾼다.
        /// </summary>
        private void ApplyMazeZoom(float e)
        {
            float m = Magnify(e);
            Transform maze = _maze.transform;
            maze.localPosition = ZoomedPosition(maze, _mazePosBefore, m);
            maze.localScale = new Vector3(_mazeScaleBefore.x * m, _mazeScaleBefore.y * m, _mazeScaleBefore.z);
            for (int i = 0; i < _zoomWith.Length; i++)
                if (_zoomWith[i] != null) _zoomWith[i].localPosition = ZoomedPosition(_zoomWith[i], _extraPosBefore[i], m);
            for (int i = 0; i < _extraLines.Count; i++)
                if (_extraLines[i] != null) _extraLines[i].widthMultiplier = _extraWidthBefore[i] * m;
        }

        /// <summary>
        /// 확대 중심을 고정한 채 배율만큼 키웠을 때의 위치를 구한다.
        /// target(옮길 Transform), before(열기 전 부모 기준 위치), m(배율), _pivotLocal을 사용하며, 부모 기준 위치를 반환한다.
        /// </summary>
        private Vector3 ZoomedPosition(Transform target, Vector3 before, float m)
        {
            // 확대 중심을 대상의 부모 기준 좌표로 옮겨 계산한다.
            Vector3 world = transform.TransformPoint(_pivotLocal);
            Vector3 pivot = target.parent != null ? target.parent.InverseTransformPoint(world) : world;
            Vector3 pos = pivot + (before - pivot) * m;
            pos.z = before.z;
            return pos;
        }

        /// <summary>
        /// 함께 확대할 오브젝트의 위치와 선 두께를 기억하고, 그 선들이 눈동자 원 안에서만 보이게 한다.
        /// _zoomWith를 사용하며, 기억 목록과 그 선들의 가림 설정을 바꾼다.
        /// </summary>
        private void SaveExtras()
        {
            _extraPosBefore.Clear();
            _extraLines.Clear();
            _extraWidthBefore.Clear();
            var lines = new List<LineRenderer>();
            foreach (Transform t in _zoomWith)
            {
                _extraPosBefore.Add(t != null ? t.localPosition : Vector3.zero);
                if (t == null) continue;
                t.GetComponentsInChildren(true, lines);
                foreach (LineRenderer lr in lines)
                {
                    _extraLines.Add(lr);
                    _extraWidthBefore.Add(lr.widthMultiplier);
                }
            }
        }

        /// <summary>
        /// 미로의 선과 그림이 눈동자 원 안에서만 보이게 한다. 원래 가림 설정은 기억해 둔다.
        /// _maze의 LineRenderer, SpriteRenderer를 사용하며, 그 가림 설정과 기억 목록을 바꾼다.
        /// </summary>
        private void ClipMaze()
        {
            _maze.GetComponentsInChildren(true, _mazeLines);
            _maze.GetComponentsInChildren(true, _mazeSprites);
            _mazeLineMasks.Clear();
            _mazeSpriteMasks.Clear();
            foreach (LineRenderer lr in _mazeLines)
            {
                _mazeLineMasks.Add(lr.maskInteraction);
                lr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            foreach (SpriteRenderer sr in _mazeSprites)
            {
                _mazeSpriteMasks.Add(sr.maskInteraction);
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            // 함께 확대하는 오브젝트의 선도 같은 목록으로 가리고 되돌린다.
            foreach (LineRenderer lr in _extraLines)
            {
                _mazeLines.Add(lr);
                _mazeLineMasks.Add(lr.maskInteraction);
                lr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
        }

        /// <summary>
        /// 미로를 열기 전 자리, 크기, 가림 설정으로 되돌리고 눈동자 가림을 끈다.
        /// 기억해 둔 미로 값을 사용하며, 미로 Transform, 미로 렌더러의 가림 설정, _mask를 바꾼다.
        /// </summary>
        private void RestoreMaze()
        {
            _maze.transform.localPosition = _mazePosBefore;
            _maze.transform.localScale = _mazeScaleBefore;
            for (int i = 0; i < _zoomWith.Length && i < _extraPosBefore.Count; i++)
                if (_zoomWith[i] != null) _zoomWith[i].localPosition = _extraPosBefore[i];
            for (int i = 0; i < _extraLines.Count; i++)
                if (_extraLines[i] != null) _extraLines[i].widthMultiplier = _extraWidthBefore[i];
            _extraPosBefore.Clear();
            _extraLines.Clear();
            _extraWidthBefore.Clear();
            for (int i = 0; i < _mazeLines.Count; i++) if (_mazeLines[i] != null) _mazeLines[i].maskInteraction = _mazeLineMasks[i];
            for (int i = 0; i < _mazeSprites.Count; i++) if (_mazeSprites[i] != null) _mazeSprites[i].maskInteraction = _mazeSpriteMasks[i];
            _mazeLines.Clear();
            _mazeSprites.Clear();
            _mazeLineMasks.Clear();
            _mazeSpriteMasks.Clear();
            if (_mask != null) _mask.enabled = false;
        }

        /// <summary>
        /// 눈동자 원 모양의 가림(SpriteMask)을 저장하지 않는 숨은 자식으로 준비한다. 원 그림은 한 번 만들어 함께 쓴다.
        /// _clipRadius를 사용하며, _mask와 _circleSprite를 바꾼다.
        /// </summary>
        private void EnsureMask()
        {
            if (_circleSprite == null) _circleSprite = CreateCircleSprite();
            if (_mask == null)
            {
                var go = new GameObject("눈동자 가림") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(transform, false);
                _mask = go.AddComponent<SpriteMask>();
                _mask.sprite = _circleSprite;
            }
            // 원 그림은 지름 2단위라 반지름만큼 키우면 눈동자 원이 된다.
            _mask.transform.localScale = new Vector3(_clipRadius, _clipRadius, 1f);
        }

        /// <summary>
        /// 지름 2단위의 꽉 찬 원 Sprite를 만든다.
        /// 입력값은 없으며, 만든 Sprite를 반환한다.
        /// </summary>
        private static Sprite CreateCircleSprite()
        {
            int n = MASK_TEXTURE_SIZE;
            var tex = new Texture2D(n, n, TextureFormat.Alpha8, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)(d <= c ? 255 : 0));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n * 0.5f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>
        /// 다 맞춘 단계로 넘어간다. 모든 층을 shift칸만큼 함께 돌려 그림을 원래 방향으로 되돌린다.
        /// shift(가장 짧은 방향의 칸 수)를 사용하며, _offsets, IsSolved, _t, 단계를 바꾼다.
        /// </summary>
        private void BeginSolved(int shift)
        {
            for (int i = 0; i < _offsets.Length; i++) _offsets[i] -= shift;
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
            _solvedResult = solved;
            _t = 0f;
            _phase = Phase.ZoomOut;
            if (_hint != null) _hint.SetActive(false);
        }

        /// <summary>
        /// 화면에 보이는 층 각도를 목표 칸 각도로 한 칸 시간에 맞춰 옮긴다.
        /// dt, _offsets, _turnSeconds를 사용하며, _visualDeg를 바꾼다.
        /// </summary>
        private void TurnVisuals(float dt)
        {
            float stepDeg = 360f / _steps;
            float speed = stepDeg / Mathf.Max(0.01f, _turnSeconds);
            for (int i = 0; i < _visualDeg.Length; i++)
                _visualDeg[i] = Mathf.MoveTowards(_visualDeg[i], _offsets[i] * stepDeg, speed * dt);
        }

        /// <summary>
        /// 층 상태를 처음 어긋난 칸으로 맞춘다. 적지 않은 층은 0칸이다.
        /// _startOffsets와 층 수를 사용하며, _offsets와 _visualDeg를 바꾼다.
        /// </summary>
        private void InitOffsets()
        {
            int layers = LayerCount;
            float stepDeg = 360f / _steps;
            _offsets = new int[layers];
            _visualDeg = new float[layers];
            for (int i = 0; i < layers; i++)
            {
                _offsets[i] = _startOffsets != null && i < _startOffsets.Length ? _startOffsets[i] : 0;
                _visualDeg[i] = _offsets[i] * stepDeg;
            }
        }

        /// <summary>
        /// 층마다 돌려도 그림이 똑같아 보이는 칸 수를 모은다. 0칸은 항상 들어간다.
        /// _segments와 _steps를 사용하며, 층별 칸 수 목록을 반환한다.
        /// </summary>
        private List<int>[] BuildSymmetry()
        {
            var result = new List<int>[LayerCount];
            float stepDeg = 360f / _steps;
            for (int l = 0; l < result.Length; l++)
            {
                result[l] = new List<int>();
                for (int k = 0; k < _steps; k++)
                    if (LayerMatchesRotated(l, k * stepDeg)) result[l].Add(k);
            }
            return result;
        }

        /// <summary>
        /// 한 층의 선들을 deg만큼 돌렸을 때 원래 선들과 겹치는지 본다.
        /// layer, deg, _segments를 사용하며, 모든 선이 같은 층의 같은 선과 겹치면 true를 반환한다.
        /// </summary>
        private bool LayerMatchesRotated(int layer, float deg)
        {
            foreach (Segment s in _segments)
            {
                if (s.Layer != layer) continue;
                bool found = false;
                foreach (Segment o in _segments)
                {
                    if (o.Layer != layer || o.Kind != s.Kind || o.Tone != s.Tone) continue;
                    if (Mathf.Abs(o.RadiusFrom - s.RadiusFrom) > RADIUS_EPS) continue;
                    if (Mathf.Abs(Mathf.DeltaAngle(o.Angle, s.Angle + deg)) > ANGLE_EPS) continue;
                    if (s.Kind != LineKind.Arc && Mathf.Abs(o.RadiusTo - s.RadiusTo) > RADIUS_EPS) continue;
                    if (s.Kind != LineKind.Radial && Mathf.Abs(Mathf.DeltaAngle(o.AngleEnd, s.AngleEnd + deg)) > ANGLE_EPS) continue;
                    found = true;
                    break;
                }
                if (!found) return false;
            }
            return true;
        }

        /// <summary>
        /// 모든 층을 같은 칸만큼 함께 되돌리면 원래 그림이 되는지 찾는다. 선이 모두 이어진 상태다.
        /// _offsets와 _symmetry를 사용하며, 찾으면 true와 가장 짧은 방향의 되돌릴 칸 수를 반환한다.
        /// </summary>
        private bool FindAlignment(out int shift)
        {
            for (int g = 0; g < _steps; g++)
            {
                bool all = true;
                for (int l = 0; l < _offsets.Length && all; l++)
                {
                    int k = ((_offsets[l] - g) % _steps + _steps) % _steps;
                    all = _symmetry[l].Contains(k);
                }
                if (!all) continue;
                shift = g <= _steps / 2 ? g : g - _steps;
                return true;
            }
            shift = 0;
            return false;
        }

        /// <summary>
        /// 층의 지금 화면 각도를 구한다. 에디트 모드에서는 미리보기 설정을 따른다.
        /// layer, _visualDeg, _preview, _startOffsets를 사용하며, 각도(도)를 반환한다.
        /// </summary>
        private float LayerDeg(int layer)
        {
            if (Application.isPlaying) return _visualDeg != null && layer < _visualDeg.Length ? _visualDeg[layer] : 0f;
            if (_preview != Preview.Scrambled || _startOffsets == null || layer >= _startOffsets.Length) return 0f;
            return _startOffsets[layer] * 360f / _steps;
        }

        /// <summary>
        /// 뒤 원, 층 경계, 선, 고른 층 표시를 그린다. 보이지 않을 때는 모두 끈다.
        /// 지금 단계, _alpha, _glow, 층 각도, 그림 설정을 사용하며, 자식 LineRenderer들의 점, 두께, 색, 표시 상태를 바꾼다.
        /// </summary>
        private void Draw()
        {
            bool show = Application.isPlaying ? _alpha > 0f : _preview != Preview.Off;
            if (!show)
            {
                SetLinesEnabled(false);
                return;
            }
            if (_maze == null) return;
            EnsureLines();
            float alpha = Application.isPlaying ? _alpha : 1f;
            bool playing = Application.isPlaying && _phase == Phase.Playing;
            PlaceView();

            Shapes.SetBlob(_backdrop, _radius * 2f * _viewScale);
            Shapes.SetColor(_backdrop, Faded(Application.isPlaying ? _openBackdrop : _backdropColor, alpha));
            _backdrop.sortingOrder = _sortingOrder;
            _backdrop.enabled = true;

            Color edge = Color.Lerp(_edgeColor, _solvedColor, _glow);
            for (int i = 0; i < _edgeLines.Count; i++)
            {
                LineRenderer lr = _edgeLines[i];
                Shapes.SetCircle(lr, _layerEdges[i] * _radius, CIRCLE_SEGMENTS);
                lr.widthMultiplier = _edgeWidth * _viewScale;
                Shapes.SetColor(lr, Faded(edge, alpha));
                lr.sortingOrder = _sortingOrder + 1;
                // 반지름 0인 중심 경계는 점으로 찍히지 않게 끈다.
                lr.enabled = _layerEdges[i] > 0f;
            }

            for (int i = 0; i < _segments.Count; i++) DrawSegment(i, alpha, playing);

            _selectOuter.enabled = playing;
            _selectInner.enabled = playing;
            if (!playing) return;
            DrawSelectRing(_selectOuter, _layerEdges[_selected], alpha);
            DrawSelectRing(_selectInner, _layerEdges[_selected + 1], alpha);
            _selectInner.enabled = _layerEdges[_selected + 1] > 0f;
        }

        /// <summary>
        /// 선 하나를 그 층의 지금 각도로 그린다. 검은 방사선은 바깥으로 갈수록 넓어지는 건반 모양이다.
        /// index(선 번호), alpha, playing(푸는 중인지)과 선 설정을 사용하며, 그 선의 LineRenderer를 바꾼다.
        /// </summary>
        private void DrawSegment(int index, float alpha, bool playing)
        {
            Segment s = _segments[index];
            LineRenderer lr = _segmentLines[index];
            bool black = s.Tone == LineTone.Black;
            float deg = LayerDeg(s.Layer);
            float ratio = 1f;
            if (s.Kind == LineKind.Radial)
            {
                float a = s.Angle + deg;
                float outer = Mathf.Max(s.RadiusFrom, s.RadiusTo) * _radius;
                float inner = Mathf.Min(s.RadiusFrom, s.RadiusTo) * _radius;
                Shapes.SetPoints(lr, new[] { Shapes.Polar(outer, a), Shapes.Polar(inner, a) }, false);
                if (black && outer > 0f)
                {
                    // 바깥 끝의 호 길이를 두께로 쓰고, 안쪽으로 갈수록 반지름에 비례해 좁힌다.
                    lr.widthMultiplier = outer * _blackDegrees * Mathf.Deg2Rad * _viewScale;
                    ratio = inner / outer;
                }
                else lr.widthMultiplier = _whiteWidth * _viewScale;
            }
            else if (s.Kind == LineKind.Line)
            {
                Shapes.SetPoints(lr, new[] { Shapes.Polar(s.RadiusFrom * _radius, s.Angle + deg), Shapes.Polar(s.RadiusTo * _radius, s.AngleEnd + deg) }, false);
                lr.widthMultiplier = _whiteWidth * _viewScale;
            }
            else
            {
                float span = Mathf.Abs(s.AngleEnd - s.Angle);
                Shapes.SetArc(lr, s.RadiusFrom * _radius, s.Angle + deg, s.AngleEnd + deg, Mathf.Max(4, Mathf.CeilToInt(span / 4f)));
                lr.widthMultiplier = _whiteWidth * _viewScale;
            }
            if (!Mathf.Approximately(_segmentCurveRatio[index], ratio))
            {
                _segmentCurveRatio[index] = ratio;
                lr.widthCurve = Mathf.Approximately(ratio, 1f) ? CONSTANT_WIDTH : AnimationCurve.Linear(0f, 1f, 1f, ratio);
            }
            Color c = black ? _blackColor : Color.Lerp(_whiteColor, _solvedColor, _glow);
            float a2 = alpha * (playing && s.Layer != _selected ? _unselectedAlpha : 1f);
            Shapes.SetColor(lr, Faded(c, a2));
            // 검은 건반은 흰 경계선 위에 놓인다.
            lr.sortingOrder = _sortingOrder + (black ? 3 : 2);
            lr.enabled = s.Layer >= 0 && s.Layer < LayerCount;
        }

        /// <summary>
        /// 고른 층의 경계 원 하나를 그린다.
        /// lr, edge(반지름 비율), alpha와 _selectColor를 사용하며, lr의 점, 두께, 색을 바꾼다.
        /// </summary>
        private void DrawSelectRing(LineRenderer lr, float edge, float alpha)
        {
            Shapes.SetCircle(lr, edge * _radius, CIRCLE_SEGMENTS);
            lr.widthMultiplier = _selectWidth * _viewScale;
            Shapes.SetColor(lr, Faded(_selectColor, alpha));
            lr.sortingOrder = _sortingOrder + 4;
        }

        /// <summary>
        /// 색의 투명도에 배율을 곱한다.
        /// c와 alpha를 사용하며, 곱한 색을 반환한다.
        /// </summary>
        private static Color Faded(Color c, float alpha)
        {
            c.a *= alpha;
            return c;
        }

        /// <summary>
        /// 선들을 담은 자식을 놓는다. Play 중에는 파편 자리의 작은 퍼즐을 미로와 같은 확대 중심, 같은 배율로 키워 놓고, 에디트 모드에서는 눈 가운데에 원래 크기로 둔다.
        /// _zoom, _originLocal, _pivotLocal, _startScale을 사용하며, _view의 위치와 크기, _viewScale을 바꾼다.
        /// </summary>
        private void PlaceView()
        {
            Vector3 local = Vector3.zero;
            _viewScale = 1f;
            if (Application.isPlaying)
            {
                float m = Magnify(_zoom);
                local = _pivotLocal + (_originLocal - _pivotLocal) * m;
                _viewScale = Mathf.Min(_startScale, MAX_START_SCALE) * m;
            }
            _view.localPosition = local;
            _view.localScale = new Vector3(_viewScale, _viewScale, 1f);
        }

        /// <summary>
        /// 그림에 필요한 LineRenderer 수를 맞춘다. 선 오브젝트는 씬에 저장하지 않는 숨은 자식이다.
        /// _layerEdges, _segments, 미로 선 재질을 사용하며, 선 목록을 바꾼다.
        /// </summary>
        private void EnsureLines()
        {
            Material mat = _maze.LineMaterial;
            if (_view == null)
            {
                var view = new GameObject("보기") { hideFlags = HideFlags.HideAndDontSave };
                view.transform.SetParent(transform, false);
                _view = view.transform;
            }
            if (_backdrop == null) _backdrop = CreateLine("뒤 원", mat, 16);
            if (_selectOuter == null) _selectOuter = CreateLine("고른 층 바깥", mat, 0);
            if (_selectInner == null) _selectInner = CreateLine("고른 층 안쪽", mat, 0);
            int edges = _layerEdges != null ? _layerEdges.Length : 0;
            while (_edgeLines.Count < edges) _edgeLines.Add(CreateLine("층 경계", mat, 0));
            while (_edgeLines.Count > edges) RemoveLast(_edgeLines);
            while (_segmentLines.Count < _segments.Count)
            {
                _segmentLines.Add(CreateLine("선", mat, 0));
                _segmentCurveRatio.Add(1f);
            }
            while (_segmentLines.Count > _segments.Count)
            {
                RemoveLast(_segmentLines);
                _segmentCurveRatio.RemoveAt(_segmentCurveRatio.Count - 1);
            }
        }

        /// <summary>
        /// 저장하지 않는 숨은 자식 오브젝트에 LineRenderer를 만든다.
        /// name, mat, caps(둥근 끝 꼭짓점 수)를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateLine(string name, Material mat, int caps)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(_view, false);
            LineRenderer lr = Shapes.Ensure(go, mat, caps);
            lr.numCornerVertices = 0;
            // Play 중에는 눈동자 원 밖으로 넘치지 않게 자른다. 에디트 모드 미리보기에는 가림이 없다.
            lr.maskInteraction = Application.isPlaying ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
            lr.enabled = false;
            return lr;
        }

        /// <summary>
        /// 목록의 마지막 선 오브젝트를 지운다.
        /// list를 사용하며, list와 자식 오브젝트를 바꾼다.
        /// </summary>
        private static void RemoveLast(List<LineRenderer> list)
        {
            LineRenderer lr = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            if (lr != null) DestroyLine(lr.gameObject);
        }

        /// <summary>
        /// 만들어 둔 선 오브젝트를 모두 지운다.
        /// 입력값은 없으며, 선 목록과 자식 오브젝트를 비운다.
        /// </summary>
        private void DestroyLines()
        {
            if (_backdrop != null) DestroyLine(_backdrop.gameObject);
            if (_selectOuter != null) DestroyLine(_selectOuter.gameObject);
            if (_selectInner != null) DestroyLine(_selectInner.gameObject);
            foreach (LineRenderer lr in _edgeLines) if (lr != null) DestroyLine(lr.gameObject);
            foreach (LineRenderer lr in _segmentLines) if (lr != null) DestroyLine(lr.gameObject);
            if (_view != null) DestroyLine(_view.gameObject);
            if (_mask != null) DestroyLine(_mask.gameObject);
            _view = null;
            _mask = null;
            _backdrop = null;
            _selectOuter = null;
            _selectInner = null;
            _edgeLines.Clear();
            _segmentLines.Clear();
            _segmentCurveRatio.Clear();
        }

        /// <summary>
        /// 저장하지 않는 선 오브젝트를 지운다. 에디트 모드에서는 바로 지운다.
        /// go를 사용하며, 반환값은 없다.
        /// </summary>
        private static void DestroyLine(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        /// <summary>
        /// 만들어 둔 선을 모두 켜거나 끈다.
        /// on을 사용하며, 선들의 enabled를 바꾼다.
        /// </summary>
        private void SetLinesEnabled(bool on)
        {
            if (_backdrop != null) _backdrop.enabled = on;
            if (_selectOuter != null) _selectOuter.enabled = on;
            if (_selectInner != null) _selectInner.enabled = on;
            foreach (LineRenderer lr in _edgeLines) if (lr != null) lr.enabled = on;
            foreach (LineRenderer lr in _segmentLines) if (lr != null) lr.enabled = on;
        }
    }
}
