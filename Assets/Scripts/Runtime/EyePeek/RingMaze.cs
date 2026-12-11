using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 안의 링 미로. 스테이지 배치를 읽어 층마다 경계, 벽, 노드를 그리고, 층을 칸 단위로 돌린다.
    /// 층의 그림은 층마다 따로 묶여 있어 층을 돌리면 벽, 회전 노드, 워프홀이 함께 돈다. 고정 노드는 화면에 고정된다.
    /// 한 층에는 고정 노드만 두거나, 회전 노드와 워프홀만 둔다. 고정 노드 층은 경계와 벽을 다른 색으로 그린다.
    /// 동공을 감싸는 경계(가장 안쪽 층의 안쪽 경계)는 돌지 않는다.
    /// 그림은 Play 중 이 오브젝트 아래에 만들며, 에디트 모드에서는 선택했을 때 기즈모로 지금 스테이지 배치를 보여 준다.
    /// 에디트 모드 미리보기를 켜면 Play 전에도 시작 스테이지를 그려 보여 주며, 그 그림은 씬에 저장되지 않는다.
    /// </summary>
    [ExecuteAlways]
    public class RingMaze : MonoBehaviour
    {
        private const int ARC_SEGMENTS = 8;
        private const int NODE_SEGMENTS = 20;
        private const int MAX_CHECK_STATES = 4000000;

        // 노드 안에서 날아갈 방향을 보여 주는 모양
        private enum PointerStyle { Triangle, Chevron, DoubleChevron, Dot, Needle }

        // 새 미로가 나타나는 동안 되돌릴 선 하나의 원래 굵기와 색, 그 선이 나타나는 단계
        private struct AppearLine
        {
            public LineRenderer Line;
            public float Width;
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
        [Tooltip("층 한 칸이 돌아가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _turnSeconds = 0.15f;
        [Tooltip("켜면 층 수에 맞춰 노드와 플레이어 크기를 줄이거나 키운다. 층 폭이 기준 층 수일 때와 같은 비율로 바뀐다")]
        [SerializeField] private bool _scaleWithRings;
        [Tooltip("노드와 플레이어가 Inspector에 적은 크기 그대로 보이는 층 수")]
        [SerializeField, Min(1)] private int _sizeReferenceRings = 4;

        [Header("그리기")]
        [Tooltip("경계, 벽, 노드에 쓰는 선 재질")]
        [SerializeField] private Material _lineMaterial;
        [SerializeField, Min(0.005f)] private float _wallWidth = 0.06f;
        [SerializeField] private Color _wallColor = Color.white;
        [Tooltip("고정 노드가 있는 층의 경계와 벽 색. 그 층은 벽과 뚫린 칸만 노드 밑에서 돈다")]
        [SerializeField] private Color _fixedRingWallColor = new Color(0.7f, 1f, 0.75f, 1f);
        [Tooltip("동공을 감싸는 돌지 않는 경계의 색")]
        [SerializeField] private Color _coreWallColor = new Color(1f, 0.45f, 0.45f, 1f);
        [Tooltip("W, S로 고른 층의 경계와 벽 색")]
        [SerializeField] private Color _selectedWallColor = new Color(1f, 0.85f, 0.1f, 1f);
        [Tooltip("고른 층 전체에 까는 띠의 색. 어느 층을 골랐는지 영역으로 보여 준다")]
        [SerializeField] private Color _selectedBandColor = new Color(1f, 0.85f, 0.1f, 0.12f);
        [Tooltip("고른 층에서 함께 도는 것(회전 노드, 워프홀)의 선 두께 배율")]
        [SerializeField, Min(1f)] private float _selectedMoverWidthScale = 1.8f;
        [SerializeField, Min(0.01f)] private float _nodeRadius = 0.13f;
        [SerializeField, Min(0.005f)] private float _nodeWidth = 0.035f;
        [Tooltip("노드 속을 채우는 진하기 (노드 색 알파에 대한 비율). 0이면 테두리만 그린다")]
        [SerializeField, Range(0f, 1f)] private float _nodeFillAlpha = 0.22f;
        [Tooltip("노드 안에서 날아갈 방향을 보여 주는 모양. 세모, 꺾쇠, 겹꺾쇠, 점(날아갈 쪽에 치우친 점), 바늘(가운데에서 날아갈 쪽으로 뻗은 선)")]
        [SerializeField] private PointerStyle _pointerStyle = PointerStyle.Chevron;
        [Tooltip("방향 표시의 길이 (노드 크기에 대한 비율)")]
        [SerializeField, Range(0.1f, 1.6f)] private float _pointerLengthRatio = 0.9f;
        [Tooltip("방향 표시의 폭 (노드 크기에 대한 비율). 세모는 밑변, 꺾쇠는 벌어진 폭, 점은 지름이다")]
        [SerializeField, Range(0.1f, 1.5f)] private float _pointerWidthRatio = 0.8f;
        [Tooltip("꺾쇠와 바늘 선의 두께 (노드 선 두께에 대한 비율)")]
        [SerializeField, Range(0.2f, 2f)] private float _pointerStrokeRatio = 0.8f;
        [Tooltip("층과 함께 도는 노드(원) 색")]
        [SerializeField] private Color _rotatingNodeColor = new Color(0.45f, 0.85f, 1f, 1f);
        [Tooltip("화면에 고정된 노드(네모) 색")]
        [SerializeField] private Color _fixedNodeColor = new Color(0.5f, 1f, 0.55f, 1f);
        [Tooltip("한 번 떠나면 사라지는 노드의 테두리를 끊어 그리는 토막 수")]
        [SerializeField, Range(3, 16)] private int _oneShotDashes = 5;
        [Tooltip("사라지는 노드 테두리에서 토막 하나가 자기 몫 중 보이는 비율. 나머지가 틈이다. 둥근 선 끝까지 넣어 잰다")]
        [SerializeField, Range(0.1f, 0.9f)] private float _oneShotDashFill = 0.5f;
        [Tooltip("사라지는 노드 테두리 토막의 두께 (노드 선 두께에 대한 비율)")]
        [SerializeField, Range(0.2f, 1f)] private float _oneShotDashWidthRatio = 0.55f;
        [Tooltip("사라지는 노드가 곧 부서질 듯 파르르 떠는 폭. 0이면 떨지 않는다")]
        [SerializeField, Min(0f)] private float _oneShotShake = 0.02f;
        [Tooltip("사라지는 노드가 한 번 떨고 다음에 떨 때까지의 시간(초)")]
        [SerializeField, Min(0.3f)] private float _oneShotShakeEvery = 1.4f;
        [Tooltip("사라지는 노드가 옅어지며 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _vanishSeconds = 0.35f;
        [Tooltip("사라지는 노드가 사라지며 굵어지는 선 두께 배율")]
        [SerializeField, Min(1f)] private float _vanishWidthScale = 2.5f;
        [Tooltip("워프홀 쌍마다의 색. 쌍 번호 순서로 쓰고, 모자라면 처음부터 다시 쓴다")]
        [SerializeField] private Color[] _warpColors =
        {
            new Color(0.75f, 0.45f, 1f, 1f),
            new Color(1f, 0.55f, 0.2f, 1f),
            new Color(0.3f, 1f, 0.9f, 1f),
        };
        [Tooltip("미로 선의 Sorting Order. 눈 그림 위, 플레이어 빛 아래에 둔다")]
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
        // 층마다 그림을 묶는 오브젝트와 그 층의 경계, 벽 선
        private Transform[] _ringRoots = new Transform[0];
        private List<LineRenderer>[] _ringWalls = new List<LineRenderer>[0];
        // 층마다 그 층과 함께 도는 회전 노드와 워프홀의 선
        private List<LineRenderer>[] _ringMovers = new List<LineRenderer>[0];
        // 고른 층 전체에 까는 띠
        private LineRenderer _selectedBand;
        // 층마다 실제 회전(칸)과 화면에 보이는 회전
        private int[] _turns = new int[0];
        private float[] _shownTurns = new float[0];
        private int _selectedRing = -1;
        private int _stage;
        // 새 미로가 나타나는 동안 원래 굵기와 색을 기억해 둔 선들. 다 나타나면 비운다.
        private readonly List<AppearLine> _appearLines = new List<AppearLine>();
        // 노드마다의 선과 색, 사라진 노드 비트, 사라지기 시작한 뒤 지난 시간(음수면 사라지는 중 아님)
        private List<LineRenderer>[] _nodeLines = new List<LineRenderer>[0];
        // 노드 선마다 원래 색과 굵기. 사라졌다 돌아올 때와 사라지는 동안 이 값을 기준으로 한다.
        private readonly Dictionary<LineRenderer, Color> _nodeLineColors = new Dictionary<LineRenderer, Color>();
        private readonly Dictionary<LineRenderer, float> _nodeLineWidths = new Dictionary<LineRenderer, float>();
        private int _gone;
        private float[] _vanishT = new float[0];
        // 미로 영역에 까는 원판. 그림 묶음 밖에 두어 스테이지가 바뀌어도 남는다.
        private LineRenderer _backdrop;
        // 원판을 깔기 시작했는지와 깔린 정도(0~1)
        private bool _backdropShown;
        private float _backdropT;
        // 에디트 모드 미리보기를 다시 그려야 하는지. Inspector 값이 바뀌면 켠다.
        private bool _previewDirty = true;

        public RingMazeLayout Layout => _stages[_stage].Layout;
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
            if (!Application.isPlaying) return;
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
            AnimateShake();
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
            if (_drawing != null) Destroy(_drawing);
            _appearLines.Clear();
            BuildLines();
            ResetTurns();
            _gone = 0;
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
        /// 사라진 노드를 모두 되돌려 다시 보인다.
        /// 입력값은 없으며, _gone, _vanishT, 노드 선의 보이는지, 색, 굵기를 바꾼다.
        /// </summary>
        public void ResetNodes()
        {
            _gone = 0;
            for (int i = 0; i < _nodeLines.Length; i++)
            {
                _vanishT[i] = -1f;
                foreach (LineRenderer line in _nodeLines[i])
                {
                    line.enabled = true;
                    line.widthMultiplier = _nodeLineWidths[line];
                    Shapes.SetColor(line, _nodeLineColors[line]);
                }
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
            _appearLines.Clear();
            // 뗀 묶음이 지워진 뒤에도 Update가 옛 층 묶음을 돌리지 않게 층을 비운다.
            _ringRoots = new Transform[0];
            _ringWalls = new List<LineRenderer>[0];
            _ringMovers = new List<LineRenderer>[0];
            _turns = new int[0];
            _shownTurns = new float[0];
            _nodeLines = new List<LineRenderer>[0];
            _nodeLineColors.Clear();
            _nodeLineWidths.Clear();
            _vanishT = new float[0];
            IsTurning = false;
            return old;
        }

        /// <summary>
        /// 한 단계의 선들이 나타난 정도를 정한다. a가 0이면 보이지 않고 1이면 원래 진하기이며, 굵기는 원래 굵기에 width를 곱한다.
        /// 처음 부를 때 그림의 선마다 원래 굵기와 색, 단계를 기억해 두며, EndAppear로 되돌린다.
        /// step(0~AppearSteps-1), a(0~1), width(굵기 배율)를 사용하며, 그 단계 선의 굵기와 색, _appearLines를 바꾼다.
        /// </summary>
        public void SetAppear(int step, float a, float width)
        {
            if (_drawing == null) return;
            if (a > 0f) _backdropShown = true;
            if (_appearLines.Count == 0) CaptureAppearLines();
            foreach (AppearLine entry in _appearLines)
            {
                if (entry.Step != step) continue;
                entry.Line.widthMultiplier = entry.Width * width;
                Color color = entry.Color;
                color.a *= a;
                Shapes.SetColor(entry.Line, color);
            }
        }

        /// <summary>
        /// 나타나는 중이던 선을 모두 원래 굵기와 색으로 되돌리고 기억을 비운다.
        /// _appearLines를 사용하며, 그림 선의 굵기와 색, _appearLines를 바꾼다.
        /// </summary>
        public void EndAppear()
        {
            foreach (AppearLine entry in _appearLines)
            {
                entry.Line.widthMultiplier = entry.Width;
                Shapes.SetColor(entry.Line, entry.Color);
            }
            _appearLines.Clear();
        }

        /// <summary>
        /// 그림의 선마다 원래 굵기와 색, 나타나는 단계를 기억한다. 층 묶음 아래 선은 그 층, 노드 선은 노드의 층, 나머지는 미로 가운데에서의 평균 거리로 단계를 정한다.
        /// _drawing, _ringRoots, _nodeLines, Layout을 사용하며, _appearLines를 채운다.
        /// </summary>
        private void CaptureAppearLines()
        {
            int rings = _ringRoots.Length;
            var steps = new Dictionary<LineRenderer, int>();
            for (int i = 0; i < _nodeLines.Length; i++)
            {
                foreach (LineRenderer line in _nodeLines[i]) steps[line] = rings - Layout.Node(i).Ring;
            }
            for (int r = 0; r < rings; r++)
            {
                foreach (LineRenderer line in _ringRoots[r].GetComponentsInChildren<LineRenderer>(true)) steps[line] = rings - r;
            }
            foreach (LineRenderer line in _drawing.GetComponentsInChildren<LineRenderer>(true))
            {
                if (!steps.TryGetValue(line, out int step)) step = AppearStepAt(MeanRadius(line));
                _appearLines.Add(new AppearLine { Line = line, Width = line.widthMultiplier, Color = line.startColor, Step = step });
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
        /// 선의 점들이 미로 가운데에서 떨어진 평균 거리를 계산한다. 층이 돌아도 거리는 같다.
        /// line의 점과 Transform을 사용하며, 미로 기준 평균 거리를 반환한다.
        /// </summary>
        private float MeanRadius(LineRenderer line)
        {
            if (line.positionCount == 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < line.positionCount; i++)
            {
                Vector3 point = line.GetPosition(i);
                if (!line.useWorldSpace) point = line.transform.TransformPoint(point);
                sum += ((Vector2)transform.InverseTransformPoint(point)).magnitude;
            }
            return sum / line.positionCount;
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
            _ringWalls = new List<LineRenderer>[ringCount];
            _ringMovers = new List<LineRenderer>[ringCount];
            _turns = new int[ringCount];
            _shownTurns = new float[ringCount];

            _selectedBand = CreateLine("고른 층 띠", _drawing.transform, 1f);
            _selectedBand.sortingOrder = _sortingOrder - 1;
            _selectedBand.numCapVertices = 0;
            Shapes.SetColor(_selectedBand, _selectedBandColor);

            LineRenderer rim = CreateLine("바깥 테두리", _drawing.transform, _wallWidth);
            Shapes.SetCircle(rim, _outerRadius, 96);
            Shapes.SetColor(rim, _wallColor);

            for (int r = 0; r < ringCount; r++)
            {
                GameObject root = new GameObject($"층 {r}");
                root.transform.SetParent(_drawing.transform, false);
                _ringRoots[r] = root.transform;
                _ringWalls[r] = new List<LineRenderer>();
                _ringMovers[r] = new List<LineRenderer>();
                RingLayer ring = layout.Ring(r);

                // 동공을 감싸는 경계는 층과 함께 돌지 않게 미로 그림 바로 아래에 그린다.
                bool core = r == ringCount - 1;
                for (int s = 0; s < layout.Sectors; s++)
                {
                    if (ring.HasGap(s)) continue;
                    LineRenderer arc = CreateLine(core ? $"동공 경계 {s}" : $"경계 {s}", core ? _drawing.transform : root.transform, _wallWidth);
                    Shapes.SetArc(arc, InnerRadius(r), BoundaryAngle(s), BoundaryAngle(s + 1), ARC_SEGMENTS);
                    if (core) Shapes.SetColor(arc, _coreWallColor);
                    else _ringWalls[r].Add(arc);
                }
                foreach (int s in ring.Walls)
                {
                    LineRenderer wall = CreateLine($"벽 {s}", root.transform, _wallWidth);
                    float angle = BoundaryAngle(layout.Wrap(s) + 1);
                    Shapes.SetPoints(wall, new[] { Shapes.Polar(InnerRadius(r), angle), Shapes.Polar(OuterRadius(r), angle) }, false);
                    _ringWalls[r].Add(wall);
                }
            }

            _nodeLines = new List<LineRenderer>[layout.NodeCount];
            _nodeLineColors.Clear();
            _nodeLineWidths.Clear();
            _vanishT = new float[layout.NodeCount];
            for (int i = 0; i < layout.NodeCount; i++) BuildNode(i);
            for (int i = 0; i < layout.WarpCount; i++) BuildWarp(i);
            PaintRings();
        }

        /// <summary>
        /// 노드 하나를 종류에 맞는 모양으로 그린다. 회전 노드는 원, 고정 노드는 네모이며 속을 옅게 채우고, 노드 안의 세모가 날아갈 방향을 가리킨다. 한 번 떠나면 사라지는 노드는 테두리를 끊어 그린다.
        /// node 번호를 사용하며, 회전 노드는 그 층 묶음 아래에, 고정 노드는 미로 그림 아래에 선을 만들고 _nodeLines, _vanishT를 채운다. 속 채움은 고른 층에서 굵어지지 않게 층과 함께 도는 선 목록에서 뺀다.
        /// </summary>
        private void BuildNode(int node)
        {
            RingNode n = Layout.Node(node);
            LineRenderer[] lines;
            LineRenderer fill;
            if (n.Kind == RingNodeKind.Rotating)
            {
                lines = BuildNodeShape($"노드 {node}", _ringRoots[n.Ring], CellPoint(n.Ring, n.Sector), SectorAngle(n.Sector), n.Direction, true, _rotatingNodeColor, n.OneShot, out fill);
                _ringMovers[n.Ring].AddRange(lines);
            }
            else lines = BuildNodeShape($"고정 노드 {node}", _drawing.transform, CellPoint(n.Ring, n.Sector), SectorAngle(n.Sector), n.Direction, false, _fixedNodeColor, n.OneShot, out fill);
            _nodeLines[node] = new List<LineRenderer>(lines);
            if (fill != null) _nodeLines[node].Add(fill);
            _vanishT[node] = -1f;
        }

        /// <summary>
        /// 사라지는 중인 노드 그림을 한 프레임 진행한다. 선이 굵어지며 옅어지고, 다 사라지면 숨긴다.
        /// Time.deltaTime, _vanishSeconds, _vanishWidthScale, 노드 선마다의 원래 색과 굵기를 사용하며, _vanishT와 노드 선의 굵기, 색, 보이는지를 바꾼다.
        /// </summary>
        private void AnimateVanish()
        {
            for (int i = 0; i < _vanishT.Length; i++)
            {
                if (_vanishT[i] < 0f) continue;
                _vanishT[i] += Time.deltaTime;
                float u = Mathf.Clamp01(_vanishT[i] / _vanishSeconds);
                foreach (LineRenderer line in _nodeLines[i])
                {
                    Color color = _nodeLineColors[line];
                    color.a *= 1f - u;
                    line.enabled = u < 1f;
                    line.widthMultiplier = _nodeLineWidths[line] * Mathf.Lerp(1f, _vanishWidthScale, u);
                    Shapes.SetColor(line, color);
                }
                if (u >= 1f) _vanishT[i] = -1f;
            }
        }

        /// <summary>
        /// 아직 남은 사라지는 노드를 _oneShotShakeEvery초마다 잠깐 파르르 떨게 한다. 노드마다 떠는 때를 어긋나게 한다.
        /// Time.time, _oneShotShake, _oneShotShakeEvery, Layout, _gone을 사용하며, 그 노드 선들의 로컬 위치를 바꾼다.
        /// </summary>
        private void AnimateShake()
        {
            if (_oneShotShake <= 0f) return;
            const float SHAKE_SECONDS = 0.3f;
            const float SHAKE_SPEED = 45f;
            for (int i = 0; i < _nodeLines.Length; i++)
            {
                if (!Layout.Node(i).OneShot) continue;
                float phase = Mathf.Repeat(Time.time + i * 0.37f, _oneShotShakeEvery);
                Vector3 offset = Vector3.zero;
                if ((_gone & (1 << i)) == 0 && phase < SHAKE_SECONDS)
                {
                    // 떨기 시작할 때 가장 세고 점점 잦아든다.
                    float amount = _oneShotShake * SizeScale * (1f - phase / SHAKE_SECONDS);
                    float t = Time.time * SHAKE_SPEED;
                    offset = new Vector3(Mathf.Sin(t + i), Mathf.Sin(t * 1.3f + i * 2f), 0f) * amount;
                }
                foreach (LineRenderer line in _nodeLines[i]) line.transform.localPosition = offset;
            }
        }

        /// <summary>
        /// 워프홀 한 쌍을 그린다. 구멍마다 겹친 두 원이며, 놓인 층 묶음 아래에 그려 층과 함께 돈다. 쌍마다 색이 다르다.
        /// warp 번호를 사용하며, 구멍 두 개의 선을 만든다.
        /// </summary>
        private void BuildWarp(int warp)
        {
            RingWarp w = Layout.Warp(warp);
            Color color = _warpColors.Length > 0 ? _warpColors[warp % _warpColors.Length] : Color.white;
            BuildWarpHole($"워프홀 {warp} 가", w.RingA, w.SectorA, color);
            BuildWarpHole($"워프홀 {warp} 나", w.RingB, w.SectorB, color);
        }

        /// <summary>
        /// 워프홀 구멍 하나를 겹친 두 원으로 그린다.
        /// 이름 holeName, ring, 층 기준 sector, color를 사용하며, 그 층 묶음 아래에 선 두 개를 만든다.
        /// </summary>
        private void BuildWarpHole(string holeName, int ring, int sector, Color color)
        {
            Vector3 center = CellPoint(ring, sector);
            float nodeRadius = _nodeRadius * SizeScale;
            float[] radii = { nodeRadius * 1.2f, nodeRadius * 0.6f };
            for (int k = 0; k < radii.Length; k++)
            {
                LineRenderer circle = CreateLine($"{holeName} {k}", _ringRoots[ring], _nodeWidth);
                _ringMovers[ring].Add(circle);
                Vector3[] points = new Vector3[NODE_SEGMENTS];
                for (int i = 0; i < NODE_SEGMENTS; i++) points[i] = center + Shapes.Polar(radii[k], 360f * i / NODE_SEGMENTS);
                Shapes.SetPoints(circle, points, true);
                Shapes.SetColor(circle, color);
            }
        }

        /// <summary>
        /// 노드 모양 하나를 그린다. 회전 노드는 원, 고정 노드는 네모 테두리이고, 속을 옅게 채우며, 노드 안의 세모가 날아갈 방향을 가리킨다.
        /// dashed면 테두리를 _oneShotDashes개 토막으로 끊어 그린다. 토막은 선 끝을 둥글리지 않아 토막이 많아도 짧은 선으로 보인다.
        /// 이름 shapeName, 부모 parent, 중심 center, 자리 각도 angle(도), direction, 둥근 노드인지 round, color, dashed를 사용하며, 테두리와 뾰족한 표시 선들을 반환하고 속 채움 선을 fill로 넘긴다. 만든 선마다 원래 색과 굵기를 기억한다.
        /// </summary>
        private LineRenderer[] BuildNodeShape(string shapeName, Transform parent, Vector3 center, float angle, RingFlyDirection direction, bool round, Color color, bool dashed, out LineRenderer fill)
        {
            List<LineRenderer> made = new List<LineRenderer>();
            float nodeRadius = _nodeRadius * SizeScale;
            // 네모는 원과 비슷한 크기로 보이게 반 변을 원 반지름보다 조금 작게 둔다.
            float half = nodeRadius * 0.88f;
            Vector3[] points;
            if (round)
            {
                points = new Vector3[NODE_SEGMENTS];
                for (int i = 0; i < NODE_SEGMENTS; i++) points[i] = center + Shapes.Polar(nodeRadius, 360f * i / NODE_SEGMENTS);
            }
            else
            {
                points = new[]
                {
                    center + new Vector3(half, half, 0f),
                    center + new Vector3(-half, half, 0f),
                    center + new Vector3(-half, -half, 0f),
                    center + new Vector3(half, -half, 0f),
                };
            }

            fill = null;
            if (_nodeFillAlpha > 0f)
            {
                // 굵은 선 하나로 속을 채운다. 원은 아주 짧은 선에 둥근 끝을 달아 꽉 찬 원으로, 네모는 변 길이만큼 굵은 선분으로 그린다.
                fill = CreateLine($"{shapeName} 속", parent, 1f);
                fill.numCapVertices = 0;
                fill.numCornerVertices = 0;
                if (round)
                {
                    float inner = nodeRadius - _nodeWidth * 0.5f;
                    fill.numCapVertices = 10;
                    Shapes.SetPoints(fill, new[] { center, center + new Vector3(0f, 0.001f, 0f) }, false);
                    fill.widthMultiplier = inner * 2f;
                }
                else
                {
                    // 굵은 선분은 미로 평면 위에서 펴야 네모가 비틀리지 않는다.
                    fill.alignment = LineAlignment.TransformZ;
                    float inner = half - _nodeWidth * 0.5f;
                    Shapes.SetPoints(fill, new[] { center - new Vector3(inner, 0f, 0f), center + new Vector3(inner, 0f, 0f) }, false);
                    fill.widthMultiplier = inner * 2f;
                }
                Color fillColor = color;
                fillColor.a *= _nodeFillAlpha;
                Shapes.SetColor(fill, fillColor);
                RememberNodeLine(fill, fillColor);
            }

            if (dashed)
            {
                const int DASH_POINTS = 6;
                float perimeter = Perimeter(points);
                float share = 1f / _oneShotDashes;
                float drawn = share * _oneShotDashFill;
                for (int d = 0; d < _oneShotDashes; d++)
                {
                    LineRenderer dash = CreateLine($"{shapeName} 토막 {d}", parent, _nodeWidth);
                    dash.numCapVertices = 0;
                    dash.sortingOrder = _sortingOrder + 1;
                    // 노드 선 굵기는 _nodeWidth 기준 배율로 바뀌므로, 토막을 가늘게 하는 비율은 굵기 곡선에 넣는다.
                    dash.widthCurve = AnimationCurve.Constant(0f, 1f, _oneShotDashWidthRatio);
                    Vector3[] dashPoints = new Vector3[DASH_POINTS];
                    float start = d * share;
                    for (int k = 0; k < DASH_POINTS; k++) dashPoints[k] = PolygonPoint(points, perimeter, start + drawn * k / (DASH_POINTS - 1));
                    Shapes.SetPoints(dash, dashPoints, false);
                    Shapes.SetColor(dash, color);
                    RememberNodeLine(dash, color);
                    made.Add(dash);
                }
            }
            else
            {
                LineRenderer outline = CreateLine(shapeName, parent, _nodeWidth);
                outline.sortingOrder = _sortingOrder + 1;
                Shapes.SetPoints(outline, points, true);
                Shapes.SetColor(outline, color);
                RememberNodeLine(outline, color);
                made.Add(outline);
            }

            BuildPointer(shapeName, parent, center, NodeDirection(direction, angle), nodeRadius, color, made);
            return made.ToArray();
        }

        /// <summary>
        /// 노드 안에 날아갈 방향을 보여 주는 표시를 _pointerStyle 모양으로 그린다. 굵기 비율은 굵기 곡선에 넣어, 다른 곳에서 _nodeWidth 기준 배율로 굵기를 바꿔도 비율이 지켜진다.
        /// 이름 shapeName, 부모 parent, 중심 center, 날아갈 방향 dir, 노드 반지름 nodeRadius, color, 표시 길이와 폭, 선 두께 비율을 사용하며, 만든 선을 made에 더하고 원래 색과 굵기를 기억한다.
        /// </summary>
        private void BuildPointer(string shapeName, Transform parent, Vector3 center, Vector3 dir, float nodeRadius, Color color, List<LineRenderer> made)
        {
            float length = nodeRadius * _pointerLengthRatio;
            float width = nodeRadius * _pointerWidthRatio;
            Vector3 side = new Vector3(-dir.y, dir.x, 0f);
            float stroke = _nodeWidth * _pointerStrokeRatio;
            switch (_pointerStyle)
            {
                case PointerStyle.Chevron:
                    // 날개 끝의 둥근 선 끝은 뒤로 튀어나오고 꺾인 끝은 앞으로 덜 나와, 점만 가운데에 두면 뒤로 치우쳐 보인다.
                    // 그래서 끝과 날개 끝의 한가운데보다 선 두께의 절반만큼 앞으로 당겨 보이는 모양이 노드 가운데에 오게 한다.
                    AddPointerLine(shapeName, parent, color, made, ChevronPoints(center + dir * (length * 0.25f + stroke * 0.5f), dir, side, length * 0.5f, width * 0.5f), _pointerStrokeRatio, 4);
                    break;
                case PointerStyle.DoubleChevron:
                    // 앞 꺾쇠 끝에서 뒤 꺾쇠 날개 끝까지의 한가운데를, 꺾쇠 하나일 때처럼 선 두께의 절반만큼 앞으로 당겨 둔다.
                    AddPointerLine(shapeName, parent, color, made, ChevronPoints(center + dir * (-length * 0.01f + stroke * 0.5f), dir, side, length * 0.38f, width * 0.45f), _pointerStrokeRatio, 4);
                    AddPointerLine($"{shapeName} 둘째", parent, color, made, ChevronPoints(center + dir * (length * 0.39f + stroke * 0.5f), dir, side, length * 0.38f, width * 0.45f), _pointerStrokeRatio, 4);
                    break;
                case PointerStyle.Dot:
                    // 아주 짧은 선에 둥근 끝을 달아 꽉 찬 점을 날아갈 쪽에 치우쳐 둔다.
                    Vector3 at = center + dir * length * 0.5f;
                    AddPointerLine(shapeName, parent, color, made, new[] { at, at + dir * 0.001f }, width / _nodeWidth, 10);
                    break;
                case PointerStyle.Needle:
                    AddPointerLine(shapeName, parent, color, made, new[] { center, center + dir * length * 0.75f }, _pointerStrokeRatio * 1.4f, 4);
                    break;
                default:
                    // 선분 하나를 끝으로 갈수록 폭이 0이 되게 그린 속 찬 세모다.
                    LineRenderer triangle = AddPointerLine(shapeName, parent, color, made, new[] { center - dir * length * 0.4f, center + dir * length * 0.6f }, 1f, 0);
                    triangle.widthCurve = AnimationCurve.Linear(0f, width / _nodeWidth, 1f, 0f);
                    break;
            }
        }

        /// <summary>
        /// 꺾쇠 하나의 세 점을 구한다. 끝은 tip에 있고, 두 날개가 날아갈 반대쪽으로 벌어진다.
        /// 끝 tip, 방향 dir, 옆 방향 side, 날개 길이 back, 날개 벌어진 반폭 spread를 사용하며, 날개-끝-날개 순서의 점들을 반환한다.
        /// </summary>
        private static Vector3[] ChevronPoints(Vector3 tip, Vector3 dir, Vector3 side, float back, float spread)
        {
            return new[] { tip - dir * back + side * spread, tip, tip - dir * back - side * spread };
        }

        /// <summary>
        /// 방향 표시 선 하나를 만든다. 선 두께는 _nodeWidth에 stroke 비율을 곱한 값으로 굵기 곡선에 넣고, 미로 평면 위에서 편다.
        /// 이름 lineName, 부모 parent, color, made, 점 points, 두께 비율 stroke, 둥근 끝과 꺾임 점 수 round를 사용하며, 만든 LineRenderer를 반환하고 made에 더한다.
        /// </summary>
        private LineRenderer AddPointerLine(string lineName, Transform parent, Color color, List<LineRenderer> made, Vector3[] points, float stroke, int round)
        {
            LineRenderer line = CreateLine($"{lineName} 방향", parent, _nodeWidth);
            line.numCapVertices = round;
            line.numCornerVertices = round;
            line.alignment = LineAlignment.TransformZ;
            line.sortingOrder = _sortingOrder + 1;
            line.widthCurve = AnimationCurve.Constant(0f, 1f, stroke);
            Shapes.SetPoints(line, points, false);
            Shapes.SetColor(line, color);
            RememberNodeLine(line, color);
            made.Add(line);
            return line;
        }

        /// <summary>
        /// 노드 선 하나의 원래 색과 지금 굵기를 기억한다.
        /// line과 color를 사용하며, _nodeLineColors와 _nodeLineWidths를 채운다.
        /// </summary>
        private void RememberNodeLine(LineRenderer line, Color color)
        {
            _nodeLineColors[line] = color;
            _nodeLineWidths[line] = line.widthMultiplier;
        }

        /// <summary>
        /// 닫힌 다각형의 둘레 길이를 구한다.
        /// 꼭짓점 points를 사용하며, 둘레 길이를 반환한다.
        /// </summary>
        private static float Perimeter(Vector3[] points)
        {
            float length = 0f;
            for (int i = 0; i < points.Length; i++) length += Vector3.Distance(points[i], points[(i + 1) % points.Length]);
            return length;
        }

        /// <summary>
        /// 닫힌 다각형 둘레를 따라 t만큼 간 점을 구한다. 실제 길이로 나눠 변 길이가 달라도 고르게 간다.
        /// 꼭짓점 points, 둘레 길이 perimeter, 둘레 비율 t(0~1)를 사용하며, 점을 반환한다.
        /// </summary>
        private static Vector3 PolygonPoint(Vector3[] points, float perimeter, float t)
        {
            float left = Mathf.Repeat(t, 1f) * perimeter;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[(i + 1) % points.Length];
                float edge = Vector3.Distance(a, b);
                if (left <= edge || i == points.Length - 1) return Vector3.Lerp(a, b, edge > 0f ? Mathf.Clamp01(left / edge) : 0f);
                left -= edge;
            }
            return points[0];
        }

        /// <summary>
        /// 미로 영역에 까는 원판을 한 프레임 진행한다. 처음 그릴 때 원판을 만들고, 미로가 나타나기 시작하면 _backdropFadeSeconds 동안 _backdropColor까지 짙어진다.
        /// 나타나는 장면 없이 미로가 바로 보이면(나타남 기억이 비어 있으면) 그때부터 깐다.
        /// _backdropColor, _backdropFadeSeconds, _outerRadius, _appearLines를 사용하며, _backdrop, _backdropShown, _backdropT를 바꾼다.
        /// </summary>
        private void AnimateBackdrop()
        {
            if (_backdropColor.a <= 0f) return;
            if (_backdrop == null)
            {
                // 반지름의 절반 자리에 반지름만큼 굵은 원을 그려 가운데까지 채운다.
                _backdrop = CreateLine("미로 바탕", transform, _outerRadius);
                _backdrop.sortingOrder = _sortingOrder - 2;
                _backdrop.numCapVertices = 0;
                Shapes.SetCircle(_backdrop, _outerRadius * 0.5f, 96);
            }
            if (_appearLines.Count == 0) _backdropShown = true;
            if (_backdropShown) _backdropT = Mathf.MoveTowards(_backdropT, 1f, Time.deltaTime / _backdropFadeSeconds);
            Color color = _backdropColor;
            color.a *= Mathf.SmoothStep(0f, 1f, _backdropT);
            Shapes.SetColor(_backdrop, color);
        }

        /// <summary>
        /// 에디트 모드 미리보기를 맞춘다. 켜져 있으면 시작 스테이지 그림과 다 깔린 바탕을 그리고, 꺼져 있으면 지운다. 값이 바뀌었을 때만 다시 그린다.
        /// _editPreview, _previewDirty, _stages, _startStage를 사용하며, 미리보기 그림과 _previewDirty를 바꾼다. 미리보기 오브젝트는 씬에 저장되지 않게 표시한다.
        /// </summary>
        private void RefreshEditPreview()
        {
            int stage = Mathf.Clamp(_startStage, 0, _stages.Length - 1);
            if (!_editPreview || _stages.Length == 0 || _stages[stage] == null)
            {
                if (_drawing != null || _backdrop != null) ClearEditPreview();
                return;
            }
            if (_drawing != null && !_previewDirty) return;

            ClearEditPreview();
            LoadStage(stage);
            _backdropShown = true;
            _backdropT = 1f;
            AnimateBackdrop();
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform) child.gameObject.hideFlags = HideFlags.DontSave;
            }
            _previewDirty = false;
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
            _ringWalls = new List<LineRenderer>[0];
            _ringMovers = new List<LineRenderer>[0];
            _nodeLines = new List<LineRenderer>[0];
            _nodeLineColors.Clear();
            _nodeLineWidths.Clear();
            _vanishT = new float[0];
            _backdropShown = false;
            _backdropT = 0f;
            _previewDirty = true;
        }

        /// <summary>
        /// 이 미로에 쓰는 선 하나를 만든다.
        /// 이름 lineName, 부모 parent, 두께 width를 사용하며, 설정된 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateLine(string lineName, Transform parent, float width)
        {
            GameObject go = new GameObject(lineName);
            go.transform.SetParent(parent, false);
            LineRenderer line = Shapes.Ensure(go, _lineMaterial, 4);
            line.widthMultiplier = width;
            line.sortingOrder = _sortingOrder;
            return line;
        }

        /// <summary>
        /// 층마다 경계와 벽 색을 칠한다. 고른 층은 고른 층 색, 고정 노드가 있는 층은 고정 층 색으로 칠한다.
        /// 고른 층에는 띠를 깔고, 그 층과 함께 도는 회전 노드와 워프홀을 굵게 그린다.
        /// _selectedRing과 Layout을 사용하며, _ringWalls, _ringMovers, _selectedBand를 바꾼다.
        /// </summary>
        private void PaintRings()
        {
            for (int r = 0; r < _ringWalls.Length; r++)
            {
                bool selected = r == _selectedRing;
                Color color = selected ? _selectedWallColor : RingMazeRules.HasFixedNodes(Layout, r) ? _fixedRingWallColor : _wallColor;
                foreach (LineRenderer line in _ringWalls[r]) Shapes.SetColor(line, color);
                foreach (LineRenderer line in _ringMovers[r]) line.widthMultiplier = _nodeWidth * (selected ? _selectedMoverWidthScale : 1f);
            }

            _selectedBand.enabled = _selectedRing >= 0 && _selectedRing < _ringWalls.Length;
            if (!_selectedBand.enabled) return;
            Shapes.SetCircle(_selectedBand, MidRadius(_selectedRing), 96);
            _selectedBand.widthMultiplier = OuterRadius(_selectedRing) - InnerRadius(_selectedRing);
        }

        /// <summary>
        /// 보이는 회전을 실제 회전 쪽으로 한 칸에 _turnSeconds 걸리는 속도로 옮긴다.
        /// _turns를 사용하며, _shownTurns와 층 그림의 회전을 바꾸고, 아직 도는 층이 있으면 true를 반환한다.
        /// </summary>
        private bool AnimateTurns()
        {
            bool turning = false;
            float step = Time.deltaTime / _turnSeconds;
            for (int r = 0; r < _turns.Length; r++)
            {
                _shownTurns[r] = Mathf.MoveTowards(_shownTurns[r], _turns[r], step);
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
        private float MidRadius(int ring) => ring >= Layout.RingCount ? 0f : (OuterRadius(ring) + InnerRadius(ring)) * 0.5f;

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
                Gizmos.color = rotating ? _rotatingNodeColor : _fixedNodeColor;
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
