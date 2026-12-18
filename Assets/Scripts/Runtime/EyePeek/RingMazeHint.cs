using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로에서 키를 누르면, 동공까지 가장 빨리 가는 방법에서 영혼이 있는 자리부터 다음에 닿을 노드(또는 동공)까지의 길을 은은한 빛의 길로 깐다.
    /// 길은 떠날 노드의 층을 돌려 노드가 옮겨 갈 길(층을 따라 휨), 날아가면 지날 칸들, 도착할 노드의 층을 돌려 노드가 옮겨 올 길을 이어 그리며, 날아갈 쪽으로 빛이 흐른다.
    /// 빛의 길은 미로 위에 깐 판 하나에 셰이더로 그린다. 판의 점마다 길까지의 거리로 빛을 정하므로 길이 꺾이거나 겹쳐도 진하게 뭉치지 않는다.
    /// 층이 다 돈 뒤에만 길을 다시 찾고, 보여 주던 발사가 여전히 가장 빠르면 바꾸지 않는다. 바뀌면 옛 길은 옅어지고 새 길이 짙어진다.
    /// 다음 발사 전에 돌릴 층이 남았으면 빛의 길 대신 그 층 위에 돌릴 쪽 화살표를 그리고, 글로 다음에 누를 키 하나를 알려 준다.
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

        /// <summary>플레이어가 다음에 할 일. 화살표와 글이 이것을 알려 준다.</summary>
        private enum NextAction { None, SelectOuter, SelectInner, Turn, Launch, Stuck }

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

        [Header("나타남")]
        [Tooltip("빛의 길이 나타나거나 사라지고, 새 길로 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.6f;
        [Tooltip("날아가는 동안의 진하기 배율")]
        [SerializeField, Range(0f, 1f)] private float _flyingAlpha = 0.35f;

        [Header("돌릴 쪽 화살표")]
        [Tooltip("돌릴 층 위에 그리는 화살표 색. 알파가 기본 진하기다")]
        [SerializeField] private Color _arrowColor = new Color(1f, 0.82f, 0.35f, 0.95f);
        [Tooltip("화살표 너비. 미로 크기 배율에 곱한다")]
        [SerializeField, Min(0.01f)] private float _arrowWidth = 0.16f;
        [Tooltip("화살표 머리의 길이. 미로 크기 배율에 곱한다")]
        [SerializeField, Min(0.01f)] private float _arrowHeadSize = 0.3f;
        [Tooltip("화살표 Sorting Order. 미로 막대 위에 올려 잘 보이게 한다")]
        [SerializeField] private int _arrowSortingOrder = 12;

        [Header("다음 할 일 글")]
        [Tooltip("다음에 누를 키를 보여 주는 글. 미로 프리팹 안에 둔다")]
        [SerializeField] private TextMeshPro _label;
        [Tooltip("글이 영혼에서 떨어지는 거리(미로 기준). 미로 크기 배율에 곱한다")]
        [SerializeField] private Vector2 _labelOffset = new Vector2(0f, 0.55f);
        [Tooltip("바깥 층을 골라야 할 때의 공용 문구 key")]
        [SerializeField] private string _selectOuterKey = "hint.ring_select_outer";
        [Tooltip("안쪽 층을 골라야 할 때의 공용 문구 key")]
        [SerializeField] private string _selectInnerKey = "hint.ring_select_inner";
        [Tooltip("시계 방향으로 돌려야 할 때의 공용 문구 key. {count}는 남은 횟수")]
        [SerializeField] private string _turnClockwiseKey = "hint.ring_turn_cw";
        [Tooltip("반시계 방향으로 돌려야 할 때의 공용 문구 key. {count}는 남은 횟수")]
        [SerializeField] private string _turnCounterKey = "hint.ring_turn_ccw";
        [Tooltip("층이 다 맞아 날리면 될 때의 공용 문구 key")]
        [SerializeField] private string _launchKey = "hint.ring_launch";
        [Tooltip("갇혀서 다시 시작해야 할 때의 공용 문구 key")]
        [SerializeField] private string _stuckKey = "hint.ring_stuck";

        private bool _on;
        private int _exitIndex = -1;
        private RingMazeLayout _guideLayout;
        private readonly Dictionary<int, RingMazeGuide> _guides = new Dictionary<int, RingMazeGuide>();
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
        // 돌릴 층 위의 화살표. 빛의 길과 같은 셰이더 판에 그린다.
        private Glow _arrow = new Glow();
        // 길잡이는 있지만 동공까지 갈 길이 없는 상태.
        private bool _stuck;
        // 빛의 길 진하기 배율. 날리면 될 때와 날아가는 동안만 1이다.
        private float _pathShown;
        private float _labelShown;
        private NextAction _shownAction = NextAction.None;
        private int _shownCount;
        private Mesh _boardMesh;
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly Vector4[] _pointData = new Vector4[MAX_POINTS];
        private readonly Vector4[] _runData = new Vector4[MAX_POINTS];

        public RingMemoryExit TargetExit => _maze.MemoryFork.At(_exitIndex);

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

            int ring = -1;
            int count = 0;
            NextAction action = _on && _player.IsOnNode ? DecideAction(out ring, out count) : NextAction.None;
            bool arrowWanted = action == NextAction.SelectOuter || action == NextAction.SelectInner || action == NextAction.Turn;
            if (arrowWanted) BuildArrow(ring);
            // 층을 돌리는 동안의 빛의 길은 지금 벽과 맞지 않으므로, 날리면 될 때와 날아가는 동안만 보인다.
            bool pathWanted = action == NextAction.Launch || (_on && _player.IsFlying);

            _current.Alpha = Mathf.MoveTowards(_current.Alpha, _hasRoute ? 1f : 0f, step);
            _leaving.Alpha = Mathf.MoveTowards(_leaving.Alpha, 0f, step);
            _arrow.Alpha = Mathf.MoveTowards(_arrow.Alpha, arrowWanted ? 1f : 0f, step);
            _pathShown = Mathf.MoveTowards(_pathShown, pathWanted ? 1f : 0f, step);
            float scale = _maze.SizeScale;
            Paint(_current, _current.Alpha * _visible * _pathShown, _color, _width * scale, _endFade);
            Paint(_leaving, _leaving.Alpha * _visible * _pathShown, _color, _width * scale, _endFade);
            Paint(_arrow, _arrow.Alpha * _visible, _arrowColor, _arrowWidth * scale, 0f);
            ShowLabel(action, count, step);
        }

        /// <summary>
        /// 빛의 길을 끈다. 다시 켜면 그때의 상태에서 길을 새로 찾는다.
        /// 입력값은 없으며, _on과 마지막으로 길을 찾은 상태를 바꾼다. 보이던 길은 서서히 사라진다.
        /// </summary>
        public void Hide()
        {
            _exitIndex = -1;
            _on = false;
            _hasRoute = false;
            _stuck = false;
            _checkedNode = -1;
        }

        /// <summary>
        /// 안내 키 입력으로 입구별 길을 차례로 보여 주고 마지막 입구 다음에 끈다. 일반 판은 바로 끈다.
        /// Keyboard.current, _toggleKey, 플레이어 상태를 사용하며, _on과 마지막으로 길을 찾은 상태를 바꾼다.
        /// </summary>
        private void ReadInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || _toggleKey == Key.None || ModalInput.Blocks(Modal.Clues)) return;
            if (!kb[_toggleKey].wasPressedThisFrame) return;
            if (_on && _exitIndex + 1 >= _maze.MemoryFork.Count)
            {
                Hide();
                return;
            }
            if (!_player.IsOnNode && !_player.IsFlying) return;
            if (_maze.MemoryFork.Count > 0) _exitIndex++;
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
                // 길잡이는 있는데 길이 없으면 갇힌 것이다. 스테이지가 너무 커서 길잡이가 없을 때는 알리지 않는다.
                _stuck = guide != null;
                return;
            }
            _stuck = false;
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
        /// 현재 배치와 선택한 입구의 길잡이를 반환한다. 같은 판에서 힌트를 바꿀 때 이전 탐색 결과를 다시 쓴다.
        /// 배치가 바뀌면 캐시를 비우며 탐색이 _maxStates를 넘으면 null을 저장한다.
        /// </summary>
        private RingMazeGuide Guide()
        {
            RingMazeLayout layout = _maze.Layout;
            int sector = TargetExit?.Sector ?? -1;
            if (_guideLayout != layout)
            {
                _guideLayout = layout;
                _guides.Clear();
            }
            if (!_guides.TryGetValue(sector, out RingMazeGuide guide))
            {
                guide = RingMazeGuide.Build(layout, _maxStates, sector);
                _guides.Add(sector, guide);
            }
            return guide;
        }

        /// <summary>
        /// 보여 주는 발사 전에 플레이어가 할 일 하나를 정한다. 돌릴 층이 남았으면 고른 층을, 아니면 고른 층에서 가장 가까운 층을 먼저 알린다.
        /// _route, _stuck, 미로 회전과 고른 층, 플레이어 노드를 사용하며, 할 일을 반환하고 ring에 돌릴 층, count에 남은 칸 수(양수가 시계 방향)를 담는다.
        /// </summary>
        private NextAction DecideAction(out int ring, out int count)
        {
            ring = -1;
            count = 0;
            if (!_hasRoute) return _stuck ? NextAction.Stuck : NextAction.None;
            RingRouteStep next = _route[0];
            if (next.Node != _player.CurrentNode) return NextAction.None;

            IReadOnlyList<int> turns = _maze.Turns;
            int selected = _maze.SelectedRing;
            for (int r = 0; r < turns.Count; r++)
            {
                int left = TurnsLeft(next.Turns[r], turns[r]);
                if (left == 0) continue;
                if (ring >= 0 && Mathf.Abs(r - selected) >= Mathf.Abs(ring - selected)) continue;
                ring = r;
                count = left;
            }
            if (ring < 0) return NextAction.Launch;
            if (ring < selected) return NextAction.SelectOuter;
            if (ring > selected) return NextAction.SelectInner;
            return NextAction.Turn;
        }

        /// <summary>
        /// 층 하나를 목표 회전까지 가까운 쪽으로 돌릴 칸 수를 구한다.
        /// 목표 회전 goal(감은 값), 지금 회전 now, 배치의 칸 수를 사용하며, 남은 칸 수를 반환한다. 양수가 시계 방향이다.
        /// </summary>
        private int TurnsLeft(int goal, int now)
        {
            RingMazeLayout layout = _maze.Layout;
            int d = layout.Wrap(goal - now);
            return d > layout.Sectors / 2 ? d - layout.Sectors : d;
        }

        /// <summary>
        /// 돌릴 층 위에 남은 회전만큼 층을 따라 휘는 화살표를 _arrow에 담는다. 층의 보이는 회전을 따르므로 돌리는 동안 줄어든다.
        /// 그 층에 떠날 노드나 도착할 노드가 돌며 놓여 있으면 그 노드에서, 아니면 영혼이 있는 쪽에서 시작한다.
        /// ring, _route, 미로의 보이는 회전과 층 반지름, 화살표 머리 크기를 사용하며, _arrow의 줄들을 바꾼다.
        /// </summary>
        private void BuildArrow(int ring)
        {
            RingRouteStep next = _route[0];
            RingMazeLayout layout = _maze.Layout;
            float goal = _maze.Turns[ring] + TurnsLeft(next.Turns[ring], _maze.Turns[ring]);
            float left = goal - _maze.ShownTurn(ring);

            int anchorNode = next.Node;
            if (!IsTurningNodeOn(next.Node, ring) && _current.EndNode >= 0 && IsTurningNodeOn(_current.EndNode, ring)) anchorNode = _current.EndNode;
            Vector3 anchor = _maze.transform.InverseTransformPoint(_maze.NodePosition(anchorNode));
            float radius = _maze.RingMidRadius(ring);
            float from = Mathf.Atan2(anchor.y, anchor.x) * Mathf.Rad2Deg;
            // 양수 회전은 시계 방향이라 각도가 줄어든다.
            float to = from - left * 360f / layout.Sectors;

            _arrow.RunCount = 0;
            _arrow.Layout = layout;
            _arrow.LiveNode = -1;
            _arrow.EndNode = -1;
            if (Mathf.Abs(left) < 0.02f) return;

            Run arc = NewRun(_arrow, false);
            int count = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) / ARC_STEP_DEGREES) + 1);
            for (int i = 0; i < count; i++) arc.Points.Add(MazePoint(Shapes.Polar(radius, Mathf.Lerp(from, to, i / (float)(count - 1)))));

            // 머리는 끝에서 온 쪽으로 꺾인 두 날개다.
            float a = to * Mathf.Deg2Rad;
            Vector3 outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 travel = left > 0f ? new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) : new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            float head = _arrowHeadSize * _maze.SizeScale;
            Vector3 tip = Shapes.Polar(radius, to);
            Run wings = NewRun(_arrow, false);
            wings.Points.Add(MazePoint(tip - travel * head + outward * head * 0.7f));
            wings.Points.Add(MazePoint(tip));
            wings.Points.Add(MazePoint(tip - travel * head - outward * head * 0.7f));
        }

        /// <summary>
        /// 노드가 그 층과 함께 도는 노드인지 확인한다.
        /// node, ring, 배치를 사용하며, 그 층의 회전 노드면 true를 반환한다.
        /// </summary>
        private bool IsTurningNodeOn(int node, int ring)
        {
            RingNode n = _maze.Layout.Node(node);
            return n.Kind == RingNodeKind.Rotating && n.Ring == ring;
        }

        /// <summary>
        /// 미로 기준 로컬 자리를 이 오브젝트 기준 자리로 바꾼다.
        /// point를 사용하며, 로컬 좌표를 반환한다.
        /// </summary>
        private Vector3 MazePoint(Vector3 point)
        {
            return transform.InverseTransformPoint(_maze.transform.TransformPoint(point));
        }

        /// <summary>
        /// 다음 할 일 글을 바꾸고 서서히 보이거나 숨긴다. 할 일이나 남은 횟수가 바뀔 때만 글을 다시 쓴다. 글은 영혼이 붙은 노드 위에 띄운다.
        /// action, count, 이번 프레임의 옅어짐 step, _visible, _labelOffset, 플레이어 노드의 보이는 자리를 사용하며, _label의 글과 자리, 진하기, _labelShown, _shownAction, _shownCount를 바꾼다.
        /// </summary>
        private void ShowLabel(NextAction action, int count, float step)
        {
            if (_player.IsOnNode)
            {
                // 영혼은 노드에 붙어 있으므로 노드의 보이는 자리를 따라간다.
                Vector3 soul = _maze.transform.InverseTransformPoint(_maze.NodePosition(_player.CurrentNode));
                Vector3 at = soul + (Vector3)(_labelOffset * _maze.SizeScale);
                at.z = _label.transform.localPosition.z;
                _label.transform.localPosition = transform.InverseTransformPoint(_maze.transform.TransformPoint(at));
            }
            bool wanted = action != NextAction.None;
            if (wanted && (action != _shownAction || count != _shownCount))
            {
                _label.text = LabelText(action, count);
                _shownAction = action;
                _shownCount = count;
            }
            _labelShown = Mathf.MoveTowards(_labelShown, wanted ? 1f : 0f, step);
            _label.alpha = _labelShown * _visible;
            _label.enabled = _label.alpha > 0.001f;
        }

        /// <summary>
        /// 할 일에 맞는 공용 문구를 현재 언어로 가져온다.
        /// action, count(양수가 시계 방향)와 문구 key들을 사용하며, 보일 글을 반환한다.
        /// </summary>
        private string LabelText(NextAction action, int count)
        {
            switch (action)
            {
                case NextAction.SelectOuter: return Strings.Get(_selectOuterKey);
                case NextAction.SelectInner: return Strings.Get(_selectInnerKey);
                case NextAction.Turn: return Strings.Get(count > 0 ? _turnClockwiseKey : _turnCounterKey, ("count", Mathf.Abs(count)));
                case NextAction.Launch: return Strings.Get(_launchKey);
                case NextAction.Stuck: return Strings.Get(_stuckKey);
                default: return "";
            }
        }

        /// <summary>
        /// 다음 발사 하나의 길 점을 줄에 담는다. 떠날 노드와 도착할 노드의 층을 돌려 노드가 옮겨 갈 길은 Paint에서 매 프레임 앞뒤에 붙인다. 워프홀을 지나는 곳에서 새 줄을 시작한다.
        /// glow, 발사 step, 미로의 칸 자리를 사용하며, glow의 줄들과 휘는 빛을 붙일 두 노드, 배치를 바꾼다.
        /// </summary>
        private void Build(Glow glow, RingRouteStep step)
        {
            glow.RunCount = 0;
            glow.Layout = _maze.Layout;
            glow.LiveNode = step.Node;
            RingFlight flight = RingMazeRules.Fly(_maze.Layout, step.Turns, step.Node, step.Gone);
            glow.EndNode = flight.End == RingFlightEnd.Node ? flight.Node : -1;
            List<RingFlightStep> path = flight.Path;
            Run run = NewRun(glow, true);
            run.Points.Add(LocalPoint(path[0], path[0], 0f));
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
        /// 점이 셰이더가 받는 수보다 많으면 넘치는 뒤쪽은 그리지 않는다.
        /// glow, 진하기 alpha, 색 color, 너비 width, 끝 옅어짐 비율 endFade, 노드의 지금 자리, 흐르는 빛 설정, 시간을 사용하며, glow 판의 보이는지와 셰이더 값을 바꾼다.
        /// </summary>
        private void Paint(Glow glow, float alpha, Color color, float width, float endFade)
        {
            bool shown = alpha > 0.001f && glow.RunCount > 0 && glow.Layout == _maze.Layout;
            if (!shown)
            {
                if (glow.Board != null) glow.Board.enabled = false;
                return;
            }
            MeshRenderer board = Board(glow, glow == _arrow ? _arrowSortingOrder : _sortingOrder);
            board.enabled = true;

            int count = 0;
            float total = 0f;
            for (int r = 0; r < glow.RunCount && count < MAX_POINTS; r++)
            {
                Run run = glow.Runs[r];
                CollectRun(glow, run);
                int first = count;
                float length = 0f;
                for (int i = 0; i < _points.Count && count < MAX_POINTS; i++)
                {
                    if (i > 0) length += Vector3.Distance(_points[i - 1], _points[i]);
                    // 줄의 처음 점은 앞 줄의 끝과 잇지 않도록 표시한다. 진하기는 모두 1이다.
                    float w = i == 0 ? -2f : 1f;
                    _pointData[count++] = new Vector4(_points[i].x, _points[i].y, total + length, w);
                }
                Vector4 runInfo = new Vector4(total, total + length, endFade * length, 0f);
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
            block.SetFloat(HALF_WIDTH_ID, width * 0.5f);
            block.SetFloat(FLOW_CENTER_ID, center);
            block.SetFloat(FLOW_HALF_ID, half);
            block.SetFloat(FLOW_BOOST_ID, _flowBoost);
            block.SetFloat(ALPHA_ID, alpha);
            block.SetColor(COLOR_ID, color);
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
        /// glow, _material, Sorting Order order, 미로 바깥 반지름을 사용하며, 판의 MeshRenderer를 반환하고 glow의 판과 _boardMesh를 채운다.
        /// </summary>
        private MeshRenderer Board(Glow glow, int order)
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
            board.sortingOrder = order;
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
