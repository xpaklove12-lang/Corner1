using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 육각 길 판을 홍채 안에 선으로 그린다. 칸 사이의 길과 칸 점, 출발 고리, 눈꺼풀, 상처, 기억과 그 기억이 더 주는 실, 동공 문 고리를 보인다.
    /// 플레이어가 그린 길과 남은 실, 시선이 걸은 길과 막힌 자리, 남은 기회도 그린다. 지금 막힌 칸으로 이어지는 길은 흐리게 그린다.
    /// 판의 가운데 칸은 동공에 놓이고, 나머지 칸은 동공 가장자리부터 홍채 가장자리까지 고르게 펼친다.
    /// 깊이를 옮겨 갈 때는 미로처럼 굵고 흐린 선에서 가늘고 선명한 선으로 떠오르고, 흩어질 때는 미로 문과 같은 먼지가 된다.
    /// </summary>
    public class WallGuideBoardView
    {
        private const int CIRCLE_POINTS = 28;
        private const int LID_POINTS = 24;
        private const int BOARD_ORDER = 4;
        private const int MARK_ORDER = 6;
        private const int ROUTE_ORDER = 7;
        // 동공 그림(8~11) 위에 문 고리와 남은 실, 남은 기회를 올린다.
        private const int TOP_ORDER = 12;
        // 지금 막힌 칸으로 이어지는 길의 진하기 배율
        private const float BLOCKED_PATH_ALPHA = 0.2f;
        // 다 흐린 순간의 선 굵기 배율. 새 미로가 초점이 맞을 때처럼 굵은 선이 가늘어진다.
        private const float BLUR_WIDTH = 2.5f;
        // 남은 실로 닿지 못하는 칸과 길의 진하기 배율
        private const float REACH_DIM_ALPHA = 0.25f;
        // 남은 실로 닿지 못하는 기억 마름모의 진하기 배율
        private const float REACH_DIM_MEMORY = 0.5f;
        // 기억이 준 실 구슬이 위쪽 실 줄로 날아가는 시간
        private const float GIFT_FLY_SECONDS = 0.45f;
        // 실을 쓴 자리의 구슬이 번져 사라지는 시간
        private const float SPENT_SECONDS = 0.4f;
        // 실이 떨어졌을 때 기억 위 구슬이 번쩍이는 시간
        private const float GIFT_FLASH_SECONDS = 1.2f;

        /// <summary>판을 그리는 색과 굵기, 크기. 걷기 컴포넌트의 Inspector에서 고친다.</summary>
        [Serializable]
        public class Look
        {
            [Tooltip("칸 사이 길의 색")]
            [SerializeField] private Color _path = new Color(0.85f, 0.8f, 0.7f, 0.42f);
            [Tooltip("칸 점의 색")]
            [SerializeField] private Color _node = new Color(0.85f, 0.8f, 0.7f, 0.75f);
            [Tooltip("눈꺼풀 칸 무늬의 색")]
            [SerializeField] private Color _lid = new Color(0.92f, 0.9f, 0.95f, 0.95f);
            [Tooltip("상처 칸 무늬와 막히기까지 남은 깜빡임 점의 색")]
            [SerializeField] private Color _wound = new Color(0.95f, 0.3f, 0.3f, 1f);
            [Tooltip("다 번져 막힌 상처 칸의 색")]
            [SerializeField] private Color _scar = new Color(0.45f, 0.08f, 0.1f, 0.95f);
            [Tooltip("기억 마름모의 색. 기억이 더 주는 실 구슬은 남은 실과 같은 그린 길 색이다")]
            [SerializeField] private Color _gift = new Color(1f, 0.8f, 0.4f, 1f);
            [Tooltip("기억을 다 지나지 않은 동공 문 고리의 색")]
            [SerializeField] private Color _doorClosed = new Color(0.95f, 0.35f, 0.32f, 0.8f);
            [Tooltip("기억을 다 지난 동공 문 고리의 색")]
            [SerializeField] private Color _doorOpen = new Color(1f, 0.85f, 0.45f, 0.95f);
            [Tooltip("플레이어가 그린 길과 남은 실의 색")]
            [SerializeField] private Color _plan = new Color(0.45f, 0.85f, 1f, 0.95f);
            [Tooltip("시선이 걸은 길의 색")]
            [SerializeField] private Color _route = new Color(1f, 0.96f, 0.82f, 1f);
            [Tooltip("시선을 막은 칸 표시의 색")]
            [SerializeField] private Color _stop = new Color(1f, 0.42f, 0.36f, 1f);
            [Tooltip("남은 기회 점의 색")]
            [SerializeField] private Color _chance = new Color(0.95f, 0.93f, 0.9f, 0.95f);
            [Tooltip("칸 사이 길 선 굵기")]
            [SerializeField, Min(0.001f)] private float _pathWidth = 0.035f;
            [Tooltip("그린 길과 걸은 길 선 굵기")]
            [SerializeField, Min(0.001f)] private float _routeWidth = 0.07f;
            [Tooltip("칸 점 지름")]
            [SerializeField, Min(0.01f)] private float _nodeSize = 0.11f;
            [Tooltip("기억 마름모의 대각선 길이")]
            [SerializeField, Min(0.01f)] private float _memorySize = 0.3f;
            [Tooltip("실 구슬 지름")]
            [SerializeField, Min(0.01f)] private float _beadSize = 0.095f;
            [Tooltip("실 구슬 사이 거리")]
            [SerializeField, Min(0.01f)] private float _beadGap = 0.13f;
            [Tooltip("동공에 가장 가까운 칸이 동공 가장자리에서 떨어진 정도. 동공에서 홍채 가장자리까지를 1로 본다")]
            [SerializeField, Range(0.05f, 0.5f)] private float _firstGap = 0.17f;
            [Tooltip("가장 바깥 칸이 놓이는 자리. 홍채 반지름을 1로 본다")]
            [SerializeField, Range(0.6f, 1f)] private float _boardReach = 0.89f;
            [Tooltip("남은 실과 남은 기회를 그리는 자리. 홍채 반지름을 1로 본다")]
            [SerializeField, Range(0.6f, 1f)] private float _hudReach = 0.955f;
            [Tooltip("깜빡여 바뀐 눈꺼풀과 상처 칸이 번쩍이는 시간")]
            [SerializeField, Min(0.01f)] private float _flipFlashSeconds = 0.9f;
            [Tooltip("판이 먼지로 흩어질 때 선이 사라지는 시간")]
            [SerializeField, Min(0.05f)] private float _dissolveSeconds = 0.6f;
            [Tooltip("먼지로 흩어질 때 선 길이 1마다 날리는 먼지 알갱이 수")]
            [SerializeField, Min(1f)] private float _dustPerLength = 30f;

            public Color Path => _path;
            public Color Node => _node;
            public Color Lid => _lid;
            public Color Wound => _wound;
            public Color Scar => _scar;
            public Color Gift => _gift;
            public Color DoorClosed => _doorClosed;
            public Color DoorOpen => _doorOpen;
            public Color Plan => _plan;
            public Color Route => _route;
            public Color Stop => _stop;
            public Color Chance => _chance;
            public float PathWidth => _pathWidth;
            public float RouteWidth => _routeWidth;
            public float NodeSize => _nodeSize;
            public float MemorySize => _memorySize;
            public float BeadSize => _beadSize;
            public float BeadGap => _beadGap;
            public float FirstGap => _firstGap;
            public float BoardReach => _boardReach;
            public float HudReach => _hudReach;
            public float FlipFlashSeconds => _flipFlashSeconds;
            public float DissolveSeconds => _dissolveSeconds;
            public float DustPerLength => _dustPerLength;
        }

        // 선마다 기억해 둔 본래 색과 굵기. 떠오름과 흩어짐 정도는 그릴 때 곱한다.
        private struct Tint
        {
            public Color Color;
            public float Width;
        }

        private struct Edge
        {
            public int A;
            public int B;
            public LineRenderer Line;
        }

        // 기억이 준 실 구슬 하나가 기억 위에서 위쪽 실 줄로 날아가는 중의 상태
        private struct Flight
        {
            public int Memory;
            public Vector3 From;
            public float T;
        }

        private readonly IrisMaze _maze;
        private readonly Look _look;
        private readonly WallGuideBoard _board;
        private readonly Transform _root;
        private readonly List<Edge> _edges = new List<Edge>();
        private readonly Dictionary<LineRenderer, Tint> _tints = new Dictionary<LineRenderer, Tint>();
        private readonly LineRenderer[] _marks;
        private readonly LineRenderer[] _scars;
        private readonly List<LineRenderer>[] _woundBeads;
        private readonly LineRenderer[] _memories;
        private readonly List<LineRenderer>[] _giftBeads;
        private readonly List<LineRenderer> _threadBeads = new List<LineRenderer>();
        private readonly LineRenderer[] _chances;
        private readonly LineRenderer _door;
        private readonly LineRenderer _planLine;
        private readonly LineRenderer _planHead;
        private readonly LineRenderer _route;
        private readonly LineRenderer _stopMark;
        private readonly LineRenderer[] _dots;
        private readonly bool[] _taken;
        private readonly List<Flight> _flights = new List<Flight>();
        private readonly List<LineRenderer> _flightBeads = new List<LineRenderer>();
        private readonly LineRenderer _spentRing;
        private LineRenderer _startDot;
        private bool[] _reach;
        private bool[] _reachPlan;
        private int[] _reachSteps;
        private int _reachLeft;
        private float _spentT = -1f;
        private Vector3 _spentAt;
        private int _lastLeft = -1;
        private int _lastPlanCount = -1;
        private float _giftFlash;
        private ParticleSystem _dust;
        private float _flipFlash;
        private float _fade = 1f;
        private float _dissolveT = -1f;
        private float _dissolveAlpha = 1f;

        /// <summary>판이 흩어지기 시작했는지</summary>
        public bool Dissolving => _dissolveT >= 0f;

        /// <summary>
        /// 미로 아래에 판을 그릴 오브젝트 묶음을 만들고, 움직이지 않는 길과 칸 점을 한 번 그린다.
        /// maze, look, board, chances(남은 기회 표시 수), fade(처음 보이는 정도)를 사용하며, 미로 아래에 그리기용 오브젝트를 만든다.
        /// </summary>
        public WallGuideBoardView(IrisMaze maze, Look look, WallGuideBoard board, int chances, float fade)
        {
            _maze = maze;
            _look = look;
            _board = board;
            _fade = fade;
            _root = new GameObject("길 판").transform;
            _root.SetParent(maze.transform, false);
            _marks = new LineRenderer[board.CellCount];
            _scars = new LineRenderer[board.CellCount];
            _woundBeads = new List<LineRenderer>[board.CellCount];
            _memories = new LineRenderer[board.MemoryCount];
            _giftBeads = new List<LineRenderer>[board.MemoryCount];
            for (int m = 0; m < board.MemoryCount; m++)
            {
                _memories[m] = MakeLine("기억", MARK_ORDER, 0);
                _giftBeads[m] = new List<LineRenderer>();
            }
            _chances = new LineRenderer[chances];
            for (int i = 0; i < chances; i++) _chances[i] = MakeLine("남은 기회", TOP_ORDER, 6);
            _door = MakeLine("동공 문 고리", TOP_ORDER, 0);
            _planLine = MakeLine("그린 길", ROUTE_ORDER, 4);
            _planHead = MakeLine("그린 길 끝", ROUTE_ORDER, 0);
            _route = MakeLine("시선이 걸은 길", ROUTE_ORDER, 4);
            _stopMark = MakeLine("시선을 막은 자리", TOP_ORDER, 2);
            _spentRing = MakeLine("쓴 실", TOP_ORDER, 0);
            _dots = new LineRenderer[board.CellCount];
            _taken = new bool[board.MemoryCount];
            DrawGround();
        }

        /// <summary>
        /// 그리기용 오브젝트를 모두 지운다. 입력값은 없으며, 미로 아래의 판 오브젝트를 없앤다.
        /// </summary>
        public void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }

        /// <summary>
        /// 칸 가운데가 놓일 미로 기준 자리를 구한다. 가운데 칸은 동공 한가운데이고, 나머지 칸은 판 가운데에서 떨어진 거리에 따라
        /// 동공 가장자리 가까이부터 홍채 가장자리 가까이까지 펼친다. cell을 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        public Vector3 CellLocal(int cell)
        {
            Vector2 p = _board.Lattice(cell);
            float d = p.magnitude;
            if (d < 0.001f) return Vector3.zero;
            float inner = _maze.InnerRadius + (_maze.OuterRadius - _maze.InnerRadius) * _look.FirstGap;
            float outer = _maze.OuterRadius * _look.BoardReach;
            float radius = Mathf.Lerp(inner, outer, (d - 1f) / (WallGuideBoard.RADIUS - 1f));
            return new Vector3(p.x / d * radius, p.y / d * radius, 0f);
        }

        /// <summary>
        /// 칸 from에서 동공에 들어설 때 시선이 서는 자리를 구한다. 동공 가장자리 바로 안쪽, from 칸과 같은 방향이다.
        /// from(동공 바로 앞 칸)을 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        public Vector3 DoorEntry(int from)
        {
            Vector3 p = CellLocal(from);
            return Shapes.Polar(_maze.InnerRadius - _maze.RingWidth * 0.5f, Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 미로 기준 자리에서 가장 가까운 칸을 찾는다. 칸 점 둘레 안에 있을 때만 찾는다.
        /// local을 사용하며, 찾으면 true를 반환하고 cell에 칸 번호를 넣는다.
        /// </summary>
        public bool CellAt(Vector3 local, out int cell)
        {
            cell = -1;
            float best = _maze.OuterRadius * 0.11f;
            for (int i = 0; i < _board.CellCount; i++)
            {
                if (_board.KindOf(i) == WallGuideBoard.Kind.Void) continue;
                // 동공 문은 동공 안 어디를 가리켜도 고른다.
                float reach = i == _board.DoorCell ? _maze.InnerRadius : best;
                float distance = Vector3.Distance(local, CellLocal(i));
                if (distance > reach) continue;
                best = Mathf.Min(best, distance);
                cell = i;
            }
            return cell >= 0;
        }

        /// <summary>
        /// 판이 보이는 정도를 정한다. 0이면 보이지 않고 굵게 흐리며, 1로 갈수록 짙어지고 가늘어진다. 깊이를 옮겨 갈 때 미로의 깊이 흐림을 넘겨받는다.
        /// fade를 사용하며, 모든 선의 진하기와 굵기를 바꾼다.
        /// </summary>
        public void SetFade(float fade)
        {
            if (Mathf.Approximately(fade, _fade)) return;
            _fade = fade;
            RepaintAll();
        }

        /// <summary>
        /// 움직이지 않는 칸 사이 길과 칸 점, 출발 고리를 만든다. 눈꺼풀과 상처 칸은 점 대신 무늬를 그린다. _board를 사용하며, 판 오브젝트를 만든다.
        /// </summary>
        private void DrawGround()
        {
            for (int a = 0; a < _board.CellCount; a++)
            {
                WallGuideBoard.Kind kind = _board.KindOf(a);
                if (kind == WallGuideBoard.Kind.Void) continue;
                foreach (int b in _board.Neighbors(a))
                {
                    if (b < a) continue;
                    LineRenderer edge = MakeLine("길", BOARD_ORDER, 2);
                    Shapes.SetPoints(edge, new[] { CellLocal(a), CellLocal(b) }, false);
                    Paint(edge, _look.Path, _look.PathWidth);
                    edge.enabled = true;
                    _edges.Add(new Edge { A = a, B = b, Line = edge });
                }
                if (kind != WallGuideBoard.Kind.Open && kind != WallGuideBoard.Kind.Start) continue;
                bool start = kind == WallGuideBoard.Kind.Start;
                LineRenderer dot = MakeLine(start ? "출발 자리" : "칸", BOARD_ORDER, start ? 0 : 6);
                dot.transform.localPosition = CellLocal(a);
                if (start)
                {
                    Shapes.SetCircle(dot, _look.NodeSize * 1.1f, CIRCLE_POINTS);
                    Paint(dot, Color.white, _look.PathWidth * 1.3f);
                }
                else
                {
                    Shapes.SetBlob(dot, _look.NodeSize);
                    Paint(dot, _look.Node, _look.NodeSize);
                }
                dot.enabled = true;
                _dots[a] = dot;
                if (start) _startDot = dot;
            }
        }

        /// <summary>
        /// 깜빡인 횟수에 맞춰 칸 사이 길과 칸 점, 눈꺼풀, 상처 칸을 그린다. 지금 막힌 칸으로 이어지는 길은 흐리게 하고, 남은 실로 닿지 못하는 칸과 길도 흐리게 한다.
        /// 뜬 눈꺼풀은 눈동자가 있는 아몬드, 감긴 눈꺼풀은 속눈썹이 아래로 난 감은 눈이다. 상처는 붉은 금이고, 그 위 붉은 점은 막히기까지 남은 깜빡임 수다. 다 번진 상처는 검붉은 흉터다.
        /// blinks(지금까지 깜빡인 횟수)를 사용하며, 길 선과 눈꺼풀, 상처 오브젝트를 바꾼다.
        /// </summary>
        public void DrawCells(int blinks)
        {
            foreach (Edge edge in _edges)
            {
                bool cut = !_board.Passable(edge.A, blinks) || !_board.Passable(edge.B, blinks);
                Color c = _look.Path;
                if (cut) c.a *= BLOCKED_PATH_ALPHA;
                c.a *= EdgeReachAlpha(edge.A, edge.B);
                Paint(edge.Line, c, _look.PathWidth);
            }
            for (int cell = 0; cell < _board.CellCount; cell++)
            {
                WallGuideBoard.Kind kind = _board.KindOf(cell);
                if (kind == WallGuideBoard.Kind.Lid) DrawLid(cell, _board.LidOpen(cell, blinks), ReachAlpha(cell));
                else if (kind == WallGuideBoard.Kind.Wound) DrawWound(cell, _board.WoundLeft(cell, blinks), ReachAlpha(cell));
                else if (kind == WallGuideBoard.Kind.Open)
                {
                    Color node = _look.Node;
                    node.a *= ReachAlpha(cell);
                    Paint(_dots[cell], node, _look.NodeSize);
                }
            }
        }

        /// <summary>
        /// 칸이 남은 실로 닿을 수 있는지에 따른 진하기 배율을 구한다. cell과 _reach를 사용하며, 배율을 반환한다.
        /// </summary>
        private float ReachAlpha(int cell) => _reach == null || _reach[cell] ? 1f : REACH_DIM_ALPHA;

        /// <summary>
        /// 두 칸 사이 선이 남은 실로 지날 수 있는 선인지에 따른 진하기 배율을 구한다. 두 칸이 모두 그린 길 위에 있거나, 둘 다 닿을 수 있고 가까운 쪽에서 한 칸 더 갈 실이 남았으면 밝다.
        /// a, b(선의 두 칸)와 닿을 수 있는 칸까지의 걸음 수를 사용하며, 배율을 반환한다.
        /// </summary>
        private float EdgeReachAlpha(int a, int b)
        {
            if (_reach == null || (_reachPlan[a] && _reachPlan[b])) return 1f;
            int stepsA = _reachSteps[a];
            int stepsB = _reachSteps[b];
            return stepsA >= 0 && stepsB >= 0 && Mathf.Min(stepsA, stepsB) < _reachLeft ? 1f : REACH_DIM_ALPHA;
        }

        /// <summary>
        /// 그린 길 끝에서 남은 실로 이어 갈 수 있는 칸을 정한다. 그린 길 위의 칸도 밝게 둔다. 기억을 다 지나지 않았으면 동공은 넣지 않는다.
        /// 기억이 앞으로 줄 실은 더하지 않고, 눈꺼풀과 상처는 막힌 칸으로 치지 않는다.
        /// plan(출발 자리부터 그린 칸, null이면 모든 칸을 원래대로)과 threadLeft를 사용하며, 닿을 수 있는 칸 표시를 바꾼다.
        /// </summary>
        public void SetReach(IReadOnlyList<int> plan, int threadLeft)
        {
            if (plan == null)
            {
                _reach = null;
                return;
            }
            _reach ??= new bool[_board.CellCount];
            _reachPlan ??= new bool[_board.CellCount];
            _reachSteps ??= new int[_board.CellCount];
            _reachLeft = threadLeft;
            bool[] inPlan = _reachPlan;
            int[] steps = _reachSteps;
            for (int cell = 0; cell < _board.CellCount; cell++)
            {
                _reach[cell] = false;
                inPlan[cell] = false;
                steps[cell] = -1;
            }
            foreach (int cell in plan)
            {
                inPlan[cell] = true;
                _reach[cell] = true;
            }
            bool doorOpen = _board.MemoriesOn(plan) >= _board.MemoryCount;
            int end = plan[plan.Count - 1];
            steps[end] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(end);
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue();
                if (steps[cell] >= threadLeft || cell == _board.DoorCell) continue;
                foreach (int next in _board.Neighbors(cell))
                {
                    if (steps[next] >= 0 || inPlan[next] || _board.KindOf(next) == WallGuideBoard.Kind.Void) continue;
                    if (next == _board.DoorCell && !doorOpen) continue;
                    steps[next] = steps[cell] + 1;
                    _reach[next] = true;
                    queue.Enqueue(next);
                }
            }
        }

        /// <summary>
        /// 출발 고리를 그린다. 처음 길을 긋기 전에는 숨 쉬듯 커졌다 작아진다. pulse(0~1, 0보다 작으면 멈춘 고리)를 사용하며, 출발 고리 오브젝트를 바꾼다.
        /// </summary>
        public void DrawStart(float pulse)
        {
            float k = Mathf.Max(0f, pulse);
            Shapes.SetCircle(_startDot, _look.NodeSize * Mathf.Lerp(1.1f, 1.8f, k), CIRCLE_POINTS);
            Paint(_startDot, Color.white, _look.PathWidth * Mathf.Lerp(1.3f, 2f, k));
        }

        /// <summary>
        /// 눈꺼풀 칸 하나를 그린다. cell, open, dim(진하기 배율)을 사용하며, 그 칸의 눈꺼풀 무늬와 눈동자 오브젝트를 바꾼다.
        /// </summary>
        private void DrawLid(int cell, bool open, float dim)
        {
            LineRenderer mark = _marks[cell] ??= MakeLine("눈꺼풀", MARK_ORDER, 2);
            mark.transform.localPosition = CellLocal(cell);
            float half = _look.NodeSize * 1.5f;
            var points = new List<Vector3>();
            if (open)
            {
                // 뜬 눈꺼풀은 벌어진 아몬드다. 번쩍이는 동안에는 잠깐 좁아진다.
                for (int i = 0; i < LID_POINTS; i++)
                {
                    float t = i / (float)LID_POINTS * 2f * Mathf.PI;
                    points.Add(new Vector3(Mathf.Cos(t) * half, Mathf.Sin(t) * _look.NodeSize * 0.75f * (1f - _flipFlash * 0.8f), 0f));
                }
            }
            else
            {
                // 감긴 눈꺼풀은 아래로 휜 선에 속눈썹 셋이 아래로 난 감은 눈이다.
                for (int i = 0; i < LID_POINTS; i++)
                {
                    float x = Mathf.Lerp(-half, half, i / (LID_POINTS - 1f));
                    points.Add(LidCurve(x, half));
                    if (i != LID_POINTS / 4 && i != LID_POINTS / 2 && i != LID_POINTS * 3 / 4) continue;
                    Vector3 root = LidCurve(x, half);
                    points.Add(root + new Vector3(x * 0.35f, -_look.NodeSize * 0.55f, 0f));
                    points.Add(root);
                }
            }
            Shapes.SetPoints(mark, points.ToArray(), open);
            Color color = open ? _look.Lid : Color.Lerp(_look.Lid, _look.Stop, 0.55f);
            color = Color.Lerp(color, Color.white, _flipFlash);
            color.a *= dim;
            Paint(mark, color, _look.PathWidth * (open ? 1.1f : 1.5f));
            mark.enabled = true;
            Transform holder = mark.transform;
            LineRenderer pupil = holder.childCount > 0 ? holder.GetChild(0).GetComponent<LineRenderer>() : MakeLine("눈동자", MARK_ORDER, 6, holder);
            Shapes.SetBlob(pupil, _look.NodeSize * 0.7f);
            Color pupilColor = _look.Lid;
            pupilColor.a *= dim;
            Paint(pupil, pupilColor, _look.NodeSize * 0.7f);
            pupil.enabled = open && _flipFlash < 0.5f;
        }

        /// <summary>
        /// 감긴 눈꺼풀 선의 한 점을 구한다. x(가로 자리)와 half(눈 너비의 반)를 사용하며, 무늬 기준 좌표를 반환한다.
        /// </summary>
        private Vector3 LidCurve(float x, float half) => new Vector3(x, _look.NodeSize * (0.25f - 0.5f * (1f - x * x / (half * half))), 0f);

        /// <summary>
        /// 상처 칸 하나를 그린다. 막히기 전에는 붉은 금과 남은 깜빡임 수만큼의 붉은 점, 막힌 뒤에는 검붉은 흉터다.
        /// cell, left(막히기까지 남은 깜빡임 수), dim(진하기 배율)을 사용하며, 그 칸의 상처 무늬와 흉터, 점 오브젝트를 바꾼다.
        /// </summary>
        private void DrawWound(int cell, int left, float dim)
        {
            Vector3 at = CellLocal(cell);
            bool closed = left <= 0;
            LineRenderer scar = _scars[cell] ??= MakeLine("흉터", MARK_ORDER, 6);
            scar.transform.localPosition = at;
            Shapes.SetBlob(scar, _look.NodeSize * 2.2f);
            Color scarColor = _look.Scar;
            scarColor.a *= dim;
            Paint(scar, scarColor, _look.NodeSize * 2.2f);
            scar.enabled = closed;
            LineRenderer mark = _marks[cell] ??= MakeLine("상처", MARK_ORDER, 2);
            mark.transform.localPosition = at;
            float w = _look.NodeSize * 1.25f;
            float h = _look.NodeSize * 0.55f;
            Shapes.SetPoints(mark, new[] { new Vector3(-w, -h, 0f), new Vector3(-w * 0.33f, h, 0f), new Vector3(w * 0.33f, -h, 0f), new Vector3(w, h, 0f) }, false);
            Color color = closed ? Color.Lerp(_look.Scar, _look.Wound, 0.35f) : _look.Wound;
            color = Color.Lerp(color, Color.white, _flipFlash);
            color.a *= dim;
            Paint(mark, color, _look.PathWidth * (closed ? 2.2f : 1.5f));
            mark.enabled = true;
            List<LineRenderer> beads = _woundBeads[cell] ??= new List<LineRenderer>();
            DrawBeads(beads, Mathf.Max(0, left), at + Vector3.up * _look.NodeSize * 1.35f, _look.Wound, dim, 1f);
        }

        /// <summary>
        /// 기억을 그린다. 기억은 금빛 마름모이고, 그 위에 길이 닿으면 더 주는 실만큼 남은 실과 같은 색의 구슬을 얹는다.
        /// 그린 길이 기억에 새로 닿으면 그 구슬은 위쪽 실 줄로 날아가고, 길을 지워 떨어지면 기억 위로 돌아온다. 남은 실로 닿지 못하는 기억은 흐리다.
        /// 물러나는 동안에는 앞 단계 자리에서 다음 단계 자리로 미끄러지고, 사라지는 동안에는 작아지며 옅어진다.
        /// from과 to(물러나기 전과 뒤 단계), move(미끄러진 정도 0~1), vanish(사라진 정도 0~1), read(이번 걸음에 읽은 기억), plan(그리는 중인 길, 걷는 중이면 null), pulse(맥동 0~1)를 사용하며,
        /// 기억 오브젝트와 날아가는 구슬을 바꾼다.
        /// </summary>
        public void DrawMemories(int from, int to, float move, float vanish, bool[] read, IReadOnlyList<int> plan, float pulse)
        {
            float flash = _giftFlash > 0f ? Mathf.Abs(Mathf.Sin(_giftFlash * Mathf.PI * 3f)) : 0f;
            for (int m = 0; m < _board.MemoryCount; m++)
            {
                Vector3 at = MemoryLocal(m, from, to, move);
                Vector3 beadCenter = at + Vector3.up * _look.MemorySize * 0.72f;
                bool taken = plan != null && Contains(plan, _board.MemoryCell(m, to));
                // 그린 길이 기억에 새로 닿으면 그 기억의 구슬을 기억 위 자리에서 날려 보낸다.
                if (taken && !_taken[m]) AddFlights(m, beadCenter, _board.Gift(m));
                // 길에서 빠진 기억의 구슬만 날기를 거둔다.
                if (!taken && _taken[m]) _flights.RemoveAll(flight => flight.Memory == m);
                _taken[m] = taken;
                float show = Mathf.Clamp01(1f - vanish);
                bool done = read != null && read[m];
                LineRenderer body = _memories[m];
                body.transform.localPosition = at;
                float size = _look.MemorySize * (done ? 0.6f : Mathf.Lerp(0.92f, 1.06f, pulse)) * Mathf.Lerp(0.3f, 1f, show);
                MemoryFragment.DrawDiamond(body, size);
                Color color = _look.Gift;
                float reach = ReachAlpha(_board.MemoryCell(m, to)) < 1f ? REACH_DIM_MEMORY : 1f;
                color.a *= (done ? 0.35f : 1f) * show * reach;
                Paint(body, color, size);
                body.enabled = show > 0.01f;
                Color bead = Color.Lerp(_look.Plan, Color.white, flash * 0.7f);
                DrawBeads(_giftBeads[m], done || taken ? 0 : _board.Gift(m), beadCenter, bead, show * reach, 1f + flash * 0.5f);
            }
            // 걷기 시작했으면 날던 구슬을 모두 거둔다.
            if (plan == null) _flights.Clear();
        }

        /// <summary>
        /// 기억 위 구슬 줄과 같은 배치로 날아갈 구슬을 더한다. memory(구슬을 준 기억), center(기억 위 구슬 줄 가운데), count를 사용하며, 날아가는 구슬 목록을 바꾼다.
        /// </summary>
        private void AddFlights(int memory, Vector3 center, int count)
        {
            float gap = _look.BeadGap * 0.85f;
            for (int i = 0; i < count; i++) _flights.Add(new Flight { Memory = memory, From = center + Vector3.right * ((i - (count - 1) * 0.5f) * gap), T = 0f });
        }

        /// <summary>
        /// 그린 길에 칸이 있는지 본다. plan과 cell을 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool Contains(IReadOnlyList<int> plan, int cell)
        {
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i] == cell) return true;
            }
            return false;
        }

        /// <summary>
        /// 실이 떨어졌을 때 기억 위 구슬을 잠깐 번쩍여, 기억에서 실을 더 받는다는 것을 가리킨다. 입력값은 없으며, 구슬 번쩍임 세기를 바꾼다.
        /// </summary>
        public void FlashGifts() => _giftFlash = 1f;

        /// <summary>
        /// 기억이 지금 놓인 미로 기준 자리를 구한다. m, from, to, move를 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        private Vector3 MemoryLocal(int m, int from, int to, float move) =>
            Vector3.Lerp(CellLocal(_board.MemoryCell(m, from)), CellLocal(_board.MemoryCell(m, to)), Mathf.SmoothStep(0f, 1f, move));

        /// <summary>
        /// 구슬 줄을 가운데 맞춤으로 가로로 놓는다. beads(구슬 오브젝트 목록), count, center, color, show(보이는 정도), scale(구슬 크기 배율)을 사용하며, 구슬 오브젝트를 바꾼다.
        /// </summary>
        private void DrawBeads(List<LineRenderer> beads, int count, Vector3 center, Color color, float show, float scale)
        {
            while (beads.Count < count) beads.Add(MakeLine("구슬", MARK_ORDER, 6));
            float gap = _look.BeadGap * 0.85f;
            for (int i = 0; i < beads.Count; i++)
            {
                LineRenderer bead = beads[i];
                bead.enabled = i < count && show > 0.01f;
                if (!bead.enabled) continue;
                bead.transform.localPosition = center + Vector3.right * ((i - (count - 1) * 0.5f) * gap);
                Shapes.SetBlob(bead, _look.BeadSize * 0.85f * scale);
                Color c = color;
                c.a *= show;
                Paint(bead, c, _look.BeadSize * 0.85f * scale);
            }
        }

        /// <summary>
        /// 동공 둘레에 문 고리를 그린다. 그린 길이 기억을 다 지나면 금빛, 아니면 붉은빛이다. 시선이 동공에 들어서 진짜 문이 나타나면 감춘다.
        /// open, visible, pulse(0~1이면 숨 쉬듯 커졌다 작아짐, 0보다 작으면 멈춤)를 사용하며, 문 고리 오브젝트를 바꾼다.
        /// </summary>
        public void DrawDoor(bool open, bool visible, float pulse)
        {
            _door.enabled = visible;
            if (!visible) return;
            float k = Mathf.Max(0f, pulse);
            Shapes.SetCircle(_door, _maze.InnerRadius * Mathf.Lerp(1.02f, 1.1f, k), CIRCLE_POINTS * 2);
            Paint(_door, open ? _look.DoorOpen : _look.DoorClosed, _look.PathWidth * Mathf.Lerp(1.6f, 3f, k));
        }

        /// <summary>
        /// 그린 길의 i번째 점을 구한다. 동공 문은 바로 앞 칸 방향의 동공 가장자리 안쪽이다. plan과 i를 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        private Vector3 PlanPoint(IReadOnlyList<int> plan, int i) => i > 0 && plan[i] == _board.DoorCell ? DoorEntry(plan[i - 1]) : CellLocal(plan[i]);

        /// <summary>
        /// 플레이어가 그린 길과 길 끝 고리, 홍채 위쪽 가장자리의 남은 실 구슬을 그린다.
        /// plan(출발 자리부터 그린 칸), threadLeft, show(그린 길이 보이는 정도), pulse(맥동 0~1)를 사용하며, 그린 길 오브젝트와 실 구슬을 바꾼다.
        /// </summary>
        public void DrawPlan(IReadOnlyList<int> plan, int threadLeft, float show, float pulse)
        {
            var points = new Vector3[plan.Count];
            for (int i = 0; i < plan.Count; i++) points[i] = PlanPoint(plan, i);
            Color color = _look.Plan;
            color.a *= show;
            _planLine.enabled = plan.Count > 1 && show > 0.01f;
            if (_planLine.enabled)
            {
                Shapes.SetPoints(_planLine, points, false);
                Paint(_planLine, color, _look.RouteWidth);
            }
            _planHead.enabled = show > 0.01f && plan[plan.Count - 1] != _board.DoorCell;
            if (_planHead.enabled)
            {
                _planHead.transform.localPosition = points[points.Length - 1];
                Shapes.SetCircle(_planHead, _look.NodeSize * Mathf.Lerp(1.2f, 1.5f, pulse), CIRCLE_POINTS);
                Paint(_planHead, threadLeft > 0 ? color : _look.Stop * new Color(1f, 1f, 1f, show), _look.PathWidth * 1.4f);
            }
            bool stepped = plan.Count == _lastPlanCount + 1;
            _lastPlanCount = plan.Count;
            DrawThread(threadLeft, stepped);
        }

        /// <summary>
        /// 홍채 위쪽 가장자리에 남은 실을 구슬로 늘어놓는다. 다섯 개마다 조금 띄운다.
        /// 기억에서 날아오는 구슬이 있으면 그만큼 끝자리를 비워 두고 그 자리로 날려 보낸다. 한 칸을 그어 실을 하나 쓰면 꺼진 구슬 자리가 잠깐 번져 사라진다.
        /// left(남은 실), stepped(이번에 그린 길이 한 칸 늘었는지), 날아가는 구슬을 사용하며, 실 구슬과 날아가는 구슬, 쓴 실 번짐 오브젝트를 바꾼다.
        /// </summary>
        private void DrawThread(int left, bool stepped)
        {
            // 기억 칸에 들어서 실을 받은 걸음도 한 칸을 쓴 것이므로 쓰기 전 마지막 구슬 자리를 번지게 한다.
            if (stepped && _lastLeft > 0)
            {
                _spentAt = ThreadSlot(_lastLeft - 1, _lastLeft);
                _spentT = 0f;
            }
            _lastLeft = left;
            int flying = Mathf.Min(_flights.Count, left);
            while (_threadBeads.Count < left) _threadBeads.Add(MakeLine("남은 실", TOP_ORDER, 6));
            for (int i = 0; i < _threadBeads.Count; i++)
            {
                LineRenderer bead = _threadBeads[i];
                bead.enabled = i < left - flying;
                if (!bead.enabled) continue;
                bead.transform.localPosition = ThreadSlot(i, left);
                Shapes.SetBlob(bead, _look.BeadSize);
                Paint(bead, _look.Plan, _look.BeadSize);
            }
            while (_flightBeads.Count < flying) _flightBeads.Add(MakeLine("날아가는 실", TOP_ORDER, 6));
            for (int j = 0; j < _flightBeads.Count; j++)
            {
                LineRenderer bead = _flightBeads[j];
                bead.enabled = j < flying;
                if (!bead.enabled) continue;
                Flight flight = _flights[_flights.Count - flying + j];
                float t = Mathf.SmoothStep(0f, 1f, flight.T);
                // 기억에서 위쪽 실 줄까지 위로 볼록하게 날아간다.
                bead.transform.localPosition = Vector3.Lerp(flight.From, ThreadSlot(left - flying + j, left), t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * _look.MemorySize);
                float size = Mathf.Lerp(_look.BeadSize * 0.85f, _look.BeadSize, t);
                Shapes.SetBlob(bead, size);
                Paint(bead, _look.Plan, size);
            }
            _spentRing.enabled = _spentT >= 0f;
            if (!_spentRing.enabled) return;
            float k = _spentT / SPENT_SECONDS;
            _spentRing.transform.localPosition = _spentAt;
            Shapes.SetCircle(_spentRing, _look.BeadSize * Mathf.Lerp(0.6f, 1.8f, k), CIRCLE_POINTS);
            Color c = _look.Plan;
            c.a *= 1f - k;
            Paint(_spentRing, c, _look.PathWidth);
        }

        /// <summary>
        /// 위쪽 실 줄에서 i번째 구슬이 놓일 미로 기준 자리를 구한다. i와 count(줄의 구슬 수)를 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        private Vector3 ThreadSlot(int i, int count)
        {
            float radius = _maze.OuterRadius * _look.HudReach;
            float width = (count - 1) * _look.BeadGap + (count - 1) / 5 * _look.BeadGap * 0.6f;
            float along = i * _look.BeadGap + i / 5 * _look.BeadGap * 0.6f - width * 0.5f;
            return Shapes.Polar(radius, 90f - along / radius * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 홍채 아래쪽 가장자리에 남은 기회를 흰 점으로 그린다. 쓴 기회는 빈 고리로 남는다.
        /// left(남은 기회)를 사용하며, 남은 기회 오브젝트를 바꾼다.
        /// </summary>
        public void DrawChances(int left)
        {
            float radius = _maze.OuterRadius * _look.HudReach;
            float gap = _look.BeadGap * 1.6f;
            for (int i = 0; i < _chances.Length; i++)
            {
                LineRenderer dot = _chances[i];
                float along = (i - (_chances.Length - 1) * 0.5f) * gap;
                dot.transform.localPosition = Shapes.Polar(radius, 270f + along / radius * Mathf.Rad2Deg);
                bool alive = i < left;
                if (alive)
                {
                    Shapes.SetBlob(dot, _look.BeadSize * 1.2f);
                    Paint(dot, _look.Chance, _look.BeadSize * 1.2f);
                }
                else
                {
                    Shapes.SetCircle(dot, _look.BeadSize * 0.5f, CIRCLE_POINTS);
                    Paint(dot, _look.Chance * new Color(1f, 1f, 1f, 0.35f), _look.PathWidth * 0.9f);
                }
                dot.enabled = true;
            }
        }

        /// <summary>
        /// 시선이 지금까지 걸은 길을 밝게 그린다. plan의 첫 칸부터 steps번째 칸까지와, 그다음 칸으로 t만큼 나아간 자리까지다.
        /// plan, steps(다 걸은 걸음 수), t를 사용하며, 걸은 길 오브젝트를 바꾼다.
        /// </summary>
        public void DrawRoute(IReadOnlyList<int> plan, int steps, float t)
        {
            int count = Mathf.Min(steps + 1, plan.Count);
            bool partial = t > 0f && count < plan.Count;
            var points = new Vector3[count + (partial ? 1 : 0)];
            for (int i = 0; i < count; i++) points[i] = PlanPoint(plan, i);
            if (partial) points[count] = Vector3.Lerp(PlanPoint(plan, count - 1), PlanPoint(plan, count), t);
            _route.enabled = points.Length > 1;
            if (!_route.enabled) return;
            Shapes.SetPoints(_route, points, false);
            Paint(_route, _look.Route, _look.RouteWidth * 1.15f);
        }

        /// <summary>
        /// 시선을 막은 칸에 붉은 X를 그린다. cell이 0보다 작으면 지운다. cell을 사용하며, 막힌 자리 표시를 바꾼다.
        /// </summary>
        public void DrawStop(int cell)
        {
            _stopMark.enabled = cell >= 0;
            if (cell < 0) return;
            _stopMark.transform.localPosition = CellLocal(cell);
            float s = _look.NodeSize * 1.3f;
            Shapes.SetPoints(_stopMark, new[] { new Vector3(-s, -s, 0f), new Vector3(s, s, 0f), Vector3.zero, new Vector3(-s, s, 0f), new Vector3(s, -s, 0f) }, false);
            Paint(_stopMark, _look.Stop, _look.PathWidth * 1.6f);
        }

        /// <summary>
        /// 걸은 길을 지운다. 입력값은 없으며, 걸은 길 오브젝트를 끈다.
        /// </summary>
        public void HideRoute() => _route.enabled = false;

        /// <summary>
        /// 눈꺼풀과 상처 칸을 번쩍이기 시작한다. 입력값은 없으며, 번쩍임 세기를 바꾼다.
        /// </summary>
        public void FlashCells() => _flipFlash = 1f;

        /// <summary>
        /// 기억 마름모를 미로 문과 같은 먼지로 흩뜨린다. 기억이 사라지기 시작할 때 한 번 부른다.
        /// 지금 기억 자리와 미로의 먼지 설정을 사용하며, 먼지 알갱이를 내보낸다.
        /// </summary>
        public void DustMemories()
        {
            foreach (LineRenderer body in _memories)
            {
                if (body.enabled) EmitDust(body, _look.MemorySize * 4f);
            }
        }

        /// <summary>
        /// 판 전체를 먼지로 흩뜨리기 시작한다. 보이는 선마다 먼지를 날리고 선은 _dissolveSeconds 동안 사라진다. 이미 흩어지는 중이면 아무것도 하지 않는다.
        /// 입력값은 없으며, 흩어짐 상태와 먼지 알갱이를 바꾼다.
        /// </summary>
        public void Dissolve()
        {
            if (Dissolving) return;
            _dissolveT = 0f;
            foreach (LineRenderer line in _root.GetComponentsInChildren<LineRenderer>(false))
            {
                if (line.enabled && line.startColor.a > 0.01f) EmitDust(line, 0f);
            }
            GameSound.Play(SoundCue.GateDust, 0.6f);
        }

        /// <summary>
        /// 번쩍임을 줄이고, 날아가는 구슬과 쓴 실 번짐을 진행하고, 흩어지는 중이면 선을 옅게 한다.
        /// dt를 사용하며, 번쩍임 세기, 날아가는 구슬, 쓴 실 번짐, 흩어짐 정도, 선 진하기를 바꾼다.
        /// </summary>
        public void Tick(float dt)
        {
            if (_flipFlash > 0f) _flipFlash = Mathf.Max(0f, _flipFlash - dt / _look.FlipFlashSeconds);
            if (_giftFlash > 0f) _giftFlash = Mathf.Max(0f, _giftFlash - dt / GIFT_FLASH_SECONDS);
            if (_spentT >= 0f)
            {
                _spentT += dt;
                if (_spentT >= SPENT_SECONDS) _spentT = -1f;
            }
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                Flight flight = _flights[i];
                flight.T += dt / GIFT_FLY_SECONDS;
                if (flight.T >= 1f) _flights.RemoveAt(i);
                else _flights[i] = flight;
            }
            if (!Dissolving || _dissolveAlpha <= 0f) return;
            _dissolveT += dt;
            _dissolveAlpha = 1f - Mathf.Clamp01(_dissolveT / _look.DissolveSeconds);
            RepaintAll();
        }

        /// <summary>
        /// 선 하나의 본래 색과 굵기를 기억하고, 지금 보이는 정도를 곱해 칠한다. line, color, width를 사용하며, 선의 색과 굵기를 바꾼다.
        /// </summary>
        private void Paint(LineRenderer line, Color color, float width)
        {
            _tints[line] = new Tint { Color = color, Width = width };
            Apply(line, color, width);
        }

        /// <summary>
        /// 선에 보이는 정도를 곱한 색과 굵기를 칠한다. 흐릴수록 굵고 옅다. line, color, width, _fade, _dissolveAlpha를 사용하며, 선의 색과 굵기를 바꾼다.
        /// </summary>
        private void Apply(LineRenderer line, Color color, float width)
        {
            color.a *= _fade * _dissolveAlpha;
            line.widthMultiplier = width * Mathf.Lerp(BLUR_WIDTH, 1f, _fade);
            Shapes.SetColor(line, color);
        }

        /// <summary>
        /// 기억해 둔 모든 선을 지금 보이는 정도로 다시 칠한다. 입력값은 없으며, 선의 색과 굵기를 바꾼다.
        /// </summary>
        private void RepaintAll()
        {
            foreach (KeyValuePair<LineRenderer, Tint> pair in _tints)
            {
                if (pair.Key != null) Apply(pair.Key, pair.Value.Color, pair.Value.Width);
            }
        }

        /// <summary>
        /// 선 하나를 따라 먼지 알갱이를 날린다. 알갱이는 미로 문이 흩어질 때처럼 천천히 퍼지며 가라앉고 작아지면서 사라진다.
        /// line과 spread(0보다 크면 선 대신 선 가운데 둘레의 그 지름 안에 고르게 날림), 미로의 먼지 설정을 사용하며, 먼지 알갱이를 내보낸다.
        /// </summary>
        private void EmitDust(LineRenderer line, float spread)
        {
            _dust ??= MakeDust();
            var points = new Vector3[line.positionCount];
            line.GetPositions(points);
            if (points.Length == 0) return;
            for (int i = 0; i < points.Length; i++) points[i] = line.useWorldSpace ? points[i] : line.transform.TransformPoint(points[i]);
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += Vector3.Distance(points[i - 1], points[i]);
            float scale = Mathf.Abs(_maze.transform.lossyScale.x);
            float span = spread > 0f ? spread * scale : length;
            int count = Mathf.Max(3, Mathf.RoundToInt(span / Mathf.Max(0.0001f, scale) * _look.DustPerLength));
            float seconds = Mathf.Max(0.05f, _maze.DustSeconds);
            for (int k = 0; k < count; k++)
            {
                Vector3 p = spread > 0f ? line.transform.position + (Vector3)(UnityEngine.Random.insideUnitCircle * spread * 0.5f * scale) : PointAlong(points, length * UnityEngine.Random.value);
                var emit = new ParticleSystem.EmitParams
                {
                    position = p,
                    velocity = UnityEngine.Random.insideUnitCircle * _maze.DustSpeed,
                    startLifetime = seconds * UnityEngine.Random.Range(0.6f, 1.3f),
                    startSize = _maze.WallWidthNow * UnityEngine.Random.Range(0.7f, 1.8f),
                    startColor = _maze.DustColor,
                };
                _dust.Emit(emit, 1);
            }
            _dust.Play();
        }

        /// <summary>
        /// 꺾인 선 위에서 처음부터 target만큼 간 자리를 구한다. points와 target을 사용하며, 그 자리를 반환한다.
        /// </summary>
        private static Vector3 PointAlong(Vector3[] points, float target)
        {
            for (int i = 1; i < points.Length; i++)
            {
                float seg = Vector3.Distance(points[i - 1], points[i]);
                if (target <= seg) return Vector3.Lerp(points[i - 1], points[i], seg > 0f ? target / seg : 0f);
                target -= seg;
            }
            return points[points.Length - 1];
        }

        /// <summary>
        /// 미로 문과 같은 모양(미로 선 재질, 점점 투명해지고 작아짐)의 먼지 파티클을 판 아래에 만든다.
        /// 미로의 선 재질과 먼지 가라앉음을 사용하며, 만든 ParticleSystem을 반환한다.
        /// </summary>
        private ParticleSystem MakeDust()
        {
            var go = new GameObject("판 먼지");
            go.transform.SetParent(_root, false);
            ParticleSystem dust = go.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = dust.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 20000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = _maze.DustFall;
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule fade = dust.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystem.SizeOverLifetimeModule shrink = dust.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var dustRenderer = go.GetComponent<ParticleSystemRenderer>();
            dustRenderer.material = _maze.LineMaterial;
            dustRenderer.sortingOrder = TOP_ORDER;
            return dust;
        }

        /// <summary>
        /// 판 아래에 선 오브젝트 하나를 만든다. name, order(그리는 순서), caps(끝 둥글기), parent(없으면 판 묶음)를 사용하며, 만든 선을 반환한다.
        /// </summary>
        private LineRenderer MakeLine(string name, int order, int caps, Transform parent = null)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent != null ? parent : _root, false);
            LineRenderer line = Shapes.Ensure(holder, _maze.LineMaterial, caps);
            line.sortingOrder = order;
            line.enabled = false;
            return line;
        }
    }
}
