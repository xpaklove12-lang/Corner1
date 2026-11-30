using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 폭발 미로. 들여다보는 동안 순서표의 무늬대로 사각 미로 칸이 경고한 뒤 터지고, 시선이 터진 칸에 있으면 최근 안전지대로 돌려보낸다.
    /// 미로(IrisMaze) 아래에 두어 미로가 돌면 함께 돈다. 칸 그림과 격자는 Play 중 이 오브젝트 아래에 만든다.
    /// 순서표는 한 바퀴 끝나면 처음부터 다시 돌고, 바퀴마다 조금씩 빨라진다.
    /// </summary>
    public class MazeBoomField : MonoBehaviour
    {
        private const string CELL_CONTAINER_NAME = "폭발 칸";
        private const string GRID_CONTAINER_NAME = "격자";
        // 칸 상태 배열에서 경고나 폭발이 없는 칸의 값
        private const float NONE = -1f;

        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("미로를 그리는 카메라. 격자선을 화면에서 최소 몇 픽셀 굵기로 그릴지 계산하는 데 쓴다")]
        [SerializeField] private Camera _camera;
        [Tooltip("칸, 벽, 동공 자리를 정하는 사각 미로")]
        [SerializeField] private BoomSquareMaze _square;

        [Header("미로 선택")]
        [Tooltip("넣으면 손님 설정과 상관없이 이 미로로 시작한다. 레벨을 확인할 때 쓴다. 비우면 지금 손님의 폭발 미로를 쓴다")]
        [SerializeField] private BoomMazeLayout _testLayout;
        [Tooltip("Play 중 [ ] 키로 차례로 바꿔 볼 미로 목록. 바꾸면 시험할 미로가 되고 처음부터 시작한다")]
        [SerializeField] private List<BoomMazeLayout> _testLayouts = new List<BoomMazeLayout>();
        [Tooltip("공용 문구 파일에 msg.boom_layout이 없을 때 쓰는 글. {name} = 미로 에셋 이름")]
        [SerializeField, TextArea(1, 2)] private string _layoutMessage = "미로: {name}";
        [Tooltip("공용 문구 파일에 msg.boom_no_layout이 없을 때 쓰는 글")]
        [SerializeField, TextArea(1, 2)] private string _noLayoutMessage = "폭발 미로 에셋이 없다.";

        [Header("문 비추기")]
        [Tooltip("켜면 대화로 연 문이 열릴 때, 대화가 끝난 뒤 화면이 그 문으로 다가가 열리는 모습을 보여 주고 돌아온다")]
        [SerializeField] private bool _focusGates;
        [Tooltip("문을 비출 때의 카메라 크기(직교 크기). 작을수록 크게 확대된다")]
        [SerializeField, Min(0.1f)] private float _focusSize = 2.5f;
        [Tooltip("문으로 다가가는 시간, 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _focusMoveSeconds = 0.5f;
        [Tooltip("문이 열리는 동안 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _focusHoldSeconds = 1f;

        [Header("단서")]
        [Tooltip("켜면 단서 대화에서 그 단서 장면의 플래그를 하나도 켜지 못했을 때(오답) 단서가 칸에 다시 나타난다. 그 칸을 벗어났다가 다시 밟으면 또 고를 수 있다")]
        [SerializeField] private bool _retryWrongClues;

        [Header("문 앞 대화")]
        [Tooltip("켜면 단서를 밟아도 대화가 열리지 않고 단서 글이 배경에 떠다닌다. 시선이 닫힌 문과 맞닿은 칸에 들어가면 그 문의 대화가 열린다")]
        [SerializeField] private bool _gateTalk;
        [Tooltip("문 번호 순서대로, 그 문 앞에서 열 대화 장면 이름(대사 CSV의 id). 비어 있는 문은 대화를 열지 않는다")]
        [SerializeField] private List<string> _gateTalkScenes = new List<string>();
        [Tooltip("주운 단서 글을 배경에 띄우는 컴포넌트")]
        [SerializeField] private ClueDrift _clueDrift;

        [Header("진행")]
        [Tooltip("켜면 폭발 미로를 쓰는 동안 눈이 깜빡이지 않아 미로가 돌지 않는다")]
        [SerializeField] private bool _pauseBlink = true;

        [Header("이동")]
        [Tooltip("폭발 미로를 쓰는 동안의 칸 단위 이동 설정. 디렉터 Inspector의 같은 설정 대신 이 값을 쓴다")]
        [SerializeField] private GridMoveSettings _move = new GridMoveSettings(true, GridControl.Screen);
        [Tooltip("순서표가 한 바퀴 끝난 뒤 다시 돌기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _loopGapSeconds = 1f;
        [Tooltip("한 바퀴 돌 때마다 더해지는 배속")]
        [SerializeField, Min(0f)] private float _speedUpPerLoop = 0.1f;
        [Tooltip("가장 빠를 때의 배속")]
        [SerializeField, Min(1f)] private float _maxSpeed = 1.6f;
        [Tooltip("폭발 순서표. 시작 시각은 한 바퀴 안에서의 시각이다")]
        [SerializeField] private List<BoomWave> _waves = CreateDefaultWaves();

        [Header("난이도 단계")]
        [Tooltip("문을 하나 열 때마다 다음 단계로 오른다. 처음(외각)은 0번이고, 목록 끝에서 멈춘다")]
        [SerializeField] private List<BoomStage> _stages = new List<BoomStage> { new BoomStage(0.6f, 0.5f), new BoomStage(0.8f, 0.75f) };
        [Tooltip("공용 문구 파일에 msg.boom_stage_up이 없을 때 쓰는 글. 단계가 오를 때 문 열림 안내 아래에 붙는다")]
        [SerializeField, TextArea(1, 2)] private string _stageUpMessage = "폭발이 거세진다.";

        [Header("휩쓸림")]
        [Tooltip("켜면 가장 최근에 밟은 안전지대로 돌아간다. 끄면 언제나 시작 칸으로 돌아간다")]
        [SerializeField] private bool _respawnAtLastSafe = true;
        [Tooltip("돌아간 뒤 다시 휩쓸리지 않는 시간(초)")]
        [SerializeField, Min(0f)] private float _hitGraceSeconds = 1f;
        [Tooltip("공용 문구 파일에 msg.boom_hit가 없을 때 쓰는 글. {hits} = 휩쓸린 횟수")]
        [SerializeField, TextArea(1, 2)] private string _hitMessage = "폭발에 휩쓸렸다. ({hits}번째)";

        [Header("안전지대")]
        // 안전지대 칸은 이 오브젝트 아래의 BoomSafeZone 오브젝트로 놓는다. 씬 뷰에서 끌어 옮긴다.
        [Tooltip("켜면 휩쓸렸을 때 돌아가는 칸(시작 칸 또는 마지막 안전지대)도 터지지 않는다")]
        [SerializeField] private bool _checkpointSafe = true;
        [Tooltip("안전지대 칸의 색")]
        [SerializeField] private Color _safeColor = new Color(0.35f, 0.95f, 0.75f, 0.22f);

        [Header("그림")]
        [Tooltip("경고가 막 뜰 때의 색. 검은 홍채 위에서 겨우 보이는 어두운 붉은빛으로 시작한다")]
        [SerializeField] private Color _warnColor = new Color(0.35f, 0.08f, 0.05f, 0.1f);
        [Tooltip("터지기 직전의 경고 색. 미로가 덮여 보이지 않도록 짙은 붉은빛까지만 올린다")]
        [SerializeField] private Color _warnEndColor = new Color(0.6f, 0.12f, 0.06f, 0.45f);
        [Tooltip("경고 색이 바뀌는 빠르기 곡선. 1이면 고르게, 클수록 처음엔 천천히 달아오르다 터지기 직전에 확 밝아진다")]
        [SerializeField, Range(1f, 4f)] private float _warnEase = 2f;
        [Tooltip("터지는 순간의 색")]
        [SerializeField] private Color _burstColor = new Color(1f, 0.62f, 0.18f, 1f);
        [Tooltip("터진 뒤 가라앉으며 바뀌는 색. 투명도 0이면 검은 배경으로 꺼지듯 사라진다")]
        [SerializeField] private Color _burstEndColor = new Color(0.9f, 0.1f, 0.05f, 0f);
        [Tooltip("터지는 순간 칸이 부풀어 오르는 배율. 칸 폭을 넘지 않는다")]
        [SerializeField, Min(1f)] private float _popScale = 1.16f;
        [Tooltip("폭발 시간 중 부풀었다 돌아오는 앞부분의 비율. 나머지 동안 색이 가라앉는다")]
        [SerializeField, Range(0.05f, 1f)] private float _popPortion = 0.35f;
        [Tooltip("칸 폭 대비 채우는 비율")]
        [SerializeField, Range(0.1f, 1f)] private float _fillScale = 0.86f;
        [Tooltip("칸 그림의 정렬 순서. 격자선과 벽(5)보다 낮게 두어 칸 위로 격자와 벽이 보이게 한다")]
        [SerializeField] private int _sortingOrder = 3;

        [Header("격자")]
        [Tooltip("켜면 들여다보는 동안 칸을 나누는 격자선을 그린다")]
        [SerializeField] private bool _showGrid = true;
        [Tooltip("격자선 색. 흰 벽보다 훨씬 어두운 반투명 회색으로 두어 벽이 먼저 보이게 한다")]
        [SerializeField] private Color _gridColor = new Color(0.5f, 0.5f, 0.5f, 0.22f);
        [Tooltip("격자선 굵기. 픽셀 카메라에서 한 픽셀(이 씬은 약 0.05)보다 가늘면 끊기거나 사라진다")]
        [SerializeField, Min(0.001f)] private float _gridWidth = 0.03f;
        [Tooltip("격자선이 화면에서 적어도 이 픽셀 수만큼 굵게 보이도록 한다. 굵기는 늘 픽셀 정수배로 맞춘다. 벽(약 1픽셀)보다 덜 보이도록 1로 둔다")]
        [SerializeField, Min(1)] private int _gridMinPixels = 1;
        [Tooltip("격자선의 정렬 순서. 칸 그림보다 높고 벽(5)보다 낮게 두어, 칸이 터져도 격자가 보이고 벽은 격자 위에 보인다")]
        [SerializeField] private int _gridSortingOrder = 4;

        private LineRenderer[,] _cells;
        private int _cellsKey = int.MinValue;
        private float _cellWidth;
        // 칸마다 경고 진행(0~1)과 폭발 뒤 남은 비율(1~0). 없으면 NONE이다.
        private float[,] _warn;
        // 칸 경계의 가로선과 세로선
        private readonly List<LineRenderer> _gridLines = new List<LineRenderer>();
        private float[,] _burst;
        // 칸마다 앞 프레임에 터져 있었는지와, 이번 프레임에 막 터졌는지. 막 터진 칸에서만 휩쓸린다.
        private bool[,] _wasBursting;
        private bool[,] _justBurst;
        private bool _running;
        private float _time;
        private int _loop;
        private float _graceT;
        private int _hits;
        private Vector2Int _checkpoint;
        // 지금 난이도 단계(_stages 번호)
        private int _stage;
        // 칸마다 안전지대 오브젝트가 놓였는지. 매 프레임 다시 모아 Play 중에 옮겨도 바로 반영한다.
        private bool[,] _safeMap;
        // 다음 판을 시작할 때 미로 이름을 알릴지
        private bool _announceLayout;
        // 비추고 있는 문 번호(아니면 -1), 경과 시간, 문을 열었는지, 비추기 전 카메라 값과 다가갈 위치, 비추기 전 입력 상태
        private int _focusGate = -1;
        private float _focusT;
        private bool _focusOpened;
        private Vector3 _focusFromPos;
        private float _focusFromSize;
        private Vector3 _focusToPos;
        private bool _focusInputWas;
        // 지금 대화 중인 단서와 그 칸, 다시 줍지 않을 칸(시선이 벗어나면 풀린다)
        private MemoryFragment _talkClue;
        private Vector2Int _talkClueCell;
        private bool _hasBlockedCell;
        private Vector2Int _blockedCell;
        // 단서 Flag ID로 찾은 손님의 파편
        private readonly Dictionary<string, MemoryFragment> _clueFragments = new Dictionary<string, MemoryFragment>();

        /// <summary>이번 판에서 휩쓸린 횟수</summary>
        public int Hits => _hits;

        private IrisMaze Maze => _director.Maze;
        private BoomStage Stage => _stages.Count > 0 ? _stages[Mathf.Clamp(_stage, 0, _stages.Count - 1)] : null;

        // 깜빡임, 읽기, 회상, 단서 대화, 문 비추기, 창, 탈출 뒤에는 무늬 시간이 멈춘다.
        private bool IsPaused => _focusGate >= 0 || !_director.AcceptInput || _director.IsReading || _director.IsBlinking
                                 || _director.CurrentMode != EyeMazeDirector.Mode.Gaze
                                 || FlashbackPlayer.IsPlaying || DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput;

        void Update()
        {
            _director.BlinkPaused = _pauseBlink;
            _director.GridOverride = _move;
            _director.SquareGrid = _square;
            _square.PixelSize = LocalPerPixel();
            _square.CaseGateFlags = _director.ActiveCase != null ? _director.ActiveCase.GateFlags : null;
            HandleLayoutKeys();
            // 단서 대화와 엔딩 중에는 판을 끝내지 않고 멈춰 둔다. 대화를 닫으면 그 자리에서 이어 간다.
            if (_director.CurrentMode == EyeMazeDirector.Mode.Talk && !_director.InClueTalk)
            {
                if (_running) StopRun();
                return;
            }
            if (!_running) BeginRun();

            CollectSafeZones();
            TrackCheckpoint();
            if (_talkClue != null && !_director.InClueTalk) FinishClueTalk();
            if (_hasBlockedCell && CursorCell() != _blockedCell) _hasBlockedCell = false;
            if (_square.UsesClues) UpdateClues();
            if (!IsPaused) TakeShard();
            if (_gateTalk && !IsPaused) TryGateTalk();
            if (_focusGate >= 0) TickGateFocus();
            else if (_square.UsesGateFlags && !IsPaused) OpenFlaggedGate();
            if (!IsPaused) Advance(Time.deltaTime);
            EvaluateCells();
            DrawCells();
            DrawGrid();
            if (!IsPaused) CheckHit();
        }

        void OnDisable()
        {
            // 씬을 닫는 중이면 디렉터가 먼저 사라질 수 있다.
            if (_director != null)
            {
                _director.BlinkPaused = false;
                _director.GridOverride = null;
                _director.SquareGrid = null;
            }
            if (_running) StopRun();
        }

        /// <summary>
        /// 기본 폭발 순서표를 만든다. 체크 무늬, 대각선 줄 무늬, 흩뿌림, 빠른 체크 무늬 순서로 이어진다.
        /// 입력값은 없으며, 새 무늬 목록을 반환한다.
        /// </summary>
        private static List<BoomWave> CreateDefaultWaves()
        {
            return new List<BoomWave>
            {
                new BoomWave("체크 무늬", BoomShape.Checker, 1f, 4, 1.8f, 1.4f, 0.4f),
                new BoomWave("대각선 줄 무늬", BoomShape.Diagonal, 8.6f, 8, 0.55f, 1.2f, 0.4f, stripeGap: 3, stripeStep: 1),
                new BoomWave("흩뿌림", BoomShape.Scatter, 14.6f, 4, 1.5f, 1.4f, 0.4f, density: 0.3f, seed: 1),
                new BoomWave("빠른 체크 무늬", BoomShape.Checker, 21.3f, 6, 1.2f, 1f, 0.35f)
            };
        }

        /// <summary>
        /// 들여다보기가 시작될 때 사각 미로를 만들고 단서마다 짝 문을 정한 뒤 순서표를 처음부터 돌린다. 시선을 시작 칸에 놓고 그 칸을 돌아갈 칸으로 정한다.
        /// 사각 미로의 시작 칸을 사용하며, _running, _time, _loop, _hits, _graceT, 돌아갈 칸, 시선 위치와 칸 그림을 바꾼다.
        /// </summary>
        private void BeginRun()
        {
            _running = true;
            _time = 0f;
            _loop = 0;
            _hits = 0;
            _graceT = 0f;
            _stage = 0;
            _talkClue = null;
            _hasBlockedCell = false;
            BoomMazeLayout layout = CurrentLayout();
            if (!_square.Load(layout)) _director.Message = Strings.Get("msg.boom_no_layout", _noLayoutMessage);
            else
            {
                PairCluesWithGates();
                if (_announceLayout) _director.Message = Strings.Get("msg.boom_layout", _layoutMessage, ("name", layout.name));
            }
            _announceLayout = false;
            _square.Active = true;
            SetCheckpoint(_square.StartCell);
            _director.WarpGazeTo(_square.CellCenterMaze(_square.StartCell), false);
            EnsureCells();
        }

        /// <summary>
        /// 들여다보기가 끝나면 순서표를 멈추고 칸 그림을 모두 숨긴다. 문을 비추던 중이면 카메라와 입력을 되돌린다.
        /// 비추기 전 카메라 값을 사용하며, _running, 칸 그림의 표시 상태, 카메라, 디렉터 입력, _focusGate를 바꾼다.
        /// </summary>
        private void StopRun()
        {
            _running = false;
            // 문을 비추던 중이면 카메라와 입력을 바로 되돌린다.
            if (_focusGate >= 0)
            {
                _camera.transform.position = _focusFromPos;
                _camera.orthographicSize = _focusFromSize;
                _director.AcceptInput = _focusInputWas;
                _focusGate = -1;
            }
            _square.Active = false;
            if (_cells == null) return;
            foreach (LineRenderer lr in _cells) if (lr != null) lr.enabled = false;
            foreach (LineRenderer lr in _gridLines) if (lr != null) lr.enabled = false;
        }

        /// <summary>
        /// 단서마다 짝 문을 찾아 사각 미로에 넘긴다. 어떤 선택지가 문 플래그(a|b로 묶었으면 그 중 하나)를 켜면, 그 선택지의 조건에 든 단서와 그 선택지가 있는 장면(단서 장면), 같은 장면의 다른 선택지 조건에 든 단서가 그 문의 짝이다.
        /// 여러 문에 쓰이는 단서는 바깥 문을 짝으로 한다. 손님 대사 파일, 사각 미로의 문 플래그와 단서 목록을 사용하며, 사각 미로의 단서 짝 문을 바꾼다.
        /// </summary>
        private void PairCluesWithGates()
        {
            IReadOnlyList<string> gateFlags = _square.GateFlags;
            var gateOf = new Dictionary<string, int>();
            void Pair(string clue, int gate)
            {
                if (!gateOf.TryGetValue(clue, out int old) || gate < old) gateOf[clue] = gate;
            }
            DialogueScript script = _director.Script;
            if (script != null)
                foreach (DialogueScript.Node node in script.Nodes)
                {
                    int nodeGate = -1;
                    foreach (DialogueScript.Choice choice in node.Choices)
                        foreach (string set in choice.Set)
                        {
                            int gate = GateOfFlag(gateFlags, set);
                            if (gate < 0) continue;
                            if (nodeGate < 0 || gate < nodeGate) nodeGate = gate;
                            Pair(node.Id, gate);
                            foreach (string need in choice.Need) Pair(need, gate);
                        }
                    if (nodeGate < 0) continue;
                    // 문을 여는 장면(문 앞 대화)의 다른 선택지에 쓰인 단서도 그 문의 짝이다.
                    foreach (DialogueScript.Choice choice in node.Choices)
                        foreach (string need in choice.Need) Pair(need, nodeGate);
                }
            for (int i = 0; i < _square.ClueCount; i++)
                _square.SetClueGate(i, gateOf.TryGetValue(_square.ClueFlag(i), out int pair) ? pair : -1);
        }

        /// <summary>
        /// 플래그가 들어 있는 문 플래그 칸(a|b 묶음 포함)의 문 번호를 찾는다.
        /// gateFlags와 flag를 사용하며, 문 번호 또는 없으면 -1을 반환한다.
        /// </summary>
        private static int GateOfFlag(IReadOnlyList<string> gateFlags, string flag)
        {
            for (int i = 0; i < gateFlags.Count; i++)
                if (Array.IndexOf(BoomSquareMaze.GateFlagParts(gateFlags[i]), flag) >= 0) return i;
            return -1;
        }

        /// <summary>
        /// 휩쓸렸을 때 돌아갈 칸을 정한다.
        /// cell(열, 행)을 사용하며, _checkpoint를 바꾼다.
        /// </summary>
        private void SetCheckpoint(Vector2Int cell) => _checkpoint = cell;

        /// <summary>
        /// 지금 시선이 있는 사각 미로 칸을 계산한다.
        /// 시선 위치를 사용하며, 칸(열, 행)을 반환한다.
        /// </summary>
        private Vector2Int CursorCell() => _square.CellAtMaze(_director.Cursor.LocalPos);

        /// <summary>
        /// 시선이 안전지대 칸에 서면 그 칸을 돌아갈 칸으로 정한다. _respawnAtLastSafe가 꺼져 있으면 시작 칸을 유지한다.
        /// 시선 위치와 안전지대 배치를 사용하며, 돌아갈 칸을 바꾼다.
        /// </summary>
        private void TrackCheckpoint()
        {
            if (!_respawnAtLastSafe || _director.InAbyss) return;
            Vector2Int cell = CursorCell();
            if (IsSafeZone(cell)) SetCheckpoint(cell);
        }

        /// <summary>
        /// 무늬 시간을 배속(바퀴 배속에 난이도 단계 빠르기를 곱한 값)만큼 진행하고, 한 바퀴가 끝나면 처음으로 돌리며 바퀴 수를 올린다. 휩쓸림 유예 시간도 줄인다.
        /// dt, _loop, _speedUpPerLoop, _maxSpeed, 순서표 길이를 사용하며, _time, _loop, _graceT를 바꾼다.
        /// </summary>
        private void Advance(float dt)
        {
            float speed = Mathf.Min(_maxSpeed, 1f + _loop * _speedUpPerLoop);
            if (Stage != null) speed *= Stage.Speed;
            _time += dt * speed;
            float length = LoopLength();
            if (length > 0f && _time >= length)
            {
                _time -= length;
                _loop++;
            }
            if (_graceT > 0f) _graceT -= dt;
        }

        /// <summary>
        /// 순서표 한 바퀴의 길이를 계산한다. 가장 늦게 끝나는 무늬에 쉬는 시간을 더한다.
        /// _waves와 _loopGapSeconds를 사용하며, 초 단위 길이를 반환한다.
        /// </summary>
        private float LoopLength()
        {
            float end = 0f;
            foreach (BoomWave w in _waves) if (w != null) end = Mathf.Max(end, w.End);
            return end > 0f ? end + _loopGapSeconds : 0f;
        }

        /// <summary>
        /// 지금 무늬 시간에서 칸마다 경고 진행과 폭발 뒤 남은 비율을 계산한다. 여러 무늬가 겹치면 큰 값을 쓴다.
        /// 난이도 단계의 터지는 칸 비율만큼만 터뜨린다.
        /// _time, _waves, 난이도 단계, 사각 미로의 칸 수를 사용하며, _warn과 _burst를 바꾼다. 동공 자리와 원 밖의 칸은 터지지 않는다.
        /// </summary>
        private void EvaluateCells()
        {
            int columns = _square.Columns;
            int rows = _square.Rows;
            for (int x = 0; x < columns; x++)
                for (int y = 0; y < rows; y++) { _warn[x, y] = NONE; _burst[x, y] = NONE; }

            float ratio = Stage != null ? Stage.CellRatio : 1f;
            for (int i = 0; i < _waves.Count; i++)
            {
                BoomWave w = _waves[i];
                if (w == null) continue;
                for (int k = 0; k < w.Repeat; k++)
                {
                    float local = _time - (w.Start + k * w.Interval);
                    if (local < 0f || local >= w.WarnSeconds + w.BurstSeconds) continue;
                    bool bursting = local >= w.WarnSeconds;
                    // 경고는 0에서 1로 차오르고, 폭발은 1에서 0으로 가라앉는다.
                    float value = bursting ? 1f - (local - w.WarnSeconds) / w.BurstSeconds : local / w.WarnSeconds;
                    float[,] target = bursting ? _burst : _warn;
                    for (int x = 0; x < columns; x++)
                    {
                        for (int y = 0; y < rows; y++)
                        {
                            var cell = new Vector2Int(x, y);
                            // 사각 미로의 조각 칸과 문 양쪽 칸은 안전지대로 칠하지 않지만 터지지도 않는다.
                            if (!_square.IsMazeCell(cell) || IsSafe(cell) || _square.IsProtected(cell) || !w.Covers(x, y, k)) continue;
                            // 난이도 단계 비율만큼만 터지고, 빠지는 칸은 반복마다 다시 뽑는다.
                            if (ratio < 1f && Hash01(x, y, k, i) >= ratio) continue;
                            if (value > target[x, y]) target[x, y] = value;
                        }
                    }
                }
            }
            MarkJustBurst();
        }

        /// <summary>
        /// 앞 프레임에는 터져 있지 않다가 이번 프레임에 터진 칸을 표시한다. 무늬 시간이 멈춘 동안에는 새로 터지는 칸이 없다.
        /// _burst와 _wasBursting을 사용하며, _justBurst와 _wasBursting을 바꾼다.
        /// </summary>
        private void MarkJustBurst()
        {
            for (int x = 0; x < _square.Columns; x++)
            {
                for (int y = 0; y < _square.Rows; y++)
                {
                    bool bursting = _burst[x, y] >= 0f;
                    _justBurst[x, y] = bursting && !_wasBursting[x, y];
                    _wasBursting[x, y] = bursting;
                }
            }
        }

        /// <summary>
        /// 칸 상태에 맞춰 칸 그림을 켜고 색을 칠한다. 폭발이 경고보다 먼저 보인다.
        /// _warn, _burst, 그림 색 설정, 미로의 모드 투명도를 사용하며, 칸 LineRenderer의 표시 상태와 색을 바꾼다.
        /// </summary>
        private void DrawCells()
        {
            float modeAlpha = Maze.WallAlpha;
            for (int x = 0; x < _square.Columns; x++)
            {
                for (int y = 0; y < _square.Rows; y++)
                {
                    LineRenderer lr = _cells[x, y];
                    if (lr == null) continue;
                    float burst = _burst[x, y];
                    float warn = _warn[x, y];
                    bool safe = IsSafe(new Vector2Int(x, y));
                    if (burst < 0f && warn < 0f && !safe) { if (lr.enabled) lr.enabled = false; continue; }

                    Color c;
                    float scale = 1f;
                    if (safe) c = _safeColor;
                    else if (burst >= 0f)
                    {
                        // 앞부분에 하얗게 부풀었다 돌아오고, 나머지 동안 불씨 색으로 꺼지듯 가라앉는다.
                        float p = 1f - burst;
                        if (p < _popPortion)
                        {
                            c = _burstColor;
                            scale = 1f + (_popScale - 1f) * Mathf.Sin(p / _popPortion * Mathf.PI);
                        }
                        else c = Color.Lerp(_burstColor, _burstEndColor, (p - _popPortion) / Mathf.Max(0.01f, 1f - _popPortion));
                    }
                    else
                    {
                        // 깜빡이지 않고 어두운 불씨에서 금빛으로 천천히 달아오른다.
                        c = Color.Lerp(_warnColor, _warnEndColor, Mathf.Pow(warn, _warnEase));
                    }
                    c.a *= modeAlpha;
                    Shapes.SetColor(lr, c);
                    // 부풀어도 칸 폭을 넘지 않아 옆 칸을 덮지 않는다.
                    float size = Mathf.Min(_cellWidth * scale, _square.CellSize);
                    Shapes.SetFilledRect(lr, size, size);
                    if (!lr.enabled) lr.enabled = true;
                }
            }
        }

        /// <summary>
        /// 격자선을 켜고 끄고, 미로의 모드 투명도를 곱한 격자 색으로 칠한다.
        /// _showGrid, _gridColor, 미로의 모드 투명도를 사용하며, 격자 LineRenderer의 표시 상태와 색을 바꾼다.
        /// </summary>
        private void DrawGrid()
        {
            Color c = _gridColor;
            c.a *= Maze.WallAlpha;
            float width = GridLineWidth();
            foreach (LineRenderer lr in _gridLines)
            {
                if (lr.enabled != _showGrid) lr.enabled = _showGrid;
                if (!_showGrid) continue;
                Shapes.SetColor(lr, c);
                lr.widthMultiplier = width;
            }
        }

        /// <summary>
        /// 격자선 굵기를 계산한다. 카메라가 그리는 화면(픽셀 카메라면 낮은 해상도 텍스처)에서 한 픽셀이 미로 기준으로 얼마인지 구해,
        /// _gridMinPixels픽셀보다 가늘지 않게 하고 픽셀 정수배로 맞춘다.
        /// _gridWidth, _gridMinPixels, _camera의 직교 크기와 그리는 높이, 미로의 크기 배율을 사용하며, 미로 기준 굵기를 반환한다.
        /// </summary>
        private float GridLineWidth()
        {
            float localPerPixel = LocalPerPixel();
            // 픽셀 정수배로 맞춰 화면 크기나 확대가 바뀌어도 선마다 굵기가 덜 들쭉날쭉하게 한다.
            int px = Mathf.Max(_gridMinPixels, Mathf.RoundToInt(_gridWidth / localPerPixel));
            return px * localPerPixel;
        }

        /// <summary>
        /// 카메라가 그리는 화면(픽셀 카메라면 낮은 해상도 텍스처)에서 한 픽셀이 미로 기준으로 얼마인지 계산한다. 격자선과 사각 미로 벽 굵기를 픽셀에 맞추는 데 쓴다.
        /// _camera의 직교 크기와 그리는 높이, 미로의 크기 배율을 사용하며, 미로 기준 길이를 반환한다.
        /// </summary>
        private float LocalPerPixel()
        {
            int pixels = _camera.targetTexture != null ? _camera.targetTexture.height : _camera.pixelHeight;
            float worldPerPixel = 2f * _camera.orthographicSize / Mathf.Max(1, pixels);
            return worldPerPixel / Mathf.Max(1e-4f, Mathf.Abs(Maze.transform.lossyScale.y));
        }

        /// <summary>
        /// 칸이 터지지 않는 칸인지 판단한다. 안전지대이거나, _checkpointSafe가 켜져 있으면 돌아갈 칸도 포함한다.
        /// cell(열, 행)과 돌아갈 칸을 사용하며, 터지지 않으면 true를 반환한다.
        /// </summary>
        private bool IsSafe(Vector2Int cell)
        {
            if (_checkpointSafe && cell == _checkpoint) return true;
            return IsSafeZone(cell);
        }

        /// <summary>
        /// 칸에 안전지대 오브젝트가 놓였는지 판단한다.
        /// cell(열, 행)과 _safeMap을 사용하며, 안전지대면 true를 반환한다.
        /// </summary>
        private bool IsSafeZone(Vector2Int cell) => _safeMap[cell.x, cell.y];

        /// <summary>
        /// 이 오브젝트 아래의 켜진 안전지대 오브젝트를 모아 칸마다 안전지대인지 기록한다.
        /// 자식 BoomSafeZone의 열과 행을 사용하며, _safeMap을 바꾼다.
        /// </summary>
        private void CollectSafeZones()
        {
            Array.Clear(_safeMap, 0, _safeMap.Length);
            // 미로 에셋을 불러왔으면 에셋의 안전지대를 쓴다.
            if (_square.Layout != null)
            {
                foreach (Vector2Int c in _square.Layout.SafeCells)
                    if (_square.InBounds(c)) _safeMap[c.x, c.y] = true;
                return;
            }
            foreach (BoomSafeZone z in GetComponentsInChildren<BoomSafeZone>())
                _safeMap[Mathf.Clamp(z.Cell.x, 0, _square.Columns - 1), Mathf.Clamp(z.Cell.y, 0, _square.Rows - 1)] = true;
        }

        /// <summary>
        /// 시선이 있는 칸이 이번 프레임에 막 터졌으면 휩쓸림을 처리한다. 터진 뒤 불꽃이 남은 칸에서는 휩쓸리지 않는다. 유예 중이거나 동공 안이면 넘어간다.
        /// 시선 위치, _justBurst, _graceT를 사용하며, 휩쓸리면 Hit을 부른다.
        /// </summary>
        private void CheckHit()
        {
            if (_graceT > 0f || _director.InAbyss) return;
            Vector2Int cell = CursorCell();
            if (_justBurst[cell.x, cell.y]) Hit();
        }

        /// <summary>
        /// 휩쓸린 횟수를 올리고 시선을 돌아갈 칸으로 돌려보낸 뒤 안내를 띄운다.
        /// 돌아갈 칸, _hitGraceSeconds, _hitMessage를 사용하며, _hits, _graceT, 시선 위치, 디렉터 문구를 바꾼다.
        /// </summary>
        private void Hit()
        {
            _hits++;
            _graceT = _hitGraceSeconds;
            _director.WarpGazeTo(_square.CellCenterMaze(_checkpoint), true);
            _director.Message = Strings.Get("msg.boom_hit", _hitMessage, ("hits", _hits));
        }

        /// <summary>
        /// 칸마다 사각 그림을 만든다. 사각 미로 모양이 바뀌었으면 옛 그림을 지우고 다시 만든다. 미로 칸에만 만든다.
        /// 사각 미로의 칸 수와 크기, 선 재질과 _fillScale, _sortingOrder를 사용하며, _cells, _warn, _burst, _wasBursting, _justBurst, _safeMap과 자식 오브젝트를 바꾼다.
        /// </summary>
        private void EnsureCells()
        {
            int key = HashCode.Combine(_square.GeometryKey, _fillScale);
            if (_cells != null && key == _cellsKey) return;
            _cellsKey = key;

            Transform old = transform.Find(CELL_CONTAINER_NAME);
            if (old != null) Destroy(old.gameObject);
            Transform container = new GameObject(CELL_CONTAINER_NAME).transform;
            container.SetParent(transform, false);

            int columns = _square.Columns;
            int rows = _square.Rows;
            _cells = new LineRenderer[columns, rows];
            _warn = new float[columns, rows];
            _burst = new float[columns, rows];
            _wasBursting = new bool[columns, rows];
            _justBurst = new bool[columns, rows];
            _safeMap = new bool[columns, rows];
            // 이웃 칸과 붙지 않도록 칸보다 조금 작게 채운다.
            _cellWidth = _square.CellSize * _fillScale;
            for (int x = 0; x < columns; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!_square.IsMazeCell(cell)) continue;
                    var go = new GameObject($"칸 {x}-{y}");
                    go.transform.SetParent(container, false);
                    go.transform.localPosition = _square.CellCenterLocal(cell);
                    LineRenderer lr = Shapes.Ensure(go, Maze.LineMaterial, 0);
                    Shapes.SetFilledRect(lr, _cellWidth, _cellWidth);
                    lr.sortingOrder = _sortingOrder;
                    lr.enabled = false;
                    _cells[x, y] = lr;
                }
            }
            BuildGrid();
        }

        /// <summary>
        /// 칸 경계마다 곧은 세로선과 가로선을 만든다. 미로 칸에 닿는 경계만 그리고, 끊기지 않은 구간은 선 하나로 잇는다. 옛 격자는 지운다.
        /// 사각 미로의 칸 수와 크기, _gridWidth, _gridSortingOrder를 사용하며, _gridLines와 자식 오브젝트를 바꾼다.
        /// </summary>
        private void BuildGrid()
        {
            Transform old = transform.Find(GRID_CONTAINER_NAME);
            if (old != null) Destroy(old.gameObject);
            _gridLines.Clear();
            Transform container = new GameObject(GRID_CONTAINER_NAME).transform;
            container.SetParent(transform, false);

            int columns = _square.Columns;
            int rows = _square.Rows;
            float size = _square.CellSize;
            float left = -columns * 0.5f * size;
            float bottom = -rows * 0.5f * size;
            for (int x = 0; x <= columns; x++)
            {
                int runStart = -1;
                for (int y = 0; y <= rows; y++)
                {
                    bool drawn = y < rows && _square.HasEdgeV(x, y);
                    if (drawn && runStart < 0) runStart = y;
                    if (drawn || runStart < 0) continue;
                    float ex = left + x * size;
                    AddGridLine(container, $"세로 {x}-{runStart}", new Vector3(ex, bottom + runStart * size, 0f), new Vector3(ex, bottom + y * size, 0f));
                    runStart = -1;
                }
            }
            for (int y = 0; y <= rows; y++)
            {
                int runStart = -1;
                for (int x = 0; x <= columns; x++)
                {
                    bool drawn = x < columns && _square.HasEdgeH(x, y);
                    if (drawn && runStart < 0) runStart = x;
                    if (drawn || runStart < 0) continue;
                    float ey = bottom + y * size;
                    AddGridLine(container, $"가로 {y}-{runStart}", new Vector3(left + runStart * size, ey, 0f), new Vector3(left + x * size, ey, 0f));
                    runStart = -1;
                }
            }
        }

        /// <summary>
        /// 격자선 한 구간을 만든다.
        /// container, name, 양 끝 a와 b를 사용하며, 격자선을 만들어 _gridLines를 바꾼다.
        /// </summary>
        private void AddGridLine(Transform container, string name, Vector3 a, Vector3 b)
        {
            LineRenderer lr = MakeGridLine(container, name);
            Shapes.SetPoints(lr, new[] { a, b }, false);
        }

        /// <summary>
        /// 시선이 있는 칸에 아직 먹지 않은 조각이 있으면 먹고, 안쪽 문이 열렸다고 알린다. 동공 안에서는 넘어간다.
        /// 연 문 수만큼 난이도 단계를 올리고, 단계가 올랐으면 단계 오름 안내를 문 열림 안내 아래에 붙인다.
        /// 시선 칸과 사각 미로의 조각, 연 문 수, _stages를 사용하며, 조각과 문 상태, _stage, 디렉터 문구를 바꾼다.
        /// </summary>
        private void TakeShard()
        {
            if (_square.UsesClues) { TakeClue(); return; }
            if (_director.InAbyss || !_square.TryTakeShard(CursorCell())) return;
            string message = _square.GateOpenMessage;
            int stage = Mathf.Min(_square.OpenedGateCount, _stages.Count - 1);
            if (stage > _stage)
            {
                _stage = stage;
                message += "\n" + Strings.Get("msg.boom_stage_up", _stageUpMessage);
            }
            _director.Message = message;
        }

        /// <summary>
        /// 칸 하나가 난이도 단계에서 빠질지 정하는 뽑기 값을 계산한다. 같은 칸, 반복, 무늬면 언제나 같은 값이다.
        /// x, y(칸), repeat, wave(무늬 번호)를 사용하며, 0 이상 1 미만의 값을 반환한다.
        /// </summary>
        private static float Hash01(int x, int y, int repeat, int wave)
        {
            unchecked
            {
                uint h = (uint)x * 2654435761u + (uint)y * 2246822519u + (uint)repeat * 3266489917u + (uint)wave * 668265263u + 374761393u;
                h = (h ^ (h >> 15)) * 2246822519u;
                h = (h ^ (h >> 13)) * 3266489917u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        /// <summary>
        /// 격자선 하나를 만들어 목록에 넣는다. 처음에는 꺼 둔다.
        /// container, name, 미로의 선 재질, _gridWidth, _gridSortingOrder를 사용하며, 만든 LineRenderer를 반환하고 _gridLines를 바꾼다.
        /// </summary>
        private LineRenderer MakeGridLine(Transform container, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(container, false);
            LineRenderer lr = Shapes.Ensure(go, Maze.LineMaterial, 0);
            lr.widthMultiplier = _gridWidth;
            lr.sortingOrder = _gridSortingOrder;
            lr.enabled = false;
            _gridLines.Add(lr);
            return lr;
        }
    
        /// <summary>
        /// 단서마다 칸에 보일지 정해 사각 미로에 넘긴다. 아직 줍지 않았고, 뒤에 나타나는 단서면 앞 단서를 주웠을 때만 보인다.
        /// 사각 미로의 단서 목록과 손님 파편의 수집 상태, AppearAfter를 사용하며, 사각 미로의 단서 표시 상태를 바꾼다.
        /// </summary>
        private void UpdateClues()
        {
            for (int i = 0; i < _square.ClueCount; i++)
            {
                MemoryFragment f = ClueFragment(_square.ClueFlag(i));
                bool visible = f != null && !f.Collected && (string.IsNullOrEmpty(f.AppearAfter) || IsCollected(f.AppearAfter));
                _square.SetClueVisible(i, visible);
            }
        }

        /// <summary>
        /// 시선이 보이는 단서 칸에 내려앉아 있으면 그 단서를 줍게 한다. 걸음 중이거나 동공 안이면 넘어간다.
        /// 시선 칸, 사각 미로의 단서 칸, 손님 파편을 사용하며, 디렉터의 PickClue를 부른다.
        /// </summary>
        private void TakeClue()
        {
            if (_director.InAbyss || _director.IsGridStepping) return;
            Vector2Int cell = CursorCell();
            if (_hasBlockedCell && cell == _blockedCell) return;
            int index = _square.ClueAt(cell);
            if (index < 0) return;
            MemoryFragment f = ClueFragment(_square.ClueFlag(index));
            if (f == null || f.Collected) return;
            if (!string.IsNullOrEmpty(f.AppearAfter) && !IsCollected(f.AppearAfter)) return;
            if (_gateTalk)
            {
                // 단서는 대화 없이 줍고, 그 단서 글을 주운 칸에서 배경으로 띄운다.
                _director.CollectClue(f);
                _clueDrift.Show(f.Flag, ClueText(f), _camera.WorldToViewportPoint(_square.CellCenterWorld(cell)));
                return;
            }
            _director.PickClue(f);
            if (!_director.InClueTalk) return;
            _talkClue = f;
            _talkClueCell = cell;
        }

        /// <summary>
        /// 배경에 띄울 단서 글을 구한다. 대사 CSV에 단서 이름의 장면이 있으면 그 장면 설명을, 없으면 파편 제목을 쓴다.
        /// f와 손님 대사 파일을 사용하며, 단서 글을 반환한다.
        /// </summary>
        private string ClueText(MemoryFragment f)
        {
            DialogueScript.Node node = _director.Script != null ? _director.Script.Find(f.Flag) : null;
            return _director.Personalize(node != null && !string.IsNullOrEmpty(node.Situation) ? node.Situation : f.Title);
        }

        /// <summary>
        /// 시선이 닫힌 문과 맞닿은 칸에 내려앉아 있으면 그 문의 대화를 연다. 대화를 연 칸은 시선이 벗어날 때까지 다시 열지 않는다. 걸음 중이거나 동공 안이면 넘어간다.
        /// 시선 칸, 사각 미로의 닫힌 문, _gateTalkScenes를 사용하며, 디렉터의 대화 상태와 막은 칸을 바꾼다.
        /// </summary>
        private void TryGateTalk()
        {
            if (_director.InAbyss || _director.IsGridStepping || _director.CurrentMode != EyeMazeDirector.Mode.Gaze) return;
            Vector2Int cell = CursorCell();
            if (_hasBlockedCell && cell == _blockedCell) return;
            int gate = _square.ClosedGateAt(cell);
            if (gate < 0 || gate >= _gateTalkScenes.Count || string.IsNullOrEmpty(_gateTalkScenes[gate])) return;
            _director.StartSceneTalk(_gateTalkScenes[gate]);
            if (!_director.InClueTalk) return;
            _hasBlockedCell = true;
            _blockedCell = cell;
        }

        /// <summary>
        /// 단서 대화가 끝나면, 다시 나오기가 켜져 있고 그 단서 장면의 플래그를 하나도 켜지 못했을 때 단서를 줍지 않은 상태로 되돌린다.
        /// 되돌린 단서 칸은 시선이 벗어날 때까지 다시 줍지 않는다.
        /// _talkClue, _retryWrongClues, 손님 대사 파일, 플래그를 사용하며, 파편 수집 상태, _talkClue, 막은 칸을 바꾼다.
        /// </summary>
        private void FinishClueTalk()
        {
            MemoryFragment f = _talkClue;
            _talkClue = null;
            if (!_retryWrongClues || _director.CurrentMode != EyeMazeDirector.Mode.Gaze || IsClueSolved(f.Flag)) return;
            f.Collected = false;
            _hasBlockedCell = true;
            _blockedCell = _talkClueCell;
        }

        /// <summary>
        /// 단서 장면을 풀었는지 판단한다. 장면이 없거나 장면의 선택지가 켜는 플래그가 없으면 푼 것으로 본다. 아니면 그 플래그 중 하나라도 켜져 있어야 푼 것이다.
        /// flag(단서 장면 이름), 손님 대사 파일, 플래그를 사용하며, 풀었으면 true를 반환한다.
        /// </summary>
        private bool IsClueSolved(string flag)
        {
            DialogueScript.Node node = _director.Script != null ? _director.Script.Find(flag) : null;
            if (node == null) return true;
            bool anySet = false;
            foreach (DialogueScript.Choice choice in node.Choices)
                foreach (string set in choice.Set)
                {
                    anySet = true;
                    if (Flags.IsOn(set)) return true;
                }
            return !anySet;
        }

        /// <summary>
        /// 문 플래그가 켜진 닫힌 문이 있으면 연다. 문 비추기가 켜져 있으면 화면이 그 문으로 다가간 뒤 열고, 꺼져 있으면 바로 연다.
        /// 사각 미로의 열 문, _focusGates를 사용하며, 문 비추기 상태 또는 문 열림 상태와 안내를 바꾼다.
        /// </summary>
        private void OpenFlaggedGate()
        {
            int gate = _square.NextFlaggedGate();
            if (gate < 0) return;
            if (!_focusGates || _camera == null) { OpenAndAnnounce(gate); return; }
            _focusGate = gate;
            _focusT = 0f;
            _focusFromPos = _camera.transform.position;
            _focusFromSize = _camera.orthographicSize;
            Vector3 target = _square.GateCenterWorld(gate);
            _focusToPos = new Vector3(target.x, target.y, _focusFromPos.z);
            _focusOpened = false;
            _focusInputWas = _director.AcceptInput;
            _director.AcceptInput = false;
        }

        /// <summary>
        /// 문을 열고 문 열림 안내를 띄우며, 열린 문 수로 난이도 단계를 올린다.
        /// gate, 사각 미로의 열린 문 수, _stages를 사용하며, 문 상태, _stage, 디렉터 문구를 바꾼다.
        /// </summary>
        private void OpenAndAnnounce(int gate)
        {
            _square.OpenGate(gate);
            string message = _square.GateOpenMessage;
            int stage = Mathf.Min(_square.OpenedGateCount, _stages.Count - 1);
            if (stage > _stage)
            {
                _stage = stage;
                message += "\n" + Strings.Get("msg.boom_stage_up", _stageUpMessage);
            }
            _director.Message = message;
        }

        /// <summary>
        /// 문 비추기를 한 프레임 진행한다. 화면이 문으로 다가가 확대되고, 다 다가가면 문을 열고 잠깐 머문 뒤 원래 위치와 크기로 돌아온다. 끝나면 입력을 되돌린다.
        /// 실제 경과 시간, _focusMoveSeconds, _focusHoldSeconds, _focusSize, 비추기 시작 때의 카메라 값을 사용하며, 카메라 위치와 크기, 문 상태, _focusGate, 디렉터 입력을 바꾼다.
        /// </summary>
        private void TickGateFocus()
        {
            _focusT += Time.unscaledDeltaTime;
            float move = Mathf.Max(0.01f, _focusMoveSeconds);
            float k;
            if (_focusT < move) k = Mathf.SmoothStep(0f, 1f, _focusT / move);
            else if (_focusT < move + _focusHoldSeconds) k = 1f;
            else k = 1f - Mathf.SmoothStep(0f, 1f, (_focusT - move - _focusHoldSeconds) / move);

            if (!_focusOpened && _focusT >= move)
            {
                _focusOpened = true;
                OpenAndAnnounce(_focusGate);
            }
            _camera.transform.position = Vector3.Lerp(_focusFromPos, _focusToPos, k);
            _camera.orthographicSize = Mathf.Lerp(_focusFromSize, _focusSize, k);
            if (_focusT < move * 2f + _focusHoldSeconds) return;

            // 원래 카메라 값으로 정확히 돌려놓고 입력을 되돌린다.
            _camera.transform.position = _focusFromPos;
            _camera.orthographicSize = _focusFromSize;
            _focusGate = -1;
            _director.AcceptInput = _focusInputWas;
        }

        /// <summary>
        /// 단서 Flag ID로 지금 손님의 파편을 찾는다. 한 번 찾은 파편은 기억해 둔다.
        /// flag와 디렉터의 지금 손님을 사용하며, 찾은 파편 또는 null을 반환하고 _clueFragments를 바꾼다.
        /// </summary>
        private MemoryFragment ClueFragment(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return null;
            if (_clueFragments.TryGetValue(flag, out MemoryFragment cached) && cached != null) return cached;
            if (_director.ActiveCase == null) return null;
            foreach (MemoryFragment f in _director.ActiveCase.Fragments())
            {
                if (f.Flag != flag) continue;
                _clueFragments[flag] = f;
                return f;
            }
            return null;
        }

        /// <summary>
        /// 그 Flag ID의 파편을 주웠는지 판단한다.
        /// flag와 손님 파편을 사용하며, 주웠으면 true를 반환한다.
        /// </summary>
        private bool IsCollected(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            return f != null && f.Collected;
        }
    
        /// <summary>
        /// 이번 판에 불러올 미로를 고른다. 시험할 미로가 있으면 그것을, 없으면 지금 손님의 폭발 미로를 쓴다.
        /// _testLayout과 디렉터의 지금 손님을 사용하며, 미로 에셋 또는 null을 반환한다.
        /// </summary>
        private BoomMazeLayout CurrentLayout()
        {
            if (_testLayout != null) return _testLayout;
            return _director.ActiveCase != null ? _director.ActiveCase.BoomMaze : null;
        }

        /// <summary>
        /// Play 중 [ ] 키로 넘겨 볼 미로 목록의 이전, 다음 미로를 시험할 미로로 정하고 처음부터 다시 시작한다. 바꾼 미로 이름은 다음 판을 시작할 때 알린다.
        /// 키 입력, _testLayouts, 지금 미로를 사용하며, _testLayout, _announceLayout, 디렉터의 진행 상태를 바꾼다.
        /// </summary>
        private void HandleLayoutKeys()
        {
            Keyboard kb = Keyboard.current;
            if (_testLayouts.Count == 0 || kb == null || !_director.AcceptInput || DialogueLog.BlocksInput) return;
            int step = kb.rightBracketKey.wasPressedThisFrame ? 1 : kb.leftBracketKey.wasPressedThisFrame ? -1 : 0;
            if (step == 0) return;
            int index = _testLayouts.IndexOf(CurrentLayout());
            index = index < 0 ? (step > 0 ? 0 : _testLayouts.Count - 1) : (index + step + _testLayouts.Count) % _testLayouts.Count;
            _testLayout = _testLayouts[index];
            _announceLayout = true;
            _director.ResetAll();
        }
    }
}
