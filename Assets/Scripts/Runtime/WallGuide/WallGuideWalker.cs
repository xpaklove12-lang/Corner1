using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 시선이 스스로 걷는 길 판의 흐름을 맡는다. 깊이마다 육각 판을 홍채 안에 얹고, 이 깊이의 기억을 판의 기억 자리에 놓는다.
    /// 플레이어가 실을 써 가며 출발 자리에서 동공까지 길을 그리고 스페이스를 누르면, 시선은 그 길을 걷는다.
    /// 시선이 기억을 읽으면 그녀가 깜빡이고 눈꺼풀 칸이 뜨고 감기며 상처가 번진다. 감긴 눈꺼풀이나 번진 상처에 막히면 기억이 더 멀어지고, 기회를 다 쓰면 기억이 흩어져 상대가 떠난다.
    /// 상대가 떠나면 상담은 실패이고 눈 미로를 처음부터 다시 시작한다. 기억을 다 읽고 동공에 닿으면 들어선 자리에 미로의 문이 나타나고 문 앞 대화로 넘어간다.
    /// 깊이를 옮겨 갈 때는 새 깊이의 판을 미리 얹어, 파동 뒤에 새 판이 떠오르고 시선은 그 판의 출발 자리에 나타난다.
    /// </summary>
    public class WallGuideWalker : MonoBehaviour
    {
        private enum Phase { Demo, Plan, Run, React, Bump, Fail, Leave, Gate }

        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private EyeMazeMovement _movement;
        [SerializeField] private WallGuidePlacer _placer;
        [Tooltip("상대 얼굴 칸 그림. 상대가 떠날 때 어두워지며 사라진다. 비우면 건너뛴다")]
        [SerializeField] private Image _clientFace;

        [Header("판")]
        [Tooltip("깊이마다 쓰는 길 판. 깊이가 이 목록보다 깊으면 마지막 판을 쓴다")]
        [SerializeField] private WallGuideLayout[] _layouts = WallGuideLayout.Defaults();
        [Tooltip("판을 그리는 색과 굵기, 크기")]
        [SerializeField] private WallGuideBoardView.Look _look = new WallGuideBoardView.Look();
        [Tooltip("한 판에서 막힐 수 있는 횟수. 이만큼 막히면 기억이 흩어지고 상대가 떠난다")]
        [SerializeField, Range(1, WallGuideBoard.STAGES)] private int _chances = 3;

        [Header("걷기")]
        [Tooltip("시선이 판 칸 하나를 건너가는 시간")]
        [SerializeField, Min(0.02f)] private float _nodeSeconds = 0.32f;
        [Tooltip("걷는 동안 스페이스를 누르고 있을 때의 빠르기 배수")]
        [SerializeField, Min(1f)] private float _hurryScale = 3f;
        [Tooltip("기억 자리에 닿은 뒤 깜빡이기 전에 머무는 시간")]
        [SerializeField, Min(0f)] private float _readPause = 0.25f;
        [Tooltip("깜빡임이 끝나지 않을 때 기다리는 가장 긴 시간")]
        [SerializeField, Min(0.5f)] private float _blinkTimeout = 3f;
        [Tooltip("눈꺼풀이나 상처가 있는 판에 처음 들어선 뒤 시범으로 깜빡이기 전에 머무는 시간")]
        [SerializeField, Min(0f)] private float _demoDelay = 0.8f;
        [Tooltip("감긴 눈꺼풀에 부딪혀 튕겨 나오는 시간")]
        [SerializeField, Min(0.05f)] private float _bumpSeconds = 0.45f;
        [Tooltip("대화 칸이 닫힌 뒤 이 시간이 지나야 스페이스로 시선을 보낼 수 있다")]
        [SerializeField, Min(0f)] private float _releaseGuardSeconds = 0.35f;

        [Header("실패")]
        [Tooltip("막힌 뒤 기억이 더 먼 자리로 미끄러지는 시간")]
        [SerializeField, Min(0.05f)] private float _retreatSeconds = 0.9f;
        [Tooltip("기회를 다 썼을 때 기억이 흩어져 사라지는 시간")]
        [SerializeField, Min(0.05f)] private float _vanishSeconds = 1.4f;
        [Tooltip("기억이 사라진 뒤 상대가 떠나기 시작할 때까지 기다리는 시간")]
        [SerializeField, Min(0f)] private float _leaveDelay = 0.6f;
        [Tooltip("상대 얼굴이 어두워지며 사라지는 시간")]
        [SerializeField, Min(0.05f)] private float _leaveSeconds = 2f;

        [Header("안내 글")]
        [Tooltip("그린 길이 동공에 닿지 않았는데 스페이스를 누르면 띄우는 한마디")]
        [SerializeField] private string _unfinishedText = "그린 길이 동공에 닿아야 시선을 보낼 수 있다.";
        [Tooltip("실이 다 떨어져 더 잇지 못할 때 띄우는 한마디")]
        [SerializeField] private string _noThreadText = "실이 다 떨어졌다. 기억에 닿으면 그 위 푸른 구슬만큼 실을 더 받는다.";
        [Tooltip("그린 길이 처음으로 기억을 다 지났을 때 한 번만 띄우는 한마디")]
        [SerializeField] private string _sendHintText = "기억을 다 지났다. 동공까지 잇고 스페이스를 누르면 시선이 그 길을 걷는다.";
        [Tooltip("기억을 다 지나지 않고 동공에 이으려 할 때 띄우는 한마디")]
        [SerializeField] private string _doorLockedText = "기억을 모두 지나야 동공까지 이을 수 있다.";
        [Tooltip("감긴 눈꺼풀에 막혔을 때 띄우는 한마디")]
        [SerializeField] private string _lidClosedText = "감긴 눈은 지나갈 수 없다.";
        [Tooltip("번진 상처에 막혔을 때 띄우는 한마디")]
        [SerializeField] private string _woundClosedText = "마음의 상처가 번져 지나갈 수 없다.";
        [Tooltip("막혀서 기억이 물러날 때 덧붙이는 한마디")]
        [SerializeField] private string _retreatText = "나디아의 기억이 한 걸음 더 멀어졌다. 스페이스를 누르면 처음 자리에서 다시 그린다.";
        [Tooltip("기회가 하나 남았을 때 덧붙이는 한마디")]
        [SerializeField] private string _lastChanceText = "한 번 더 막히면 기억이 흩어진다.";
        [Tooltip("기회를 다 써 기억이 흩어질 때 덧붙이는 한마디")]
        [SerializeField] private string _vanishText = "기억이 흩어져 사라졌다.";
        [Tooltip("상대가 떠난 뒤 띄우는 한마디")]
        [SerializeField] private string _leaveText = "그녀는 자리에서 일어나 나가 버렸다. 상담에 실패했다. 스페이스를 누르면 눈 미로를 처음부터 다시 시작한다.";
        [Tooltip("시범 깜빡임 없이 처음으로 깜빡여 눈꺼풀 칸이 바뀌었을 때 한 번만 띄우는 한마디")]
        [SerializeField] private string _firstBlinkText = "그녀가 깜빡이자 뜬 눈은 감기고, 감긴 눈은 떴다. 감긴 눈 칸은 지나갈 수 없다.";
        [Tooltip("시범 깜빡임 없이 처음으로 깜빡여 상처가 번졌을 때 한 번만 띄우는 한마디")]
        [SerializeField] private string _firstWoundText = "그녀가 깜빡이자 상처가 번졌다. 붉은 점이 다 꺼진 상처 칸은 지나갈 수 없다.";

        private WallGuideBoard _board;
        private WallGuideBoardView _view;
        private WallGuideBoard.Route _route;
        private MazeGate _gate;
        private MazeWall _probe;
        private Vector3 _doorLocal;
        private readonly List<MemoryFragment> _fragments = new List<MemoryFragment>();
        private Phase _phase;
        private int _depth = -1;
        private int _resetCount = -1;
        private readonly HashSet<int> _hintedDepths = new HashSet<int>();
        private readonly HashSet<int> _demoDepths = new HashSet<int>();
        private bool _drawTaught;
        private bool _threadTaught;
        private bool _doorTaught;
        private bool _sendTaught;
        private bool _demoRequested;
        private bool _demoStarted;
        private int _demoBlinks;
        private float _unblockedFor;
        private int _stepIndex;
        private float _stepT;
        private int _blinks;
        private bool[] _read;
        private float _reactElapsed;
        private bool _blinkRequested;
        private bool _blinkStarted;
        private bool _reacted;
        private bool _hasLids;
        private bool _hasWounds;
        private bool _blinkTaught;
        private bool _woundTaught;
        // 입력이 막힌 동안 새 시도를 준비했으면, 입력이 풀린 뒤 시선을 출발 자리에 놓는다.
        private bool _gazePending;
        private int _failures;
        private int _fromStage;
        private float _move = 1f;
        private float _vanish;
        private float _leaveT;
        private bool _leaveShown;
        private Color _faceColor;
        private bool _faceDimmed;
        // 지난 프레임 끝에 안내 한마디가 떠 있었는지. 대화 칸이 같은 프레임에 먼저 글을 닫아도 스페이스를 글 닫기로 본다.
        private bool _barkWasShowing;

        private IGazeContext Context => _director;

        void OnEnable()
        {
            EyeMazeDive dive = ((IEncounterSetup)_director).Dive;
            if (dive != null) dive.ArrivalPolar = ArrivalPolar;
        }

        void OnDisable()
        {
            EyeMazeDive dive = ((IEncounterSetup)_director).Dive;
            if (dive != null) dive.ArrivalPolar = null;
            _movement.ExternalDrive = false;
            _director.RouteHoldsSpace = false;
            RestoreFace();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            _movement.ExternalDrive = true;
            // 눈은 시선이 기억을 읽을 때만 깜빡인다. 심연에서는 멈추지 않는다.
            _director.SetBlinkPaused(!Context.InAbyss);
            // 문 앞에 닿기 전까지 스페이스는 시선을 보내는 데 쓴다.
            _director.RouteHoldsSpace = _phase != Phase.Gate;
            IrisMaze maze = Context.Maze;
            // 깊이를 옮겨 가는 동안에도 새 깊이의 판을 바로 얹어, 파동 뒤에 옛 미로 대신 새 판이 떠오르게 한다.
            if (NeedsRebuild()) Rebuild();
            if (!enabled) return;
            // 미로가 벽을 새로 만들었으면 이 깊이의 벽을 다시 숨긴다.
            if (_probe == null || _probe.gameObject.activeSelf) HideWalls(maze);
            _view.Tick(Time.deltaTime);
            // 깜빡임은 입력이 막힌 동안에도 진행되므로 막힘 판정보다 먼저 본다.
            if (_phase == Phase.React) React();
            // 시범 깜빡임도 깜빡이는 동안 입력이 막히므로, 깜빡임을 청한 뒤에는 막힘 판정보다 먼저 본다.
            if (_phase == Phase.Demo && _demoRequested) Demo();
            // 마지막 문을 열고 심연으로 빨려 들어가면 판은 미로 문처럼 먼지로 흩어진다.
            // 깊이 문을 열고 파고들 때도 같은 빨려 듦을 쓰므로, 그때는 판을 남겨 파동의 잔상이 되게 한다.
            EyeMazeDive dive = ((IEncounterSetup)_director).Dive;
            bool diving = dive != null && dive.IsPlaying;
            if (_phase == Phase.Gate && (Context.InAbyss || (Context.DoorFx != null && Context.DoorFx.IsAbyssPulling && !diving))) _view.Dissolve();

            bool blocked = Blocked();
            _unblockedFor = blocked ? 0f : _unblockedFor + Time.deltaTime;
            if (!blocked)
            {
                if (_gazePending)
                {
                    _gazePending = false;
                    PutGaze(PointOf(_board.StartCell));
                }
                // 판 한마디는 시범 깜빡임 뒤에 띄우고, 처음부터 다시 해도 같은 판에서 다시 띄우지 않는다.
                if (_phase != Phase.Demo && _hintedDepths.Add(_depth))
                {
                    string hint = _layouts[Mathf.Clamp(_depth, 0, _layouts.Length - 1)].Hint;
                    if (!string.IsNullOrEmpty(hint)) _director.ShowBark(hint);
                }
                if (_phase == Phase.Demo)
                {
                    if (!_demoRequested) Demo();
                }
                else if (_phase == Phase.Plan) Plan(keyboard);
                else if (_phase == Phase.Run) Walk(keyboard);
                else if (_phase == Phase.Bump) Bump();
                else if (_phase == Phase.Fail) Fail(keyboard);
                else if (_phase == Phase.Leave) Leave(keyboard);
            }
            DrawBoard();
        }

        /// <summary>
        /// 시선을 움직이거나 판을 고칠 수 없는 때인지 알려 준다. 깜빡임, 깊이 장면, 대화, 심연이 막는다.
        /// 만남 상태를 사용하며, 막혔으면 true를 반환한다.
        /// </summary>
        private bool Blocked() => Context.SteerBlocked || Context.InAbyss || ModalInput.Blocks(Modal.Encounter);

        /// <summary>
        /// 얹은 판이 지금 깊이와 만남 회차의 판이 아닌지 알려 준다. 미로의 깊이와 디렉터의 다시 시작 횟수를 사용하며, 새로 얹어야 하면 true를 반환한다.
        /// </summary>
        private bool NeedsRebuild() => _board == null || _depth != Context.Maze.Depth || _resetCount != _director.ResetCount;

        /// <summary>
        /// 깊이 장면이 새 깊이에서 시선을 나타낼 자리를 알려 준다. 판이 아직 새 깊이 것이 아니면 먼저 새로 얹고, 그 판의 출발 자리를 반지름과 각도로 돌려준다.
        /// 미로의 깊이와 판을 사용하며, (반지름, 각도)를 반환한다. 판을 읽지 못했으면 홍채 위쪽 가장자리 자리를 반환한다.
        /// </summary>
        private Vector2 ArrivalPolar()
        {
            if (NeedsRebuild()) Rebuild();
            if (_board == null) return new Vector2(Context.Maze.OuterRadius * 0.9f, 90f);
            Vector3 p = PointOf(_board.StartCell);
            return new Vector2(p.magnitude, Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 지금 깊이의 판을 새로 얹는다. 이 깊이의 층을 처음 자리로 돌리고 벽과 문 선을 숨기고, 기회와 기억의 단계를 처음으로 돌린 뒤 첫 시도를 준비한다.
        /// 깊이를 옮겨 가는 중이면 새 판은 미로의 깊이 흐림만큼만 보인다. 안내 한마디는 입력이 풀린 뒤 Update가 띄운다.
        /// 미로의 깊이, _layouts, 이 만남의 파편을 사용하며, 판과 표시, 파편, 시선의 자리, 실패 상태, _phase를 바꾼다.
        /// </summary>
        private void Rebuild()
        {
            IrisMaze maze = Context.Maze;
            WallGuideLayout layout = _layouts[Mathf.Clamp(maze.Depth, 0, _layouts.Length - 1)];
            _board = WallGuideBoard.Parse(layout, out string error);
            if (_board == null)
            {
                Debug.LogError($"[WallGuideWalker] 깊이 {maze.Depth + 1}의 판을 읽지 못했다: {error}", this);
                enabled = false;
                return;
            }
            _depth = maze.Depth;
            _resetCount = _director.ResetCount;
            foreach (MazeLayer layer in maze.LayersInDepth) layer.Offset = 0;
            FindGate(maze);
            HideWalls(maze);
            _view?.Destroy();
            _view = new WallGuideBoardView(maze, _look, _board, _chances, maze.DepthFade);
            _hasLids = false;
            _hasWounds = false;
            for (int cell = 0; cell < _board.CellCount; cell++)
            {
                _hasLids |= _board.KindOf(cell) == WallGuideBoard.Kind.Lid;
                _hasWounds |= _board.KindOf(cell) == WallGuideBoard.Kind.Wound;
            }
            _failures = 0;
            _fromStage = 0;
            _move = 1f;
            _vanish = 0f;
            RestoreFace();
            CollectFragments(maze);
            StartAttempt();
            // 눈꺼풀이나 상처가 있는 판에 처음 들어서면 길을 그리기 전에 깜빡임을 먼저 보인다.
            if ((_hasLids || _hasWounds) && !_demoDepths.Contains(_depth))
            {
                _phase = Phase.Demo;
                _demoBlinks = -1;
                _demoRequested = false;
                _reactElapsed = 0f;
            }
        }

        /// <summary>
        /// 이 깊이의 가장 안쪽 고리에 있는 문을 찾는다. 판을 그리는 동안은 동공 둘레의 문 고리가 문을 대신하므로 문 선을 숨긴다.
        /// maze를 사용하며, _gate와 문 선의 표시 상태를 바꾼다.
        /// </summary>
        private void FindGate(IrisMaze maze)
        {
            int lastRing = maze.DepthLastRing;
            _gate = null;
            foreach (MazeGate gate in maze.GetComponentsInChildren<MazeGate>(true))
            {
                if (gate.Ring != lastRing || !gate.gameObject.activeSelf) continue;
                _gate = gate;
            }
            ShowGate(false);
        }

        /// <summary>
        /// 이 깊이의 동공 문 선을 보이거나 숨긴다. show를 사용하며, 문 선의 표시 상태를 바꾼다. 문이 없으면 아무것도 하지 않는다.
        /// </summary>
        private void ShowGate(bool show)
        {
            if (_gate == null) return;
            foreach (LineRenderer line in _gate.GetComponentsInChildren<LineRenderer>()) line.enabled = show;
        }

        /// <summary>
        /// 시선이 동공에 들어설 자리를 정하고, 동공 문이 그 자리에 오도록 문이 속한 층을 돌린다. 문 앞 질문과 문 쪽 다가가기, 문 먼지가 들어선 자리에서 나온다.
        /// from(동공 바로 앞 칸)을 사용하며, _doorLocal과 층의 회전량을 바꾼다.
        /// </summary>
        private void AlignGate(int from)
        {
            _doorLocal = _view.DoorEntry(from);
            if (_gate == null) return;
            IrisMaze maze = Context.Maze;
            float angle = Mathf.Repeat(Mathf.Atan2(_doorLocal.y, _doorLocal.x) * Mathf.Rad2Deg, 360f);
            int sector = maze.Mod(Mathf.FloorToInt(angle / maze.SectorDeg));
            MazeLayer layer = maze.GetLayer(maze.ArcOwner(maze.DepthLastRing));
            if (layer != null) layer.Offset = maze.Mod(sector - _gate.Sector);
        }

        /// <summary>
        /// 이 깊이 안쪽의 벽을 모두 숨긴다. 깊이의 바깥 테두리와 동공 테두리는 남긴다. 판의 길이 미로의 길을 대신한다.
        /// maze를 사용하며, 벽 오브젝트의 활성 상태와 _probe를 바꾼다.
        /// </summary>
        private void HideWalls(IrisMaze maze)
        {
            int firstRing = maze.DepthFirstRing;
            int lastRing = maze.DepthLastRing;
            _probe = null;
            foreach (MazeWall wall in maze.GetComponentsInChildren<MazeWall>(true))
            {
                bool arc = wall.WallKind == MazeWall.Kind.Arc;
                if (wall.Ring < firstRing || wall.Ring > (arc ? lastRing - 1 : lastRing)) continue;
                // 숨은 상처로 정해 둔 벽도 다시 나타나지 않게 보통 벽으로 돌린다.
                wall.CloseAtStage = -1;
                if (wall.gameObject.activeSelf) wall.gameObject.SetActive(false);
                _probe = wall;
            }
        }

        /// <summary>
        /// 이 깊이의 파편을 모아 기억 번호에 짝짓는다. 파편은 만남에 적힌 순서대로 기억 번호가 되고, 판이 대신 그리고 직접 줍는다.
        /// maze, 이 만남의 파편, _board를 사용하며, _fragments와 파편의 OnBoard를 바꾼다.
        /// </summary>
        private void CollectFragments(IrisMaze maze)
        {
            _fragments.Clear();
            foreach (MemoryFragment fragment in _director.Fragments.All)
            {
                if (!maze.InDepth(fragment.Ring)) continue;
                fragment.OnBoard = true;
                _fragments.Add(fragment);
            }
            if (_fragments.Count != _board.MemoryCount)
            {
                Debug.LogWarning($"[WallGuideWalker] 깊이 {maze.Depth + 1}의 파편은 {_fragments.Count}개, 판의 기억은 {_board.MemoryCount}개다.", this);
            }
        }

        /// <summary>
        /// 기억을 읽은 뒤 새로 나타난 이 깊이의 파편도 판이 맡게 해, 고리 칸에 따로 그려지거나 시선 칸으로 주워지지 않게 한다.
        /// 미로의 깊이와 이 만남의 파편을 사용하며, 파편의 OnBoard를 바꾼다.
        /// </summary>
        private void KeepFragmentsOnBoard()
        {
            IrisMaze maze = Context.Maze;
            foreach (MemoryFragment fragment in _director.Fragments.All)
            {
                if (maze.InDepth(fragment.Ring)) fragment.OnBoard = true;
            }
        }

        /// <summary>
        /// 새 시도를 준비한다. 그린 길을 출발 자리만 남기고 지우고, 깜빡인 횟수와 읽은 기억을 비우고, 시선을 출발 자리에 둔다.
        /// _board를 사용하며, 그린 길, 걸음 상태, 표시, 파편의 자리, 시선의 자리, _phase를 바꾼다.
        /// </summary>
        private void StartAttempt()
        {
            _placer.ResetPlan(_board.StartCell);
            _blinks = 0;
            _read = new bool[_board.MemoryCount];
            _stepIndex = 0;
            _stepT = 0f;
            _view.HideRoute();
            _view.DrawStop(-1);
            ShowGate(false);
            _gazePending = Blocked();
            if (!_gazePending) PutGaze(PointOf(_board.StartCell));
            PlaceFragments();
            _phase = Phase.Plan;
        }

        /// <summary>
        /// 파편을 지금 단계의 기억 자리로 옮긴다. 파편을 주울 때의 고리 연출이 판의 기억 자리에서 나오게 한다.
        /// _fragments, _board의 단계, _view를 사용하며, 파편의 위치를 바꾼다.
        /// </summary>
        private void PlaceFragments()
        {
            Transform maze = Context.Maze.transform;
            for (int memory = 0; memory < _board.MemoryCount && memory < _fragments.Count; memory++)
            {
                _fragments[memory].transform.position = maze.TransformPoint(_view.CellLocal(_board.MemoryCell(memory, _board.Stage)));
            }
        }

        /// <summary>
        /// 판에 처음 들어선 뒤 길을 그리기 전에 시범으로 한 번 깜빡인다. 미로는 돌리지 않는다. 깜빡임을 청하기 전까지는 입력이 막히지 않았을 때만 불린다.
        /// 깜빡이기 전에는 눈꺼풀과 상처를 한 번 덜 깜빡인 모습으로 그리고, 눈이 다 감긴 순간 판 글의 처음 모습으로 바꾼다. 눈을 다 뜨면 바뀐 칸을 번쩍이고 길 그리기로 넘어간다.
        /// _demoDelay, _blinkTimeout, 눈꺼풀이 감긴 정도를 사용하며, _demoBlinks, 시범 상태, 배운 것, 표시, _phase를 바꾼다.
        /// </summary>
        private void Demo()
        {
            _reactElapsed += Time.deltaTime;
            if (!_demoRequested)
            {
                if (_reactElapsed < _demoDelay) return;
                _demoRequested = true;
                _demoStarted = _director.PlayBlink(false);
                _reactElapsed = 0f;
            }
            bool timedOut = _reactElapsed >= _blinkTimeout;
            if (_demoBlinks < 0 && (!_demoStarted || timedOut || _director.BlinkAmount >= 0.9f)) _demoBlinks = 0;
            bool open = !_demoStarted || timedOut || _director.BlinkAmount <= 0.02f;
            if (_demoBlinks < 0 || !open) return;
            _demoDepths.Add(_depth);
            // 시범으로 보였으니 길을 보낸 뒤의 첫 깜빡임 한마디는 띄우지 않는다.
            _blinkTaught |= _hasLids;
            _woundTaught |= _hasWounds;
            _view.FlashCells();
            GameSound.Play(SoundCue.MazeRipple, 0.35f);
            _phase = Phase.Plan;
        }

        /// <summary>
        /// 길을 그리는 단계를 진행한다. 마우스로 그린 길을 고치고, 잇지 못한 까닭을 알리며, 스페이스를 누르면 동공까지 그린 길을 시선이 걷는다.
        /// 처음 길을 그으면 첫 판 안내를 닫고, 기억에서 실을 받아 보기 전에 실이 처음 떨어지면 기억 위 구슬을 번쩍이며 한 번 알리고, 그린 길이 처음 기억을 다 지나면 보내는 법을 한 번 알린다.
        /// 실이 없어 더 긋지 못하면 구슬만 다시 번쩍인다.
        /// keyboard와 입력이 풀린 뒤로 흐른 시간을 사용하며, 그린 길, 안내 한마디, 배운 것, _phase를 바꾼다.
        /// </summary>
        private void Plan(Keyboard keyboard)
        {
            bool barkWasShowing = _barkWasShowing;
            _barkWasShowing = _director.BarkShowing;
            WallGuidePlacer.Result result = _placer.Tick(_board, _view);
            IReadOnlyList<int> drawn = _placer.Plan;
            if (!_drawTaught && drawn.Count > 1)
            {
                _drawTaught = true;
                _director.DismissBark();
            }
            // 기억에서 실을 받아 본 뒤에는 받는 법을 실 없음 한마디로 다시 알리지 않는다.
            if (_board.MemoriesOn(drawn) > 0) _threadTaught = true;
            // 실 없음 한마디는 실이 처음 바닥난 순간 한 번만 띄우고, 그 뒤 더 긋지 못하면 구슬만 번쩍인다.
            if (!_threadTaught && _board.ThreadLeft(drawn) <= 0 && drawn[drawn.Count - 1] != _board.DoorCell)
            {
                _threadTaught = true;
                _director.ShowBark(_noThreadText);
                _view.FlashGifts();
            }
            if (result == WallGuidePlacer.Result.NoThread)
            {
                _view.FlashGifts();
                GameSound.Play(SoundCue.OrbWrong, 0.25f);
            }
            else if (result == WallGuidePlacer.Result.DoorLocked)
            {
                _director.ShowBark(_doorLockedText);
                GameSound.Play(SoundCue.OrbWrong, 0.25f);
            }
            if (!_doorTaught && !_sendTaught && _board.MemoriesOn(drawn) >= _board.MemoryCount)
            {
                _doorTaught = true;
                _director.ShowBark(_sendHintText);
            }
            if (_unblockedFor < _releaseGuardSeconds || !keyboard.spaceKey.wasPressedThisFrame) return;
            // 안내 한마디가 떠 있으면 스페이스는 그 글부터 닫는다. 그린 길이 동공에 닿았으면 글을 닫고 바로 보낸다.
            bool ready = drawn[drawn.Count - 1] == _board.DoorCell;
            if ((_director.DismissBark() | barkWasShowing) && !ready)
            {
                _barkWasShowing = false;
                return;
            }
            _barkWasShowing = false;
            _placer.Cancel();
            IReadOnlyList<int> plan = _placer.Plan;
            if (plan[plan.Count - 1] != _board.DoorCell)
            {
                _director.ShowBark(_unfinishedText);
                GameSound.Play(SoundCue.OrbWrong, 0.3f);
                return;
            }
            _route = _board.Simulate(plan);
            AlignGate(plan[plan.Count - 2]);
            _stepIndex = 0;
            _stepT = 0f;
            _phase = Phase.Run;
            _sendTaught = true;
            GameSound.Play(SoundCue.LightBeam, 0.45f);
        }

        /// <summary>
        /// 그린 길을 따라 시선을 옮긴다. 기억 자리에 닿으면 그 기억을 줍고 깜빡임을 기다리며, 길 끝에서 동공에 들어서거나 감긴 눈꺼풀에 부딪힌다.
        /// keyboard(스페이스를 누르고 있으면 빨리 간다), _route, 그린 길, 흐른 시간을 사용하며, 시선의 자리, 걸음 상태, 읽은 기억, _phase를 바꾼다.
        /// </summary>
        private void Walk(Keyboard keyboard)
        {
            IReadOnlyList<int> plan = _placer.Plan;
            if (_stepIndex >= _route.Steps.Count)
            {
                if (_route.Reason == WallGuideBoard.StopReason.Arrived)
                {
                    Arrive();
                    return;
                }
                _phase = Phase.Bump;
                _stepT = 0f;
                GameSound.Play(SoundCue.OrbBounce, 0.4f);
                return;
            }
            WallGuideBoard.Step step = _route.Steps[_stepIndex];
            _stepT += Time.deltaTime * (keyboard.spaceKey.isPressed ? _hurryScale : 1f) / _nodeSeconds;
            Vector3 from = PointOf(plan[_stepIndex]);
            Vector3 to = PointOf(step.Cell);
            if (_stepT < 1f)
            {
                PutGaze(Vector3.Lerp(from, to, _stepT));
                _view.DrawRoute(plan, _stepIndex, _stepT);
                return;
            }
            PutGaze(to);
            _stepIndex++;
            _stepT = 0f;
            _view.DrawRoute(plan, _stepIndex, 0f);
            if (step.Read < 0) return;
            _read[step.Read] = true;
            if (step.Read < _fragments.Count)
            {
                _director.Fragments.Pick(_fragments[step.Read]);
                KeepFragmentsOnBoard();
            }
            _reactElapsed = 0f;
            _blinkRequested = false;
            _reacted = false;
            _phase = Phase.React;
        }

        /// <summary>
        /// 기억을 읽은 뒤의 깜빡임을 진행한다. 기억 글이 닫히고 잠깐 머문 뒤 미로를 돌리지 않는 깜빡임을 시작하고,
        /// 눈이 다 감긴 순간 깜빡인 횟수를 늘려 눈꺼풀 칸을 바꾼다. 눈이 다 뜨이면 바뀐 눈꺼풀을 번쩍이고 다시 걷는다.
        /// 입력이 막혔는지, 눈꺼풀이 감긴 정도, _readPause, _blinkTimeout을 사용하며, _blinks, 깜빡임 상태, 표시, _phase를 바꾼다.
        /// </summary>
        private void React()
        {
            bool blocked = Context.SteerBlocked || ModalInput.Blocks(Modal.Encounter);
            if (!_blinkRequested)
            {
                // 기억 글이 떠 있는 동안에는 깜빡이지 않는다.
                if (blocked) return;
                _reactElapsed += Time.deltaTime;
                if (_reactElapsed < _readPause) return;
                _blinkRequested = true;
                _blinkStarted = _director.PlayBlink(false);
                _reactElapsed = 0f;
            }
            _reactElapsed += Time.deltaTime;
            bool timedOut = _reactElapsed >= _blinkTimeout;
            if (!_reacted && (!_blinkStarted || timedOut || _director.BlinkAmount >= 0.9f))
            {
                _reacted = true;
                _blinks++;
            }
            bool open = !_blinkStarted || timedOut || _director.BlinkAmount <= 0.02f;
            if (!_reacted || !open) return;
            _phase = Phase.Run;
            if (!_hasLids && !_hasWounds) return;
            // 눈을 다 뜬 순간 바뀐 눈꺼풀과 상처 칸을 번쩍여 무엇이 바뀌었는지 보이고, 종류마다 처음 한 번은 한마디로 짚어 준다.
            _view.FlashCells();
            GameSound.Play(SoundCue.MazeRipple, 0.35f);
            if (_hasWounds && !_woundTaught)
            {
                _woundTaught = true;
                _director.ShowBark(_firstWoundText);
                return;
            }
            if (!_hasLids || _blinkTaught) return;
            _blinkTaught = true;
            _director.ShowBark(_firstBlinkText);
        }

        /// <summary>
        /// 감긴 눈꺼풀이나 번진 상처에 부딪혀 튕겨 나오는 걸음을 진행한다. 끝나면 실패를 처리한다.
        /// _route의 막은 칸과 흐른 시간을 사용하며, 시선의 자리와 걸음 상태를 바꾼다.
        /// </summary>
        private void Bump()
        {
            _stepT += Time.deltaTime / _bumpSeconds;
            Vector3 from = PointOf(_placer.Plan[_stepIndex]);
            Vector3 to = PointOf(_route.StopCell);
            PutGaze(Vector3.Lerp(from, to, Mathf.Sin(Mathf.Min(_stepT, 1f) * Mathf.PI) * 0.3f));
            if (_stepT < 1f) return;
            BeginFail();
        }

        /// <summary>
        /// 막힌 것을 실패로 센다. 막은 칸에 X를 그리고 남은 기회를 하나 줄인다. 기회가 남았으면 기억을 다음 단계 자리로 물리고, 다 썼으면 기억을 먼지로 흩는다.
        /// _failures, _chances, _board의 단계를 사용하며, _failures, 기억의 단계와 움직임, 안내 한마디, _phase를 바꾼다.
        /// </summary>
        private void BeginFail()
        {
            _failures++;
            _view.DrawStop(_route.StopCell);
            _movement.Flash(0.5f);
            GameSound.Play(SoundCue.OrbWrong, 0.4f);
            _phase = Phase.Fail;
            _barkWasShowing = false;
            string closed = _board.KindOf(_route.StopCell) == WallGuideBoard.Kind.Wound ? _woundClosedText : _lidClosedText;
            if (_failures >= _chances)
            {
                _vanish = 0f;
                _view.DustMemories();
                GameSound.Play(SoundCue.GateDust, 0.6f);
                _director.ShowBark(closed + " " + _vanishText);
                return;
            }
            _fromStage = _board.Stage;
            _board.Stage = _failures;
            _move = 0f;
            string text = closed + " " + _retreatText;
            if (_failures == _chances - 1) text += " " + _lastChanceText;
            _director.ShowBark(text);
            GameSound.Play(SoundCue.AbyssPull, 0.3f);
        }

        /// <summary>
        /// 실패 뒤를 진행한다. 기억이 물러나는 동안 기다렸다가 스페이스를 누르면 처음 자리에서 다시 그리게 하고,
        /// 기억이 흩어지는 중이면 다 사라진 뒤 상대가 떠나기 시작한다.
        /// keyboard와 흐른 시간을 사용하며, 기억의 움직임, 사라짐, 안내 한마디, _phase를 바꾼다.
        /// </summary>
        private void Fail(Keyboard keyboard)
        {
            if (_failures >= _chances)
            {
                _vanish += Time.deltaTime / _vanishSeconds;
                if (_vanish < 1f + _leaveDelay / _vanishSeconds) return;
                _vanish = 1f;
                BeginLeave();
                return;
            }
            _move = Mathf.Min(1f, _move + Time.deltaTime / _retreatSeconds);
            if (_move < 1f || _unblockedFor < _releaseGuardSeconds || !keyboard.spaceKey.wasPressedThisFrame) return;
            _director.DismissBark();
            _movement.Flash(0.5f);
            GameSound.Play(SoundCue.FingerTap, 0.4f);
            StartAttempt();
        }

        /// <summary>
        /// 상대가 자리에서 일어나 떠나기 시작한다. 의자 소리를 내고 얼굴이 어두워지기 시작한다.
        /// 입력값은 없으며, 떠남 상태와 _phase를 바꾼다.
        /// </summary>
        private void BeginLeave()
        {
            _director.DismissBark();
            _phase = Phase.Leave;
            _leaveT = 0f;
            _leaveShown = false;
            GameSound.Play(SoundCue.ChairSit, 0.7f);
        }

        /// <summary>
        /// 상대가 떠나는 것을 진행한다. 얼굴이 어두워지며 사라진 뒤 문 소리와 함께 상담 실패를 알리고, 스페이스를 누르면 눈 미로를 처음부터 다시 시작한다.
        /// keyboard와 흐른 시간을 사용하며, 얼굴 그림의 색, 안내 한마디, 만남 전체를 바꾼다.
        /// </summary>
        private void Leave(Keyboard keyboard)
        {
            _leaveT += Time.deltaTime / _leaveSeconds;
            DimFace(Mathf.Clamp01(_leaveT));
            if (_leaveT < 1f) return;
            if (!_leaveShown)
            {
                _leaveShown = true;
                GameSound.Play(SoundCue.DoorOpen, 0.5f);
                _director.ShowBark(_leaveText);
                return;
            }
            if (_unblockedFor < _releaseGuardSeconds || !keyboard.spaceKey.wasPressedThisFrame) return;
            _director.DismissBark();
            RestoreFace();
            _director.RestartMaze();
        }

        /// <summary>
        /// 문에 닿았을 때를 처리한다. 걸은 길을 지우고 문 앞 대화를 연다.
        /// _gate를 사용하며, _phase, 표시, 문 상태를 바꾼다.
        /// </summary>
        private void Arrive()
        {
            _phase = Phase.Gate;
            _view.HideRoute();
            // 동공 문 고리 대신 들어선 자리에 미로의 문이 나타나, 문 앞 질문과 문 여는 장면이 그 문에서 나온다.
            ShowGate(true);
            _movement.Flash(0.6f);
            GameSound.Play(SoundCue.OrbSeat, 0.5f);
            if (_gate != null) _director.TouchGate(_gate);
        }

        /// <summary>
        /// 판 전체를 이번 프레임 상태로 그린다. 깊이 흐림, 길과 눈꺼풀, 상처, 출발 고리, 기억, 동공 문 고리, 그린 길과 남은 실, 남은 기회다.
        /// 그리는 동안은 남은 실로 닿을 수 있는 칸을 밝히고, 아직 배우지 않은 행동의 자리(출발 고리, 동공 고리)를 숨 쉬게 한다. 시범 깜빡임 중에는 시범의 깜빡임 수로 그린다.
        /// _board, 그린 길, 깜빡인 횟수, 읽은 기억, 실패 상태, 배운 것을 사용하며, 표시를 바꾼다.
        /// </summary>
        private void DrawBoard()
        {
            IReadOnlyList<int> plan = _placer.Plan;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            bool planning = _phase == Phase.Plan;
            bool walking = !planning && _phase != Phase.Demo;
            bool doorOpen = _board.MemoriesOn(plan) >= _board.MemoryCount;
            int threadLeft = _board.ThreadLeft(plan);
            _view.SetFade(Context.Maze.DepthFade);
            // 그리는 동안은 남은 실로 닿을 수 있는 칸만 밝힌다.
            _view.SetReach(planning && plan[plan.Count - 1] != _board.DoorCell ? plan : null, threadLeft);
            _view.DrawCells(_phase == Phase.Demo ? _demoBlinks : _blinks);
            _view.DrawStart(planning && !_drawTaught ? pulse : -1f);
            _view.DrawMemories(_fromStage, _board.Stage, _move, _vanish, walking ? _read : null, planning ? plan : null, pulse);
            _view.DrawDoor(doorOpen, _phase != Phase.Gate, planning && doorOpen && !_sendTaught ? pulse : -1f);
            _view.DrawPlan(plan, threadLeft, walking ? 0.45f : 1f, pulse);
            _view.DrawChances(_chances - _failures);
        }

        /// <summary>
        /// 칸 가운데의 미로 기준 자리를 구한다. 동공 문은 시선이 동공에 들어설 자리다. cell을 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        private Vector3 PointOf(int cell) => cell == _board.DoorCell ? _doorLocal : _view.CellLocal(cell);

        /// <summary>
        /// 시선을 미로 기준 자리에 놓는다. local을 사용하며, 시선의 반지름과 각도를 바꾼다.
        /// </summary>
        private void PutGaze(Vector3 local)
        {
            _movement.Place(local.magnitude, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 상대 얼굴을 어둡게 한 뒤 투명하게 한다. 처음 부를 때 원래 색을 기억한다. 얼굴 그림이 없는 씬이면 건너뛴다.
        /// k(0이면 그대로, 1이면 다 사라짐)를 사용하며, 얼굴 그림의 색과 _faceColor, _faceDimmed를 바꾼다.
        /// </summary>
        private void DimFace(float k)
        {
            if (_clientFace == null) return;
            if (!_faceDimmed)
            {
                _faceColor = _clientFace.color;
                _faceDimmed = true;
            }
            Color color = Color.Lerp(_faceColor, Color.black, Mathf.Clamp01(k * 2f));
            color.a = _faceColor.a * (1f - Mathf.Clamp01(k * 2f - 1f));
            _clientFace.color = color;
        }

        /// <summary>
        /// 어둡게 한 상대 얼굴을 원래 색으로 되돌린다. 입력값은 없으며, 얼굴 그림의 색과 _faceDimmed를 바꾼다.
        /// </summary>
        private void RestoreFace()
        {
            if (_clientFace == null || !_faceDimmed) return;
            _clientFace.color = _faceColor;
            _faceDimmed = false;
        }
    }
}
