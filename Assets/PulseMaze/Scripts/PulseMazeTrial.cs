using System;

using UnityEngine;

using UnityEngine.InputSystem;
using UnityEngine.UI;

using EyeMaze;

namespace PulseMaze
{
    /// <summary>
    /// 이진의 박동 미로 한 번의 방문을 진행한다. 홍채 미로(IrisMaze)가 만든 동그란 미로 위에서 자유 이동과 길 보정, 박동마다 미는 벽,
    /// 맞음과 세이브 포인트, 단서의 색 채우기 퍼즐, 행동 글과 대사, 반응 파도, 깜빡임 회전, 날아오는 벽과 파도타기 벽, 정점 뒤 동공과 끝 글을 차례로 잇는다.
    /// 플레이어는 기존 시선 점(GazeCursor), 단서는 기존 기억 조각(MemoryFragment)으로 보이고, 글은 대화 칸 하나에 보인다.
    /// </summary>
    public sealed class PulseMazeTrial : MonoBehaviour
    {
        private const float QUARTER_TURN = 90f;

        /// <summary>단서 하나의 자리 표시, 행동 글, 받아치는 대사, 퍼즐 목표색</summary>
        [Serializable]
        private sealed class Clue
        {
            [Tooltip("단서 자리를 알리는 기억 조각. 고리와 칸을 이 조각에서 읽는다")]
            [SerializeField] private MemoryFragment _marker;
            [Tooltip("단서를 얻었을 때의 행동 글 (임시 문구)")]
            [SerializeField, TextArea(1, 3)] private string _action;
            [Tooltip("행동 글 뒤 이진이 받아치는 대사 (임시 문구)")]
            [SerializeField, TextArea(1, 3)] private string _reply;
            [Tooltip("퍼즐 판 전체를 채울 목표색의 감정")]
            [SerializeField] private PulseEmotion _puzzleEmotion = PulseEmotion.Sad;

            public MemoryFragment Marker => _marker;
            public int Ring => _marker.Ring;
            public int Sector => _marker.Sector;
            public string Action => _action;
            public string Reply => _reply;
            public PulseEmotion PuzzleEmotion => _puzzleEmotion;

            /// <summary>
            /// 행동 글, 대사, 퍼즐 감정으로 단서를 만든다. 자리 표시는 Inspector에서 연결한다.
            /// action, reply, emotion을 사용하며, 단서의 설정값을 채운다.
            /// </summary>
            public Clue(string action, string reply, PulseEmotion emotion)
            {
                _action = action;
                _reply = reply;
                _puzzleEmotion = emotion;
            }
        }

        private enum Phase { Explore, Puzzle, Pain, Action, Reply, Reaction, Interlude, Recovery, Return, Pupil, Complete }

        // 퍼즐 실패 장면의 차례. 짧은 장면은 경련, 감기, 뜨기만 한다.
        private enum PainStep { Convulse, Squeeze, FigureIn, Narration, Line, FigureOut, FadeIn, Open }

        [Header("연결")]
        [SerializeField] private IrisMaze _maze;
        [SerializeField] private PulseMazeThreats _threats;
        [SerializeField] private PulseFloodPuzzle _puzzle;
        [SerializeField] private EyeVisual _eye;
        [Tooltip("플레이어 몸을 그리는 시선 점")]
        [SerializeField] private GazeCursor _cursor;
        [Tooltip("층 문과 동공 문 조건을 보는 상대")]
        [SerializeField] private Person _person;
        [SerializeField] private CoreFragment _core;
        [SerializeField] private AudioSource _heartbeat;
        [Tooltip("행동 글, 대사, 퍼즐 안내, 끝 글을 보여 주는 대화 칸과 양쪽 초상")]
        [SerializeField] private PulseDialogueView _dialogue;
        [Tooltip("미로 카메라 그림을 화면에 그리는 도트 화면. 퍼즐 실패 장면에서 눈과 퍼즐 창을 통째로 떨고 투명하게 한다")]
        [SerializeField] private Graphic _pixelView;
        [Tooltip("퍼즐 실패 장면에서 눈이 있던 자리에 나타나는 이진 모습")]
        [SerializeField] private CanvasGroup _painFigure;
        [Tooltip("이진 모습의 그림을 찡그림, 한 눈 가림, 평상시로 바꿀 Image")]
        [SerializeField] private Image _painFigureImage;
        [Tooltip("이진 모습 위에 겹쳐, 다음 그림을 서서히 드러내는 Image")]
        [SerializeField] private Image _painFigureNext;
        private PulseMazeLayout _layout;
        private Phase _phase;

        [Header("출발")]
        [Tooltip("출발 칸의 고리 (0 = 가장 바깥)")]
        [SerializeField, Min(0)] private int _startRing;
        [Tooltip("출발 칸 (반시계 방향 번호)")]
        [SerializeField, Min(0)] private int _startSector = 9;

        [Header("눈 표정")]
        [Tooltip("홍채 색조. 알파가 섞는 세기다. 기존 눈 미로의 시작 감정 표정과 같은 값이다")]
        [SerializeField] private Color _irisTint = new Color(0.5f, 0.52f, 0.58f, 0.3f);
        [Tooltip("평소 눈꺼풀이 내려온 정도 (0 = 다 뜸, 1 = 감음)")]
        [SerializeField, Range(0f, 1f)] private float _lidClosed;
        private float _blink;

        [Header("조작")]
        [Tooltip("이동 빠르기(칸/초). 칸은 고리 폭이다")]
        [SerializeField, Min(0.1f)] private float _speed = 4f;
        [Tooltip("몸 지름 (통로 폭 대비). 통로 폭은 고리 폭에서 벽 두께를 뺀 값이다")]
        [SerializeField, Range(0.1f, 0.5f)] private float _bodyWidth = 0.33f;
        [Tooltip("갈림길 입구로 당겨 주는 거리(칸)")]
        [SerializeField, Min(0f)] private float _assistDistance = 0.5f;
        private Vector2 _moveInput;
        private PlayerBody _body;
        // 처음 이동 키를 누르기 전에는 박동과 위협이 시작되지 않는다.
        private bool _begun;

