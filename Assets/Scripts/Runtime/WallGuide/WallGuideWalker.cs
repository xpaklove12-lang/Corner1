using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 벽을 세우는 동안 시선을 세워 두고, 스페이스를 누르면 가장 짧은 길로 안쪽 문 앞까지 걷게 한다. R은 처음으로 되돌린다.
    /// 도착했을 때 단서를 다 모았으면 문 앞 대화를 열고 직접 조작으로 넘기며, 모자라면 다시 하라고 알린다.
    /// </summary>
    public class WallGuideWalker : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private EyeMazeMovement _movement;
        [SerializeField] private WallGuidePlacer _placer;

        [Tooltip("문을 열려면 모두 읽어야 하는 파편")]
        [SerializeField] private MemoryFragment[] _clues;

        [Header("가는 길")]
        [SerializeField] private Color _pathColor = new Color(1f, 0.92f, 0.7f, 0.16f);
        [SerializeField, Min(0.001f)] private float _pathWidth = 0.09f;
        [Tooltip("마우스를 올린 자리에 벽을 세우면 바뀔 길의 색")]
        [SerializeField] private Color _hoverPathColor = new Color(0.55f, 0.8f, 1f, 0.2f);

        [Header("문구")]
        [SerializeField] private string _retryText = "단서가 모자라다. ({0}/{1}) R을 눌러 다시 하자.";

        [Header("걷기")]
        [SerializeField, Min(0.01f)] private float _stepSeconds = 0.06f;

        private WallGuideRoute _route;
        private WallGuidePathView _pathView;
        private WallGuidePathView _hoverView;
        private List<Vector2Int> _shownHover;
        // 길을 그렸을 때의 벽 수. 바뀔 때만 다시 그린다.
        private int _shownWalls = -1;
        private bool _departed;
        // 도착 처리를 한 번만 하고, 문 앞부터는 직접 조작하게 한다.
        private bool _judged;
        private bool _released;
        private bool _blockedBefore = true;
        // 걷는 중 층이 돌아도 따라가도록 층 기준 칸으로 둔다.
        private readonly List<Vector2Int> _path = new List<Vector2Int>();
        private int _index;
        private float _elapsed;

        private bool Arrived => _departed && _index >= _path.Count - 1;
        private IGazeContext Context => _director;

        void OnDisable()
        {
            _movement.ExternalDrive = false;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard.rKey.wasPressedThisFrame) ResetWalk();
            _movement.ExternalDrive = !_released;
            if (_released) return;
            _director.SetBlinkPaused(!_departed || Arrived);

            // 대화 칸을 넘긴 누름으로 바로 출발하지 않게 앞 프레임의 상태도 본다.
            bool blocked = Context.SteerBlocked || Context.InAbyss;
            bool wasBlocked = _blockedBefore;
            _blockedBefore = blocked;
            if (blocked) return;
            if (Arrived)
            {
                if (!_judged) Judge();
                return;
            }

            _route ??= new WallGuideRoute(Context.Maze, Context.Person);
            if (_departed) Walk();
            else if (!wasBlocked) Plan(keyboard);
        }

        /// <summary>
        /// 출발 전의 입력을 받는다. 클릭은 벽을 세우고 스페이스는 지금 칸에서 출발시킨다.
        /// keyboard를 사용하며, 세운 벽과 출발 상태를 바꾼다.
        /// </summary>
        private void Plan(Keyboard keyboard)
        {
            Vector2Int cell = new Vector2Int(Context.Cursor.Ring, Context.Cursor.Sector);
            _placer.TickPlacing(_route, cell);
            if (_shownWalls != _placer.WallCount) ShowPath(cell);
            if (_shownHover != _placer.HoverPath) ShowHoverPath();
            if (!keyboard.spaceKey.wasPressedThisFrame) return;

            List<Vector2Int> path = _route.FindShortestPath(cell);
            if (path == null) return;

            _path.Clear();
            foreach (Vector2Int step in path) _path.Add(_route.ToLocal(step));
            _index = 0;
            _elapsed = 0f;
            _departed = true;
            HidePaths();
        }

        /// <summary>
        /// 마우스를 올린 자리에 벽을 세우면 갈 길을 지금 길 위에 겹쳐 그린다.
        /// 벽 세우기의 HoverPath를 사용하며, 미리보기 선과 _shownHover를 바꾼다.
        /// </summary>
        private void ShowHoverPath()
        {
            _hoverView ??= new WallGuidePathView(Context.Maze);
            _shownHover = _placer.HoverPath;
            if (_shownHover != null) _hoverView.Show(_shownHover, _hoverPathColor, _pathWidth * 0.6f);
            else _hoverView.Hide();
        }

        /// <summary>두 길 선을 감추고 다시 그리게 한다.</summary>
        private void HidePaths()
        {
            _pathView?.Hide();
            _hoverView?.Hide();
            _shownWalls = -1;
            _shownHover = null;
        }

        /// <summary>
        /// 지금 벽 배치에서 from부터 갈 길을 그린다.
        /// from을 사용하며, 길 선과 _shownWalls를 바꾼다.
        /// </summary>
        private void ShowPath(Vector2Int from)
        {
            _pathView ??= new WallGuidePathView(Context.Maze);
            _shownWalls = _placer.WallCount;
            List<Vector2Int> path = _route.FindShortestPath(from);
            if (path != null) _pathView.Show(path, _pathColor, _pathWidth);
            else _pathView.Hide();
        }

        /// <summary>정해 둔 길의 다음 칸으로 시선을 옮긴다. 시선 위치와 _index를 바꾼다.</summary>
        private void Walk()
        {
            IrisMaze maze = Context.Maze;
            _elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(_elapsed / _stepSeconds);
            Vector2Int from = _route.ToWorld(_path[_index]);
            Vector2Int to = _route.ToWorld(_path[_index + 1]);
            float radius = Mathf.Lerp(maze.RingMid(from.x), maze.RingMid(to.x), progress);
            float angle = Mathf.LerpAngle((from.y + 0.5f) * maze.SectorDeg, (to.y + 0.5f) * maze.SectorDeg, progress);
            if (progress >= 1f)
            {
                _index++;
                _elapsed = 0f;
            }
            _movement.Place(radius, angle);
        }

        /// <summary>
        /// 도착한 자리에서 읽은 단서 수를 본다. 다 읽었으면 문 앞 대화를 열고 직접 조작으로 넘기며, 아니면 다시 하라고 알린다.
        /// _clues를 사용하며, _judged와 _released를 바꾼다.
        /// </summary>
        private void Judge()
        {
            _judged = true;
            int count = 0;
            foreach (MemoryFragment clue in _clues)
            {
                if (clue.Collected) count++;
            }

            if (count < _clues.Length)
            {
                _director.ShowNotice(string.Format(_retryText, count, _clues.Length));
                return;
            }

            _released = true;
            _movement.ExternalDrive = false;
            _director.SetBlinkPaused(false);
            _director.TouchGate(_route.InnerGate(_route.ToWorld(_path[_index])));
        }

        /// <summary>세운 벽을 지우고 출발 전 상태로 되돌린다.</summary>
        private void ResetWalk()
        {
            _placer.ClearWalls();
            HidePaths();
            _route = null;
            _departed = false;
            _judged = false;
            _released = false;
            _blockedBefore = true;
        }
    }
}
