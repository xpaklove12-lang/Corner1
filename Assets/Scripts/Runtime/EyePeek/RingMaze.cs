using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 안의 링 미로. 스테이지 배치를 읽어 층마다 경계, 벽, 노드를 2D 스프라이트 프리팹 조각으로 놓고, 층을 칸 단위로 돌린다.
    /// 경계 호와 바깥 테두리는 막대 조각을 이어 만들고, 벽은 막대 하나, 바탕과 고른 층 띠는 원 스프라이트로 만든다.
    /// 층의 그림은 층마다 따로 묶여 있어 층을 돌리면 벽, 회전 노드, 워프홀이 함께 돈다. 고정 노드는 화면에 고정된다.
    /// 한 층에는 고정 노드만 두거나, 회전 노드와 워프홀만 둔다. 고정 노드 층은 경계와 벽을 다른 색으로 그린다.
    /// 동공을 감싸는 경계(가장 안쪽 층의 안쪽 경계)는 돌지 않는다.
    /// 그림은 Play 중 이 오브젝트 아래에 만들며, 에디트 모드에서는 선택했을 때 기즈모로 지금 스테이지 배치를 보여 준다.
    /// 에디트 모드 미리보기를 켜면 Play 전에도 시작 스테이지를 그려 보여 주며, 그 그림은 씬에 저장되지 않는다.
    /// </summary>
    [ExecuteAlways]
    public class RingMaze : MonoBehaviour
    {
        // 층 경계 한 칸의 호와 바깥 테두리 한 바퀴를 잇는 막대 수
        private const int ARC_SEGMENTS = 8;
        private const int RIM_SEGMENTS = 96;
        private const int MAX_CHECK_STATES = 4000000;

        // 새 미로가 나타나는 동안 되돌릴 조각 하나의 원래 크기와 색, 그 조각이 나타나는 단계
        private struct AppearPiece
        {
            public SpriteRenderer Sprite;
            public Vector3 Scale;
            public Color Color;
            public int Step;
        }

        [Header("스테이지")]
        [Tooltip("스테이지 배치 에셋 목록. 동공에 닿으면 순서대로 다음 스테이지로 간다")]
        [SerializeField] private RingMazeStage[] _stages = new RingMazeStage[0];
        [Tooltip("Play를 시작할 스테이지 번호. 기즈모도 이 스테이지를 보여 준다")]
        [SerializeField, Min(0)] private int _startStage;

        [Header("모양")]
        [Tooltip("가장 바깥 층의 바깥 반지름")]
        [SerializeField, Min(0.1f)] private float _outerRadius = 3f;
        [Tooltip("가장 안쪽 층의 안쪽 반지름. 이 안이 동공이다")]
        [SerializeField, Min(0.05f)] private float _innerRadius = 0.9f;
        [Tooltip("층 한 칸이 빠르게 출발해 천천히 멈추기까지 걸리는 시간(초). 돌고 있는 중에 다시 누르면 그 자리에서 이 시간만큼 다시 미끄러진다")]
        [SerializeField, Min(0.01f)] private float _turnGlideSeconds = 0.28f;
        [Tooltip("층이 멈출 때의 감속 정도. 1이면 같은 빠르기로 움직이다 멈추고, 클수록 처음에 빠르고 끝에서 더 천천히 멈춘다")]
        [SerializeField, Min(1f)] private float _turnEasePower = 3f;
        [Tooltip("켜면 층 수에 맞춰 노드와 플레이어 크기를 줄이거나 키운다. 층 폭이 기준 층 수일 때와 같은 비율로 바뀐다")]
        [SerializeField] private bool _scaleWithRings;
        [Tooltip("노드와 플레이어가 Inspector에 적은 크기 그대로 보이는 층 수")]
        [SerializeField, Min(1)] private int _sizeReferenceRings = 4;

        [Header("그리기")]
        [Tooltip("층 경계 호, 벽, 바깥 테두리를 이루는 막대 조각 프리팹. 끝이 둥근 막대 스프라이트이고, 길이는 코드가 맞춘다")]
        [SerializeField] private SpriteRenderer _barPrefab;
        [Tooltip("미로 바탕 원판 프리팹. 원 스프라이트이고, 크기는 코드가 미로 크기에 맞춘다")]
        [SerializeField] private SpriteRenderer _discPrefab;
        [Tooltip("고른 층 띠 프리팹. 원 스프라이트에 안쪽을 가리는 스프라이트 마스크가 달려 있고, 크기는 코드가 고른 층에 맞춘다")]
        [SerializeField] private SpriteRenderer _bandPrefab;
        [Tooltip("스테이지가 바뀔 때 퍼지는 파동 선 재질")]
        [SerializeField] private Material _lineMaterial;
        [Tooltip("층 경계, 벽, 바깥 테두리 막대의 두께")]
        [SerializeField, Min(0.005f)] private float _wallWidth = 0.06f;
        [SerializeField, Range(0f, 0.35f)] private float _penPressure = 0.16f;
        [SerializeField, Range(1f, 1.8f)] private float _selectedWidthScale = 1.32f;
        [SerializeField] private Color _wallColor = Color.white;
        [Tooltip("고정 노드가 있는 층의 경계와 벽 색. 그 층은 벽과 뚫린 칸만 노드 밑에서 돈다")]
        [SerializeField] private Color _fixedRingWallColor = new Color(0.7f, 1f, 0.75f, 1f);
        [Tooltip("동공을 감싸는 돌지 않는 경계의 색")]
        [SerializeField] private Color _coreWallColor = new Color(1f, 0.45f, 0.45f, 1f);
        [Tooltip("W, S로 고른 층의 경계와 벽 색")]
        [SerializeField] private Color _selectedWallColor = new Color(1f, 0.85f, 0.1f, 1f);
        [Tooltip("고른 층 전체에 까는 띠의 색. 어느 층을 골랐는지 영역으로 보여 준다")]
        [SerializeField] private Color _selectedBandColor = new Color(1f, 0.85f, 0.1f, 0.12f);
        [Tooltip("기즈모에 그리는 노드 크기. 노드와 워프홀 그림의 크기는 각 프리팹에서 정한다")]
        [SerializeField, Min(0.01f)] private float _nodeRadius = 0.13f;
        [Tooltip("회전 노드 프리팹. 층과 함께 돈다")]
        [SerializeField] private RingNodeView _rotatingNodePrefab;
        [Tooltip("고정 노드 프리팹. 화면에 고정된다")]
        [SerializeField] private RingNodeView _fixedNodePrefab;
        [Tooltip("고정 노드의 칸 모양 판이 층 폭(안쪽에서 바깥쪽 방향)을 차지하는 비율. 남는 만큼을 안쪽과 바깥쪽 경계에서 반씩 들인다")]
        [SerializeField, Range(0.3f, 1f)] private float _tileFill = 0.8f;
        [Tooltip("고정 노드의 칸 모양 판을 칸의 양옆 경계에서 들이는 거리")]
        [SerializeField, Min(0f)] private float _tileSideInset = 0.07f;
        [Tooltip("칸 모양 판의 테두리 두께")]
        [SerializeField, Min(0.005f)] private float _tileOutlineWidth = 0.05f;
        [Tooltip("사라지는 고정 노드의 끊긴 테두리 토막 두께")]
        [SerializeField, Min(0.005f)] private float _tileDashWidth = 0.0275f;
        [Tooltip("끊긴 테두리 토막 하나와 틈을 합친 길이")]
        [SerializeField, Min(0.01f)] private float _tileDashPeriod = 0.11f;
        [Tooltip("끊긴 테두리에서 토막이 차지하는 비율")]
        [SerializeField, Range(0.1f, 0.9f)] private float _tileDashFill = 0.6f;
        [Tooltip("칸 모양 판 뒤 그림자가 판보다 바깥으로 번지는 거리")]
        [SerializeField, Min(0f)] private float _tileShadowSpread = 0.05f;
        [Tooltip("칸 모양 판 그림(속, 그림자, 서 있음 표시)을 만들 때 미로 길이 1에 쓰는 픽셀 수")]
        [SerializeField, Min(50f)] private float _tilePixelsPerUnit = 400f;
        [Tooltip("워프홀 구멍 프리팹. 놓인 층과 함께 돌고, 쌍마다 워프홀 색으로 칠한다")]
        [SerializeField] private RingWarpView _warpPrefab;
        [Tooltip("사라지는 노드가 옅어지며 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _vanishSeconds = 0.35f;
        [Tooltip("사라지는 노드가 사라지며 커지는 배율")]
        [SerializeField, Min(1f)] private float _vanishGrowScale = 1.4f;
        [Tooltip("워프홀 쌍마다의 색. 쌍 번호 순서로 쓰고, 모자라면 처음부터 다시 쓴다")]
        [SerializeField] private Color[] _warpColors =
        {
            new Color(0.75f, 0.45f, 1f, 1f),
            new Color(1f, 0.55f, 0.2f, 1f),
            new Color(0.3f, 1f, 0.9f, 1f),
        };
        [Tooltip("미로 막대의 Sorting Order. 눈 그림 위, 플레이어 빛 아래에 둔다. 고른 층 띠는 하나 아래, 바탕 원판은 둘 아래에 그린다")]
        [SerializeField] private int _sortingOrder = 6;

        [Header("미로 바탕")]
        [Tooltip("미로 영역에 까는 원판 색. 홍채 결을 가려 선이 잘 보이게 한다. 알파가 0이면 깔지 않는다")]
        [SerializeField] private Color _backdropColor = new Color(0f, 0f, 0f, 0.55f);
        [Tooltip("미로가 처음 나타나기 시작한 뒤 원판이 다 깔리는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _backdropFadeSeconds = 0.8f;

        [Header("에디트 모드 미리보기")]
        [Tooltip("켜면 Play 전 에디트 모드에서도 시작 스테이지 미로를 그려 보여 준다. 미리보기 그림은 씬에 저장되지 않는다")]
        [SerializeField] private bool _editPreview;

        // 지금 스테이지의 그림을 모두 담는 오브젝트
        private GameObject _drawing;
        // 층마다 그림을 묶는 오브젝트와 그 층의 경계, 벽 막대
        private Transform[] _ringRoots = new Transform[0];
        private List<SpriteRenderer>[] _ringWalls = new List<SpriteRenderer>[0];
        // 워프홀 구멍마다의 그림과 놓인 층
        private readonly List<RingWarpView> _warpViews = new List<RingWarpView>();
        private readonly List<int> _warpRings = new List<int>();
        // 고른 층 전체에 까는 띠와 그 안쪽을 가리는 마스크
        private SpriteRenderer _selectedBand;
        private SpriteMask _selectedBandMask;
        // 층마다 실제 회전(칸)과 화면에 보이는 회전
        private int[] _turns = new int[0];
        private float[] _shownTurns = new float[0];
        // 층마다 지금 미끄러지는 출발 회전, 목표 회전(칸), 출발한 뒤 지난 시간
        private float[] _glideFrom = new float[0];
        private int[] _glideGoal = new int[0];
        private float[] _glideTime = new float[0];
        private int _selectedRing = -1;
        private int _stage;
        private RingMazeLayout _activeLayout;
        private float[] _trackRadii;
        // 새 미로가 나타나는 동안 원래 크기와 색을 기억해 둔 조각들. 다 나타나면 비운다.
        private readonly List<AppearPiece> _appearPieces = new List<AppearPiece>();
        // 노드마다의 선과 색, 사라진 노드 비트, 사라지기 시작한 뒤 지난 시간(음수면 사라지는 중 아님)
        private RingNodeView[] _nodeViews = new RingNodeView[0];
        private int _gone;
        private float[] _vanishT = new float[0];
        // 미로 영역에 까는 원판. 그림 묶음 밖에 두어 스테이지가 바뀌어도 남는다.
        private SpriteRenderer _backdrop;
        // 원판을 깔기 시작했는지와 깔린 정도(0~1)
        private bool _backdropShown;
        private float _backdropT;
        // 에디트 모드 미리보기를 다시 그려야 하는지. Inspector 값이 바뀌면 켠다.
        private bool _previewDirty = true;
#if UNITY_EDITOR
        internal System.Action PreviewDrawing { get; set; }
#endif

        public RingMazeLayout Layout => _activeLayout ?? _stages[_stage].Layout;
        public RingMemoryFork MemoryFork => _stages[_stage].MemoryFork;
        public Material LineMaterial => _lineMaterial;
        public float WallWidth => _wallWidth;
        public Color WallColor => _wallColor;
        /// <summary>가장 바깥 층의 바깥 반지름 (미로 기준)</summary>
        public float MazeOuterRadius => _outerRadius;
        /// <summary>동공 반지름 (미로 기준)</summary>
        public float PupilRadius => _innerRadius;
        public IReadOnlyList<int> Turns => _turns;
        /// <summary>사라진 노드들. 노드 번호를 비트로 묶었다</summary>
        public int GoneNodes => _gone;
        public bool IsTurning { get; private set; }
        public int Stage => _stage;
        public int StageCount => _stages.Length;
        /// <summary>새 미로가 안쪽부터 나타나는 단계 수. 동공 경계(0), 안쪽 층부터 바깥 층, 바깥 테두리(마지막) 순이다.</summary>
        public int AppearSteps => Layout.RingCount + 2;
        /// <summary>지금 스테이지에서 노드와 플레이어 크기에 곱하는 배율. 층 수에 맞춘 크기 조절을 끄면 1이다.</summary>
        public float SizeScale => SizeScaleOf(Layout);

        /// <summary>W, S로 고른 층. 고른 층의 경계와 벽을 다른 색으로 그린다.</summary>
        public int SelectedRing
        {
            get => _selectedRing;
            set
            {
                _selectedRing = value;
                PaintRings();
            }
        }

        void Awake()
        {
            if (!Application.isPlaying || _stages.Length == 0) return;
            LoadStage(Mathf.Clamp(_startStage, 0, _stages.Length - 1));
        }

        void Start()
        {
            if (!Application.isPlaying) return;
            ReportStages();
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                RefreshEditPreview();
                return;
            }
            IsTurning = AnimateTurns();
            AnimateVanish();
            AnimateBackdrop();
        }

        void OnEnable()
        {
            if (!Application.isPlaying) RefreshEditPreview();
        }

        void OnDisable()
        {
            if (!Application.isPlaying) ClearEditPreview();
        }

        void OnValidate()
        {
            _previewDirty = true;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        void OnDrawGizmosSelected()
        {
            if (_stages.Length == 0) return;
            // 스테이지 칸을 채우는 중이라 비어 있으면 그리지 않는다.
            RingMazeStage stage = _stages[Mathf.Clamp(_startStage, 0, _stages.Length - 1)];
            if (stage != null) DrawLayoutGizmos(stage.Layout);
        }

        /// <summary>
        /// 스테이지를 바꾸고 그 배치로 그림을 다시 만든다.
        /// stage 번호를 사용하며, _stage와 그림, 회전 상태를 바꾼다.
        /// </summary>
        public void LoadStage(int stage)
        {
            _stage = stage;
            DrawLayout(_stages[stage].ResolveLayout());
        }

        /// <summary>layout과 선택적인 고리 반지름 trackRadii로 고리를 초기화하고 판 전환에 쓸 그림 묶음을 반환한다.</summary>
        internal Transform DrawLayout(RingMazeLayout layout, float[] trackRadii = null)
        {
            _trackRadii = trackRadii;
            _activeLayout = layout;
            if (_drawing != null) Destroy(_drawing);
            _appearPieces.Clear();
            BuildLines();
            ResetTurns();
            _gone = 0;
            return _drawing.transform;
        }

        /// <summary>현재 배치의 index에 해당하는 노드 그림을 반환한다.</summary>
        internal RingNodeView NodeView(int index) => _nodeViews[index];

        /// <summary>고리 번호 ring으로 발사점이 없는 층에도 가림막을 붙일 수 있는 회전 기준을 반환한다.</summary>
        internal Transform RingRoot(int ring) => _ringRoots[ring];

        /// <summary>
        /// 상담이 끝난 뒤 현재 판의 조건을 다시 읽어 대기 중인 길이 달라졌을 때만 그림을 다시 만들고 true를 반환한다.
        /// </summary>
        public bool RefreshWaitingLayout()
        {
            if (_activeLayout == _stages[_stage].ResolveLayout()) return false;
            LoadStage(_stage);
            return true;
        }

        /// <summary>
        /// stage 번호의 입구 중 저장된 조합 결과와 일치하는 기억을 반환한다. 선택된 입구가 없으면 null이다.
        /// </summary>
        public RingMemoryExit RememberedExit(int stage)
        {
            RingMemoryFork fork = _stages[stage].MemoryFork;
            for (int i = 0; i < fork.Count; i++)
            {
                RingMemoryExit exit = fork.At(i);
                if (!string.IsNullOrEmpty(exit.Result) && Flags.IsOn(exit.Result)) return exit;
            }
            return null;
        }

        /// <summary>
        /// 노드 하나를 사라지게 한다. 규칙에서는 바로 없는 것으로 보고, 그림은 굵어지며 옅어지다 숨는다.
        /// node 번호를 사용하며, _gone과 _vanishT를 바꾼다.
        /// </summary>
        public void ConsumeNode(int node)
        {
            _gone |= 1 << node;
            _vanishT[node] = 0f;
        }

        /// <summary>
        /// 영혼이 서 있는 노드에 노드 모양을 따라 빛나는 표시를 보이고, 다른 노드의 표시는 숨긴다.
        /// 노드 번호 node(-1이면 모두 숨김), 물결 진하기 alpha, 크기 배율 scale, 물결과 상관없는 진하기 steady(칸 모양 판의 테두리 빛에 쓴다)를 사용하며, 노드 그림의 서 있음 표시를 바꾼다.
        /// </summary>
        public void SetRest(int node, float alpha, float scale, float steady)
        {
            for (int i = 0; i < _nodeViews.Length; i++) _nodeViews[i].SetRest(i == node ? alpha : 0f, scale, i == node ? steady : 0f);
        }

        /// <summary>
        /// 사라진 노드를 모두 되돌려 다시 보인다.
        /// 입력값은 없으며, _gone, _vanishT, 노드 그림의 보이는지, 진하기, 크기를 바꾼다.
        /// </summary>
        public void ResetNodes()
        {
            _gone = 0;
            for (int i = 0; i < _nodeViews.Length; i++)
            {
                _vanishT[i] = -1f;
                _nodeViews[i].gameObject.SetActive(true);
                _nodeViews[i].SetLook(1f, 1f);
            }
            PaintRings();
        }

        /// <summary>
        /// 지금 그림 묶음을 미로에서 떼어 넘긴다. 떼기 전 고른 층 띠는 끈다. 뗀 묶음은 받은 쪽이 지우며, 다음 LoadStage는 이 묶음을 지우지 않는다.
        /// 뗀 뒤에는 LoadStage를 부를 때까지 미로에 층이 없어 아무것도 돌리지 않는다.
        /// _drawing을 사용하며, 뗀 묶음의 Transform을 반환하고 _drawing, 층 묶음과 회전 상태, 나타남 기억을 비운다.
        /// </summary>
        public Transform DetachDrawing()
        {
            _selectedBand.enabled = false;
            Transform old = _drawing.transform;
            old.name = "옛 미로 그림";
            _drawing = null;
            _appearPieces.Clear();
            // 뗀 묶음이 지워진 뒤에도 Update가 옛 층 묶음을 돌리지 않게 층을 비운다.
            _ringRoots = new Transform[0];
            _ringWalls = new List<SpriteRenderer>[0];
            _warpViews.Clear();
            _warpRings.Clear();
            _turns = new int[0];
            _shownTurns = new float[0];
            _nodeViews = new RingNodeView[0];
            _vanishT = new float[0];
            IsTurning = false;
            return old;
        }

        /// <summary>
        /// 한 단계의 선들이 나타난 정도를 정한다. a가 0이면 보이지 않고 1이면 원래 진하기이며, 굵기는 원래 굵기에 width를 곱한다.
        /// 처음 부를 때 그림의 선마다 원래 굵기와 색, 단계를 기억해 두며, EndAppear로 되돌린다.
        /// step(0~AppearSteps-1), a(0~1), width(굵기 배율)를 사용하며, 그 단계 선의 굵기와 색, _appearPieces를 바꾼다.
        /// </summary>
        public void SetAppear(int step, float a, float width)
        {
            if (_drawing == null) return;
            if (a > 0f) _backdropShown = true;
            if (_appearPieces.Count == 0) CaptureAppearPieces();
            foreach (AppearPiece entry in _appearPieces)
            {
                if (entry.Step != step) continue;
                // 막대는 로컬 Y가 두께라서 Y만 키워 굵기를 바꾼다.
                entry.Sprite.transform.localScale = new Vector3(entry.Scale.x, entry.Scale.y * width, entry.Scale.z);
                Color color = entry.Color;
                color.a *= a;
                entry.Sprite.color = color;
            }
            // 고른 층 띠는 고른 층과 같은 단계에 진해진다. 막대처럼 굵기를 바꾸면 띠가 찌그러지므로 진하기만 바꾼다.
            if (_selectedRing >= 0 && _ringRoots.Length - _selectedRing == step)
            {
                Color band = _selectedBandColor;
                band.a *= a;
                _selectedBand.color = band;
            }
            // 노드와 워프홀 그림은 놓인 층과 같은 단계에 진해진다.
            for (int i = 0; i < _nodeViews.Length; i++)
            {
                if (_ringRoots.Length - Layout.Node(i).Ring == step) _nodeViews[i].SetLook(a, 1f);
            }
            for (int i = 0; i < _warpViews.Count; i++)
            {
                if (_ringRoots.Length - _warpRings[i] == step) _warpViews[i].SetLook(a);
            }
        }

        /// <summary>
        /// 나타나는 중이던 선을 모두 원래 굵기와 색으로 되돌리고 기억을 비운다.
        /// _appearPieces를 사용하며, 그림 선의 굵기와 색, _appearPieces를 바꾼다.
        /// </summary>
        public void EndAppear()
        {
            foreach (AppearPiece entry in _appearPieces)
            {
                entry.Sprite.transform.localScale = entry.Scale;
                entry.Sprite.color = entry.Color;
            }
            _appearPieces.Clear();
            if (_selectedBand != null) _selectedBand.color = _selectedBandColor;
            foreach (RingNodeView view in _nodeViews) view.SetLook(1f, 1f);
            foreach (RingWarpView view in _warpViews) view.SetLook(1f);
        }

        /// <summary>
        /// 그림의 막대 조각마다 원래 크기와 색, 나타나는 단계를 기억한다. 층 묶음 아래 조각은 그 층, 나머지는 미로 가운데에서의 거리로 단계를 정한다. 노드, 워프홀, 고른 층 띠는 넣지 않는다.
        /// _drawing, _ringRoots를 사용하며, _appearPieces를 채운다.
        /// </summary>
        private void CaptureAppearPieces()
        {
            int rings = _ringRoots.Length;
            var steps = new Dictionary<SpriteRenderer, int>();
            for (int r = 0; r < rings; r++)
            {
                foreach (SpriteRenderer sprite in _ringRoots[r].GetComponentsInChildren<SpriteRenderer>(true)) steps[sprite] = rings - r;
            }
            foreach (SpriteRenderer sprite in _drawing.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sprite == _selectedBand || sprite.GetComponentInParent<RingNodeView>() != null || sprite.GetComponentInParent<RingWarpView>() != null) continue;
                if (!steps.TryGetValue(sprite, out int step)) step = AppearStepAt(((Vector2)transform.InverseTransformPoint(sprite.transform.position)).magnitude);
                _appearPieces.Add(new AppearPiece { Sprite = sprite, Scale = sprite.transform.localScale, Color = sprite.color, Step = step });
            }
        }

        /// <summary>
        /// 미로 가운데에서 거리 radius에 있는 선이 나타나는 단계를 찾는다. 동공 경계면 0, 바깥 테두리면 마지막, 그 사이면 그 거리를 품은 층의 단계다.
        /// radius와 층 반지름, _wallWidth를 사용하며, 단계 번호를 반환한다.
        /// </summary>
        private int AppearStepAt(float radius)
        {
            int rings = _ringRoots.Length;
            if (radius <= _innerRadius + _wallWidth) return 0;
            // 안쪽 층부터 보며, 층 바깥 경계 위의 선은 바깥 층에 맡긴다.
            for (int r = rings - 1; r >= 0; r--)
            {
                if (radius < OuterRadius(r) - _wallWidth) return rings - r;
            }
            return rings + 1;
        }

        /// <summary>
        /// 모든 층을 배치의 시작 회전으로 되돌린다.
        /// Layout의 층별 시작 회전을 사용하며, _turns, _shownTurns와 그림을 바꾼다.
        /// </summary>
        public void ResetTurns()
        {
            for (int r = 0; r < _turns.Length; r++)
            {
                _turns[r] = Layout.Ring(r).StartTurn;
                _shownTurns[r] = _turns[r];
                _glideGoal[r] = _turns[r];
                ApplyRotation(r);
            }
            IsTurning = false;
        }

        /// <summary>
        /// 층 하나를 칸 단위로 돌린다. 양수가 시계 방향이다.
        /// ring, delta를 사용하며, _turns를 바꾸고 보이는 회전은 Update에서 따라간다.
        /// </summary>
        public void Turn(int ring, int delta)
        {
            _turns[ring] += delta;
            IsTurning = true;
        }

        /// <summary>
        /// 층이 지금 화면에 보이는 회전을 칸 단위로 읽는다. 도는 동안에는 실제 회전 쪽으로 따라가는 중간 값이다.
        /// ring을 사용하며, 보이는 회전을 반환한다.
        /// </summary>
        public float ShownTurn(int ring) => _shownTurns[ring];

        /// <summary>
        /// 층 가운데 반지름을 미로 기준 로컬 거리로 읽는다.
        /// ring을 사용하며, 반지름을 반환한다.
        /// </summary>
        public float RingMidRadius(int ring) => MidRadius(ring);

        /// <summary>
        /// 노드가 지금 보이는 위치를 계산한다. 회전 노드는 보이는 층 회전을 따른다.
        /// node 번호를 사용하며, 월드 좌표를 반환한다.
        /// </summary>
        public Vector3 NodePosition(int node)
        {
            RingNode n = Layout.Node(node);
            if (n.Kind == RingNodeKind.Rotating) return _ringRoots[n.Ring].TransformPoint(CellPoint(n.Ring, n.Sector));
            return transform.TransformPoint(CellPoint(n.Ring, n.Sector));
        }

        /// <summary>
        /// 비행 경로의 두 칸 사이 점을 계산한다. 반지름과 각도를 따로 보간해 옆으로 날 때 원을 따라간다.
        /// from, to, t를 사용하며, 월드 좌표를 반환한다.
        /// </summary>
        public Vector3 FlightPoint(RingFlightStep from, RingFlightStep to, float t)
        {
            float radius = Mathf.Lerp(MidRadius(from.Ring), MidRadius(to.Ring), t);
            float angle = SectorAngle(Mathf.Lerp(from.Sector, to.Sector, t));
            return transform.TransformPoint(Shapes.Polar(radius, angle));
        }

        /// <summary>
        /// 칸 가운데에서 날아가는 방향의 칸 경계(벽)까지 사이 점을 계산한다. 옆으로 날 때는 원을 따라간다.
        /// 칸 cell, 날아가는 방향 direction, 칸 가운데 0부터 경계 1까지의 t를 사용하며, 월드 좌표를 반환한다.
        /// </summary>
        public Vector3 WallPoint(RingFlightStep cell, RingFlyDirection direction, float t)
        {
            float radius = MidRadius(cell.Ring);
            float sector = cell.Sector;
            switch (direction)
            {
                case RingFlyDirection.Inward: radius = Mathf.Lerp(radius, InnerRadius(cell.Ring), t); break;
                case RingFlyDirection.Outward: radius = Mathf.Lerp(radius, OuterRadius(cell.Ring), t); break;
                case RingFlyDirection.Clockwise: sector += 0.5f * t; break;
                default: sector -= 0.5f * t; break;
            }
            return transform.TransformPoint(Shapes.Polar(radius, SectorAngle(sector)));
        }

        /// <summary>
        /// 스테이지마다 풀 수 있는지, 갇히는 상태가 있는지, 층마다 역할이 나뉘어 있는지 검사해 문제가 있을 때만 콘솔에 경고한다.
        /// _stages를 사용하며, 상태는 바꾸지 않는다.
        /// </summary>
        private void ReportStages()
        {
            for (int i = 0; i < _stages.Length; i++)
            {
                List<int> mixed = RingMazeRules.FindMixedRings(_stages[i].Layout);
                if (mixed.Count > 0) Debug.LogWarning($"링 미로 스테이지 {i + 1}: 층 {string.Join(", ", mixed)}에 고정 노드와 회전 노드나 워프홀이 함께 있어 겹칠 수 있다", this);

                RingMazeReport report = RingMazeRules.Analyze(_stages[i].Layout, MAX_CHECK_STATES);
                if (!report.Checked) Debug.LogWarning($"링 미로 스테이지 {i + 1}: 상태가 너무 많아 검사하지 않았다", this);
                else if (report.MinMoves < 0) Debug.LogWarning($"링 미로 스테이지 {i + 1}: 동공까지 갈 수 없다", this);
                else if (report.DeadStates > 0) Debug.LogWarning($"링 미로 스테이지 {i + 1}: 들어가면 동공까지 갈 수 없는 상태가 {report.DeadStates}개 있다 (전체 {report.ReachableStates}개)", this);
            }
        }

        /// <summary>
        /// 지금 스테이지의 층 묶음을 만들고 경계, 벽, 노드 선을 그린다.
        /// Layout과 모양 설정을 사용하며, _drawing, _ringRoots, _ringWalls, _turns, _shownTurns를 만든다.
        /// </summary>
        private void BuildLines()
        {
            RingMazeLayout layout = Layout;
            int ringCount = layout.RingCount;
            _drawing = new GameObject("미로 그림");
            _drawing.transform.SetParent(transform, false);
            _ringRoots = new Transform[ringCount];
            _ringWalls = new List<SpriteRenderer>[ringCount];
            _warpViews.Clear();
            _warpRings.Clear();
            _turns = new int[ringCount];
            _shownTurns = new float[ringCount];
            _glideFrom = new float[ringCount];
            _glideGoal = new int[ringCount];
            _glideTime = new float[ringCount];

            _selectedBand = PlacePrefab(_bandPrefab, _drawing.transform);
            _selectedBand.name = "고른 층 띠";
            _selectedBand.sortingOrder = _sortingOrder - 1;
            _selectedBand.color = _selectedBandColor;
            _selectedBandMask = _selectedBand.GetComponentInChildren<SpriteMask>();
            _selectedBandMask.frontSortingOrder = _sortingOrder - 1;
            _selectedBandMask.backSortingOrder = _sortingOrder - 2;

            PlaceArc("바깥 테두리", _drawing.transform, _outerRadius, 0f, 360f, RIM_SEGMENTS, _wallColor, null);

            for (int r = 0; r < ringCount; r++)
            {
                GameObject root = new GameObject($"층 {r}");
                root.transform.SetParent(_drawing.transform, false);
                _ringRoots[r] = root.transform;
                _ringWalls[r] = new List<SpriteRenderer>();
                RingLayer ring = layout.Ring(r);
                if (_trackRadii != null)
                {
                    PlaceArc("회전선", root.transform, MidRadius(r), 0f, 360f, RIM_SEGMENTS, _wallColor, _ringWalls[r]);
                    continue;
                }

                // 동공을 감싸는 경계는 층과 함께 돌지 않게 미로 그림 바로 아래에 그린다.
                bool core = r == ringCount - 1;
                for (int s = 0; s < layout.Sectors; s++)
                {
                    if (ring.HasGap(s)) continue;
                    if (core) PlaceArc($"동공 경계 {s}", _drawing.transform, InnerRadius(r), BoundaryAngle(s), BoundaryAngle(s + 1), ARC_SEGMENTS, _coreWallColor, null);
                    else PlaceArc($"경계 {s}", root.transform, InnerRadius(r), BoundaryAngle(s), BoundaryAngle(s + 1), ARC_SEGMENTS, _wallColor, _ringWalls[r]);
                }
                foreach (int s in ring.Walls)
                {
                    float angle = BoundaryAngle(layout.Wrap(s) + 1);
                    _ringWalls[r].Add(PlaceBar($"벽 {s}", root.transform, Shapes.Polar(InnerRadius(r), angle), Shapes.Polar(OuterRadius(r), angle), _wallColor));
                }
            }

            _nodeViews = new RingNodeView[layout.NodeCount];
            _vanishT = new float[layout.NodeCount];
            for (int i = 0; i < layout.NodeCount; i++) BuildNode(i);
            for (int i = 0; i < layout.WarpCount; i++) BuildWarp(i);
            PaintRings();
        }

        /// <summary>
        /// 노드 하나를 종류에 맞는 노드 프리팹으로 놓는다. 회전 노드는 그 층 묶음 아래에, 고정 노드는 미로 그림 아래에 놓고, 날아갈 방향과 사라지는 노드인지를 알려 준다. 서 있을 때 테두리를 따라 도는 빛도 노드 모양(원이나 칸 모양 판)에 맞춰 준비한다.
        /// node 번호와 노드 프리팹, SizeScale을 사용하며, _nodeViews와 _vanishT를 채운다.
        /// </summary>
        private void BuildNode(int node)
        {
            RingNode n = Layout.Node(node);
            bool rotating = n.Kind == RingNodeKind.Rotating;
            Transform parent = rotating ? _ringRoots[n.Ring] : _drawing.transform;
            RingNodeView view = PlacePrefab(rotating ? _rotatingNodePrefab : _fixedNodePrefab, parent);
            view.name = rotating ? $"노드 {node}" : $"고정 노드 {node}";
            view.transform.localPosition = CellPoint(n.Ring, n.Sector);
            view.transform.localScale = Vector3.one * SizeScale;
            view.Setup(NodeDirection(n.Direction, SectorAngle(n.Sector)), n.OneShot);
            if (!rotating) BuildTile(view, n);
            else view.UseCircleRun(_lineMaterial);
            _nodeViews[node] = view;
            _vanishT[node] = -1f;
        }

        /// <summary>
        /// 고정 노드를 그 칸 모양의 판으로 그린다. 층 폭은 _tileFill 비율만 차고 양옆은 _tileSideInset만큼 들인 판의 속, 그림자, 서 있음 표시 그림을 칸에 맞춰 만들고, 테두리는 막대 조각으로 잇는다.
        /// 판은 칸 크기를 따르므로 노드 크기 배율을 쓰지 않고, 꺾쇠만 층 수 배율로 키운다. 노드 view, 노드 배치 n, 판 설정과 층 반지름, 칸 수를 사용하며, 노드 그림과 테두리 조각을 바꾼다.
        /// </summary>
        private void BuildTile(RingNodeView view, RingNode n)
        {
            view.transform.localScale = Vector3.one;
            view.Pointer.localScale = Vector3.one * SizeScale;
            float centerAngle = SectorAngle(n.Sector);
            float half = 180f / Layout.Sectors;
            // 층 폭에서 차지하지 않는 만큼을 안쪽과 바깥쪽으로 나눠 들인다.
            float radialInset = (OuterRadius(n.Ring) - InnerRadius(n.Ring)) * (1f - _tileFill) * 0.5f;
            float sideInset = _tileSideInset;
            float rIn = InnerRadius(n.Ring) + radialInset;
            float rOut = OuterRadius(n.Ring) - radialInset;
            Vector3 center = CellPoint(n.Ring, n.Sector);
            if (rOut <= rIn) return;

            float corner = _tileOutlineWidth * 0.5f;
            Sprite fill = TileSprite(center, rIn, rOut, centerAngle, half, sideInset, corner, 0f);
            Sprite shadow = TileSprite(center, rIn, rOut, centerAngle, half, sideInset, corner, _tileShadowSpread);
            Sprite rest = TileSprite(center, rIn, rOut, centerAngle, half, sideInset, corner, 0f);
            view.UseTile(fill, shadow, rest);

            List<Vector3> outline = TileOutline(center, rIn, rOut, centerAngle, half, sideInset);
            view.UseOutlineRun(outline, _lineMaterial);
            Color color = view.OutlineColor;
            for (int i = 0; i < outline.Count; i++)
            {
                PlaceBar($"판 테두리 {i}", view.OutlineRoot, outline[i], outline[(i + 1) % outline.Count], color, _tileOutlineWidth).sortingOrder = view.OutlineRoot.GetComponent<SpriteRenderer>().sortingOrder;
            }
            PlaceTileDashes(view, outline, color);
        }

        /// <summary>
        /// 칸 모양 판 테두리의 점들을 구한다. 바깥 호, 한쪽 옆변, 안쪽 호, 다른 옆변 순서의 닫힌 다각형이며, 옆변은 칸 경계선에서 inset만큼 안으로 평행하게 들인 선이다.
        /// 판 가운데 center, 안쪽과 바깥 반지름, 칸 가운데 각도와 절반 폭(도), inset을 사용하며, 판 가운데 기준 점들을 반환한다.
        /// </summary>
        private static List<Vector3> TileOutline(Vector3 center, float rIn, float rOut, float centerAngle, float half, float inset)
        {
            const int ARC_POINTS = 16;
            var points = new List<Vector3>();
            float outerReach = half - Mathf.Asin(Mathf.Clamp01(inset / rOut)) * Mathf.Rad2Deg;
            float innerReach = half - Mathf.Asin(Mathf.Clamp01(inset / rIn)) * Mathf.Rad2Deg;
            for (int k = 0; k <= ARC_POINTS; k++) points.Add(Shapes.Polar(rOut, centerAngle + Mathf.Lerp(outerReach, -outerReach, k / (float)ARC_POINTS)) - center);
            for (int k = 0; k <= ARC_POINTS; k++) points.Add(Shapes.Polar(rIn, centerAngle + Mathf.Lerp(-innerReach, innerReach, k / (float)ARC_POINTS)) - center);
            return points;
        }

        /// <summary>
        /// 사라지는 고정 노드의 끊긴 테두리를 판 테두리를 따라 짧은 막대로 놓는다. 토막과 틈은 둘레 길이에 맞춰 고르게 나눈다.
        /// 노드 view, 테두리 점 outline, color, 끊긴 테두리 설정을 사용하며, view의 끊긴 테두리 아래에 막대를 놓는다.
        /// </summary>
        private void PlaceTileDashes(RingNodeView view, List<Vector3> outline, Color color)
        {
            var along = new float[outline.Count + 1];
            for (int i = 0; i < outline.Count; i++) along[i + 1] = along[i] + Vector3.Distance(outline[i], outline[(i + 1) % outline.Count]);
            float total = along[outline.Count];
            int count = Mathf.Max(4, Mathf.RoundToInt(total / _tileDashPeriod));
            float period = total / count;
            int order = view.DashedRoot.GetComponent<SpriteRenderer>().sortingOrder;
            for (int d = 0; d < count; d++)
            {
                float from = d * period;
                float to = from + period * _tileDashFill;
                // 토막이 꺾이는 자리를 지나면 꺾인 점에서 나눠 놓아 모서리를 따라 휜다.
                Vector3 previous = OutlinePointAt(outline, along, from);
                for (int i = 1; i < along.Length - 1; i++)
                {
                    if (along[i] <= from || along[i] >= to) continue;
                    Vector3 corner = outline[i % outline.Count];
                    PlaceBar($"판 끊긴 테두리 {d}", view.DashedRoot, previous, corner, color, _tileDashWidth).sortingOrder = order;
                    previous = corner;
                }
                PlaceBar($"판 끊긴 테두리 {d}", view.DashedRoot, previous, OutlinePointAt(outline, along, to), color, _tileDashWidth).sortingOrder = order;
            }
        }

        /// <summary>
        /// 닫힌 테두리를 따라 처음부터 distance만큼 간 점을 구한다.
        /// 테두리 점 outline, 점마다의 누적 거리 along, distance를 사용하며, 그 점을 반환한다.
        /// </summary>
        private static Vector3 OutlinePointAt(List<Vector3> outline, float[] along, float distance)
        {
            for (int i = 1; i < along.Length; i++)
            {
                if (along[i] < distance) continue;
                float length = along[i] - along[i - 1];
                float t = length > 0f ? (distance - along[i - 1]) / length : 0f;
                return Vector3.Lerp(outline[i - 1], outline[i % outline.Count], t);
            }
            return outline[0];
        }

        /// <summary>
        /// 칸 모양 판 그림 하나를 텍스처로 그려 스프라이트로 만든다. 판 가운데가 스프라이트 기준점이고, 모서리는 corner만큼 둥글며, spread만큼 바깥으로 넓힌다.
        /// 판 가운데 center, 안쪽과 바깥 반지름, 칸 가운데 각도와 절반 폭(도), 옆변을 들인 거리 inset, corner, spread, _tilePixelsPerUnit을 사용하며, 흰 판 스프라이트를 반환한다.
        /// </summary>
        private Sprite TileSprite(Vector3 center, float rIn, float rOut, float centerAngle, float half, float inset, float corner, float spread)
        {
            // 판을 corner만큼 줄인 모양까지의 거리에서 corner를 빼면 모서리가 둥근 판이 된다.
            float innerR = rIn - spread + corner;
            float outerR = rOut + spread - corner;
            float sideInset = inset - spread + corner;
            float round = corner + spread;
            float a0 = (centerAngle + half) * Mathf.Deg2Rad;
            float a1 = (centerAngle - half) * Mathf.Deg2Rad;
            // 옆변 경계선의 안쪽을 향하는 법선
            Vector2 n0 = new Vector2(Mathf.Sin(a0), -Mathf.Cos(a0));
            Vector2 n1 = new Vector2(-Mathf.Sin(a1), Mathf.Cos(a1));

            List<Vector3> bounds = TileOutline(center, rIn - spread, rOut + spread, centerAngle, half, Mathf.Max(0f, inset - spread));
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (Vector3 p in bounds) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            float pad = 2f / _tilePixelsPerUnit;
            min -= Vector2.one * pad;
            max += Vector2.one * pad;
            int width = Mathf.Max(4, Mathf.CeilToInt((max.x - min.x) * _tilePixelsPerUnit));
            int height = Mathf.Max(4, Mathf.CeilToInt((max.y - min.y) * _tilePixelsPerUnit));

            // 판은 화면에서 줄여 그려지므로 밉맵을 두어 가장자리가 계단지지 않게 한다.
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 local = min + new Vector2((x + 0.5f) / _tilePixelsPerUnit, (y + 0.5f) / _tilePixelsPerUnit);
                    Vector2 q = local + (Vector2)center;
                    float radial = Mathf.Max(innerR - q.magnitude, q.magnitude - outerR);
                    float side = Mathf.Max(sideInset - Vector2.Dot(q, n0), sideInset - Vector2.Dot(q, n1));
                    float distance = radial > 0f && side > 0f ? Mathf.Sqrt(radial * radial + side * side) : Mathf.Max(radial, side);
                    float coverage = Mathf.Clamp01(0.5f - (distance - round) * _tilePixelsPerUnit);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(coverage * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            Vector2 pivot = new Vector2(-min.x / (max.x - min.x), -min.y / (max.y - min.y));
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, _tilePixelsPerUnit);
            if (!Application.isPlaying)
            {
                texture.hideFlags = HideFlags.DontSave;
                sprite.hideFlags = HideFlags.DontSave;
            }
            return sprite;
        }

        /// <summary>
        /// 노드나 워프홀 프리팹을 parent 아래에 놓는다. 에디트 모드 미리보기에서는 프리팹과 연결된 인스턴스로 놓아, Hierarchy에서 프리팹으로 보이고 프리팹을 고치면 바로 반영되게 한다.
        /// 프리팹 prefab과 부모 parent를 사용하며, 놓은 오브젝트의 그 컴포넌트를 반환한다.
        /// </summary>
        private static T PlacePrefab<T>(T prefab, Transform parent) where T : Component
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return ((GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab.gameObject, parent)).GetComponent<T>();
#endif
            return Instantiate(prefab, parent, false);
        }

        /// <summary>
        /// 사라지는 중인 노드 그림을 한 프레임 진행한다. 그림이 커지며 옅어지고, 다 사라지면 숨긴다.
        /// Time.deltaTime, _vanishSeconds, _vanishGrowScale을 사용하며, _vanishT와 노드 그림의 진하기, 크기, 보이는지를 바꾼다.
        /// </summary>
        private void AnimateVanish()
        {
            for (int i = 0; i < _vanishT.Length; i++)
            {
                if (_vanishT[i] < 0f) continue;
                _vanishT[i] += Time.deltaTime;
                float u = Mathf.Clamp01(_vanishT[i] / _vanishSeconds);
                _nodeViews[i].SetLook(1f - u, Mathf.Lerp(1f, _vanishGrowScale, u));
                if (u < 1f) continue;
                _nodeViews[i].gameObject.SetActive(false);
                _vanishT[i] = -1f;
            }
        }

        /// <summary>
        /// 워프홀 한 쌍을 놓는다. 구멍마다 워프홀 프리팹을 놓인 층 묶음 아래에 놓아 층과 함께 돌고, 쌍마다 색이 다르다.
        /// warp 번호와 _warpColors를 사용하며, 구멍 두 개를 놓는다.
        /// </summary>
        private void BuildWarp(int warp)
        {
            RingWarp w = Layout.Warp(warp);
            Color color = _warpColors.Length > 0 ? _warpColors[warp % _warpColors.Length] : Color.white;
            BuildWarpHole($"워프홀 {warp} 가", w.RingA, w.SectorA, color);
            BuildWarpHole($"워프홀 {warp} 나", w.RingB, w.SectorB, color);
        }

        /// <summary>
        /// 워프홀 구멍 하나를 워프홀 프리팹으로 그 층 묶음 아래에 놓고 쌍 색으로 칠한다.
        /// 이름 holeName, ring, 층 기준 sector, color, _warpPrefab, SizeScale을 사용하며, _warpViews와 _warpRings에 더한다.
        /// </summary>
        private void BuildWarpHole(string holeName, int ring, int sector, Color color)
        {
            RingWarpView view = PlacePrefab(_warpPrefab, _ringRoots[ring]);
            view.name = holeName;
            view.transform.localPosition = CellPoint(ring, sector);
            view.transform.localScale = Vector3.one * SizeScale;
            view.SetColor(color);
            _warpViews.Add(view);
            _warpRings.Add(ring);
        }

        /// <summary>
        /// 미로 영역에 까는 원판을 한 프레임 진행한다. 처음 그릴 때 원판을 만들고, 미로가 나타나기 시작하면 _backdropFadeSeconds 동안 _backdropColor까지 짙어진다.
        /// 나타나는 장면 없이 미로가 바로 보이면(나타남 기억이 비어 있으면) 그때부터 깐다.
        /// _backdropColor, _backdropFadeSeconds, _outerRadius, _appearPieces를 사용하며, _backdrop, _backdropShown, _backdropT를 바꾼다.
        /// </summary>
        private void AnimateBackdrop()
        {
            if (_backdropColor.a <= 0f) return;
            if (_backdrop == null)
            {
                _backdrop = PlacePrefab(_discPrefab, transform);
                _backdrop.name = "미로 바탕";
                _backdrop.sortingOrder = _sortingOrder - 2;
                _backdrop.transform.localScale = Vector3.one * (_outerRadius * 2f);
            }
            if (_appearPieces.Count == 0) _backdropShown = true;
            if (_backdropShown) _backdropT = Mathf.MoveTowards(_backdropT, 1f, Time.deltaTime / _backdropFadeSeconds);
            Color color = _backdropColor;
            color.a *= Mathf.SmoothStep(0f, 1f, _backdropT);
            _backdrop.color = color;
        }

        /// <summary>
        /// 에디트 모드 미리보기를 바로 다시 그린다. 스테이지 에셋을 고친 뒤 부른다.
        /// _previewDirty를 바꾸고 미리보기 그림을 새로 만들며, 열려 있는 화면을 다시 그리게 한다. 플레이 중에는 표시만 한다.
        /// </summary>
        public void RequestPreviewRefresh()
        {
            _previewDirty = true;
#if UNITY_EDITOR
            if (Application.isPlaying) return;
            RefreshEditPreview();
            UnityEditor.SceneView.RepaintAll();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
#endif
        }

        /// <summary>
        /// 에디트 모드 미리보기를 맞춘다. 켜져 있으면 시작 스테이지 그림과 다 깔린 바탕을 그리고, 꺼져 있으면 지운다. 값이 바뀌었을 때만 다시 그린다.
        /// _editPreview, _previewDirty, _stages, _startStage를 사용하며, 미리보기 그림과 _previewDirty를 바꾼다. 미리보기 오브젝트는 씬에 저장되지 않게 표시한다.
        /// </summary>
        private void RefreshEditPreview()
        {
#if UNITY_EDITOR
            int stage = Mathf.Clamp(_startStage, 0, _stages.Length - 1);
            if (!_editPreview || (PreviewDrawing == null && (_stages.Length == 0 || _stages[stage] == null)))
            {
                if (_drawing != null || _backdrop != null) ClearEditPreview();
                return;
            }
            if (_drawing != null && !_previewDirty) return;

            ClearEditPreview();
            if (PreviewDrawing != null) PreviewDrawing();
            else LoadStage(stage);
            _backdropShown = true;
            _backdropT = 1f;
            AnimateBackdrop();
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform) child.gameObject.hideFlags = HideFlags.DontSave;
            }
            _previewDirty = false;
#endif
        }

        /// <summary>
        /// 에디트 모드 미리보기로 그린 오브젝트를 모두 지우고 그림 상태를 비운다.
        /// 이 오브젝트 아래의 저장하지 않는 자식들을 사용하며, _drawing, _backdrop, 노드와 층 목록, 바탕 상태를 비운다.
        /// </summary>
        private void ClearEditPreview()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if ((child.hideFlags & HideFlags.DontSave) != 0) DestroyImmediate(child);
            }
            _drawing = null;
            _backdrop = null;
            _ringRoots = new Transform[0];
            _ringWalls = new List<SpriteRenderer>[0];
            _warpViews.Clear();
            _warpRings.Clear();
            _nodeViews = new RingNodeView[0];
            _vanishT = new float[0];
            _backdropShown = false;
            _backdropT = 0f;
            _previewDirty = true;
        }

        /// <summary>
        /// 벽 두께로 막대 조각 하나를 from에서 to까지 놓는다. 막대는 끝이 둥근 슬라이스 스프라이트라서, 두께만큼 크기를 키우고 길이는 슬라이스 크기로 맞춰 끝이 늘어나지 않게 한다.
        /// 이름 barName, 부모 parent, 부모 기준 양 끝 from과 to, color, _barPrefab, _wallWidth, _sortingOrder를 사용하며, 놓은 막대를 반환한다.
        /// </summary>
        private SpriteRenderer PlaceBar(string barName, Transform parent, Vector3 from, Vector3 to, Color color)
        {
            return PlaceBar(barName, parent, from, to, color, _wallWidth);
        }

        /// <summary>
        /// 막대 조각 하나를 두께 width로 from에서 to까지 놓는다. 두께만큼 크기를 키우고 길이는 슬라이스 크기로 맞춰 둥근 끝이 늘어나지 않게 한다.
        /// 이름 barName, 부모 parent, 부모 기준 양 끝 from과 to, color, 부모 기준 두께 width, _barPrefab, _sortingOrder를 사용하며, 놓은 막대를 반환한다.
        /// </summary>
        private SpriteRenderer PlaceBar(string barName, Transform parent, Vector3 from, Vector3 to, Color color, float width)
        {
            SpriteRenderer bar = PlacePrefab(_barPrefab, parent);
            bar.name = barName;
            Vector3 delta = to - from;
            bar.transform.localPosition = (from + to) * 0.5f;
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            bar.transform.localScale = Vector3.one * width;
            // 막대 스프라이트는 그려진 막대 높이가 1이고 양 끝이 반원이라, 둥근 끝까지 넣은 길이를 두께로 나눈 값이 그려진 막대의 가로 크기다.
            // 가장자리가 계단지지 않게 막대 둘레에 투명한 여백을 두었으므로, 그 여백만큼 슬라이스 크기를 더 키운다.
            float spriteHeight = bar.sprite.bounds.size.y;
            float pad = (spriteHeight - 1f) * 0.5f;
            bar.size = new Vector2((delta.magnitude + width) / width + pad * 2f, spriteHeight);
            bar.sortingOrder = _sortingOrder;
            bar.color = color;
            return bar;
        }

        /// <summary>
        /// 원호를 짧은 막대 조각 여러 개로 이어 놓는다. 이웃 막대의 둥근 끝이 겹쳐 매끈한 호로 보인다.
        /// 이름 arcName, 부모 parent, 반지름 radius, 시작각 a0와 끝각 a1(도), 막대 수 segments, color, 막대를 모을 목록 into(없으면 null)를 사용하며, 막대들을 놓는다.
        /// </summary>
        private void PlaceArc(string arcName, Transform parent, float radius, float a0, float a1, int segments, Color color, List<SpriteRenderer> into)
        {
            for (int k = 0; k < segments; k++)
            {
                Vector3 from = Shapes.Polar(radius, Mathf.Lerp(a0, a1, k / (float)segments));
                Vector3 to = Shapes.Polar(radius, Mathf.Lerp(a0, a1, (k + 1) / (float)segments));
                SpriteRenderer bar = PlaceBar($"{arcName} 조각 {k}", parent, from, to, color);
                ApplyPenWidth(bar, false);
                into?.Add(bar);
            }
        }

        /// <summary>
        /// 막대의 로컬 위치와 selected를 사용해 필압과 선택 굵기를 세로 크기에 반영한다.
        /// </summary>
        private void ApplyPenWidth(SpriteRenderer bar, bool selected)
        {
            Vector3 p = bar.transform.localPosition;
            float pressure = 0.68f * Mathf.Sin(p.x * 8f + p.y * 5f) + 0.32f * Mathf.Sin(p.y * 21f - p.x * 13f);
            Vector3 scale = bar.transform.localScale;
            scale.y = scale.x * (1f + pressure * _penPressure) * (selected ? _selectedWidthScale : 1f);
            bar.transform.localScale = scale;
        }

        /// <summary>
        /// 고른 층의 회전 벽과 회전 노드를 강조하고 고정 노드는 유지한다.
        /// _selectedRing과 Layout을 사용하며, _ringWalls와 _selectedBand를 바꾼다.
        /// </summary>
        private void PaintRings()
        {
            for (int r = 0; r < _ringWalls.Length; r++)
            {
                bool selected = r == _selectedRing;
                Color color = selected ? _selectedWallColor : RingMazeRules.HasFixedNodes(Layout, r) ? _fixedRingWallColor : _wallColor;
                foreach (SpriteRenderer bar in _ringWalls[r])
                {
                    bar.color = color;
                    ApplyPenWidth(bar, selected);
                }
            }

            for (int i = 0; i < _nodeViews.Length; i++)
            {
                var node = Layout.Node(i);
                if (node.Kind == RingNodeKind.Rotating)
                    _nodeViews[i].SetSelectionTint(node.Ring == _selectedRing ? _selectedWallColor : Color.white);
            }

            _selectedBand.enabled = _trackRadii == null && _selectedRing >= 0 && _selectedRing < _ringWalls.Length;
            if (!_selectedBand.enabled) return;
            // 원판을 고른 층 바깥 반지름에 맞추고, 안쪽 반지름만큼을 마스크로 가려 띠로 만든다.
            _selectedBand.transform.localScale = Vector3.one * (OuterRadius(_selectedRing) * 2f);
            _selectedBandMask.transform.localScale = Vector3.one * (InnerRadius(_selectedRing) / OuterRadius(_selectedRing));
        }

        /// <summary>
        /// 보이는 회전을 실제 회전 쪽으로 _turnGlideSeconds 동안 빠르게 출발해 천천히 멈추는 곡선으로 옮긴다.
        /// 목표가 바뀌면 지금 보이는 회전에서 다시 출발한다.
        /// _turns, _turnGlideSeconds, _turnEasePower를 사용하며, _shownTurns, _glideFrom, _glideGoal, _glideTime과 층 그림의 회전을 바꾸고, 아직 도는 층이 있으면 true를 반환한다.
        /// </summary>
        private bool AnimateTurns()
        {
            bool turning = false;
            for (int r = 0; r < _turns.Length; r++)
            {
                if (_shownTurns[r] == _turns[r])
                {
                    _glideGoal[r] = _turns[r];
                    ApplyRotation(r);
                    continue;
                }
                if (_glideGoal[r] != _turns[r])
                {
                    _glideFrom[r] = _shownTurns[r];
                    _glideGoal[r] = _turns[r];
                    _glideTime[r] = 0f;
                }
                _glideTime[r] += Time.deltaTime;
                float t = Mathf.Clamp01(_glideTime[r] / _turnGlideSeconds);
                // 1 - (1 - t)^감속 꼴이라 처음이 가장 빠르고 칸에 가까울수록 느려진다.
                float eased = 1f - Mathf.Pow(1f - t, _turnEasePower);
                _shownTurns[r] = t >= 1f ? _turns[r] : Mathf.LerpUnclamped(_glideFrom[r], _glideGoal[r], eased);
                if (_shownTurns[r] != _turns[r]) turning = true;
                ApplyRotation(r);
            }
            return turning;
        }

        /// <summary>
        /// 층 그림 묶음을 보이는 회전만큼 돌린다. 시계 방향 회전이 양수다.
        /// ring의 _shownTurns를 사용하며, 그 묶음의 localRotation을 바꾼다.
        /// </summary>
        private void ApplyRotation(int ring)
        {
            _ringRoots[ring].localRotation = Quaternion.Euler(0f, 0f, -_shownTurns[ring] * 360f / Layout.Sectors);
        }

        /// <summary>
        /// 층 기준 방향을 노드 자리의 각도에 맞춘 단위 벡터로 바꾼다.
        /// direction, 노드 자리 각도 angle(도)을 사용하며, 벡터를 반환한다.
        /// </summary>
        private static Vector3 NodeDirection(RingFlyDirection direction, float angle)
        {
            Vector3 outward = Shapes.Polar(1f, angle);
            Vector3 clockwise = new Vector3(outward.y, -outward.x, 0f);
            switch (direction)
            {
                case RingFlyDirection.Inward: return -outward;
                case RingFlyDirection.Outward: return outward;
                case RingFlyDirection.Clockwise: return clockwise;
                default: return -clockwise;
            }
        }

        /// <summary>
        /// 층과 칸 가운데의 점을 미로 기준 좌표로 계산한다.
        /// ring, sector(소수 가능)를 사용하며, 좌표를 반환한다.
        /// </summary>
        private Vector3 CellPoint(int ring, float sector) => Shapes.Polar(MidRadius(ring), SectorAngle(sector));

        /// <summary>
        /// 칸 가운데의 각도를 계산한다. 0번 칸이 맨 위이고 시계 방향으로 번호가 커진다.
        /// sector(소수 가능)를 사용하며, 각도(도)를 반환한다.
        /// </summary>
        private float SectorAngle(float sector) => 90f - (sector + 0.5f) * 360f / Layout.Sectors;

        /// <summary>
        /// 칸 경계의 각도를 계산한다. 경계 b는 칸 b-1과 칸 b 사이다.
        /// boundary를 사용하며, 각도(도)를 반환한다.
        /// </summary>
        private float BoundaryAngle(int boundary) => 90f - boundary * 360f / Layout.Sectors;

        /// <summary>
        /// 층의 바깥 반지름을 계산한다. 층 사이 간격은 같다.
        /// ring을 사용하며, 반지름을 반환한다.
        /// </summary>
        private float OuterRadius(int ring) => Mathf.Lerp(_outerRadius, _innerRadius, ring / (float)Mathf.Max(1, Layout.RingCount));

        /// <summary>
        /// 층의 안쪽 반지름을 계산한다. 이 반지름의 원이 그 층의 안쪽 경계다.
        /// ring을 사용하며, 반지름을 반환한다.
        /// </summary>
        private float InnerRadius(int ring) => OuterRadius(ring + 1);

        /// <summary>
        /// 층 가운데 반지름을 계산한다. 층 수와 같은 번호는 동공이라 0을 돌려준다.
        /// ring을 사용하며, 반지름을 반환한다.
        /// </summary>
        private float MidRadius(int ring)
        {
            if (ring >= Layout.RingCount) return 0f;
            return _trackRadii != null ? _trackRadii[ring] : (OuterRadius(ring) + InnerRadius(ring)) * 0.5f;
        }

        /// <summary>
        /// 스테이지의 노드와 플레이어 크기 배율을 계산한다. 층 폭이 기준 층 수일 때보다 좁아진 만큼 줄인다.
        /// layout의 층 수, _scaleWithRings, _sizeReferenceRings를 사용하며, 배율을 반환한다. 크기 조절을 끄면 1이다.
        /// </summary>
        private float SizeScaleOf(RingMazeLayout layout)
        {
            if (!_scaleWithRings || layout.RingCount == 0) return 1f;
            return _sizeReferenceRings / (float)layout.RingCount;
        }

        /// <summary>
        /// 스테이지의 시작 배치를 기즈모로 그린다. 경계와 벽은 선, 노드는 원과 방향 선이며 전환 노드는 A, B를 잇는다.
        /// layout과 모양 설정을 사용하며, 상태는 바꾸지 않는다. 각도 계산은 기즈모용으로 _stage 대신 layout의 칸 수를 쓴다.
        /// </summary>
        private void DrawLayoutGizmos(RingMazeLayout layout)
        {
            if (layout.RingCount == 0) return;
            float unit = 360f / layout.Sectors;
            float Radius(int ring, float t) => Mathf.Lerp(_outerRadius, _innerRadius, (ring + t) / layout.RingCount);
            Vector3 Cell(int ring, float sector) => Shapes.Polar(Radius(ring, 0.5f), 90f - (sector + 0.5f) * unit);
            float nodeRadius = _nodeRadius * SizeScaleOf(layout);

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = _wallColor;
            for (int r = 0; r < layout.RingCount; r++)
            {
                RingLayer ring = layout.Ring(r);
                float turn = ring.StartTurn * unit;
                // 동공을 감싸는 경계는 돌지 않는다.
                float boundaryTurn = r == layout.RingCount - 1 ? 0f : turn;
                for (int s = 0; s < layout.Sectors; s++)
                {
                    if (ring.HasGap(s)) continue;
                    for (int k = 0; k < ARC_SEGMENTS; k++)
                    {
                        float a0 = 90f - s * unit - boundaryTurn - k * unit / ARC_SEGMENTS;
                        Gizmos.DrawLine(Shapes.Polar(Radius(r, 1f), a0), Shapes.Polar(Radius(r, 1f), a0 - unit / ARC_SEGMENTS));
                    }
                }
                foreach (int s in ring.Walls)
                {
                    float angle = 90f - (layout.Wrap(s) + 1) * unit - turn;
                    Gizmos.DrawLine(Shapes.Polar(Radius(r, 1f), angle), Shapes.Polar(Radius(r, 0f), angle));
                }
            }

            for (int i = 0; i < layout.NodeCount; i++)
            {
                RingNode n = layout.Node(i);
                if (n.Ring >= layout.RingCount) continue;
                bool rotating = n.Kind == RingNodeKind.Rotating;
                float sector = rotating ? n.Sector + layout.Ring(n.Ring).StartTurn : n.Sector;
                Gizmos.color = rotating ? Color.cyan : Color.green;
                Vector3 center = Cell(n.Ring, sector);
                Gizmos.DrawWireSphere(center, nodeRadius);
                Gizmos.DrawLine(center, center + NodeDirection(n.Direction, 90f - (sector + 0.5f) * unit) * nodeRadius * 1.6f);
            }

            // 워프홀은 두 구멍을 원으로 그리고 선으로 잇는다.
            for (int i = 0; i < layout.WarpCount; i++)
            {
                RingWarp w = layout.Warp(i);
                if (w.RingA >= layout.RingCount || w.RingB >= layout.RingCount) continue;
                Gizmos.color = _warpColors.Length > 0 ? _warpColors[i % _warpColors.Length] : Color.white;
                Vector3 a = Cell(w.RingA, w.SectorA + layout.Ring(w.RingA).StartTurn);
                Vector3 b = Cell(w.RingB, w.SectorB + layout.Ring(w.RingB).StartTurn);
                Gizmos.DrawWireSphere(a, nodeRadius * 1.2f);
                Gizmos.DrawWireSphere(b, nodeRadius * 1.2f);
                Gizmos.DrawLine(a, b);
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