        [Header("맞음과 세이브 포인트")]
        [Tooltip("이만큼 맞으면 마지막 세이브 포인트로 옮겨진다")]
        [SerializeField, Min(1)] private int _hitLimit = 3;
        [Tooltip("맞은 뒤 깜빡이며 맞지 않는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _hitProtection = 0.8f;
        [Tooltip("세이브 포인트로 옮겨진 뒤 그 둘레의 벽이 밀지 않고 파도가 시작하지 않는 시간(초)")]
        [SerializeField, Min(0f)] private float _returnProtection = 1f;
        [Tooltip("퍼즐 창이나 실패 대사가 닫힌 뒤 맞지 않는 시간(초)")]
        [SerializeField, Min(0f)] private float _puzzleProtection = 1f;
        [Tooltip("단서 칸과 세이브 포인트 둘레에서 위협이 쉬는 고리, 칸 수")]
        [SerializeField, Min(0)] private int _safeCellPadding = 1;
        [Tooltip("단서나 세이브 포인트 칸 한가운데에서 이 거리(칸) 안에 들면 닿은 것으로 친다")]
        [SerializeField, Min(0.05f)] private float _touchReach = 0.5f;
        private int _hits;
        private Vector2Int _savePoint;
        private bool _touchingSavePoint = true;
        private float _hitCooldown;
        private float _returnCooldown;

        [Header("맞음 표시와 먼지")]
        [Tooltip("맞은 횟수별 시선 점 투명도 배율 (0번째 = 안 맞음). 모자라면 마지막 값을 쓴다")]
        [SerializeField] private float[] _hitAlphas = { 1f, 0.65f, 0.35f };
        [Tooltip("마지막으로 맞은 뒤 시선 점이 먼지로 흩어지는 시간(초). 그 뒤 눈이 깜빡이며 세이브 포인트로 돌아간다")]
        [SerializeField, Min(0.05f)] private float _vanishSeconds = 0.5f;
        [Tooltip("마지막으로 맞았을 때 시선 점 자리에서 흩어지는 먼지")]
        [SerializeField] private PulseCursorDust _dust;
        private Phase _returnTo;
        private float _returnElapsed;
        private bool _returned;
        private Color _cursorColor;

        [Header("단서")]
        [SerializeField] private Clue _firstClue = new Clue("당신은 이진에게 잠시 걸음을 멈추자고 했다.", "괜찮습니다. 아직 늦지 않았어요.", PulseEmotion.Sad);
        [SerializeField] private Clue _secondClue = new Clue("당신은 이진에게 혼자 들고 있을 필요는 없다고 했다.", "그렇게 쉽게 내려놓을 수는 없습니다.", PulseEmotion.Intense);
        [SerializeField] private Clue _lastClue = new Clue("당신은 이진에게 자기 몫을 직접 고를 수 있다고 했다.", "제가 고르면… 또 틀릴까 봐 무섭습니다.", PulseEmotion.Sad);
        [Tooltip("대사 앞에 붙는 이름")]
        [SerializeField] private string _speakerName = "이진";
        [Tooltip("한 단서의 퍼즐 창을 연 시간이 모두 합쳐 이만큼(초) 지나면 정답 한 수를 비춰 준다")]
        [SerializeField, Min(0f)] private float _hintSeconds = 30f;
        [Tooltip("아직 열 수 없거나 반응 중인 단서 표시의 투명도 배율")]
        [SerializeField, Range(0f, 1f)] private float _dimClueAlpha = 0.3f;
        private Clue[] _clues = new Clue[0];
        private LineRenderer[] _clueLines = new LineRenderer[0];
        private bool[] _collected = new bool[0];
        private float[] _puzzleSeconds = new float[0];
        private int _collectedCount;
        private int _activeClue = -1;
        private int _retryClue = -1;

        [Header("퍼즐 실패 장면")]
        [Tooltip("단서에서 처음 실패했을 때 이진 모습이 나타나며 나오는 지문")]
        [SerializeField, TextArea(1, 2)] private string _painNarration = "이진은 표정을 구기며 속이 답답하다는 듯 괴로워한다.";
        [Tooltip("지문 뒤 이진의 대사. 처음 실패하는 단서마다 차례로 돌려 쓴다")]
        [SerializeField, TextArea(1, 2)] private string[] _painLines = { "아, 미안합니다. 갑자기 가슴이 아파와서. 이어서 진행하시죠." };
        [Tooltip("눈이 경련하는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _painConvulseSeconds = 0.7f;
        [Tooltip("경련 중 눈꺼풀이 내려오는 최대 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _painTwitchLid = 0.45f;
        [Tooltip("경련 중 눈꺼풀과 떨림이 1초에 바뀌는 횟수")]
        [SerializeField, Min(1f)] private float _painTwitchRate = 14f;
        [Tooltip("경련 중 눈과 퍼즐 창이 떨리는 최대 거리(픽셀)")]
        [SerializeField, Min(0f)] private float _painShakePixels = 3f;
        [Tooltip("눈을 꾹 감는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _painSqueezeSeconds = 0.25f;
        [Tooltip("눈과 퍼즐 창이 사라지거나 다시 나타나는 시간이자, 이진 모습이 나타나거나 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _painFadeSeconds = 0.4f;
        [Tooltip("눈 자리에 처음 나타나는 찡그린 이진 그림(손 없음)")]
        [SerializeField] private Sprite _painFrownSprite;
        [Tooltip("지문을 둔 채 바뀌는, 한 눈을 손으로 가린 이진 그림")]
        [SerializeField] private Sprite _painCoverSprite;
        [Tooltip("대사 앞에 바뀌는 평상시 이진 그림")]
        [SerializeField] private Sprite _painNormalSprite;
        [Tooltip("지문이 다 찍힌 뒤 찡그린 그림이 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _painFrownSeconds = 1f;
        [Tooltip("한 눈을 가린 그림이 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _painCoverSeconds = 1.2f;
        [Tooltip("평상시 그림이 머문 뒤 대사가 나올 수 있기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _painNormalSeconds = 0.6f;
        [Tooltip("다음 그림이 위에 겹쳐 드러나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _painBlendSeconds = 0.2f;
        private readonly System.Random _painRandom = new System.Random(11);
        // 지문이 다 찍힌 뒤 지난 시간과, 플레이어가 지문을 넘겼는지
        private float _painFigureSeconds;
        private bool _painNarrationRead;
        private bool[] _painShown = new bool[0];
        private int _painLineIndex;
        private PainStep _painStep;
        private float _painElapsed;
        private int _painTwitchStep;
        private bool _painFull;
        private Vector2 _pixelViewHome;

        [Header("글")]
        [Tooltip("글 앞에 붙는 표시. 기존 대화 칸과 같다")]
        [SerializeField] private string _messagePrefix = "* ";
        [Tooltip("퍼즐 창 안내. {color}는 목표색 이름이다")]
        [SerializeField, TextArea(1, 3)] private string _puzzleText = "판 전체를 {color}으로 물들이면 단서를 얻는다.";
        [Tooltip("퍼즐 조작 키 안내. 이번 방문의 첫 퍼즐, 틀린 색 알림, 실패 장면 뒤에만 퍼즐 창 안내 아래에 붙는다")]
        [SerializeField, TextArea(1, 2)] private string _puzzleKeysText = "(칸 고르기 · 1~4·Q/E 색 고르기 · Space 붓기 · R 처음으로 · Esc 그만두기)";
        private bool _keysShown;
        [Tooltip("판이 목표색이 아닌 한 색으로 모였을 때의 안내. {color}는 목표색 이름이다")]
        [SerializeField, TextArea(1, 2)] private string _wrongColorText = "한 색으로 모였지만 {color}이 아니다.";
        [Tooltip("동공에 닿았을 때의 정리 글 (임시 문구)")]
        [SerializeField, TextArea(1, 3)] private string _ending = "이진은 자신이 내려야 했던 결정들을 떠올렸다.\n이번에는 그 결정을 누구에게도 넘기지 않았다.";
        private float _remaining;

        [Header("반응과 깜빡임")]
        [Tooltip("반응이 끝난 뒤 맞지 않고 쉬는 박 수")]
        [SerializeField, Range(1, 2)] private int _recoveryBeats = 2;
        [Tooltip("마지막 단서(정점)의 반응을 나누는 횟수")]
        [SerializeField, Min(2)] private int _climaxWaves = 3;
        [Tooltip("깜빡임에서 눈이 감기는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _blinkCloseSeconds = 0.4f;
        [Tooltip("깜빡임에서 눈을 감고 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _blinkHoldSeconds = 0.08f;
        [Tooltip("깜빡임에서 눈이 떠지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _blinkOpenSeconds = 0.55f;
        [Tooltip("깜빡임 한 번에 미로가 도는 90도 횟수")]
        [SerializeField, Min(1)] private int _rotationQuarters = 1;
        [Tooltip("눈이 떠지기 시작한 뒤 층이 돌기 시작하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _turnStartDelay = 0.2f;
        [Tooltip("층 하나가 제자리로 돌아 맞춰지는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _turnSeconds = 1f;
        [Tooltip("바깥 층부터 다음 층이 늦게 출발하는 시간(초)")]
        [SerializeField, Min(0f)] private float _turnLayerDelay = 0.12f;
        [Tooltip("층이 번갈아 반대 방향으로 돌게 할지")]
        [SerializeField] private bool _turnAlternateLayers = true;
        [Tooltip("층이 도는 동안 벽이 옅어지는 정도. 날아간 벽 자리는 그 층이 가장 옅을 때 다시 막힌다")]
        [SerializeField, Range(0f, 1f)] private float _turnWallFade = 0.9f;
        private int _reactionLeft;
        private bool _retryClimax;
        private float _recoveryElapsed;
        private bool _turned;
        private float _turnSafeLeft;
        private MazeLayer[] _turnLayers = new MazeLayer[0];
        private bool[] _layerGapsClosed = new bool[0];

        [Header("박동")]
        [Tooltip("박동 간격(초)")]
        [SerializeField, Min(0.1f)] private float _beatSeconds = 1f;
        [SerializeField, Range(0f, 1f)] private float _beatVolume = 0.32f;
        [Tooltip("박동 순간 미로 초점이 흔들렸다 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _pulseFadeSeconds = 0.24f;
        [Tooltip("박동 순간 미로 초점이 내려가는 양. 기존 미로 초점 값에서 뺀다")]
        [SerializeField, Range(0f, 0.5f)] private float _beatFocusDip = 0.12f;
        private AudioClip _beatClip;
        private float _untilBeat;
        private float _pulseLeft;

        [Header("동공")]
        [Tooltip("정점 뒤 동공이 열릴 때의 상대 동공 크기. 동공 문 조건 이상이어야 문이 열린다")]
        [SerializeField, Range(0f, 1f)] private float _openDilation = 1f;

        private int LastClue => _clues.Length - 1;

        void OnValidate()
        {
            // 편집 중에는 홍채 미로가 아직 연결되지 않았을 수 있다.
            if (_maze != null) ReportSectorCount();
        }

        void Start()
        {
            ReportSectorCount();
            _layout = new PulseMazeLayout(_maze, _person);
            _layout.Generate(_maze.Seed);
            _clues = new[] { _firstClue, _secondClue, _lastClue };
            _collected = new bool[_clues.Length];
            _puzzleSeconds = new float[_clues.Length];
            _painShown = new bool[_clues.Length];
            _pixelViewHome = _pixelView.rectTransform.anchoredPosition;
            _painFigure.alpha = 0f;
            _clueLines = new LineRenderer[_clues.Length];
            for (int i = 0; i < _clues.Length; i++) _clueLines[i] = _clues[i].Marker.GetComponent<LineRenderer>();
            float corridor = 1f - _layout.HalfWall * 2f;
            _body = new PlayerBody { Radius = _bodyWidth * corridor * 0.5f };
            _savePoint = new Vector2Int(Mathf.Clamp(_startRing, 0, _layout.Rings - 1), _layout.Mod(_startSector));
            PlaceBody(_layout.CellCenter(_savePoint.x, _savePoint.y));

            _threats.Initialize(_layout, _maze.Seed, _beatSeconds, IsProtected);
            _puzzle.Close();
            _eye.EmotionTint = _irisTint;
            _eye.EmotionClosed = _lidClosed;
            _cursor.Visible = true;
            _cursorColor = _cursor.Color;
            _dialogue.Clear();
            _beatClip = MakeHeartbeat();
            _untilBeat = _beatSeconds;
            ApplyCursor();
        }

        void OnEnable()
        {
            _puzzle.Solved += OnPuzzleSolved;
            _puzzle.Cancelled += OnPuzzleCancelled;
            _puzzle.Failed += OnPuzzleFailed;
            _puzzle.WrongColor += OnPuzzleWrongColor;
        }

        void OnDisable()
        {
            _puzzle.Solved -= OnPuzzleSolved;
            _puzzle.Cancelled -= OnPuzzleCancelled;
            _puzzle.Failed -= OnPuzzleFailed;
            _puzzle.WrongColor -= OnPuzzleWrongColor;
        }

        void OnDestroy()
        {
            if (_beatClip != null) Destroy(_beatClip);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            _moveInput = _phase == Phase.Puzzle || _phase == Phase.Pain || keyboard == null ? Vector2.zero : ReadMovement(keyboard);

            // 박동 순간 미로 초점을 잠깐 내려 미로가 한 번 맥동하게 한다. 미로가 멈춘 동안과 동공으로 가는 길에서는 맥동하지 않는다.
            bool frozen = _phase == Phase.Puzzle || _phase == Phase.Pain || _phase == Phase.Action || _phase == Phase.Reply;
            bool calm = _phase == Phase.Pupil || _phase == Phase.Complete;
            float pulse = frozen || calm ? 0f : _pulseLeft / _pulseFadeSeconds;
            _maze.Focus = 1f - _beatFocusDip * pulse;
            _eye.Closed = _blink;
        }

        void FixedUpdate()
        {
            float step = Time.fixedDeltaTime;
            _layout.RefreshGates();
            if (!_begun && _moveInput != Vector2.zero) _begun = true;
            bool beat = TickHeartbeat(step, out float sinceBeat);
            _hitCooldown = Mathf.Max(0f, _hitCooldown - step);
            _returnCooldown = Mathf.Max(0f, _returnCooldown - step);
            _turnSafeLeft = Mathf.Max(0f, _turnSafeLeft - step);
            _body.Previous = _body.Position;
            switch (_phase)
            {
                case Phase.Puzzle:
                    TickPuzzle(step);
                    return;
                case Phase.Pain:
                    TickPain(step);
                    return;
                case Phase.Complete:
                    return;
                case Phase.Action:
                case Phase.Reply:
                    TickMessage();
                    return;
                case Phase.Interlude:
                case Phase.Recovery:
                    TickRecovery(step);
                    ApplyCursor();
                    return;
                case Phase.Return:
                    TickReturn(step);
                    ApplyCursor();
                    return;
            }

            MovePlayer(step);
            if (_phase == Phase.Pupil)
            {
                if (_body.InPupil && _body.Position.magnitude <= _core.TouchRadius / _layout.CellWorld) Finish();
                ApplyCursor();
                return;
            }
            if (_phase == Phase.Explore)
            {
                CheckSavePoint();
                if (CheckClues())
                {
                    ApplyCursor();
                    return;
                }
            }

            ThreatMode mode = !_begun ? ThreatMode.Paused : _phase == Phase.Reaction ? ThreatMode.Reaction : ThreatMode.Explore;
            bool hit = _threats.Tick(step, beat, sinceBeat, _untilBeat, _body, mode, _collectedCount > 0, _returnCooldown > 0f);
            if (hit && _hitCooldown <= 0f && _turnSafeLeft <= 0f && _returnCooldown <= 0f) RegisterHit();
            if (_phase == Phase.Reaction && _threats.TakeWaveCompletion()) EndReactionWave();
            ApplyCursor();
        }

        void LateUpdate()
        {
            bool flicker = _phase != Phase.Complete && _hitCooldown > 0f && Mathf.FloorToInt(_hitCooldown * 14f) % 2 == 1;
            // 먼지로 흩어진 뒤 세이브 포인트로 옮겨지기 전까지는 시선 점을 숨긴다.
            bool vanished = _phase == Phase.Return && !_returned;
            _cursor.Visible = !flicker && !vanished;
            ApplyHitFade();
            bool reacting = _phase == Phase.Reaction || _phase == Phase.Interlude || _phase == Phase.Recovery
                || (_phase == Phase.Return && _returnTo != Phase.Explore);
            for (int i = 0; i < _clues.Length; i++)
            {
                MemoryFragment marker = _clues[i].Marker;
                if (_collected[i]) continue;
                if (!reacting && CanOpen(i)) continue;
                // 기억 조각이 이번 프레임에 칠한 색에 투명도 배율만 곱해 흐리게 보인다.
                LineRenderer line = _clueLines[i];
                Color color = line.startColor;
                color.a *= _dimClueAlpha;
                Shapes.SetColor(line, color);
            }
        }

        /// <summary>
        /// 키보드의 WASD와 방향키를 화면 기준 입력 하나로 합친다. 반대 키는 서로 지우고 대각선은 길이 1로 맞춘다.
        /// keyboard를 사용하며, 화면 기준 단위 벡터(누른 키가 없으면 0)를 반환한다.
        /// </summary>
        private static Vector2 ReadMovement(Keyboard keyboard)
        {
            bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            bool down = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
            bool up = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            return new Vector2((right ? 1 : 0) - (left ? 1 : 0), (up ? 1 : 0) - (down ? 1 : 0)).normalized;
        }

        /// <summary>
        /// 몸을 칸 단위 미로 기준 점에 바로 놓는다.
        /// point를 사용하며, 몸의 위치, 이전 위치, 동공 진입 상태를 바꾼다.
        /// </summary>
        private void PlaceBody(Vector2 point)
        {
            _body.Position = point;
            _body.Previous = point;
            _body.InPupil = false;
        }

        /// <summary>
        /// 화면 기준 입력을 지금 미로 회전에 맞춰 미로 기준으로 바꾼 뒤, 충돌과 길 보정을 거쳐 몸을 옮긴다.
        /// step, _moveInput, _speed, _assistDistance, 미로 회전을 사용하며, 몸의 위치를 바꾼다.
        /// </summary>
        private void MovePlayer(float step)
        {
            Vector2 input = _maze.transform.InverseTransformDirection(_moveInput);
            _layout.Move(_body, input, _speed, _assistDistance, step);
        }

        /// <summary>
        /// 몸의 위치를 시선 점의 반지름과 각도로 옮긴다. 시선 점은 홍채 미로 아래에 있어 미로와 함께 돈다.
        /// 몸의 위치, 고리 폭을 사용하며, 시선 점의 반지름과 각도를 바꾼다.
        /// </summary>
        private void ApplyCursor()
        {
            Vector2 local = _body.Position * _layout.CellWorld;
            _cursor.Radius = local.magnitude;
            _cursor.Angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// 맞은 횟수에 맞춰 시선 점을 흐리게 한다. 세이브 포인트에서 횟수가 지워지면 원래 밝기로 돌아온다.
        /// _hits, _hitAlphas, 시선 점의 원래 색을 사용하며, 시선 점의 색을 바꾼다.
        /// </summary>
        private void ApplyHitFade()
        {
            Color color = _cursorColor;
            color.a *= HitAlpha(_hits);
            _cursor.Color = color;
        }

        /// <summary>
        /// 맞은 횟수의 시선 점 투명도 배율을 고른다. 배열보다 많이 맞았으면 마지막 값을 쓴다.
        /// hits와 _hitAlphas를 사용하며, 투명도 배율을 반환한다.
        /// </summary>
        private float HitAlpha(int hits)
        {
            if (_hitAlphas.Length == 0) return 1f;
            return _hitAlphas[Mathf.Clamp(hits, 0, _hitAlphas.Length - 1)];
        }

        /// <summary>
        /// 칸이 위협이 쉬는 칸인지 판단한다. 단서 칸 둘레와, 옮겨진 직후 보호 중인 세이브 포인트 둘레가 해당한다.
        /// ring, sector, 단서 칸, 세이브 포인트, _safeCellPadding, 복귀 보호 시간을 사용하며, 쉬는 칸이면 true를 반환한다.
        /// </summary>
        private bool IsProtected(int ring, int sector)
        {
            foreach (Clue clue in _clues)
                if (InSafeArea(ring, sector, clue.Ring, clue.Sector)) return true;
            return _returnCooldown > 0f && InSafeArea(ring, sector, _savePoint.x, _savePoint.y);
        }

        /// <summary>
        /// 두 칸의 고리 차이와 둘레 칸 차이가 모두 보호 칸 수 안인지 판단한다. 칸 차이는 한 바퀴를 감아 잰다.
        /// ring, sector, centerRing, centerSector, _safeCellPadding을 사용하며, 안이면 true를 반환한다.
        /// </summary>
        private bool InSafeArea(int ring, int sector, int centerRing, int centerSector)
        {
            if (Mathf.Abs(ring - centerRing) > _safeCellPadding) return false;
            int d = _layout.Mod(sector - centerSector);
            return Mathf.Min(d, _layout.Sectors - d) <= _safeCellPadding;
        }

        /// <summary>
        /// 점이 칸 한가운데에서 닿는 거리 안인지 판단한다.
        /// point, ring, sector, _touchReach를 사용하며, 닿았으면 true를 반환한다.
        /// </summary>
        private bool Touching(Vector2 point, int ring, int sector) => Vector2.Distance(point, _layout.CellCenter(ring, sector)) <= _touchReach;

        /// <summary>
        /// 세이브 포인트에 새로 닿으면 맞은 횟수를 0으로 되돌린다.
        /// 몸의 위치와 세이브 포인트를 사용하며, _hits와 닿음 상태를 바꾼다.
        /// </summary>
        private void CheckSavePoint()
        {
            bool touching = Touching(_body.Position, _savePoint.x, _savePoint.y);
            if (touching && !_touchingSavePoint) _hits = 0;
            _touchingSavePoint = touching;
        }

        /// <summary>
        /// 단서를 지금 열 수 있는지 판단한다. 아직 얻지 않았고, 마지막 단서는 다른 단서를 모두 얻은 뒤에만 열린다.
        /// index, 얻은 단서 기록을 사용하며, 열 수 있으면 true를 반환한다.
        /// </summary>
        private bool CanOpen(int index) => !_collected[index] && (index < LastClue || _collectedCount == LastClue);

        /// <summary>
        /// 닿은 단서(얻은 흔적 포함)를 세이브 포인트로 삼고, 다시 열기를 막아 둔 단서에서 벗어났는지 보며, 닿은 단서가 열 수 있으면 퍼즐 창을 연다.
        /// 몸의 위치와 단서 칸, 다시 열기 막힘 상태를 사용하며, 세이브 포인트를 바꾸고 퍼즐 창을 열었으면 true를 반환한다.
        /// </summary>
        private bool CheckClues()
        {
            for (int i = 0; i < _clues.Length; i++)
            {
                bool touching = Touching(_body.Position, _clues[i].Ring, _clues[i].Sector);
                // 단서나 얻은 단서의 흔적에 닿으면 퍼즐을 풀었는지와 상관없이 그 자리가 세이브 포인트가 된다.
                Vector2Int cell = new Vector2Int(_clues[i].Ring, _clues[i].Sector);
                // 지금 세이브 포인트에 닿아 있는 동안에는 가까운 다른 단서로 옮기지 않아, 겹친 두 단서가 번갈아 횟수를 지우지 않게 한다.
                if (touching && _savePoint != cell && !_touchingSavePoint)
                {
                    // 새 세이브 포인트에 닿는 순간 맞은 횟수를 지워, 잠깐 닿고 지나가도 초기화가 빠지지 않게 한다.
                    _savePoint = cell;
                    _hits = 0;
                    _touchingSavePoint = true;
                }
                if (i == _retryClue)
                {
                    if (!touching) _retryClue = -1;
                    continue;
                }
                if (!touching || !CanOpen(i)) continue;
                OpenPuzzle(i);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 단서의 퍼즐 창을 연다. 단서마다 정해진 씨앗을 써서 다시 열면 같은 판이 처음 상태로 열리고, 미로 전체는 창이 닫힐 때까지 멈춘다.
        /// 창이 열리는 순간 나고 있던 박동 소리도 멈춘다.
        /// index, 단서 칸의 층, 퍼즐 감정, 쌓인 퍼즐 시간을 사용하며, 단계, 단서 번호, 박동 소리, 퍼즐 창과 대화 칸 글을 바꾼다.
        /// </summary>
        private void OpenPuzzle(int index)
        {
            _activeClue = index;
            _phase = Phase.Puzzle;
            _heartbeat.Stop();
            int layer = _maze.LayerOfRing(_clues[index].Ring);
            _puzzle.Open(layer, unchecked(_maze.Seed * 7919 + index * 104729 + 1), _clues[index].PuzzleEmotion);
            if (_puzzleSeconds[index] >= _hintSeconds) _puzzle.ShowHint();
            // 조작 키 안내는 이번 방문의 첫 퍼즐에만 붙인다.
            SetText(PuzzleGuide(!_keysShown));
            _keysShown = true;
        }

        /// <summary>
        /// 퍼즐 창 안내 글을 만든다. 목표색 한 줄에, 필요하면 조작 키 안내 줄을 붙인다.
        /// withKeys, 지금 단서의 퍼즐 감정, _puzzleText, _puzzleKeysText를 사용하며, 안내 글을 반환한다.
        /// </summary>
        private string PuzzleGuide(bool withKeys)
        {
            string goal = _puzzleText.Replace("{color}", ColorName(_clues[_activeClue].PuzzleEmotion));
            return withKeys ? goal + "\n" + _puzzleKeysText : goal;
        }

        /// <summary>
        /// 퍼즐 창이 열린 시간을 단서마다 쌓고, 정해진 시간이 지나면 정답 한 수를 비춰 준다.
        /// step, _hintSeconds를 사용하며, 쌓인 퍼즐 시간과 퍼즐의 도움 표시를 바꾼다.
        /// </summary>
        private void TickPuzzle(float step)
        {
            _puzzleSeconds[_activeClue] += step;
            if (_puzzleSeconds[_activeClue] >= _hintSeconds) _puzzle.ShowHint();
        }

        /// <summary>
        /// 퍼즐을 풀면 단서를 얻고 그 자리를 세이브 포인트로 삼은 뒤 행동 글로 넘어간다.
        /// 얻은 단서는 기억 조각의 얻음 표시로 바꿔, 그 자리에 본체 절반 크기의 맥동 없는 마름모 흔적을 단서 색으로 남긴다.
        /// 지금 단서를 사용하며, 얻은 단서 기록, 단서 표시, 세이브 포인트, 맞은 횟수, 위협, 단계와 대화 칸 글을 바꾼다.
        /// </summary>
        private void OnPuzzleSolved()
        {
            ClosePuzzle();
            MemoryFragment marker = _clues[_activeClue].Marker;
            Color traceColor = _clueLines[_activeClue].startColor;
            traceColor.a = 1f;
            marker.MarkSeen(traceColor);
            marker.Collected = true;
            _collected[_activeClue] = true;
            _collectedCount++;
            _savePoint = new Vector2Int(_clues[_activeClue].Ring, _clues[_activeClue].Sector);
            _touchingSavePoint = true;
            _hits = 0;
            ShowMessage(_clues[_activeClue].Action, Phase.Action);
        }

        /// <summary>
        /// Esc로 퍼즐을 그만두면 단서를 남기고, 벗어났다 돌아와야 다시 열리게 한다.
        /// 지금 단서를 사용하며, 위협, 보호 시간, 다시 열기 막힘, 단계와 대화 칸 글을 바꾼다.
        /// </summary>
        private void OnPuzzleCancelled()
        {
            ClosePuzzle();
            _retryClue = _activeClue;
            _phase = Phase.Explore;
            SetText(string.Empty);
        }

        /// <summary>
        /// 횟수를 다 써서 실패하면 창을 닫지 않고 실패 장면으로 넘긴다. 그 단서에서 처음 실패했으면 이진이 나타나는 장면 전체를,
        /// 다시 실패했으면 경련하고 눈을 감았다 뜨는 짧은 장면을 보인다. 장면 동안 퍼즐 조작은 잠근다.
        /// 지금 단서와 단서별 장면 기록을 사용하며, 단계, 장면 진행 상태, 퍼즐 조작 잠금을 바꾼다.
        /// </summary>
        private void OnPuzzleFailed()
        {
            _phase = Phase.Pain;
            _painFull = !_painShown[_activeClue];
            _painShown[_activeClue] = true;
            _painStep = PainStep.Convulse;
            _painElapsed = 0f;
            _painTwitchStep = -1;
            _puzzle.InputLocked = true;
        }

        /// <summary>
        /// 판이 목표색이 아닌 한 색으로 모였을 때 목표색을 다시 알리고 조작 키 안내를 함께 보인다.
        /// 지금 단서의 퍼즐 감정, _wrongColorText, _puzzleKeysText를 사용하며, 대화 칸 글을 바꾼다.
        /// </summary>
        private void OnPuzzleWrongColor()
        {
            // 틀린 색으로 모였을 때는 R과 Esc를 찾을 수 있게 조작 키 안내를 함께 보인다.
            SetText(_wrongColorText.Replace("{color}", ColorName(_clues[_activeClue].PuzzleEmotion)) + "\n" + _puzzleKeysText);
        }

        /// <summary>
        /// 퍼즐 창이 닫힐 때 얼어 있던 위협을 지우고 짧은 보호 시간을 준다.
        /// _puzzleProtection을 사용하며, 위협 목록과 _hitCooldown을 바꾼다.
        /// </summary>
        private void ClosePuzzle()
        {
            _threats.ClearActive();
            _hitCooldown = Mathf.Max(_hitCooldown, _puzzleProtection);
        }

        /// <summary>
        /// 퍼즐 감정을 안내에 넣을 목표색 이름으로 바꾼다.
        /// emotion을 사용하며, 색 이름을 반환한다.
        /// </summary>
        private static string ColorName(PulseEmotion emotion)
        {
            switch (emotion)
            {
                case PulseEmotion.Calm: return "초록";
                case PulseEmotion.Intense: return "빨강";
                default: return "파랑";
            }
        }

        /// <summary>
        /// 대사 앞에 말하는 사람 이름을 붙인다.
        /// line과 _speakerName을 사용하며, 이름을 붙인 글을 반환한다.
        /// </summary>
        private string Speak(string line) => $"{_speakerName}: {line}";

        /// <summary>
        /// 90도 회전이 칸과 맞도록 홍채 미로의 한 바퀴 칸 수가 4의 배수인지 확인하고, 아니면 오류를 남긴다.
        /// _maze의 칸 수를 사용하며, 바꾸는 상태는 없다.
        /// </summary>
        private void ReportSectorCount()
        {
            if (_maze.Sectors % 4 == 0) return;
            Debug.LogError($"PulseMazeTrial: 홍채 미로의 한 바퀴 칸 수({_maze.Sectors})가 4의 배수가 아니라 90도 회전이 칸과 맞지 않습니다.", this);
        }

        /// <summary>
        /// 대화 칸에 안내 글을 바로 보여 준다. 빈 글이면 칸을 비운다.
        /// text와 _messagePrefix를 사용하며, 대화 칸 글을 바꾼다.
        /// </summary>
        private void SetText(string text)
        {
            if (string.IsNullOrEmpty(text)) _dialogue.Clear();
            else _dialogue.ShowNotice(_messagePrefix + text);
        }

        /// <summary>
        /// 글을 대화 칸에 한 글자씩 찍기 시작한다. 행동 글은 주인공이, 대사는 상대가 말하고, 그 밖의 글은 초상 없이 나온다. 글이 보이는 동안 미로는 멈춘다.
        /// text, phase, _messagePrefix를 사용하며, 단계와 대화 칸을 바꾼다.
        /// </summary>
        private void ShowMessage(string text, Phase phase)
        {
            _phase = phase;
            DialogueSpeaker speaker = phase == Phase.Action ? DialogueSpeaker.Hero
                : phase == Phase.Reply ? DialogueSpeaker.Partner
                : DialogueSpeaker.None;
            // 끝 글 뒤에는 넘어갈 글이 없어 넘기기 표시를 보이지 않는다.
            _dialogue.Say(_messagePrefix + text, speaker, phase != Phase.Complete);
        }

        /// <summary>
        /// 대화 칸이 넘길 차례를 알리면 다음으로 간다. 행동 글 다음은 대사, 대사 다음은 반응이다.
        /// 대사가 닫힌 순간부터 박동을 다시 세어, 반응 파도의 첫 경고가 늘 한 박 뒤에 시작하게 한다.
        /// 대화 칸의 넘기기 알림, _beatSeconds를 사용하며, 단계, 대화 칸 글, 반응 횟수, 다음 박동까지 남은 시간을 바꾼다.
        /// </summary>
        private void TickMessage()
        {
            if (!_dialogue.TakeAdvance()) return;
            if (_phase == Phase.Action)
            {
                ShowMessage(Speak(_clues[_activeClue].Reply), Phase.Reply);
                return;
            }

            SetText(string.Empty);
            _reactionLeft = _activeClue == LastClue ? _climaxWaves : 1;
            _untilBeat = _beatSeconds;
            StartReaction();
        }

        /// <summary>
        /// 퍼즐 실패 장면을 차례대로 진행한다. 눈이 경련하다 꾹 감기고, 장면 전체라면 감긴 채로 눈과 퍼즐 창이 함께 투명해진 뒤 찡그린 이진이 나타나
        /// 지문을 두고 그림이 한 눈 가림, 평상시로 바뀐 다음 대사를 하고 사라진다. 끝으로 눈과 퍼즐 창이 다시 나타나 눈이 떠지고, 판은 처음 상태로 돌아가 퍼즐 조작이 풀린다.
        /// step, 장면 시간 설정, 대화 칸의 넘기기 알림을 사용하며, 장면 진행 상태, 깜빡임 정도, 도트 화면의 위치와 투명도, 이진 모습의 투명도와 그림,
        /// 대화 칸 글, 퍼즐 판과 조작 잠금, 단계를 바꾼다.
        /// </summary>
        private void TickPain(float step)
        {
            _painElapsed += step;
            switch (_painStep)
            {
                case PainStep.Convulse:
                    ApplyConvulsion();
                    if (_painElapsed < _painConvulseSeconds) return;
                    _pixelView.rectTransform.anchoredPosition = _pixelViewHome;
                    // 판이 사라지므로 판을 설명하던 안내 글도 함께 비운다.
                    if (_painFull) _dialogue.Clear();
                    NextPainStep(PainStep.Squeeze);
                    return;
                case PainStep.Squeeze:
                    _blink = Mathf.Lerp(_painTwitchLid, 1f, Mathf.SmoothStep(0f, 1f, _painElapsed / _painSqueezeSeconds));
                    if (_painFull)
                    {
                        // 눈꺼풀이 퍼즐 판을 덮으며 다 감긴 뒤에, 감긴 눈과 퍼즐 창이 함께 투명해진다.
                        SetPixelViewAlpha(1f - Mathf.Max(0f, _painElapsed - _painSqueezeSeconds) / _painFadeSeconds);
                        if (_painElapsed < _painSqueezeSeconds + _painFadeSeconds) return;
                        _painFigureImage.sprite = _painFrownSprite;
                        SetFigureNext(_painCoverSprite, 0f);
                        _painFigureSeconds = 0f;
                        _painNarrationRead = false;
                        _painFigure.gameObject.SetActive(true);
                        NextPainStep(PainStep.FigureIn);
                        return;
                    }
                    // 짧은 장면은 감은 채 잠깐 머문 뒤 바로 뜬다.
                    if (_painElapsed < _painSqueezeSeconds + _blinkHoldSeconds) return;
                    _puzzle.ResetBoard();
                    NextPainStep(PainStep.Open);
                    return;
                case PainStep.FigureIn:
                    _painFigure.alpha = Mathf.Clamp01(_painElapsed / _painFadeSeconds);
                    if (_painElapsed < _painFadeSeconds) return;
                    // 이진이 눈 자리에 크게 보이므로 대화 칸 위 작은 초상은 숨긴다.
                    _dialogue.Say(_messagePrefix + _painNarration, DialogueSpeaker.None);
                    NextPainStep(PainStep.Narration);
                    return;
                case PainStep.Narration:
                    // 지문은 넘길 수 있지만, 그림은 지문이 다 찍힌 뒤부터 정해진 시간대로 바뀌고 건너뛸 수 없다.
                    // 지문을 먼저 넘겨도 평상시 그림이 머무는 시간이 끝날 때까지 지문을 둔 채 기다린다.
                    if (_dialogue.TakeAdvance()) _painNarrationRead = true;
                    if (_dialogue.Typed) _painFigureSeconds += step;
                    float coverAt = _painFrownSeconds;
                    float normalAt = coverAt + _painCoverSeconds;
                    // 바뀌는 때부터 다음 그림을 위에 겹쳐 서서히 드러내고, 다 드러나면 아래 그림을 바꾼다.
                    Sprite shown = _painFrownSprite;
                    Sprite next = _painCoverSprite;
                    float blend = 0f;
                    if (_painFigureSeconds >= normalAt)
                    {
                        shown = _painCoverSprite;
                        next = _painNormalSprite;
                        blend = (_painFigureSeconds - normalAt) / _painBlendSeconds;
                    }
                    else if (_painFigureSeconds >= coverAt) blend = (_painFigureSeconds - coverAt) / _painBlendSeconds;
                    if (blend >= 1f)
                    {
                        shown = next;
                        blend = 0f;
                    }
                    _painFigureImage.sprite = shown;
                    SetFigureNext(next, blend);
                    if (!_painNarrationRead || _painFigureSeconds < normalAt + _painNormalSeconds) return;
                    string line = _painLines.Length > 0 ? _painLines[_painLineIndex++ % _painLines.Length] : string.Empty;
                    _dialogue.Say(_messagePrefix + Speak(line), DialogueSpeaker.Partner, true, false);
                    NextPainStep(PainStep.Line);
                    return;
                case PainStep.Line:
                    if (!_dialogue.TakeAdvance()) return;
                    _dialogue.Clear();
                    NextPainStep(PainStep.FigureOut);
                    return;
                case PainStep.FigureOut:
                    _painFigure.alpha = 1f - Mathf.Clamp01(_painElapsed / _painFadeSeconds);
                    if (_painElapsed < _painFadeSeconds) return;
                    _painFigure.gameObject.SetActive(false);
                    _puzzle.ResetBoard();
                    NextPainStep(PainStep.FadeIn);
                    return;
                case PainStep.FadeIn:
                    SetPixelViewAlpha(_painElapsed / _painFadeSeconds);
                    if (_painElapsed < _painFadeSeconds) return;
                    NextPainStep(PainStep.Open);
                    return;
                default:
                    _blink = 1f - Mathf.SmoothStep(0f, 1f, _painElapsed / _blinkOpenSeconds);
                    if (_painElapsed < _blinkOpenSeconds) return;
                    _blink = 0f;
                    _puzzle.InputLocked = false;
                    _phase = Phase.Puzzle;
                    SetText(PuzzleGuide(true));
                    return;
            }
        }

        /// <summary>
        /// 실패 장면의 다음 차례로 넘기고 그 차례의 시간을 처음부터 센다.
        /// next를 사용하며, 장면 차례와 지난 시간을 바꾼다.
        /// </summary>
        private void NextPainStep(PainStep next)
        {
            _painStep = next;
            _painElapsed = 0f;
        }

        /// <summary>
        /// 눈이 경련하게 한다. 정해진 빠르기로 눈꺼풀을 잘게 반쯤 감았다 뜨게 하고, 도트 화면을 조금씩 옮겨 눈과 퍼즐 창이 함께 떨리게 한다.
        /// 지난 시간, 경련 설정, 따로 둔 난수를 사용하며, 깜빡임 정도와 도트 화면 위치를 바꾼다.
        /// </summary>
        private void ApplyConvulsion()
        {
            int twitch = Mathf.FloorToInt(_painElapsed * _painTwitchRate);
            if (twitch == _painTwitchStep) return;
            _painTwitchStep = twitch;
            // 미로와 위협의 무작위 순서에 끼어들지 않게 장면 전용 난수를 쓴다.
            _blink = _painTwitchLid * (float)_painRandom.NextDouble();
            float angle = (float)_painRandom.NextDouble() * Mathf.PI * 2f;
            Vector2 shake = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_painShakePixels * (float)_painRandom.NextDouble());
            _pixelView.rectTransform.anchoredPosition = _pixelViewHome + new Vector2(Mathf.Round(shake.x), Mathf.Round(shake.y));
        }

        /// <summary>
        /// 이진 모습 위에 겹친 다음 그림과 그 드러난 정도를 정한다.
        /// sprite와 alpha(0~1)를 사용하며, 겹친 Image의 그림과 색 투명도를 바꾼다.
        /// </summary>
        private void SetFigureNext(Sprite sprite, float alpha)
        {
            _painFigureNext.sprite = sprite;
            Color color = _painFigureNext.color;
            color.a = Mathf.Clamp01(alpha);
            _painFigureNext.color = color;
        }

        /// <summary>
        /// 도트 화면의 투명도를 바꿔 눈과 퍼즐 창을 통째로 흐리게 하거나 다시 보이게 한다.
        /// alpha(0~1)를 사용하며, 도트 화면의 색 투명도를 바꾼다.
        /// </summary>
        private void SetPixelViewAlpha(float alpha)
        {
            Color color = _pixelView.color;
            color.a = Mathf.Clamp01(alpha);
            _pixelView.color = color;
        }

        /// <summary>
        /// 반응 단계로 들어가 바탕 위협을 비우고, 다음 박동에 지금 자리 둘레로 큰 범위의 반응 파도를 경고하게 한다.
        /// 입력값은 없으며, 단계, 정점 재시작 표시, 위협 상태를 바꾼다.
        /// </summary>
        private void StartReaction()
        {
            _phase = Phase.Reaction;
            _retryClimax = false;
            _threats.BeginReaction();
        }

        /// <summary>
        /// 반응 한 번을 끝낸다. 남은 반응이 있으면 미는 벽 없이 쉬는 사이로, 없으면 쉬는 박(깜빡임 회전)으로 넘긴다.
        /// 남은 반응 횟수, _recoveryBeats, _beatSeconds를 사용하며, 단계, 남은 시간, 회전 표시를 바꾼다.
        /// </summary>
        private void EndReactionWave()
        {
            _reactionLeft--;
            _phase = _reactionLeft > 0 ? Phase.Interlude : Phase.Recovery;
            _recoveryElapsed = 0f;
            _remaining = _recoveryBeats * _beatSeconds;
            _turned = false;
        }

        /// <summary>
        /// 반응 사이나 반응 뒤 쉬는 박을 진행한다. 중간 단서 뒤에는 쉬는 박 끝에 맞춰 눈을 한 번 깜빡이고, 다 감긴 순간 위협을 지우고
        /// 홍채 미로를 90도 단위로 돌린다. 눈이 떠지는 동안 층이 바깥부터 차례로 돌아 제자리에 맞춰지는 모습을 보이고,
        /// 날아가 빠진 벽 자리는 그 층이 돌며 가장 옅어질 때 다시 막는다. 층이 다 맞춰질 때까지는 움직이지 않는다.
        /// 쉬는 박이 끝나고 눈이 다 떠지면 다음 반응, 돌아다니기(뜬 직후 한 박 보호), 또는 마지막 단서 뒤 동공 열기로 넘어간다.
        /// step, 깜빡임과 층 회전 시간, _rotationQuarters를 사용하며, 남은 시간, 깜빡임 정도, 미로 회전과 층 표시, 위협, 몸의 위치, 단계를 바꾼다.
        /// </summary>
        private void TickRecovery(float step)
        {
            _remaining -= step;
            _recoveryElapsed += step;
            bool rotate = _phase == Phase.Recovery && _activeClue != LastClue;
            bool turning = false;
            _blink = 0f;
            if (rotate)
            {
                float duration = _recoveryBeats * _beatSeconds;
                float closed = _blinkCloseSeconds + _blinkHoldSeconds;
                float total = closed + Mathf.Max(_blinkOpenSeconds, TurnVisualSeconds());
                // 깜빡임은 쉬는 박 끝에 맞춰 두되, 층 회전이 쉬는 박보다 길면 처음부터 시작하고 회전이 끝날 때까지 쉰다.
                float t = _recoveryElapsed - Mathf.Max(0f, duration - total);
                _blink = BlinkAmount(t);
                if (!_turned && t >= _blinkCloseSeconds)
                {
                    _threats.ClearActive();
                    _maze.transform.localRotation *= Quaternion.Euler(0f, 0f, _rotationQuarters * QUARTER_TURN);
                    _turnLayers = _maze.Layers;
                    _layerGapsClosed = new bool[_turnLayers.Length];
                    _turned = true;
                }
                if (_turned) turning = ApplyTurnVisual(t - closed);
            }
            if (_blink <= 0f && !turning && !_retryClimax) MovePlayer(step);
            // 눈 뜨는 시간이 층 회전보다 길어도 눈이 다 떠진 뒤에 끝낸다.
            if (_remaining > 0f || turning || _blink > 0f) return;

            _blink = 0f;
            if (rotate) ClearTurnVisual();
            if (_phase == Phase.Interlude) StartReaction();
            else if (rotate)
            {
                // 눈을 뜬 직후 한 박은 맞지 않되, 맞은 뒤 무적처럼 깜빡이지는 않는다.
                _turnSafeLeft = _beatSeconds;
                _phase = Phase.Explore;
            }
            else
            {
                _threats.ClearActive();
                _threats.CloseAllGaps(_body);
                OpenPupil();
                _phase = Phase.Pupil;
            }
        }

        /// <summary>
        /// 눈이 떠지기 시작한 뒤 마지막 층이 다 맞춰지기까지의 시간을 계산한다.
        /// 층 수, _turnStartDelay, _turnSeconds, _turnLayerDelay를 사용하며, 초 단위 시간을 반환한다.
        /// </summary>
        private float TurnVisualSeconds()
        {
            int layers = Mathf.Max(1, _maze.Layers.Length);
            return _turnStartDelay + _turnSeconds + _turnLayerDelay * (layers - 1);
        }

        /// <summary>
        /// 기존 눈 미로의 층 회전 연출처럼, 이미 돌아간 미로를 층마다 돌기 전 각도에서 시작해 바깥 층부터 차례로 제자리에 맞춘다.
        /// 도는 동안 층의 벽을 옅게 하고, 그 층이 가장 옅어지는 순간 날아가 빠진 벽 자리를 다시 막는다. 플레이어 표시는 자기 층과 함께 돈다.
        /// openElapsed(눈이 떠지기 시작한 뒤 지난 초)와 층 회전 설정을 사용하며, 층과 시선 점의 표시 각도, 벽 투명도, 빠진 자리를 바꾸고 아직 도는 층이 있으면 true를 반환한다.
        /// </summary>
        private bool ApplyTurnVisual(float openElapsed)
        {
            float delta = _rotationQuarters * QUARTER_TURN;
            int playerLayer = _maze.LayerOfRing(_layout.RingAt(_body.Position.magnitude));
            bool turning = false;
            for (int i = 0; i < _turnLayers.Length; i++)
            {
                MazeLayer layer = _turnLayers[i];
                float ratio = Mathf.Clamp01((openElapsed - _turnStartDelay - _turnLayerDelay * i) / _turnSeconds);
                float side = _turnAlternateLayers && layer.Index % 2 == 1 ? -1f : 1f;
                float degrees = -delta * side * (1f - Mathf.SmoothStep(0f, 1f, ratio));
                layer.BlinkVisualDeg = degrees;
                layer.SetWallVisualAlpha(1f - _turnWallFade * Mathf.Sin(ratio * Mathf.PI));
                if (layer.Index == playerLayer) _cursor.BlinkVisualDeg = degrees;
                if (ratio >= 0.5f && !_layerGapsClosed[i])
                {
                    _threats.CloseGapsInLayer(layer, _body);
                    _layerGapsClosed[i] = true;
                }
                if (ratio < 1f) turning = true;
            }
            return turning;
        }

        /// <summary>
        /// 층 회전 연출을 끝낸다. 층과 시선 점의 표시 각도와 벽 투명도를 되돌리고, 남은 빠진 자리가 있으면 막는다.
        /// _turnLayers를 사용하며, 층과 시선 점의 표시 각도, 벽 투명도, 빠진 자리를 바꾼다.
        /// </summary>
        private void ClearTurnVisual()
        {
            foreach (MazeLayer layer in _turnLayers)
            {
                layer.BlinkVisualDeg = 0f;
                layer.SetWallVisualAlpha(1f);
            }
            _cursor.BlinkVisualDeg = 0f;
            _turnLayers = new MazeLayer[0];
            _threats.CloseAllGaps(_body);
        }

        /// <summary>
        /// 동공을 연다. 상대의 동공 크기를 올려 기존 동공 그림이 커지고 동공 문이 열리게 한다.
        /// _openDilation을 사용하며, 상대의 동공 크기와 문 잠김 상태를 바꾼다.
        /// </summary>
        private void OpenPupil()
        {
            _person.Dilation = _openDilation;
            _layout.RefreshGates();
        }

        /// <summary>
        /// 깜빡임이 시작된 뒤 지난 시간으로 눈꺼풀이 닫힌 정도를 계산한다. 감기고, 감은 채 머물고, 떠진다.
        /// t와 깜빡임 시간을 사용하며, 닫힌 정도(0~1)를 반환한다.
        /// </summary>
        private float BlinkAmount(float t)
        {
            if (t <= 0f) return 0f;
            if (t < _blinkCloseSeconds) return Mathf.SmoothStep(0f, 1f, t / _blinkCloseSeconds);
            float open = t - _blinkCloseSeconds - _blinkHoldSeconds;
            if (open <= 0f) return 1f;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open / _blinkOpenSeconds));
        }

        /// <summary>
        /// 맞은 횟수를 올리고 깜빡이며 잠깐 맞지 않게 한다. 정해진 횟수에 닿으면 깜빡이지 않고 돌아가는 단계로 넘겨,
        /// 시선 점이 먼지로 흩어진 뒤 눈이 깜빡이며 세이브 포인트로 옮겨지게 한다.
        /// _hitLimit, _hitProtection, 지금 단계를 사용하며, _hits, 보호 시간, 단계, 돌아갈 단계, 돌아가는 진행 상태와 먼지를 바꾼다.
        /// </summary>
        private void RegisterHit()
        {
            _hits++;
            if (_hits < _hitLimit)
            {
                _hitCooldown = _hitProtection;
                return;
            }

            // 시선 점이 맞기 직전의 흐려진 밝기 그대로 먼지가 되어 흩어진다.
            Color dustColor = _cursorColor;
            dustColor.a *= HitAlpha(_hits - 1);
            _dust.Burst(_cursor.transform.position, dustColor);
            _hits = 0;
            _returnTo = _phase;
            _phase = Phase.Return;
            _returnElapsed = 0f;
            _returned = false;
        }

        /// <summary>
        /// 돌아가는 단계를 진행한다. 미로를 멈춘 채 시선 점이 먼지로 흩어지는 시간이 지나면 눈을 감았다 뜨고, 다 감긴 순간 세이브 포인트로 옮긴다.
        /// 눈이 다 떠지면 복귀 보호를 시작하고 맞기 전 단계(정점 반응이었으면 쉬는 사이)로 돌아간다.
        /// step, _vanishSeconds, 깜빡임 시간, _returnProtection을 사용하며, 지난 시간, 깜빡임 정도, 몸의 위치, 복귀 보호 시간, 단계를 바꾼다.
        /// </summary>
        private void TickReturn(float step)
        {
            _returnElapsed += step;
            float t = _returnElapsed - _vanishSeconds;
            _blink = BlinkAmount(t);
            if (!_returned && t >= _blinkCloseSeconds)
            {
                ReturnToSavePoint();
                _returned = true;
            }
            if (t < _blinkCloseSeconds + _blinkHoldSeconds + _blinkOpenSeconds) return;

            _blink = 0f;
            // 보호는 눈이 다 떠진 뒤부터 세어, 플레이어가 세이브 포인트를 보고 나서 움직일 시간을 준다.
            _returnCooldown = _returnProtection;
            _phase = _returnTo;
        }

        /// <summary>
        /// 몸을 마지막 세이브 포인트로 옮기고 밀기 경고를 지운다. 단서 자리면 그 퍼즐은 벗어났다 와야 열리게 하고,
        /// 정점 반응 중이었으면 위협을 비운 뒤 쉬는 사이를 거쳐 정점 반응을 처음부터 다시 하게 한다.
        /// 세이브 포인트, 돌아갈 단계, 지금 단서, _climaxWaves, _returnProtection, _beatSeconds를 사용하며,
        /// 몸의 위치, 다시 열기 막힘, 위협, 반응 횟수, 돌아갈 단계를 바꾼다.
        /// </summary>
        private void ReturnToSavePoint()
        {
            PlaceBody(_layout.CellCenter(_savePoint.x, _savePoint.y));
            _touchingSavePoint = true;
            // 단서 자리로 되살아나면 퍼즐 창을 바로 열지 않고, 한 번 벗어났다 돌아와야 열리게 한다.
            for (int i = 0; i < _clues.Length; i++)
            {
                if (_clues[i].Ring == _savePoint.x && _clues[i].Sector == _savePoint.y) _retryClue = i;
            }
            _threats.ClearPushWarnings();
            if (_returnTo != Phase.Reaction || _activeClue != LastClue) return;

            _threats.ClearActive();
            _reactionLeft = _climaxWaves;
            _returnTo = Phase.Interlude;
            _retryClimax = true;
            _recoveryElapsed = 0f;
            _remaining = Mathf.Max(_returnProtection, _beatSeconds);
        }

        /// <summary>
        /// 동공 한가운데 파편에 닿으면 파편을 빛내고 이번 방문의 정리 글을 띄운다.
        /// _ending을 사용하며, 파편 상태, 단계, 대화 칸 글을 바꾼다.
        /// </summary>
        private void Finish()
        {
            _core.Touch();
            ShowMessage(_ending, Phase.Complete);
        }

        /// <summary>
        /// 박동 시간을 진행하고 박동 순간 임시 박동 소리를 내며 미로 맥동을 시작한다. 처음 이동하기 전, 동공으로 가는 길과 끝 글에서는 멈추고, 퍼즐 창이 열린 동안에는 소리만 내지 않는다.
        /// step, _begun, _beatSeconds, _beatVolume, _pulseFadeSeconds를 사용하며, 다음 박동까지 남은 시간과 맥동을 바꾸고,
        /// 박동이면 true와 함께 박동 뒤 지난 시간을 sinceBeat로 내보낸다.
        /// </summary>
        private bool TickHeartbeat(float step, out float sinceBeat)
        {
            sinceBeat = 0f;
            _pulseLeft = Mathf.Max(0f, _pulseLeft - step);
            if (!_begun || _phase == Phase.Pupil || _phase == Phase.Complete) return false;
            _untilBeat -= step;
            if (_untilBeat > 0f) return false;
            _untilBeat += _beatSeconds;
            sinceBeat = _beatSeconds - _untilBeat;
            // 퍼즐 창이 열린 동안(실패 장면 포함)에는 박자만 세고 박동 소리는 내지 않는다.
            if (_phase != Phase.Puzzle && _phase != Phase.Pain) _heartbeat.PlayOneShot(_beatClip, _beatVolume);
            _pulseLeft = _pulseFadeSeconds;
            return true;
        }

        /// <summary>
        /// 낮은 음 두 번으로 박동을 알리는 임시 소리를 만든다.
        /// 입력값은 없으며, 만든 AudioClip을 반환한다.
        /// </summary>
        private static AudioClip MakeHeartbeat()
        {
            const int FREQUENCY = 22050;
            var samples = new float[FREQUENCY / 4];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)FREQUENCY;
                float part = t < 0.1f ? t : t - 0.1f;
                float strength = t < 0.1f ? 1f : 0.66f;
                samples[i] = strength * Mathf.Sin(part * Mathf.PI * 116f) * Mathf.Exp(-part * 30f);
            }
            AudioClip clip = AudioClip.Create("임시 심장 박동", samples.Length, 1, FREQUENCY, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
