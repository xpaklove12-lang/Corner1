using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로에서 키를 누르면, 동공까지 가장 빨리 가는 방법에서 지금 해야 할 조작 하나를 보여 준다.
    /// 돌려야 할 층이 남아 있으면 그 가운데 하나의 띠를 밝히고, 돌릴 방향을 가리키는 꺾쇠를 남은 칸 수만큼 놓는다. 층은 날아갈 길이 지나는 차례로 하나씩 보여 준다.
    /// 돌릴 층이 없으면 영혼이 있는 자리부터 다음에 닿을 노드(또는 동공)까지의 길을 빛의 길로 깔고 길 끝에 둥근 표시를 띄운다. 길에는 날아갈 쪽으로 빛이 흐른다.
    /// 띠와 빛의 길은 미로 위에 깐 판 하나에 셰이더로 그린다. 판의 점마다 길까지의 거리로 빛을 정하므로 길이 꺾이거나 겹쳐도 진하게 뭉치지 않는다.
    /// 층이 다 돈 뒤에만 길을 다시 찾고, 보여 주던 발사가 여전히 가장 빠르면 바꾸지 않는다. 바뀌면 옛 길은 옅어지고 새 길이 짙어진다.
    /// </summary>
    public class RingMazeHint : MonoBehaviour
    {
        // 셰이더가 받는 길의 점 최대 수. 셰이더의 MAX_POINTS와 같아야 한다.
        private const int MAX_POINTS = 512;
        // 옆으로 날 때 한 칸을 나누는 점 수. 원을 따라 휘게 그린다. 안쪽, 바깥쪽으로 날 때는 곧은 길이라 나누지 않는다.
        private const int SUBSTEPS = 6;
        // 층을 돌려 노드를 옮길 길을 그릴 때 점 하나가 맡는 각도(도).
        private const float ARC_STEP_DEGREES = 7.5f;
        // 빛의 길 판이 미로 바깥 테두리보다 더 덮는 거리. 테두리 근처 길의 빛이 잘리지 않게 한다.
        private const float BOARD_MARGIN = 1f;

        private static readonly int POINTS_ID = Shader.PropertyToID("_Points");
        private static readonly int RUNS_ID = Shader.PropertyToID("_Runs");
        private static readonly int POINT_COUNT_ID = Shader.PropertyToID("_PointCount");
        private static readonly int HALF_WIDTH_ID = Shader.PropertyToID("_HalfWidth");
        private static readonly int FLOW_CENTER_ID = Shader.PropertyToID("_FlowCenter");
        private static readonly int FLOW_HALF_ID = Shader.PropertyToID("_FlowHalf");
        private static readonly int FLOW_BOOST_ID = Shader.PropertyToID("_FlowBoost");
        private static readonly int ALPHA_ID = Shader.PropertyToID("_Alpha");
        private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
        private static readonly int PATH_ALPHA_ID = Shader.PropertyToID("_PathAlpha");
        private static readonly int BAND_ID = Shader.PropertyToID("_Band");
        private static readonly int BAND_INFO_ID = Shader.PropertyToID("_BandInfo");
        private static readonly int BAND_BASE_ID = Shader.PropertyToID("_BandBase");
        private static readonly int END_ID = Shader.PropertyToID("_End");
        private static readonly int END_PULSE_ID = Shader.PropertyToID("_EndPulse");

        /// <summary>
        /// 워프홀 없이 이어지는 빛의 길 한 줄.
        /// 첫 줄은 앞에 영혼이 붙은 노드의 지금 자리에서 옮겨 갈 자리까지, 마지막 줄은 뒤에 도착할 노드가 옮겨 올 자리에서 그 노드의 지금 자리까지 휘는 빛을 매 프레임 붙인다.
        /// </summary>
        private class Run
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public bool Live;
            public bool LiveEnd;
        }

        /// <summary>그려 둔 빛의 길 하나. 워프홀마다 끊긴 줄들로 되어 있고, 판 하나에 그린다.</summary>
        private class Glow
        {
            public readonly List<Run> Runs = new List<Run>();
            public int RunCount;
            // 첫 줄 앞에 휘는 빛을 붙일 노드. -1이면 붙이지 않는다.
            public int LiveNode = -1;
            // 마지막 줄 뒤에 휘는 빛을 붙일 도착 노드. 동공으로 가면 -1이다.
            public int EndNode = -1;
            // 이 길을 그린 스테이지 배치. 스테이지가 바뀌면 옛 길은 그리지 않는다.
            public RingMazeLayout Layout;
            public MeshRenderer Board;
            public MaterialPropertyBlock Block;
            public float Alpha;
            // 이 길로 날아가려면 맞춰야 할 층별 회전.
            public int[] Target;
            // 띠를 보여 줄 층의 차례. 날아갈 길이 처음 지나는 순서이고, 길이 지나지 않는 층은 뒤에 붙는다.
            public readonly List<int> Order = new List<int>();
            // 층마다 꺾쇠 줄이 끝나는 각도(라디안). 날아갈 길이 그 층을 처음 지나는 자리다.
            public float[] EndAngle;
            // 지금 띠를 보여 주는 층과 돌릴 방향(시계 방향이 1), 보이는 꺾쇠 수.
            public int BandRing = -1;
            public int BandDir;
            public float BandSteps;
            // 띠와 빛의 길의 진하기. 돌릴 층이 남아 있으면 띠가, 없으면 길이 짙어진다.
            public float BandAlpha;
            public float PathAlpha;
        }

        [Header("연결")]
        [SerializeField] private RingMaze _maze;
        [SerializeField] private RingMazePlayer _player;

        [Header("부르기")]
        [Tooltip("빛의 길을 켜고 끄는 키")]
        [SerializeField] private Key _toggleKey = Key.H;
        [Tooltip("길을 찾을 때 살필 최대 상태 수. 스테이지의 상태가 이보다 많으면 빛의 길이 나오지 않는다")]
        [SerializeField, Min(1)] private int _maxStates = 4000000;

        [Header("빛의 길")]
        [Tooltip("빛의 길을 그리는 재질. 셰이더 EyeMaze/RingHintPath를 쓴다")]
        [SerializeField] private Material _material;
        [Tooltip("빛의 길 색. 알파가 기본 진하기다")]
        [SerializeField] private Color _color = new Color(0.75f, 0.9f, 1f, 0.18f);
        [Tooltip("빛의 길 너비. 가운데가 가장 밝고 가장자리로 갈수록 옅어진다. 미로 크기 배율에 곱한다")]
        [SerializeField, Min(0.01f)] private float _width = 0.3f;
        [Tooltip("길 처음과 끝, 워프홀 양쪽이 옅어지는 길이 (끊기지 않은 줄 길이에 대한 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _endFade = 0.15f;
        [Tooltip("빛의 길 Sorting Order. 미로 바탕 위, 미로 막대 아래에 깐다")]
        [SerializeField] private int _sortingOrder = 5;

        [Header("흐르는 빛")]
        [Tooltip("날아갈 쪽으로 흐르는 밝은 빛의 빠르기(초당 거리). 미로 크기 배율에 곱한다. 0이면 흐르지 않는다")]
        [SerializeField, Min(0f)] private float _flowSpeed = 0.8f;
        [Tooltip("흐르는 밝은 빛의 길이. 미로 크기 배율에 곱한다")]
        [SerializeField, Min(0.01f)] private float _flowLength = 0.8f;
        [Tooltip("흐르는 빛이 지날 때 진하기가 더해지는 정도 (기본 진하기에 대한 비율)")]
        [SerializeField, Min(0f)] private float _flowBoost = 1.2f;

        [Header("돌릴 층")]
        [Tooltip("돌릴 층의 띠 전체에 까는 빛의 진하기 (꺾쇠 진하기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _bandBase = 0.3f;
        [Tooltip("꺾쇠 위로 돌릴 방향으로 빛이 흐르는 빠르기 (초당 꺾쇠 두 개). 0이면 흐르지 않는다")]
        [SerializeField, Min(0f)] private float _bandFlow = 1.2f;
        [Tooltip("층을 돌렸을 때 꺾쇠가 남은 칸 수를 따라 줄어드는 빠르기 (초당 칸 수)")]
        [SerializeField, Min(0.1f)] private float _bandShrink = 8f;
        [Tooltip("돌릴 층이 바뀌거나 띠와 빛의 길이 서로 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _switchSeconds = 0.25f;

        [Header("길 끝 표시")]
        [Tooltip("빛의 길 끝에서 퍼지는 둥근 표시의 크기. 미로 크기 배율에 곱한다. 0이면 그리지 않는다")]
        [SerializeField, Min(0f)] private float _endRadius = 0.3f;
        [Tooltip("길 끝 표시가 한 번 퍼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _endPulseSeconds = 1.1f;

        [Header("나타남")]
        [Tooltip("빛의 길이 나타나거나 사라지고, 새 길로 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.6f;
        [Tooltip("날아가는 동안의 진하기 배율")]
        [SerializeField, Range(0f, 1f)] private float _flyingAlpha = 0.35f;

        private bool _on;
        private RingMazeGuide _guide;
        // 상태가 너무 많아 길잡이를 만들지 못한 배치. 같은 배치에서 다시 만들지 않는다.
        private RingMazeLayout _failedLayout;
        // 지금 보여 주는 길과 새로 찾은 길. 발사마다 층 회전, 노드, 사라진 노드를 담는다.
        private List<RingRouteStep> _route = new List<RingRouteStep>();
        private List<RingRouteStep> _found = new List<RingRouteStep>();
        private bool _hasRoute;
        // 마지막으로 길을 찾은 상태. 같은 상태에서는 다시 찾지 않는다. 노드가 -1이면 다음에 꼭 찾는다.
        private int[] _checkedTurns = new int[0];
        private int _checkedNode = -1;
        private int _checkedGone;
        // 빛의 길 전체 진하기. 켜고 끄거나 날아갈 때 바뀐다.
        private float _visible;
        private Glow _current = new Glow();
        private Glow _leaving = new Glow();
        private Mesh _boardMesh;
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly Vector4[] _pointData = new Vector4[MAX_POINTS];
        private readonly Vector4[] _runData = new Vector4[MAX_POINTS];

        void Update()
        {
            ReadInput();
        }

        void LateUpdate()
        {
            if (_on && _player.IsOnNode && !_maze.IsTurning) Refresh();

            float goal = 0f;
            if (_on && _player.IsOnNode) goal = 1f;
            else if (_on && _player.IsFlying) goal = _flyingAlpha;
            float step = Time.deltaTime / _fadeSeconds;
            _visible = Mathf.MoveTowards(_visible, goal, step);
            _current.Alpha = Mathf.MoveTowards(_current.Alpha, _hasRoute ? 1f : 0f, step);
            _leaving.Alpha = Mathf.MoveTowards(_leaving.Alpha, 0f, step);
            Paint(_current, true);
            Paint(_leaving, false);
        }

        /// <summary>
        /// 빛의 길을 끈다. 다시 켜면 그때의 상태에서 길을 새로 찾는다.
        /// 입력값은 없으며, _on과 마지막으로 길을 찾은 상태를 바꾼다. 보이던 길은 서서히 사라진다.
        /// </summary>
        public void Hide()
        {
            _on = false;
            _hasRoute = false;
            _checkedNode = -1;
        }

        /// <summary>
        /// 켜고 끄는 키를 읽는다. 모은 단서를 읽는 동안이나 영혼이 미로에 없을 때는 켜지 않는다.
        /// Keyboard.current, _toggleKey, 플레이어 상태를 사용하며, _on과 마지막으로 길을 찾은 상태를 바꾼다.
        /// </summary>
        private void ReadInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || _toggleKey == Key.None || ModalInput.Blocks(Modal.Clues)) return;
            if (!kb[_toggleKey].wasPressedThisFrame) return;
            if (_on)
            {
                Hide();
                return;
            }
            if (!_player.IsOnNode && !_player.IsFlying) return;
            _on = true;
            _checkedNode = -1;
        }

        /// <summary>
        /// 지금 상태가 마지막으로 길을 찾은 상태와 다르면 동공까지의 길을 다시 찾는다. 보여 주던 길에서 지금 노드부터의 첫 발사가 여전히 가장 빠르면 그 발사를 그대로 쓰고, 길이 같으면 다시 그리지 않는다. 갇혔으면 길을 지운다.
        /// 미로 회전, 사라진 노드, 플레이어의 노드를 사용하며, 마지막으로 길을 찾은 상태, _hasRoute, _route, 빛의 길 그림을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            IReadOnlyList<int> turns = _maze.Turns;
            int node = _player.CurrentNode;
            int gone = _maze.GoneNodes;
            if (SameState(turns, node, gone)) return;
            RememberState(turns, node, gone);

            RingMazeGuide guide = Guide();
            int[] keep = null;
            if (_hasRoute)
            {
                // 보여 주던 길을 따라 날아왔으면 지금 노드에서의 발사가 그 길에 있다.
                foreach (RingRouteStep step in _route)
                {
                    if (step.Node != node || step.Gone != gone || step.Turns.Length != turns.Count) continue;
                    keep = step.Turns;
                    break;
                }
            }
            if (guide == null || !guide.TryRoute(turns, node, gone, keep, _found))
            {
                _hasRoute = false;
                return;
            }
            // 길 전체는 다음 노드에서 같은 발사를 이어 쓰려고 기억하고, 그리는 것은 다음 발사 하나다.
            bool sameLaunch = _hasRoute && SameStep(_found[0], _route[0]);
            List<RingRouteStep> shown = _route;
            _route = _found;
            _found = shown;
            _hasRoute = true;
            if (sameLaunch) return;

            // 보이던 길은 옅어지며 남고, 새 길은 투명한 데서 짙어진다.
            Glow old = _current;
            _current = _leaving;
            _leaving = old;
            _current.Alpha = 0f;
            Build(_current, _route[0]);
        }

        /// <summary>
        /// 지금 스테이지의 길잡이를 찾는다. 스테이지가 바뀌었으면 새로 만든다.
        /// _maze.Layout과 _maxStates를 사용하며, 길잡이를 반환하고 _guide, _failedLayout을 바꾼다. 상태가 너무 많으면 null을 반환한다.
        /// </summary>
        private RingMazeGuide Guide()
        {
            RingMazeLayout layout = _maze.Layout;
            if (_guide != null && _guide.Layout == layout) return _guide;
            if (_failedLayout == layout) return null;
            _guide = RingMazeGuide.Build(layout, _maxStates);
            if (_guide == null) _failedLayout = layout;
            return _guide;
        }

        /// <summary>
        /// 다음 발사 하나의 길 점을 줄에 담는다. 떠날 노드와 도착할 노드의 층을 돌려 노드가 옮겨 갈 길은 Paint에서 매 프레임 앞뒤에 붙인다. 워프홀을 지나는 곳에서 새 줄을 시작한다.
        /// 이 발사에 맞춰야 할 층별 회전과, 띠를 보여 줄 층의 차례, 층마다 꺾쇠 줄이 끝나는 각도도 함께 정한다.
        /// glow, 발사 step, 미로의 칸 자리를 사용하며, glow의 줄들과 휘는 빛을 붙일 두 노드, 배치, 층별 목표 회전과 차례, 띠 상태를 바꾼다.
        /// </summary>
        private void Build(Glow glow, RingRouteStep step)
        {
            glow.RunCount = 0;
            glow.Layout = _maze.Layout;
            glow.LiveNode = step.Node;
            RingFlight flight = RingMazeRules.Fly(_maze.Layout, step.Turns, step.Node, step.Gone);
            glow.EndNode = flight.End == RingFlightEnd.Node ? flight.Node : -1;
            List<RingFlightStep> path = flight.Path;

            int ringCount = _maze.Layout.RingCount;
            glow.Target = step.Turns;
            if (glow.EndAngle == null || glow.EndAngle.Length != ringCount) glow.EndAngle = new float[ringCount];
            glow.Order.Clear();
            glow.BandRing = -1;
            glow.BandSteps = 0f;
            glow.BandAlpha = 0f;
            glow.PathAlpha = 0f;
            for (int k = 0; k < path.Count; k++) AddBandRing(glow, path[k].Ring, LocalPoint(path[k], path[k], 0f));
            // 길이 지나지 않는 층은 영혼이 떠날 자리의 각도에 꺾쇠를 놓는다.
            Vector3 start = LocalPoint(path[0], path[0], 0f);
            for (int r = 0; r < ringCount; r++) AddBandRing(glow, r, start);

            Run run = NewRun(glow, true);
            run.Points.Add(start);
            for (int k = 1; k < path.Count; k++)
            {
                if (path[k].Warped)
                {
                    run = NewRun(glow, false);
                    run.Points.Add(LocalPoint(path[k], path[k], 0f));
                    continue;
                }
                int substeps = path[k].Sector == path[k - 1].Sector ? 1 : SUBSTEPS;
                for (int p = 1; p <= substeps; p++) run.Points.Add(LocalPoint(path[k - 1], path[k], p / (float)substeps));
            }
            run.LiveEnd = true;
        }

        /// <summary>
        /// 띠를 보여 줄 층의 차례에 층 하나를 더하고, 그 층의 꺾쇠 줄이 끝나는 각도를 정한다. 이미 있는 층과 동공은 넘어간다.
        /// glow, 층 번호 ring, 꺾쇠 줄이 끝날 로컬 자리 point를 사용하며, glow의 차례와 층별 끝 각도를 바꾼다.
        /// </summary>
        private static void AddBandRing(Glow glow, int ring, Vector3 point)
        {
            if (ring < 0 || ring >= glow.EndAngle.Length || glow.Order.Contains(ring)) return;
            glow.Order.Add(ring);
            glow.EndAngle[ring] = Mathf.Atan2(point.y, point.x);
        }

        /// <summary>
        /// 아직 덜 돌린 층 가운데 차례가 가장 앞선 층을 찾는다. 돌릴 칸 수는 가까운 쪽으로 세며 시계 방향이 양수다.
        /// glow의 층별 목표 회전과 차례, 미로의 지금 회전과 칸 수를 사용하며, 층 번호를 반환하고 delta에 돌릴 칸 수를 담는다. 돌릴 층이 없으면 -1을 반환한다.
        /// </summary>
        private int PendingRing(Glow glow, out int delta)
        {
            delta = 0;
            IReadOnlyList<int> turns = _maze.Turns;
            if (glow.Target == null || glow.Target.Length != turns.Count) return -1;
            RingMazeLayout layout = _maze.Layout;
            int sectors = layout.Sectors;
            for (int i = 0; i < glow.Order.Count; i++)
            {
                int ring = glow.Order[i];
                int steps = layout.Wrap(glow.Target[ring] - turns[ring]);
                if (steps == 0) continue;
                delta = steps * 2 > sectors ? steps - sectors : steps;
                return ring;
            }
            return -1;
        }

        /// <summary>
        /// 돌릴 층이 남아 있으면 그 층의 띠를 짙게 하고 꺾쇠 수를 남은 칸 수로 맞추며, 없으면 띠를 옅게 하고 빛의 길을 짙게 한다. 층이나 방향이 바뀌면 띠는 투명한 데서 다시 짙어진다.
        /// glow, 덜 돌린 층, 꺾쇠가 줄어드는 빠르기, 바뀌는 시간을 사용하며, glow의 띠 층과 방향, 꺾쇠 수, 띠와 길의 진하기를 바꾼다.
        /// </summary>
        private void UpdateBand(Glow glow)
        {
            float step = Time.deltaTime / _switchSeconds;
            int ring = PendingRing(glow, out int delta);
            if (ring < 0)
            {
                // 다 돌린 층의 꺾쇠는 띠가 옅어지는 동안 남지 않게 마저 줄인다.
                glow.BandSteps = Mathf.MoveTowards(glow.BandSteps, 0f, Time.deltaTime * _bandShrink);
                glow.BandAlpha = Mathf.MoveTowards(glow.BandAlpha, 0f, step);
                glow.PathAlpha = Mathf.MoveTowards(glow.PathAlpha, 1f, step);
                return;
            }
            int dir = delta > 0 ? 1 : -1;
            int steps = Mathf.Abs(delta);
            if (glow.BandRing != ring || glow.BandDir != dir)
            {
                glow.BandRing = ring;
                glow.BandDir = dir;
                glow.BandSteps = steps;
                glow.BandAlpha = 0f;
            }
            glow.BandSteps = Mathf.MoveTowards(glow.BandSteps, steps, Time.deltaTime * _bandShrink);
            glow.BandAlpha = Mathf.MoveTowards(glow.BandAlpha, 1f, step);
            glow.PathAlpha = Mathf.MoveTowards(glow.PathAlpha, 0f, step);
        }

        /// <summary>
        /// glow의 다음 줄을 비워서 꺼낸다. 없으면 만든다.
        /// glow, 첫 줄인지 live를 사용하며, 그 줄을 반환하고 glow의 줄 수를 늘린다.
        /// </summary>
        private static Run NewRun(Glow glow, bool live)
        {
            if (glow.Runs.Count <= glow.RunCount) glow.Runs.Add(new Run());
            Run run = glow.Runs[glow.RunCount++];
            run.Points.Clear();
            run.Live = live;
            run.LiveEnd = false;
            return run;
        }

        /// <summary>
        /// 노드 층이 돌아 노드가 from에서 to로 옮겨 가는 길을 원을 따라 점으로 더한다. from은 넣지 않고 to도 넣지 않는다. 거의 같은 자리면 아무것도 넣지 않는다.
        /// 미로 가운데 기준 로컬 자리 from과 to, points를 사용하며, points에 점을 더한다.
        /// </summary>
        private static void AddArc(List<Vector3> points, Vector3 from, Vector3 to)
        {
            float a0 = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg;
            float a1 = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(a0, a1);
            if (Mathf.Abs(delta) < 0.5f) return;
            float r0 = new Vector2(from.x, from.y).magnitude;
            float r1 = new Vector2(to.x, to.y).magnitude;
            int count = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(delta) / ARC_STEP_DEGREES));
            for (int i = 1; i < count; i++)
            {
                float t = i / (float)count;
                Vector3 point = Shapes.Polar(Mathf.Lerp(r0, r1, t), a0 + delta * t);
                point.z = Mathf.Lerp(from.z, to.z, t);
                points.Add(point);
            }
        }

        /// <summary>
        /// 비행 경로의 두 칸 사이 점을 이 오브젝트 기준 자리로 구한다.
        /// from, to, t와 미로의 칸 자리를 사용하며, 로컬 좌표를 반환한다.
        /// </summary>
        private Vector3 LocalPoint(RingFlightStep from, RingFlightStep to, float t)
        {
            return transform.InverseTransformPoint(_maze.FlightPoint(from, to, t));
        }

        /// <summary>
        /// 빛의 길 판에 길을 넘겨 그린다. 줄마다 첫 줄이면 노드의 지금 자리에서 휘는 빛을 앞에 붙이고, 점마다 길 처음부터의 거리와 진하기, 줄의 처음과 끝 거리를 셰이더에 넘긴다.
        /// 돌릴 층이 남아 있으면 그 층의 띠와 꺾쇠를, 없으면 길과 길 끝 표시를 그리도록 띠의 반지름, 꺾쇠 줄 끝 각도, 방향, 꺾쇠 수와 두 진하기도 넘긴다.
        /// 점이 셰이더가 받는 수보다 많으면 넘치는 뒤쪽은 그리지 않는다.
        /// 사라지는 길은 띠와 꺾쇠를 그리지 않는다. 새 길의 꺾쇠와 방향이 다른 꺾쇠가 함께 보이지 않게 한다.
        /// glow, 지금 보여 주는 길인지 current, _visible, 노드의 지금 자리, 너비, 색, 끝 옅어짐, 흐르는 빛과 띠, 길 끝 표시 설정, 시간을 사용하며, glow 판의 보이는지와 셰이더 값, glow의 띠 상태를 바꾼다.
        /// </summary>
        private void Paint(Glow glow, bool current)
        {
            float alpha = glow.Alpha * _visible;
            bool shown = alpha > 0.001f && glow.RunCount > 0 && glow.Layout == _maze.Layout;
            if (!shown)
            {
                if (glow.Board != null) glow.Board.enabled = false;
                return;
            }
            MeshRenderer board = Board(glow);
            board.enabled = true;
            if (current) UpdateBand(glow);
            else glow.BandAlpha = 0f;

            int count = 0;
            float total = 0f;
            Vector3 end = Vector3.zero;
            for (int r = 0; r < glow.RunCount && count < MAX_POINTS; r++)
            {
                Run run = glow.Runs[r];
                CollectRun(glow, run);
                // 마지막 줄의 마지막 점이 길 끝 표시가 놓일 자리다.
                if (_points.Count > 0) end = _points[_points.Count - 1];
                int first = count;
                float length = 0f;
                for (int i = 0; i < _points.Count && count < MAX_POINTS; i++)
                {
                    if (i > 0) length += Vector3.Distance(_points[i - 1], _points[i]);
                    // 줄의 처음 점은 앞 줄의 끝과 잇지 않도록 표시한다. 진하기는 모두 1이다.
                    float w = i == 0 ? -2f : 1f;
                    _pointData[count++] = new Vector4(_points[i].x, _points[i].y, total + length, w);
                }
                Vector4 runInfo = new Vector4(total, total + length, _endFade * length, 0f);
                for (int i = first; i < count; i++) _runData[i] = runInfo;
                total += length;
            }
            _points.Clear();

            float scale = _maze.SizeScale;
            float half = _flowLength * scale * 0.5f;
            // 흐르는 빛은 길 앞에서 들어와 끝으로 빠져나간 뒤 다시 앞에서 들어온다.
            float center = Mathf.Repeat(Time.time * _flowSpeed * scale, total + half * 2f) - half;
            MaterialPropertyBlock block = glow.Block;
            board.GetPropertyBlock(block);
            block.SetVectorArray(POINTS_ID, _pointData);
            block.SetVectorArray(RUNS_ID, _runData);
            block.SetFloat(POINT_COUNT_ID, count);
            block.SetFloat(HALF_WIDTH_ID, _width * scale * 0.5f);
            block.SetFloat(FLOW_CENTER_ID, center);
            block.SetFloat(FLOW_HALF_ID, half);
            block.SetFloat(FLOW_BOOST_ID, _flowBoost);
            block.SetFloat(ALPHA_ID, alpha);
            block.SetColor(COLOR_ID, _color);
            block.SetFloat(PATH_ALPHA_ID, glow.PathAlpha);
            Vector4 band = Vector4.zero;
            if (glow.BandRing >= 0)
            {
                // 층의 안쪽과 바깥쪽 반지름은 미로 바깥 테두리에서 동공까지를 층 수로 고르게 나눈 값이다.
                float rings = glow.Layout.RingCount;
                float inner = Mathf.Lerp(_maze.MazeOuterRadius, _maze.PupilRadius, (glow.BandRing + 1) / rings);
                float outer = Mathf.Lerp(_maze.MazeOuterRadius, _maze.PupilRadius, glow.BandRing / rings);
                band = new Vector4(inner, outer, glow.EndAngle[glow.BandRing], glow.BandDir);
            }
            block.SetVector(BAND_ID, band);
            block.SetVector(BAND_INFO_ID, new Vector4(glow.BandSteps, Mathf.PI * 2f / glow.Layout.Sectors, Mathf.Repeat(Time.time * _bandFlow, 1f), glow.BandAlpha));
            block.SetFloat(BAND_BASE_ID, _bandBase);
            block.SetVector(END_ID, new Vector4(end.x, end.y, _endRadius * scale, glow.PathAlpha));
            block.SetFloat(END_PULSE_ID, Mathf.Repeat(Time.time / _endPulseSeconds, 1f));
            board.SetPropertyBlock(block);
        }

        /// <summary>
        /// 줄 하나의 점을 _points에 모은다. 첫 줄이면 떠날 노드의 지금 자리에서 줄 첫 점까지, 마지막 줄이면 줄 끝 점에서 도착할 노드의 지금 자리까지 휘는 빛을 붙인다.
        /// glow, run, 노드들의 보이는 자리를 사용하며, _points를 채운다.
        /// </summary>
        private void CollectRun(Glow glow, Run run)
        {
            _points.Clear();
            if (run.Live && glow.LiveNode >= 0 && run.Points.Count > 0)
            {
                // 층이 도는 동안에도 영혼이 붙은 노드의 보이는 자리에서 시작한다.
                Vector3 node = transform.InverseTransformPoint(_maze.NodePosition(glow.LiveNode));
                _points.Add(node);
                AddArc(_points, node, run.Points[0]);
            }
            _points.AddRange(run.Points);
            if (run.LiveEnd && glow.EndNode >= 0 && run.Points.Count > 0)
            {
                // 도착할 노드의 층이 덜 돌았으면 길 끝에서 그 노드의 보이는 자리까지 층을 따라 잇는다.
                Vector3 node = transform.InverseTransformPoint(_maze.NodePosition(glow.EndNode));
                AddArc(_points, run.Points[run.Points.Count - 1], node);
                _points.Add(node);
            }
        }

        /// <summary>
        /// glow의 빛의 길 판을 찾고, 없으면 이 오브젝트 아래에 미로를 덮는 판을 만든다.
        /// glow, _material, _sortingOrder, 미로 바깥 반지름을 사용하며, 판의 MeshRenderer를 반환하고 glow의 판과 _boardMesh를 채운다.
        /// </summary>
        private MeshRenderer Board(Glow glow)
        {
            if (glow.Board != null) return glow.Board;
            if (_boardMesh == null)
            {
                float r = _maze.MazeOuterRadius + BOARD_MARGIN;
                _boardMesh = new Mesh { name = "빛의 길 판" };
                _boardMesh.vertices = new[] { new Vector3(-r, -r, 0f), new Vector3(-r, r, 0f), new Vector3(r, r, 0f), new Vector3(r, -r, 0f) };
                _boardMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                _boardMesh.RecalculateBounds();
            }
            GameObject go = new GameObject("빛의 길");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _boardMesh;
            MeshRenderer board = go.AddComponent<MeshRenderer>();
            board.sharedMaterial = _material;
            board.sortingOrder = _sortingOrder;
            board.shadowCastingMode = ShadowCastingMode.Off;
            board.receiveShadows = false;
            board.enabled = false;
            glow.Board = board;
            glow.Block = new MaterialPropertyBlock();
            return board;
        }

        /// <summary>
        /// 지금 상태가 마지막으로 길을 찾은 상태와 같은지 확인한다.
        /// turns, node, gone과 마지막으로 길을 찾은 상태를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private bool SameState(IReadOnlyList<int> turns, int node, int gone)
        {
            if (_checkedNode != node || _checkedGone != gone || _checkedTurns.Length != turns.Count) return false;
            for (int r = 0; r < turns.Count; r++) if (_checkedTurns[r] != turns[r]) return false;
            return true;
        }

        /// <summary>
        /// 길을 찾은 상태를 기억한다.
        /// turns, node, gone을 사용하며, _checkedTurns, _checkedNode, _checkedGone을 바꾼다.
        /// </summary>
        private void RememberState(IReadOnlyList<int> turns, int node, int gone)
        {
            if (_checkedTurns.Length != turns.Count) _checkedTurns = new int[turns.Count];
            for (int r = 0; r < turns.Count; r++) _checkedTurns[r] = turns[r];
            _checkedNode = node;
            _checkedGone = gone;
        }

        /// <summary>
        /// 두 발사가 같은지 확인한다. 층 회전, 노드, 사라진 노드를 비교한다.
        /// a, b를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool SameStep(RingRouteStep a, RingRouteStep b)
        {
            return a.Node == b.Node && a.Gone == b.Gone && SameTurns(a.Turns, b.Turns);
        }

        /// <summary>
        /// 두 층 회전 배열이 같은지 확인한다.
        /// a, b를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool SameTurns(int[] a, int[] b)
        {
            for (int r = 0; r < a.Length; r++) if (a[r] != b[r]) return false;
            return true;
        }
    }
}
