using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 흐름: 시작 대화 → 미로 스테이지(미로 탐색, 기억 파편 모으기, 문 앞과 파편 뒤의 대화) → 더 깊은 층 → 심연.
    /// 미로 스테이지에서는 대화 CSV의 trigger 장면이 문에 막힘, 파편 읽기, 새 층을 계기로 나온다.
    /// Play 모드에서는 WASD / 방향키 / 왼쪽 스틱으로 이동하고, 1~4로 대화를 고르고, R로 처음부터 한다.
    /// 대화는 지금 손님의 대화 CSV(ClientCase.DialogueCsv)에서 읽는다.
    /// 에디트 모드에서는 디렉터 인스펙터의 버튼으로 같은 조작을 한다.
    /// </summary>
    [ExecuteAlways]
    public class EyeMazeDirector : MonoBehaviour, IGazeContext
    {
        public enum Mode { Talk, Gaze, Ending }

        /// <summary>단서 칸의 열쇠를 사용했을 때의 결과</summary>
        // 깜빡임이나 미로 변화 중이라 열쇠를 쓰지 못하는 결과 추가
        public enum KeyUseResult { NoLock, Wrong, Right, Busy }

        /// <summary>공용 문구의 손님 이름 칸</summary>
        private const string CLIENT_VAR = "client";
        /// <summary>공용 문구의 손님 3인칭 칸</summary>
        private const string CLIENT_PRONOUN_VAR = "client_pron";
        /// <summary>단서를 다 모은 잠긴 문에 막혔을 때의 계기. 뒤에 문을 여는 플래그가 붙는다</summary>
        private const string TRIGGER_GATE = "gate:";
        /// <summary>단서가 모자란 잠긴 문에 처음 막혔을 때의 계기</summary>
        private const string TRIGGER_GATE_WAIT = "gate_wait:";
        /// <summary>단서가 모자란 잠긴 문에 막힐 때마다 화면 가운데에 띄울 내담자에 대한 의문. 뒤에 문을 여는 플래그가 붙는다</summary>
        private const string TRIGGER_GATE_QUESTION = "gate_question:";
        // 부담감을 없애며 잠긴 문 반복(gate_push)과 부담감(burden) 계기를 지움
        /// <summary>파편을 주웠을 때의 계기. 뒤에 파편 플래그가 붙는다</summary>
        private const string TRIGGER_PICKUP = "pickup:";
        // 층에 들어서도 멈추지 않게 하며 층 진입(layer) 계기를 지움
        /// <summary>잠긴 문에 막힌 것을 기다리는 줄에 넣을 때 쓰는 내부 표시. 꺼낼 때 gate나 gate_wait로 바뀐다</summary>
        private const string PENDING_APPROACH = "approach:";
        /// <summary>두 구슬을 조합할 때의 계기. 뒤에 두 단서 플래그를 +로 이어 붙인다(순서 상관없음)</summary>
        private const string TRIGGER_COMBINE = "combine:";

        [Header("연결")]
        [SerializeField, FormerlySerializedAs("maze")] private IrisMaze _maze;
        [SerializeField, FormerlySerializedAs("cursor")] private GazeCursor _cursor;
        [SerializeField, FormerlySerializedAs("person")] private Person _person;
        [Tooltip("동공 한가운데의 가장 반짝이는 파편")]
        [SerializeField, FormerlySerializedAs("core")] private CoreFragment _core;
        [Tooltip("키 입력을 받을지. 필드 화면에 있을 땐 GameFlow가 끈다")]
        [SerializeField, FormerlySerializedAs("acceptInput")] private bool _acceptInput = true;
        [Tooltip("플래그 목록 (Data/Flags.csv). condition이 있는 계산 플래그를 여기서 읽는다")]
        [SerializeField] private TextAsset _flagsCsv;
        [Tooltip("공용 문구 표 (Data/Loc/UI.csv). 안내/시스템 문구를 여기서 읽는다")]
        [SerializeField] private TextAsset _stringsCsv;
        // 회상 방을 없애며 회상 재생기 연결을 지우고 회상 대본만 남김
        [Tooltip("회상 대본 (Data/Flashbacks.csv). 파편을 주울 때의 감정 변화와 뒤에 나타나는 파편을 여기서 읽는다")]
        [SerializeField] private TextAsset _flashbacksCsv;
        [Tooltip("손님 감정과 눈 표현")]
        [SerializeField] private EyeMazeEmotion _eyeEmotion;
        [Tooltip("눈 깜빡임과 미로 회전, 벽 변화")]
        [SerializeField] private EyeMazeBlink _blink;
        [Tooltip("시선 이동과 벽 부딪힘")]
        [SerializeField] private EyeMazeMovement _movement;
        [Tooltip("문을 연 뒤의 화면 연출")]
        [SerializeField] private EyeMazeDoorFx _doorFx;

        [Header("상태")]
        [SerializeField, FormerlySerializedAs("mode")] private Mode _mode = Mode.Talk;
        [Tooltip("지금 대화 장면 id (대화 CSV의 node)")]
        [SerializeField] private string _currentNodeId;
        [Tooltip("지나온 장면 id들. '다른 질문을 해볼까요?'를 고르면 하나씩 되돌아간다")]
        [SerializeField] private List<string> _nodeHistory = new List<string>();
        [SerializeField, FormerlySerializedAs("message"), TextArea(2, 5)] private string _message;
        [SerializeField, FormerlySerializedAs("inAbyss")] private bool _inAbyss;

        [Header("이야기")]
        [Tooltip("첫 노드가 아닐 때 맨 마지막에 보이는 공통 선택지. 고르면 첫 노드로 돌아간다")]
        [SerializeField, TextArea(1, 2)] private string _returnText = "다른 이야기를 해볼까요?";
        [Tooltip("공통 선택지를 고른 뒤 보이는 문구")]
        [SerializeField, TextArea(1, 2)] private string _returnMessage = "화제를 돌렸다.";
        [SerializeField, FormerlySerializedAs("introMessage"), TextArea(2, 4)] private string _introMessage = "은재는 석 달째 말을 하지 않았다. 눈을 들여다보면 마음속으로 들어갈 수 있다.";
        [SerializeField, TextArea(2, 4)] private string _firstGuide = "Space를 누르면 은재의 눈을 들여다본다.";
        [SerializeField, TextArea(2, 4)] private string _againGuide = "다시 마주 앉았다. Space를 누르면 눈을 들여다본다.";
        [SerializeField, FormerlySerializedAs("idleSituation"), TextArea(2, 4)] private string _idleSituation = "은재가 조용히 나를 바라보고 있다.";
        [SerializeField, FormerlySerializedAs("endingText"), TextArea(3, 6)] private string _endingText;
        [Tooltip("미로를 지나 동공(심연)에 들어섰을 때")]
        [SerializeField, FormerlySerializedAs("abyssMessage"), TextArea(1, 3)] private string _abyssMessage = "그녀의 마음 속 심연에 들어왔다.\n가장 깊은 곳에서 무언가가 반짝인다.";

        [Header("미로 스테이지")]
        [Tooltip("미로를 움직이는 동안 한마디나 안내 글이 대화 칸에 머무는 기본 시간(초)")]
        [SerializeField] private float _barkBaseSeconds = 2f;
        [Tooltip("그 글의 글자 하나마다 더 머무는 시간(초)")]
        [SerializeField] private float _barkSecondsPerChar = 0.08f;

        [Header("문 열림 연출")]
        [Tooltip("추리로 여는 문 앞에서 단서 구슬을 돌리고, 정답을 고르면 결론 구슬로 합쳐 문에 끼우는 연출. 비워 두면 정답 반응 뒤 바로 문이 열린다")]
        [SerializeField] private GateClueOrbit _clueOrbit;
        [Tooltip("대화 칸의 글이 사라진 뒤 대화 칸이 내려가기를 기다리는 시간(초)")]
        [SerializeField] private float _gateRevealLowerSeconds = 0.45f;
        [Tooltip("화면이 열릴 문으로 다가가는 시간(초)")]
        [SerializeField] private float _gateRevealApproachSeconds = 0.8f;
        [Tooltip("문을 비춘 채 사라지기 시작할 때까지 머무는 시간(초)")]
        [SerializeField] private float _gateRevealHoldSeconds = 0.35f;
        [Tooltip("문이 밝게 빛났다가 사라지는 시간(초)")]
        [SerializeField] private float _gateRevealVanishSeconds = 1.1f;
        [Tooltip("문이 사라진 뒤 그 자리를 비추는 시간(초)")]
        [SerializeField] private float _gateRevealAfterSeconds = 0.4f;
        [Tooltip("화면이 원래 자리로 돌아오는 시간(초)")]
        [SerializeField] private float _gateRevealReturnSeconds = 0.7f;

        [Header("결말")]
        [Tooltip("이 손님의 결말들. 가장 반짝이는 파편에 닿거나 특정 선택지를 고르면 끝난다")]
        [SerializeField, FormerlySerializedAs("endings")] private List<EndingDef> _endings = new List<EndingDef>();
        // 신뢰와 부담감을 없애며 truth 신뢰 기준과 leave 신뢰·부담 기준을 지움
        [Tooltip("진짜 결말에 꼭 필요한 기억 파편. 파편에 닿았을 때 이 파편을 주웠으면 truth, 아니면 half 엔딩 (없으면 늘 truth). 케이스를 불러오면 회차 CSV의 key_flag로 찾은 파편으로 바뀐다")]
        [SerializeField, FormerlySerializedAs("keyFragment")] private MemoryFragment _keyFragment;
        [Tooltip("지금 진행 중인 엔딩 id")]
        [SerializeField, FormerlySerializedAs("currentEnding")] private string _currentEnding;
        // 케이스의 회차 CSV에서 읽은 열쇠 파편 Flag ID (비면 파편 조건 없음)
        private string _keyFlag = "";

        [Header("상담 케이스")]
        [Tooltip("지금 눈 속에 불러온 손님")]
        [SerializeField, FormerlySerializedAs("activeCase")] private ClientCase _activeCase;

        [NonSerialized] private bool _fragmentTextShowing;

        [Header("파편 읽은 뒤")]
        [Tooltip("파편을 다 읽고 나면 지금 층을 뺀 나머지 층의 벽을 무작위로 다시 만든다 (멈춰 있는 동안 길을 외우지 못하게)")]
        [SerializeField, FormerlySerializedAs("respawnMazeAfterReading")] private bool _respawnMazeAfterReading = true;
        // 회상을 본 파편 자리의 표시 색 추가
        [Tooltip("회상을 본 파편 자리(기억의 자리)에 남는 표시 색")]
        [SerializeField] private Color _seenMarkColor = new Color(0.6f, 0.95f, 1f, 0.45f);

        [Header("숨은 벽")]
        [Tooltip("손님의 의심이 풀렸을 때 숨은 벽이 다 나타나기까지 걸리는 시간(초)")]
        [SerializeField] private float _hiddenWallRevealSeconds = 0.6f;

        [Header("잠긴 문")]
        [Tooltip("잠긴 문에 새로 닿은 것으로 세기 위해 문에서 떨어져 있어야 하는 시간(초)")]
        [SerializeField] private float _gatePushGap = 0.4f;

        [Header("연출")]
        [SerializeField, FormerlySerializedAs("talkWallAlpha"), Range(0f, 1f)] private float _talkWallAlpha = 0.22f;
        [SerializeField, FormerlySerializedAs("startRing")] private int _startRing;
        [SerializeField, FormerlySerializedAs("startSector")] private int _startSector = 4;
        // 지난 프레임에 의심이 풀려 있었는지. 풀리는 순간 숨은 벽을 번쩍이는 데 쓴다.
        [NonSerialized] private bool _doubtWasCleared;
        // 테스트용으로 정한 상처 단계. 음수면 주운 파편 수를 따른다.
        [NonSerialized] private int _stageOverride = -1;
        // 눈꺼풀 값을 전달할 눈 그림 참조 추가
        [NonSerialized] private EyeVisual _eye;
        // 잠긴 문에 마지막으로 막힌 뒤 지난 시간
        [NonSerialized] private float _gateIdleT;
        // 층 진입 알림을 없애며 마지막 층 기록을 지움
        [NonSerialized] private int _heartIndex;
        [NonSerialized] private List<string> _endingLines;
        [NonSerialized] private readonly HashSet<string> _usedOptions = new HashSet<string>();
        [NonSerialized] private bool _reading;
        // 미로 스테이지 진행 상태, 이미 나온 계기, 기다리는 계기, 한마디 표시 상태
        [NonSerialized] private bool _mazeStage;
        // 시작 대화가 다음 씬으로 넘어가기를 요청했는지
        [NonSerialized] private bool _nextSceneRequested;
        [NonSerialized] private readonly HashSet<string> _firedTriggers = new HashSet<string>();
        [NonSerialized] private readonly List<string> _pendingTriggers = new List<string>();
        [NonSerialized] private float _barkT;
        [NonSerialized] private string _barkText;
        // 읽는 중인 새 파편과, 줍기 전과 읽은 뒤에 이야기를 꺼낼 수 있던 문
        [NonSerialized] private MemoryFragment _pickedFragment;
        [NonSerialized] private readonly HashSet<string> _readyGatesBefore = new HashSet<string>();
        [NonSerialized] private readonly HashSet<string> _readyGatesNow = new HashSet<string>();
        [NonSerialized] private bool _gateHintPending;
        // 자물쇠에 끼워 쓴 열쇠, 맞는 열쇠가 자물쇠로 날아가는 중인지, 자동 문 앞 대화 중인지, 그 대화가 끝날 때 켤 플래그
        [NonSerialized] private readonly HashSet<string> _consumedClues = new HashSet<string>();
        // 조합으로 만든 구슬과 그 색, 단서 칸에 보일 단서 목록과 플래그별 파편
        [NonSerialized] private readonly List<string> _madeKeys = new List<string>();
        [NonSerialized] private readonly Dictionary<string, Color> _madeKeyColors = new Dictionary<string, Color>();
        // 단서별 조각 크기와 그 값을 계산한 대화 장면. 장면이 바뀌면 다시 계산한다.
        [NonSerialized] private readonly Dictionary<string, float> _portionCache = new Dictionary<string, float>();
        [NonSerialized] private DialogueScript _portionScript;
        [NonSerialized] private readonly List<string> _clueList = new List<string>();
        [NonSerialized] private readonly List<string> _gateAskClues = new List<string>();
        [NonSerialized] private readonly Dictionary<string, MemoryFragment> _fragmentByFlag = new Dictionary<string, MemoryFragment>();
        // 조합 대화의 장면과 두 단서
        [NonSerialized] private DialogueScript.Node _combineNode;
        [NonSerialized] private string _combineA;
        [NonSerialized] private string _combineB;
        [NonSerialized] private bool _keyTalkPending;
        // 자물쇠로 날아가는 열쇠와 그 열쇠가 열 문의 플래그, 문이 있는 고리. 날아가는 동안 문이 다시 만들어져도 같은 문을 찾는 데 쓴다.
        [NonSerialized] private string _pendingKey;
        [NonSerialized] private string _pendingGateFlag;
        [NonSerialized] private int _pendingGateRing = -1;
        // 열쇠로 연 문 앞 대화가 끝날 때 문이 열렸다고 알릴지
        [NonSerialized] private bool _keyGateOpened;
        // 문 앞 대화 뒤 문이 열렸다는 한마디는 이동을 막지 않도록 그 글을 기억함
        [NonSerialized] private string _freeMoveBark;
        [NonSerialized] private bool _autoTalk;
        [NonSerialized] private readonly List<string> _deferredFlags = new List<string>();
        // 열리는 연출을 기다리는 문, 지금 연출 중인 문과 진행 시간(0 미만이면 대화 칸의 글이 사라지기를 기다리는 중)
        [NonSerialized] private readonly List<MazeGate> _revealQueue = new List<MazeGate>();
        [NonSerialized] private MazeGate _revealGate;
        [NonSerialized] private float _revealT = -1f;
        // 결론 구슬 연출: 진행 중인지, 합쳐지는 단서, 고른 정답, 열릴 문, 고르기 전에 열려 있던 문
        [NonSerialized] private bool _concluding;
        [NonSerialized] private readonly List<string> _conclusionClues = new List<string>();
        [NonSerialized] private DialogueScript.Choice _conclusionChoice;
        [NonSerialized] private MazeGate _conclusionGate;
        [NonSerialized] private HashSet<MazeGate> _conclusionOpenBefore;
        // 빨간 문 질문에서 시작한 결론 연출이면 그 질문 장면. 끝나면 결론 구슬을 넣는 장면으로 넘어간다
        [NonSerialized] private DialogueScript.Node _conclusionAbyssNode;
        // 문 열림 연출 뒤에 대화 칸에 보일 정답 반응, 마지막 줄 뒤 안내, 그 뒤 갈 장면
        [NonSerialized] private string _afterRevealResponse;
        [NonSerialized] private string _afterRevealNotes;
        [NonSerialized] private string _afterRevealGoto;
        // 상황 글을 대화 칸에 띄울 때: 상황 글을 띄운 장면, 지금 줄을 넘긴 뒤 띄울 상황 글, 대화 칸의 글을 아직 넘기지 않았는지
        [NonSerialized] private string _situationShownNode;
        [NonSerialized] private string _pendingSituation;
        // 미로 안에서 R로 다시 시작하는 중인지. 책상 화면이어도 인사 대신 미로로 바로 들어가게 한다.
        [NonSerialized] private bool _restartToMaze;
        // 이 만남에서 조합 안내를 이미 보였는지
        [NonSerialized] private bool _combineHintShown;
        [NonSerialized] private bool _messageUnread;
        // 파편을 주운 뒤 대화 칸에 차례로 띄울 조사 글
        [NonSerialized] private readonly Queue<string> _lineQueue = new Queue<string>();
        // 마지막으로 막힌 잠긴 문과, 지금 의문 문장을 띄우고 있는 문
        [NonSerialized] private MazeGate _lastBlockedGate;
        [NonSerialized] private MazeGate _questionGate;
        [NonSerialized] private float _readT;
        [NonSerialized] private bool _typingPrev;
        [NonSerialized] private readonly List<ChoiceView> _choices = new List<ChoiceView>();
        // 여러 줄 결과를 한 줄씩 넘기는 상태
        [NonSerialized] private readonly List<string> _responseLines = new List<string>();
        [NonSerialized] private int _responseIndex;
        // 넘기는 대답 줄을 보일 때마다 대화 기록에 남길지
        [NonSerialized] private bool _logResponseLines = true;
        [NonSerialized] private string _pendingGoto;
        [NonSerialized] private int _responseDoneFrame = -1;
        // 손님이 자기 이름을 말하기 전이라 이름을 ???로 보이는 중인지
        [NonSerialized] private bool _nameHidden;
        // 화면에 보이는 선택지의 CSV 순번 목록 추가
        [NonSerialized] private readonly List<int> _visibleChoiceIndices = new List<int>();
        // 마지막으로 상황 문구를 대화 기록에 남긴 장면 추가
        [NonSerialized] private DialogueScript.Node _loggedNode;
        // 시선이 칸을 벗어날 때까지 줍지 않는 새로 나타난 파편
        [NonSerialized] private readonly List<MemoryFragment> _pickupWait = new List<MemoryFragment>();
        // 층 맞추기 퍼즐을 열어 둔 파편, 다 맞춘 퍼즐 안에서 파편 글을 읽는 중인지
        [NonSerialized] private MemoryFragment _puzzleFragment;
        [NonSerialized] private bool _puzzleReading;
        // 책상 화면을 쓰는 씬인지. GameFlow가 시작할 때 알린다.
        [NonSerialized] private bool _deskView;

        /// <summary>화면에 보여줄 선택지 하나 (뒤로가기 포함)</summary>
        // 빨간 문 질문에서 문을 여는 답을 골라 구슬 넣는 장면을 보여 줄 때 알림 추가
        // 알림에 넘기는 값을 넣을 구슬의 색과 모양 씨앗으로 바꿈
        /// <summary>빨간 문 질문에서 문을 여는 답을 골랐을 때 넣을 구슬의 색과 모양 씨앗(결론 구슬이면 섞은 색과 결론 문장 씨앗)을 함께 알린다. 받은 쪽은 구슬 넣는 장면을 보여 준 뒤 StartKeyTalk를 부른다.</summary>
        public event Action<Color, int> AnswerOrbChosen;

        public struct ChoiceView
        {
            public string Text;
            public bool Available;
            public bool IsBack;
            /// <summary>아직 켜지지 않은 need 플래그들</summary>
            public string Missing;
            // 빨간 문 질문의 답이 쓰는 구슬 플래그 추가
            /// <summary>이 답이 쓰는 구슬의 단서 플래그. 빨간 문 질문의 고를 수 있는 답이 아니면 null이다.</summary>
            public string OrbFlag;
        }

        public IrisMaze Maze => _maze;
        public GazeCursor Cursor => _cursor;
        public Person Person => _person;
        public Mode CurrentMode => _mode;
        public bool AcceptInput => _acceptInput;
        public string Message => _message;
        /// <summary>켜져 있으면 들여다보는 동안 깜빡임 시간을 세지 않아 눈이 깜빡이지 않는다. SetBlinkPaused로 바꾼다.</summary>
        public bool BlinkPaused { get; private set; }
        /// <summary>눈을 깜빡이는 중이거나 뜬 직후라 움직일 수 없는지</summary>
        // 문을 연 뒤 눈이 경련하는 동안도 깜빡이는 중으로 침
        public bool IsBlinking => BlinkPlaying || BlinkRecovering || DoorConvulsing || AbyssPulling;
        /// <summary>빨간 문을 연 뒤 시선이 심연으로 빨려 들어가는 중인지</summary>
        public bool IsAbyssPulling => AbyssPulling;
        // 눈과 미로가 없는 씬에서는 깜빡임, 이동, 문 연출, 감정 컴포넌트를 두지 않아도 되므로, 없으면 해당 연출이 없는 것으로 본다.
        private bool BlinkPlaying => _blink != null && _blink.IsPlaying;
        private bool BlinkRecovering => _blink != null && _blink.IsRecovering;
        private bool RespawnPlaying => _blink != null && _blink.IsRespawnPlaying;
        private bool WallChangePlaying => _blink != null && _blink.IsWallChangePlaying;
        private bool DoorConvulsing => _doorFx != null && _doorFx.IsConvulsing;
        private bool AbyssPulling => _doorFx != null && _doorFx.IsAbyssPulling;
        private bool DoorChangeAfterZoom => _doorFx != null && _doorFx.ChangeAfterZoom;
        /// <summary>이 씬에 눈과 미로가 있는지. 없으면 들여다보기와 미로 스테이지에 들어가지 않는다.</summary>
        public bool HasMaze => _maze != null && _cursor != null;
        /// <summary>시선 이동과 칸 단위 이동 설정을 맡는 컴포넌트</summary>
        public EyeMazeMovement Movement => _movement;
        /// <summary>문을 연 뒤의 화면 연출을 맡는 컴포넌트</summary>
        public EyeMazeDoorFx DoorFx => _doorFx;
        /// <summary>동공 한가운데의 가장 반짝이는 파편</summary>
        public CoreFragment Core => _core;
        /// <summary>손님의 의심이 풀려 숨은 벽을 보여 줄 때인지. 의심 플래그가 없는 손님은 처음부터 풀린 것으로 본다.</summary>
        public bool DoubtCleared => _activeCase == null || string.IsNullOrEmpty(_activeCase.DoubtFlag) || Flags.IsOn(_activeCase.DoubtFlag);
        public string IdleSituation => _activeCase != null && !string.IsNullOrEmpty(_activeCase.IdleSituation) ? _activeCase.IdleSituation : _idleSituation;
        /// <summary>지금 손님의 결말 목록 (엔딩 CSV가 바뀌면 바로 반영된다)</summary>
        public List<EndingDef> Endings => _activeCase != null ? _activeCase.Endings : _endings;
        private string IntroText => _activeCase != null && !string.IsNullOrEmpty(_activeCase.IntroMessage) ? _activeCase.IntroMessage : _introMessage;
        private string AbyssText => _activeCase != null && !string.IsNullOrEmpty(_activeCase.AbyssMessage) ? _activeCase.AbyssMessage : _abyssMessage;
        public ClientCase ActiveCase => _activeCase;
        // 부담감과 신뢰를 없애며 부담감 막대용 눈꺼풀 값, 부담감, 휴식 신호, 신뢰 기준 공개를 지움
        /// <summary>눈꺼풀이 닫힌 정도 (0~1)</summary>
        public float BlinkAmount => _blink != null ? _blink.Amount : 0f;
        public string ReturnText => Strings.Get("ui.return_choice", _returnText);

        /// <summary>대화 중이고 시작 장면이 아니며 4번 칸이 비어 있으면 처음 이야기로 돌아가는 공통 선택지를 고를 수 있다. 상담에서 이 선택지를 끄면 고를 수 없다.</summary>
        public bool CanReturnToStart
        {
            get
            {
                // CSV 장면 기준으로 판단하고 뒤로가기가 4번 칸을 차지하면 숨긴다.
                DialogueScript.Node node = CurrentNode;
                // 뒤로가기가 있는 장면에는 공통 선택지를 만들지 않음
                // 빠져나가는 선택지를 막은 장면에도 만들지 않는다.
                return !_mazeStage && _mode == Mode.Talk && node != null && node != Script.Root && !CanGoBack && node.BackLabel != DialogueScript.NoExit
                       && (_activeCase == null || _activeCase.ReturnToStartChoice);
            }
        }

        /// <summary>시작 대화가 끝나 미로 스테이지에 들어와 있는지</summary>
        public bool MazeStage => _mazeStage;
        /// <summary>시작 대화의 반응을 다 보여 주고 다음 씬으로 넘어가기를 요청했는지</summary>
        public bool NextSceneRequested => _nextSceneRequested;
        // 결론 구슬 연출 중에는 미로로 돌아가는 선택지를 숨김
        /// <summary>미로 스테이지의 대화 중이라 다시 미로로 돌아가는 공통 선택지를 고를 수 있는지. 대답을 읽는 중이나 결론 구슬 연출 중에는 고를 수 없다.</summary>
        public bool CanResumeMaze => _mazeStage && _mode == Mode.Talk && !IsReadingResponse && !_concluding;
        /// <summary>맞는 구슬을 끼운 뒤 선택지 없이 이어지는 문 앞 대화 중인지</summary>
        public bool IsAutoTalk => _autoTalk;
        /// <summary>추리 질문 문의 질문에 답하는 대화 중인지. 질문은 대화 칸에 보인다.</summary>
        public bool IsGateAsk => _mazeStage && _mode == Mode.Talk && CurrentNode != null && CurrentNode.Trigger.StartsWith(TRIGGER_GATE_QUESTION);
        /// <summary>다시 미로로 돌아가는 공통 선택지의 글</summary>
        public string ResumeText => _combineNode != null
            ? Strings.Get("dialogue.cancel_combine", "(조합을 그만둔다.)")
            : Strings.Get("dialogue.resume_maze", "(말없이 다시 눈을 들여다본다.)");
        /// <summary>단서 칸에 단서(주운 파편이나 조합한 구슬)가 새로 들어올 때. 단서 플래그를 넘긴다</summary>
        public event Action<string> ClueAdded;
        /// <summary>조합 대화가 끝날 때. 만든 구슬 플래그를 넘기고, 틀렸거나 그만두면 null을 넘긴다</summary>
        public event Action<string> CombineFinished;
        // 다시 시작한 횟수를 알려 화면 연출이 남은 상태를 지우게 함
        /// <summary>상담을 처음부터 다시 시작한 횟수. 바뀌면 남아 있던 화면 연출을 지운다.</summary>
        public int ResetCount { get; private set; }
        /// <summary>조합 화면이 열려 있는지</summary>
        public bool IsCombining { get; private set; }
        // 열쇠가 자물쇠로 날아가는 중인지 조합 메뉴에서 알 수 있게 공개함
        /// <summary>맞는 열쇠가 자물쇠로 날아가는 중이라 아직 문을 열지 않았는지</summary>
        public bool KeyTalkPending => _keyTalkPending;
        /// <summary>조합 화면에서 처음 고른 단서 플래그</summary>
        public string CombineFirst { get; private set; }
        /// <summary>파편의 층 맞추기 퍼즐이 열려 있는지</summary>
        public bool IsPuzzleOpen => _puzzleFragment != null;

        /// <summary>지금 화면 가운데에 띄울 잠긴 문의 의문 문장(이름 칸을 채우기 전 글). 그 문 옆에 있는 동안만 있고, 없으면 null이다.</summary>
        public string ActiveGateQuestion { get; private set; }

        /// <summary>미로를 지나 동공 안(심연)에 들어와 있는지</summary>
        public bool InAbyss => _mode == Mode.Gaze && _inAbyss;
        /// <summary>파편 요약 패널을 열 수 있는 상태인지</summary>
        public bool CanOpenRecap => Application.isPlaying && _acceptInput && _mode != Mode.Ending && !_inAbyss && !_reading
            && !IsReadingResponse && !BlinkPlaying && !WallChangePlaying && !ModalInput.Blocks(Modal.DialogueLog)
            // 문을 연 뒤 경련하거나 심연으로 빨려 들어가는 중에는 조사하기 창을 열지 않음
            && !DoorConvulsing && !AbyssPulling;

        /// <summary>
        /// 시선이 움직일 수 없는 상태인지. 들여다보는 중이 아니거나, 파편을 읽거나, 깜빡임과 벽 변화, 문 연출 중이거나,
        /// 대화 칸의 글이 이동을 막거나, 열쇠를 끼우거나 조합하는 중이면 true다.
        /// </summary>
        public bool SteerBlocked => _mode != Mode.Gaze || _reading || BlinkPlaying || BlinkRecovering || RespawnPlaying
            || DoorConvulsing || AbyssPulling || DoorChangeAfterZoom
            // 문 앞 대화 뒤 문이 열렸다는 한마디가 떠 있을 때는 움직일 수 있게 함
            || (MessageHoldsMaze && _message != _freeMoveBark)
            || _keyTalkPending || IsCombining;

        /// <summary>파편을 읽는 중이면 시선이 멈춘다.</summary>
        public bool IsReading => _mode == Mode.Gaze && _reading;

        /// <summary>미로 스테이지에서 움직이는 중에 대화 칸에 글이 떠 있어 이동을 멈춰야 하는지. Space로 글을 넘기면 다시 움직인다.</summary>
        public bool MessageHoldsMaze => _mazeStage && _mode == Mode.Gaze && !_reading && !string.IsNullOrEmpty(_message);

        /// <summary>파편을 주운 뒤의 조사 글이나 그 파편의 대화가 아직 이어지는 중이라 단서 칸을 꺼내지 말아야 하는지</summary>
        public bool ClueRevealHeld => _lineQueue.Count > 0 || MessageHoldsMaze || (_mazeStage && _mode == Mode.Talk) || IsRevealingGate
            || _pendingTriggers.Exists(k => k.StartsWith(TRIGGER_PICKUP));

        /// <summary>
        /// 시작 대화의 장면 상황 글을 가운데 상황 창 대신 대화 칸에 한 줄로 띄울지. 책상 화면의 시작 대화 동안 GameFlow가 켠다.
        /// </summary>
        public bool SituationInDialogue { get; private set; }

        /// <summary>
        /// 왼쪽 아래 손님 얼굴 칸을 숨길지. 책상 화면을 쓰는 씬에서 미로에 들어가기 전까지 숨긴다.
        /// </summary>
        public bool ClientFaceHidden => _deskView && !_mazeStage;

        /// <summary>
        /// 엔딩 뒤 대사(after)를 엔딩 대사의 마지막 줄로 대화 칸에 띄울지. 책상 화면을 쓰는 씬에서 켠다.
        /// </summary>
        public bool AfterLineInEnding => _deskView;

        /// <summary>
        /// 상황 글을 대화 칸에 띄우는 중에, 대화 칸의 지금 줄이 손님의 말이 아니라 주인공의 생각이나 서술인지.
        /// 큰따옴표로 시작하는 줄을 손님의 말로 본다.
        /// </summary>
        public bool ShowingThought => SituationInDialogue && _mode == Mode.Talk && !string.IsNullOrEmpty(_message) && !IsSpokenLine(_message);

        /// <summary>
        /// 상황 글을 대화 칸에 띄우는 중에, 대화 칸의 지금 줄이 대사 파일에서 주인공의 생각(speaker=player)으로 표시한 줄인지.
        /// 책상 화면에서 손님 그림을 어둡게 할 때 쓴다. 표시 없는 서술 줄은 생각으로 보지 않는다.
        /// </summary>
        public bool ShowingPlayerThought => SituationInDialogue && _mode == Mode.Talk && IsPlayerThought(_message);

        /// <summary>문이 열리는 연출을 보여 주는 중인지. 이때는 움직이거나 단서 칸을 열 수 없다.</summary>
        public bool IsRevealingGate => _revealGate != null;

        /// <summary>추리 문의 정답을 골라 결론 구슬 연출을 보여 주는 중인지. 이때는 선택지와 대화 칸을 숨기고 움직일 수 없다.</summary>
        public bool IsConcluding => _concluding;

        /// <summary>결론 구슬 연출에서 하나로 합쳐지는 단서들</summary>
        public IReadOnlyList<string> ConclusionClues => _conclusionClues;

        /// <summary>결론 구슬 아래에 새겨지는 결론 문장. 고른 정답의 글이다.</summary>
        public string ConclusionText => _conclusionChoice != null ? _conclusionChoice.Text : "";

        /// <summary>결론 구슬이 날아가 박힐 문의 월드 위치</summary>
        public Vector3 ConclusionGateWorld => _conclusionGate != null ? _conclusionGate.WorldCenter : Vector3.zero;

        // 빨간 문 결론 연출인지 알려 결론 구슬이 문으로 날아가지 않게 함
        /// <summary>빨간 문 질문에서 시작한 결론 연출인지. 이때는 결론 구슬이 문으로 날아가지 않고 구슬 넣는 장면으로 넘어간다.</summary>
        public bool ConcludesToAbyss => _conclusionAbyssNode != null;

        /// <summary>추리 문 앞에서 틀린 답을 고른 횟수. 바뀌면 돌던 단서 구슬이 흔들린다.</summary>
        public int GateAskMisses { get; private set; }

        /// <summary>문이 열리는 연출에서 화면이 문으로 다가간 정도. 0이면 원래 자리, 1이면 문을 크게 비춘 자리다.</summary>
        public float GateRevealZoom
        {
            get
            {
                if (_revealGate == null || _revealT < 0f) return 0f;
                float t = _revealT - _gateRevealLowerSeconds;
                if (t <= 0f) return 0f;
                if (t < _gateRevealApproachSeconds) return Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, _gateRevealApproachSeconds));
                t -= _gateRevealApproachSeconds + _gateRevealHoldSeconds + _gateRevealVanishSeconds + _gateRevealAfterSeconds;
                if (t <= 0f) return 1f;
                return 1f - Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, _gateRevealReturnSeconds));
            }
        }

        /// <summary>문이 열리는 연출에서 화면이 다가갈 문의 월드 자리. 연출 중이 아니면 원점이다.</summary>
        public Vector3 GateRevealTarget => _revealGate != null ? _revealGate.WorldCenter : Vector3.zero;

        /// <summary>선택지 결과를 한 줄씩 넘기는 중인지. 이때는 선택지와 들여다보기 전환을 받지 않는다.</summary>
        public bool IsReadingResponse => _mode == Mode.Talk && _responseLines.Count > 0;
        /// <summary>미로 스테이지로 이어지는 반응의 마지막 줄이 떠 있는지. 이 줄을 넘기면 미로가 시작된다.</summary>
        public bool AtMazeEntry => IsReadingResponse && (_pendingGoto == DialogueScript.MazeGoto || _pendingGoto == DialogueScript.NextSceneGoto) && _responseIndex >= _responseLines.Count - 1;
        // 마지막 결과 줄을 넘긴 그 프레임의 Space가 들여다보기를 켜지 않게 한다.
        private bool BlockTalkKeys => IsReadingResponse || _responseDoneFrame == Time.frameCount;
        /// <summary>대답 줄을 넘기는 중이거나 마지막 줄을 막 넘긴 프레임이라 선택지를 고를 수 없는지</summary>
        public bool TalkKeysBlocked => BlockTalkKeys;

        /// <summary>엔딩 대사를 끝까지 봤는지 (그 다음 입력부터 필드로 돌아갈 수 있음)</summary>
        public bool HeartFinished => _mode == Mode.Ending && _heartIndex >= EndingLines.Count - 1;

        public EndingDef CurrentEnding => FindEnding(_currentEnding);
        /// <summary>지금 손님의 대화 (CSV를 읽은 것)</summary>
        public DialogueScript Script => _activeCase != null ? _activeCase.Script : null;

        /// <summary>지금 대화 장면. id가 비었거나 CSV에 없으면 시작 장면</summary>
        public DialogueScript.Node CurrentNode
        {
            get
            {
                DialogueScript s = Script;
                if (s == null) return null;
                return s.Find(_currentNodeId) ?? s.Root;
            }
        }

        /// <summary>지금 장면에서 뒤로가기('다른 질문을 해볼까요?')를 보여줄지</summary>
        public bool CanGoBack
        {
            get
            {
                // 미로 스테이지의 대화에는 뒤로가기 대신 미로로 돌아가는 공통 선택지가 붙는다.
                DialogueScript.Node n = CurrentNode;
                return !_mazeStage && n != null && n != Script.Root && n.BackLabel != DialogueScript.NoBack && n.BackLabel != DialogueScript.NoExit;
            }
        }

        /// <summary>지금 케이스의 파편만 (다른 손님의 파편 묶음은 꺼져 있음)</summary>
        public MemoryFragment[] Fragments => _maze != null ? _maze.GetComponentsInChildren<MemoryFragment>(false) : new MemoryFragment[0];

        /// <summary>눈을 들여다보는 중인지</summary>
        public bool Gazing => _mode == Mode.Gaze;
        public bool CanGaze => _mode == Mode.Talk && HasMaze;
        public MazeLayer CursorLayer => _maze != null && _cursor != null ? _maze.GetLayer(_maze.LayerOfRing(_cursor.Ring)) : null;

        private string Name => _person != null ? _person.DisplayName : _activeCase != null ? _activeCase.PersonName : "그 사람";

        /// <summary>대화창 이름 칸에 쓸 지금 손님 이름(원래 이름). 자기 이름을 말하기 전이면 ???이다.</summary>
        public string SpeakerName => _nameHidden ? Strings.UNKNOWN_SPEAKER : _person != null ? _person.DisplayName : _activeCase != null ? _activeCase.PersonName : "";

        private List<string> EndingLines
        {
            get
            {
                if (_endingLines == null) _endingLines = BuildEndingLines(CurrentEnding, null);
                return _endingLines;
            }
        }

        void OnValidate()
        {
            Strings.Load(_stringsCsv);
            Flags.LoadDefinitions(_flagsCsv);
            // 회상 대본을 Flags.csv와 같은 때에 읽는다
            FlashbackScript.Load(_flashbacksCsv);
            EyeHooks.Repaint();
        }

        void Awake() => Strings.Load(_stringsCsv);

        void Start()
        {
            // 씬에 저장된 시선 위치와 무관하게 Play는 시작 칸에서 시작한다.
            // 미로 없이 시작 대화만 하는 책상 씬에는 시선과 미로가 없다.
            if (Application.isPlaying && _cursor != null) _cursor.SnapTo(_startRing, _startSector);
            // 씬에 저장된 상담은 LoadCase를 거치지 않으므로 Play 시작 때 그 상담의 시작 감정으로 맞춘다.
            if (Application.isPlaying && _eyeEmotion != null) _eyeEmotion.ResetLook(_activeCase, _eye);
            // 씬에 저장된 상담으로 시작해도 층 문 플래그가 들어간 미로로 새로 만든다.
            if (Application.isPlaying && _activeCase != null && _maze != null) RebuildMaze(_activeCase, true);
            // 처음부터 의심이 풀려 있는 손님은 숨은 벽을 번쩍이지 않고 바로 보인다.
            if (Application.isPlaying) SyncHiddenWalls();
        }

        /// <summary>
        /// 손님의 층 문 플래그를 미로에 알리고, generate가 켜져 있으면 그 손님의 시드로 미로를 새로 만든다.
        /// c(손님)와 generate를 사용하며, 미로의 문 플래그 목록과 벽을 바꾼다.
        /// </summary>
        private void RebuildMaze(ClientCase c, bool generate)
        {
            // 이 손님의 층 문을 여는 플래그를 미로에 알린다.
            _maze.SetGateFlags(c.GateFlags);
            // 손님의 홍채 무늬 장과, 그 장을 나눠 막을 단계 수(파편 수)를 미로에 알린다.
            _maze.SetPatternSheets(c.IrisPattern);
            _maze.ComplexityStages = c.Fragments().Count;
            // 손님이 정해 둔 마지막 층 구조 씨앗을 미로에 알림
            _maze.SetLayerSeedPool(_maze.LayerCount - 1, c.LastLayerSeeds, c.LastLayerCells(_maze), c.AbyssGateAfterIndex);
            if (generate) _maze.Generate(c.MazeSeed);
        }

        void OnEnable()
        {
            Strings.Load(_stringsCsv);
            Flags.Values = FlagValue;
            Flags.LoadDefinitions(_flagsCsv);
            // 회상 대본을 Flags.csv와 같은 때에 읽는다
            FlashbackScript.Load(_flashbacksCsv);
            BindParts(true);
        }

        void OnDisable() => BindParts(false);

        /// <summary>
        /// 시선 이동, 깜빡임, 문 연출 컴포넌트에 만남 상태를 넘기고 그 알림을 구독하거나 구독을 푼다.
        /// on을 사용하며, 각 컴포넌트의 상태 참조와 이벤트 구독을 바꾼다. 없는 컴포넌트는 건너뛴다.
        /// </summary>
        private void BindParts(bool on)
        {
            if (_movement != null)
            {
                _movement.Bind(this);
                _movement.Moved -= OnMoved;
                _movement.GateBlocked -= GateBlocked;
                _movement.EnteredAbyss -= EnterAbyss;
                _movement.CoreTouched -= TouchCore;
                _movement.MessageRaised -= ShowMessage;
                if (on)
                {
                    _movement.Moved += OnMoved;
                    _movement.GateBlocked += GateBlocked;
                    _movement.EnteredAbyss += EnterAbyss;
                    _movement.CoreTouched += TouchCore;
                    _movement.MessageRaised += ShowMessage;
                }
            }
            if (_blink != null) _blink.Bind(this);
            if (_doorFx != null)
            {
                _doorFx.Bind(this);
                _doorFx.DoorOpened -= ShowDoorOpenedBark;
                _doorFx.DoorTalkReady -= StartDoorTalk;
                _doorFx.ChangeStarted -= OnDoorChangeStart;
                _doorFx.CoreTouched -= TouchCore;
                if (on)
                {
                    _doorFx.DoorOpened += ShowDoorOpenedBark;
                    _doorFx.DoorTalkReady += StartDoorTalk;
                    _doorFx.ChangeStarted += OnDoorChangeStart;
                    _doorFx.CoreTouched += TouchCore;
                }
            }
        }

        /// <summary>
        /// 계산 플래그의 condition에서 쓰는 수치를 알려준다. 신뢰(trust)는 값을 주지 않아 신뢰로 계산하는 플래그는 늘 꺼져 있다.
        /// name(dilation)을 사용하며, 지금 상대의 값 또는 null을 반환한다.
        /// </summary>
        private float? FlagValue(string name)
        {
            switch (name)
            {
                // 신뢰를 없애며 trust 값을 지워 신뢰 비교가 늘 거짓이 되게 함
                case "dilation": return _person != null ? _person.Dilation : (float?)null;
                default: return null;
            }
        }

        void Update()
        {
            if (_maze != null)
            {
                // 회상 방을 없애며 회상 재생기의 미로 투명도를 곱하던 것을 지움
                float a = _mode == Mode.Gaze ? 1f : _talkWallAlpha;
                if (!Mathf.Approximately(_maze.WallAlpha, a)) _maze.WallAlpha = a;
            }
            if (_movement != null) _movement.ApplyCursorColor(Application.isPlaying);

            if (!Application.isPlaying)
            {
                if (_blink != null && _blink.Amount != 0f) _blink.Amount = 0f;
                return;
            }

            // 만남 중 장면이 바뀌면 그 장면의 상황 문구를 대화 기록에 남긴다. 대답 줄을 넘기는 중이면 다 넘긴 뒤에 남긴다.
            if (_acceptInput && _mode != Mode.Ending && !IsReadingResponse) LogSituation();

            float dt = Time.deltaTime;
            if (_movement != null) _movement.TickFlash(dt);
            TickBark(dt);
            TickPuzzleReading();
            TickGateQuestion();
            // 의심이 풀리면 숨은 벽을 번쩍이며 서서히 보이고, 다시 의심하면 서서히 숨긴다.
            if (_maze != null)
            {
                bool cleared = DoubtCleared;
                if (cleared && !_doubtWasCleared) _maze.FlashHiddenWalls();
                _doubtWasCleared = cleared;
                _maze.HiddenWallAlpha = Mathf.MoveTowards(_maze.HiddenWallAlpha, cleared ? 1f : 0f, dt / Mathf.Max(0.01f, _hiddenWallRevealSeconds));
            }

            // 감기, 완전히 감김, 뜨기 순서로 진행하고 눈꺼풀 값을 눈 그림에 전달한다.
            if (_blink != null) _blink.TickRecover(dt);
            // 문을 연 뒤의 경련, 문 쪽으로 다가가기, 심연으로 빨려 들어가기를 진행한다.
            if (_doorFx != null) _doorFx.Tick(dt);
            if (_blink != null) _blink.Advance(dt);
            if (_eye == null && _maze != null) _eye = _maze.GetComponentInParent<EyeVisual>();
            if (_eye != null) _eye.Closed = BlinkAmount;
            // 감정 전환을 진행하고 눈 표현을 전달한다.
            if (_eyeEmotion != null) _eyeEmotion.Tick(dt, _mode == Mode.Gaze, _eye);

            // 벽에 부딪힌 뒤 밀려남, 대기 시간, 초점 요동을 진행한다.
            if (_movement != null) _movement.Tick(dt);
            // 잠긴 문에서 떨어져 있던 시간을 잰다.
            TickGatePush(dt);

            // 파편을 읽은 뒤의 벽 변화 연출을 진행한다.
            if (_blink != null) _blink.TickRespawnEffect(dt);
            // 부담감을 없애며 들여다보는 동안 부담감을 채우던 것을 지움
            // 성도 퍼즐이 열려 있는 동안에도 깜빡임 시간을 세지 않음
            if (_mode == Mode.Gaze && !_inAbyss && !_reading && !IsPuzzleOpen)
            {
                // 벽 변화 연출 중에는 깜빡임 시간을 세지 않는다.
                // 파편 글처럼 이동을 막는 글이 떠 있는 동안은 깜빡임 시간을 세지 않고, 파편 글이 다 닫히면 처음부터 셈
                bool textHolds = _lineQueue.Count > 0 || (MessageHoldsMaze && _message != _freeMoveBark);
                if (_fragmentTextShowing && !textHolds) { _fragmentTextShowing = false; if (_blink != null) _blink.RestartInterval(); }
                // 문 여는 장면과 문을 연 뒤의 경련, 심연으로 빨려 들어가는 중에도 깜빡임 시간을 세지 않음
                // 대화 끝에 다가간 화면이 돌아오는 동안에도 깜빡임 시간을 멈춤
                bool blinkHeld = RespawnPlaying || BlinkPaused || _keyTalkPending || DoorConvulsing || AbyssPulling || DoorChangeAfterZoom || textHolds;
                // 깜빡임이 시작되면 밀려남과 초점 요동을 멈춘다.
                if (!blinkHeld && _blink != null && _blink.TickInterval(dt) && _movement != null) _movement.StopBump();
            }
            if (_reading) _readT += dt;

            // 대화 기록 창이 열려 있으면 입력을 받지 않는다.
            // 파편 요약 패널이나 상황 창이 열려 있어도 입력을 받지 않는다.
            // 상담 기록 홀로그램 큰 창이 열려 있을 때도 막도록 조건 추가
            if (!_acceptInput || ModalInput.Blocks(Modal.Encounter))
            {
                // 필드 화면에서는 입력을 받지 않는다.
                if (_movement != null) _movement.Halt();
                _typingPrev = Typewriter.AnyTyping;
                return;
            }
            // 문이 열리는 연출이 시작되면 끝날 때까지 입력을 받지 않는다. 그 전에는 남은 글을 넘길 수 있다.
            if (IsRevealingGate && _revealT >= 0f)
            {
                if (_movement != null) _movement.Halt();
                _typingPrev = Typewriter.AnyTyping;
                return;
            }
            // 결론 구슬 연출 중에는 GateClueOrbit이 끝을 알릴 때까지 입력을 받지 않는다.
            if (_concluding)
            {
                if (_movement != null) _movement.Halt();
                _typingPrev = Typewriter.AnyTyping;
                return;
            }
            ShowSituationInDialogue();
            ProcessTriggers();
            HandleInput(dt);
            _typingPrev = Typewriter.AnyTyping;
        }

        // 바깥에서 바꾸는 상태

        /// <summary>
        /// 키 입력을 받을지 정한다. 필드 화면에 있거나 장면이 바뀌는 동안 GameFlow가 끈다.
        /// on을 사용하며, _acceptInput을 바꾼다.
        /// </summary>
        public void SetInputEnabled(bool on) => _acceptInput = on;

        /// <summary>
        /// 대화 칸에 안내 글을 띄운다. 미로 스테이지에서 움직이는 중이면 Space로 넘길 때까지 이동을 멈춘다.
        /// text를 사용하며, _message를 바꾼다.
        /// </summary>
        public void ShowMessage(string text) => _message = text;

        /// <summary>
        /// 들여다보는 동안 깜빡임 시간을 세지 않게 하거나 다시 세게 한다.
        /// paused를 사용하며, BlinkPaused를 바꾼다.
        /// </summary>
        public void SetBlinkPaused(bool paused) => BlinkPaused = paused;

        /// <summary>
        /// 이 씬이 책상 화면을 쓰는지 알린다. 켜면 미로 전까지 얼굴 칸을 숨기고, 엔딩 뒤 대사를 엔딩 마지막 줄로 띄운다.
        /// on을 사용하며, _deskView를 바꾼다.
        /// </summary>
        public void UseDeskView(bool on) => _deskView = on;

        /// <summary>
        /// 책상 화면의 시작 대화 중인지 알린다. 켜져 있으면 장면 상황 글을 상황 창 대신 대화 칸에 띄운다.
        /// on을 사용하며, SituationInDialogue를 바꾼다.
        /// </summary>
        public void SetDeskTalk(bool on) => SituationInDialogue = on;

        // 케이스

        /// <summary>
        /// 손님 한 명의 데이터(대화/파편/결말/미로)를 불러오고 처음 상태로 되돌린다.
        /// c를 사용하며, 디렉터의 이야기 설정과 파편 묶음, 대화 루트의 활성 상태, 미로를 바꾼다.
        /// </summary>
        public void LoadCase(ClientCase c)
        {
            if (c == null) return;
            _activeCase = c;
            if (_person != null) _person.DisplayName = c.PersonName;
            _nameHidden = c.HideNameUntilIntro;
            _endings = c.Endings;
            // 신뢰와 부담감을 없애며 엔딩 판정 기준은 열쇠 파편만 읽음. 열쇠 파편을 못 찾으면 알리고, 파편 조건은 충족되지 않은 것으로 본다.
            _keyFlag = c.KeyFlag;
            _keyFragment = c.FindKeyFragment(out string keyError);
            if (keyError.Length > 0) Debug.LogError($"[엔딩 판정] {keyError} truth 엔딩은 나오지 않는다.", c);
            if (!string.IsNullOrEmpty(c.IntroMessage)) _introMessage = c.IntroMessage;
            if (!string.IsNullOrEmpty(c.IdleSituation)) _idleSituation = c.IdleSituation;
            if (!string.IsNullOrEmpty(c.AbyssMessage)) _abyssMessage = c.AbyssMessage;

            ClientCase[] all = FindObjectsByType<ClientCase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ClientCase other in all)
                foreach (GameObject g in other.FragmentGroups)
                    if (g != null && g.activeSelf != (other == c)) g.SetActive(other == c);

            if (_maze != null) RebuildMaze(c, Application.isPlaying || _maze.Seed != c.MazeSeed);
            ResetAll();
        }

        /// <summary>
        /// 공용 문구 속 {client}(손님 이름)와 {client_pron}(손님 3인칭) 칸을 지금 손님의 현재 언어 값으로 채운다.
        /// {client|이/가}처럼 조사를 함께 적으면 이름 받침에 맞춰 붙인다. 이름은 name.원래이름, 3인칭은 pron.원래이름 key에서 읽는다.
        /// s와 지금 케이스를 사용하며, 채운 문구를 반환한다.
        /// </summary>
        public string Personalize(string s) => PersonalizeFor(_activeCase, s);

        /// <summary>
        /// Personalize와 같지만 지금 손님 대신 c의 이름과 3인칭으로 채운다.
        /// 대화 기록처럼 나중에 다시 그리는 글이, 그 뒤에 바뀐 손님 이름을 쓰지 않게 할 때 쓴다.
        /// c와 s를 사용하며, 채운 문구를 반환한다.
        /// </summary>
        public static string PersonalizeFor(ClientCase c, string s)
        {
            if (string.IsNullOrEmpty(s) || c == null) return s;
            string name = c.PersonName;
            s = Strings.Fill(s, CLIENT_PRONOUN_VAR, Strings.Get(Strings.PRONOUN_PREFIX + name, c.Pronoun));
            return Strings.Fill(s, CLIENT_VAR, Strings.Name(name));
        }

        /// <summary>
        /// 대화 기록에 남길 글을 가져오는 방법을 만든다. 남기는 때의 손님을 붙잡아 두고, 기록 창이 그릴 때마다 현재 언어로 다시 채운다.
        /// text(글을 돌려주는 방법)와 지금 손님을 사용하며, 기록용 글 가져오기를 반환한다.
        /// </summary>
        private Func<string> LogText(Func<string> text)
        {
            ClientCase c = _activeCase;
            return () => PersonalizeFor(c, text());
        }

        /// <summary>
        /// 결말 목록에서 id로 결말을 찾는다.
        /// id를 사용하며, 찾은 EndingDef 또는 null을 반환한다.
        /// </summary>
        public EndingDef FindEnding(string id)
        {
            List<EndingDef> list = Endings;
            if (list == null || string.IsNullOrEmpty(id)) return null;
            foreach (EndingDef e in list) if (e != null && e.Id == id) return e;
            return null;
        }

        // 시선

        /// <summary>
        /// 눈을 들여다보기 시작하거나 시선을 거둔다. 심연과 엔딩 중에는 거둘 수 없다.
        /// 지금 모드를 사용하며, 모드와 시선 표시, 문구를 바꾼다.
        /// </summary>
        public void ToggleGaze()
        {
            if (_mode == Mode.Ending) return;
            if (_mode == Mode.Gaze && _inAbyss) { _message = AbyssText; return; }
            // 관찰을 멈출 때의 문구를 "관찰을 잠시 멈추고 생각에 잠긴다."로 변경
            if (_mode == Mode.Gaze) { ExitGaze(Strings.Get("msg.gaze_off")); return; }
            if (!CanGaze) return;
            EnterGaze();
            _message = Strings.Get("msg.gaze_on", ("name", Strings.Name(Name)));
        }

        /// <summary>
        /// 눈을 들여다보는 모드로 바꾸고 시선을 보인다.
        /// 시선 위치를 사용하며, 모드, 속도, 시선 표시, 마지막 층 기록을 바꾼다.
        /// </summary>
        private void EnterGaze()
        {
            _mode = Mode.Gaze;
            if (_movement != null) _movement.ResetSteps();
            if (_cursor != null) { _cursor.Visible = true; _cursor.Stretch = Vector2.zero; }
        }

        /// <summary>
        /// 시작 대화를 마치고 미로 스테이지를 시작한다. 이 뒤로는 대화가 미로 안의 계기로만 나온다.
        /// 시작한 층에 처음 들어선 것으로 보고 그 층의 계기를 기다리는 줄에 넣는다.
        /// 눈과 미로가 없는 씬이면 아무것도 하지 않는다. 입력값은 없으며, _mazeStage와 모드, 시선 표시를 바꾼다.
        /// </summary>
        private void StartMazeStage()
        {
            // 눈과 미로가 없는 씬에서는 미로 스테이지에 들어가지 않고 대화에 남는다.
            if (!HasMaze)
            {
                Debug.LogWarning("[만남] 이 씬에는 눈과 미로가 없어 미로 스테이지를 시작하지 않는다.", this);
                return;
            }
            _mazeStage = true;
            EnterGaze();
        }

        /// <summary>
        /// 시작 대화 없이 지금 상담의 미로 스테이지를 바로 시작한다. 앞 씬에서 눈으로 파고들어 넘어왔을 때 쓴다.
        /// 입력값은 없으며, 대화 칸 문구를 비우고 _mazeStage와 모드, 시선 표시를 바꾼다.
        /// </summary>
        public void StartMazeNow()
        {
            _message = "";
            _messageUnread = false;
            StartMazeStage();
        }

        /// <summary>
        /// 미로 스테이지의 대화를 마치고 그 자리에서 미로를 다시 움직인다.
        /// 입력값은 없으며, 모드와 속도, 잠긴 문에서 떨어져 있던 시간을 바꾼다.
        /// </summary>
        private void ResumeMaze()
        {
            _mode = Mode.Gaze;
            if (_movement != null) _movement.Halt();
            // 문을 계속 밀고 있으면 같은 문의 대화가 바로 다시 나오지 않게 한다.
            _gateIdleT = 0f;
        }

        /// <summary>
        /// 미로 스테이지에서 계기 장면의 대화를 시작한다. 미로는 멈추고 시선은 그 자리에 남는다.
        /// node를 사용하며, 모드, 지금 장면, 지나온 장면 목록, 속도, 밀려남을 바꾼다.
        /// </summary>
        private void EnterMazeTalk(DialogueScript.Node node)
        {
            _mode = Mode.Talk;
            if (_movement != null) _movement.Halt();
            if (_movement != null) _movement.StopBump();
            _currentNodeId = node.Id;
            _nodeHistory.Clear();
        }

        /// <summary>
        /// 시선을 거두고 대화로 돌아온다.
        /// why(보여줄 문구)를 사용하며, 모드와 시선 표시, 읽기 상태를 바꾼다.
        /// </summary>
        public void ExitGaze(string why)
        {
            _reading = false;
            _mode = Mode.Talk;
            if (_movement != null) _movement.ResetSteps();
            if (_cursor != null) { _cursor.Visible = false; _cursor.Stretch = Vector2.zero; }
            _message = why;
            // 밀려남과 초점 요동을 멈춘다.
            if (_movement != null) _movement.StopBump();
        }

        /// <summary>
        /// 파편을 읽은 뒤 지금 시선이 있는 층을 뺀 나머지 층의 벽을 무작위로 새로 만든다. Play 중에는 바뀌는 모습을 파문 교차 전환으로 보여 준다.
        /// 지금 시선의 층을 사용하며, 미로의 벽과 문구, 깜빡임 컴포넌트의 벽 변화 연출을 바꾼다.
        /// </summary>
        public void RespawnMaze()
        {
            // 벽을 다시 만들지 않아도 읽은 파편 수만큼 상처 무늬를 새긴다.
            if (!_respawnMazeAfterReading || _maze == null) { UpdateComplexityStage(); return; }
            int keep = _cursor != null ? _maze.LayerOfRing(_cursor.Ring) : -1;
            // 깜빡임이나 다른 벽 변화 연출과 겹치지 않을 때만 옛 벽을 잔상으로 남긴다.
            bool animate = _blink != null && _blink.CaptureRespawn(keep);
            _maze.Generate(UnityEngine.Random.Range(1, 999999), keep);
            if (animate) _blink.StartRespawnEffect();
            // 벽을 새로 만든 뒤에 단계를 올려야 모든 층의 새 상처가 금이 번지듯 새겨진다.
            UpdateComplexityStage();
            _message = Strings.Get("msg.respawn");
        }

        /// <summary>
        /// 숨은 벽의 표시를 지금 의심 상태에 바로 맞춘다. 연출 없이 보이거나 숨긴다.
        /// DoubtCleared를 사용하며, 미로의 HiddenWallAlpha와 _doubtWasCleared를 바꾼다.
        /// </summary>
        private void SyncHiddenWalls()
        {
            _doubtWasCleared = DoubtCleared;
            if (_maze != null) _maze.HiddenWallAlpha = _doubtWasCleared ? 1f : 0f;
        }

        /// <summary>
        /// 지금 손님의 주운 파편 수(테스트로 정한 단계가 있으면 그 단계)를 미로의 복잡도 단계로 정한다.
        /// Fragments의 수집 상태, _stageOverride, 미로의 ComplexityStages를 사용하며, 미로의 복잡도 단계와 무늬 벽을 바꾼다.
        /// </summary>
        private void UpdateComplexityStage()
        {
            if (_maze == null) return;
            int stage = _stageOverride >= 0 ? _stageOverride : Fragments.Count(f => f.Collected);
            _maze.SetComplexityStage(Mathf.Min(stage, _maze.ComplexityStages));
        }

        /// <summary>
        /// 테스트용으로 상처 단계를 바로 정한다. 정한 단계는 파편을 읽어도 바뀌지 않고, 리셋하면 풀린다.
        /// stage(음수면 주운 파편 수를 다시 따른다)를 사용하며, _stageOverride와 미로의 복잡도 단계를 바꾼다.
        /// </summary>
        public void SetStageOverride(int stage)
        {
            _stageOverride = stage;
            UpdateComplexityStage();
        }

        // 부담감을 없애며 부담감 차오름, burden 계기, 가득 차서 끝나는 처리를 지움

        // 심연과 결말

        /// <summary>
        /// 가장 반짝이는 파편에 닿아 마음이 들린다. 열쇠 파편을 주웠는지에 따라 truth / half 엔딩이 된다.
        /// 열쇠 파편을 사용하며, 엔딩을 시작한다.
        /// </summary>
        public void TouchCore()
        {
            if (_core != null) _core.Touch();
            // key_flag가 정해져 있으면 그 파편을 주웠을 때만 충족된다. 파편을 못 찾았으면 충족되지 않는다.
            bool keyOk = string.IsNullOrEmpty(_keyFlag) ? _keyFragment == null || _keyFragment.Collected : _keyFragment != null && _keyFragment.Collected;
            // 신뢰를 없애며 truth는 열쇠 파편만 보게 함
            StartEnding(keyOk ? "truth" : "half", null);
        }

        /// <summary>
        /// 엔딩을 시작한다.
        /// id와 prefix(엔딩 대사 앞에 먼저 보여줄 한 줄)를 사용하며, 모드를 Ending으로 바꾸고 첫 줄을 띄운다.
        /// </summary>
        public void StartEnding(string id, string prefix)
        {
            _mode = Mode.Ending;
            _inAbyss = false;
            if (_movement != null) _movement.Halt();
            _pendingTriggers.Clear();
            _lineQueue.Clear();
            _barkT = 0f;
            // 밀려남과 초점 요동을 멈춘다.
            if (_movement != null) _movement.StopBump();
            if (_cursor != null) _cursor.Visible = false;
            _currentEnding = id;
            _responseLines.Clear();
            _endingLines = BuildEndingLines(FindEnding(id), prefix);
            _heartIndex = 0;
            ShowHeartLine();
        }

        /// <summary>
        /// 엔딩 대사를 다음 줄로 넘긴다. 입력은 GameFlow가 받아서 이 메서드를 부른다.
        /// 입력값은 없으며, 엔딩 줄 번호와 문구를 바꾼다.
        /// </summary>
        public void NextHeartLine()
        {
            if (_mode != Mode.Ending || _heartIndex >= EndingLines.Count - 1) return;
            _heartIndex++;
            ShowHeartLine();
        }

        // 대화

        /// <summary>
        /// 선택지를 고를 수 있는지 판단한다.
        /// o의 need 플래그들을 사용하며, 모두 켜져 있으면 true를 반환한다.
        /// </summary>
        public bool IsAvailable(DialogueScript.Choice o) => o != null && Flags.AllSet(o.Need);

        /// <summary>
        /// 지금 장면에서 보여줄 선택지 목록을 만든다. 시작 장면이 아니면 맨 끝에 뒤로가기가 붙는다.
        /// 지금 장면과 플래그를 사용하며, 선택지 목록을 반환한다 (매번 같은 리스트를 다시 채운다).
        /// </summary>
        public IReadOnlyList<ChoiceView> CurrentChoices()
        {
            _choices.Clear();
            DialogueScript.Node node = CurrentNode;
            if (node == null || _concluding) return _choices;
            // 이미 고른 안 좋은 말을 목록에서 제외
            foreach (int i in VisibleChoiceIndices(node))
            {
                DialogueScript.Choice c = node.Choices[i];
                bool ok = IsAvailable(c);
                _choices.Add(new ChoiceView
                {
                    Text = c.Text,
                    Available = ok,
                    Missing = ok ? "" : string.Join(", ", c.Need.Where(f => !Flags.IsOn(f))),
                    // 빨간 문 질문의 고를 수 있는 답에는 그 답이 쓰는 구슬을 붙임
                    OrbFlag = ok && IsAbyssQuestion(node) ? AnswerOrb(c) : null,
                });
            }
            if (CanGoBack)
                _choices.Add(new ChoiceView
                {
                    Text = string.IsNullOrEmpty(node.BackLabel) ? Strings.Get("dialogue.back", DialogueScript.DefaultBackLabel) : node.BackLabel,
                    Available = true,
                    IsBack = true,
                    Missing = "",
                });
            return _choices;
        }

        /// <summary>
        /// 지금 손님의 미로에서 지나갈 수 있는 문의 수를 센다.
        /// 활성화된 문과 _person을 사용하며, 열린 문의 수(미로가 없으면 0)를 반환한다.
        /// </summary>
        private int OpenGateCount() => _maze != null ? _maze.GetComponentsInChildren<MazeGate>(false).Count(g => g.CanPass(_person)) : 0;

        /// <summary>
        /// 지금 손님의 미로에서 지나갈 수 있는 문을 모은다.
        /// 활성화된 문과 _person을 사용하며, 열린 문 집합(미로가 없으면 빈 집합)을 반환한다.
        /// </summary>
        private HashSet<MazeGate> OpenGates() => _maze != null ? new HashSet<MazeGate>(_maze.GetComponentsInChildren<MazeGate>(false).Where(g => g.CanPass(_person))) : new HashSet<MazeGate>();

        /// <summary>
        /// before 뒤에 새로 열린 문을 찾는다. 미로 스테이지면 그 문을 잠긴 모양으로 붙잡아 두고 열리는 연출 차례에 넣는다.
        /// before와 지금 열린 문, _mazeStage를 사용하며, 새로 열린 문의 수를 반환하고 문의 Reveal과 _revealQueue를 바꾼다.
        /// </summary>
        private int QueueOpenedGates(HashSet<MazeGate> before)
        {
            int count = 0;
            foreach (MazeGate g in OpenGates())
            {
                if (before.Contains(g)) continue;
                count++;
                if (!_mazeStage) continue;
                g.Reveal = 0f;
                _revealQueue.Add(g);
            }
            return count;
        }

        /// <summary>
        /// 문이 열리는 연출을 진행한다. 미로로 돌아와 대화 칸의 글이 사라지면 대화 칸이 내려가기를 기다리고,
        /// 화면이 문으로 다가가 문이 빛나며 사라진 뒤 화면이 돌아온다. 문이 열린 것은 연출로만 보여 주고 따로 안내하지 않는다.
        /// dt와 _revealQueue, 연출 시간 설정값을 사용하며, _revealGate, _revealT, 문의 Reveal을 바꾼다.
        /// </summary>
        private void TickGateReveal(float dt)
        {
            if (_revealGate == null)
            {
                // 깜빡임으로 층이 새로 만들어지면 기다리던 문이 사라질 수 있다.
                _revealQueue.RemoveAll(g => g == null);
                if (_revealQueue.Count == 0 || !_mazeStage || _mode != Mode.Gaze || _inAbyss) return;
                _revealGate = _revealQueue[0];
                _revealQueue.RemoveAt(0);
                _revealT = -1f;
                if (_movement != null) _movement.Halt();
            }
            if (_revealGate == null) { _revealT = -1f; return; }
            if (_revealT < 0f)
            {
                // 남은 반응 글을 다 넘겨 대화 칸이 비면 연출을 시작한다.
                if (!string.IsNullOrEmpty(_message) || _lineQueue.Count > 0 || _reading || BlinkPlaying) return;
                _revealT = 0f;
            }
            _revealT += dt;
            float vanishStart = _gateRevealLowerSeconds + _gateRevealApproachSeconds + _gateRevealHoldSeconds;
            _revealGate.Reveal = Mathf.Clamp01((_revealT - vanishStart) / Mathf.Max(0.01f, _gateRevealVanishSeconds));
            float total = vanishStart + _gateRevealVanishSeconds + _gateRevealAfterSeconds + _gateRevealReturnSeconds;
            if (_revealT < total) return;
            _revealGate.Reveal = -1f;
            _revealGate = null;
            _revealT = -1f;
            if (_afterRevealResponse != null && _revealQueue.Count == 0) ShowAfterRevealResponse();
        }

        /// <summary>
        /// 결론 구슬로 문이 열린 뒤 미뤄 둔 정답 반응을 대화 칸에 보인다. 다 넘기면 미로로 돌아간다.
        /// _afterRevealResponse, _afterRevealNotes, _afterRevealGoto를 사용하며, 모드와 결과 넘기기 상태를 바꾸고 미뤄 둔 반응을 비운다.
        /// </summary>
        private void ShowAfterRevealResponse()
        {
            string response = _afterRevealResponse;
            string notes = _afterRevealNotes;
            string gotoId = _afterRevealGoto;
            _afterRevealResponse = null;
            _afterRevealNotes = null;
            _afterRevealGoto = null;
            _mode = Mode.Talk;
            if (_movement != null) _movement.Halt();
            ShowResponse(response, notes, gotoId);
        }

        /// <summary>
        /// 추리 문의 정답을 골랐을 때 돌던 단서가 있고 연출이 연결돼 있으면 결론 구슬 연출을 시작한다. 플래그와 반응은 연출이 끝날 때까지 미룬다.
        /// o(고른 정답), GateAskClues, _lastBlockedGate, _clueOrbit을 사용하며, 시작했으면 true를 반환하고 결론 연출 상태와 _message를 바꾼다.
        /// </summary>
        private bool StartConclusion(DialogueScript.Choice o)
        {
            if (_clueOrbit == null || _lastBlockedGate == null) return false;
            IReadOnlyList<string> clues = GateAskClues();
            if (clues.Count == 0) return false;
            _conclusionClues.Clear();
            _conclusionClues.AddRange(clues);
            _conclusionChoice = o;
            _conclusionGate = _lastBlockedGate;
            _conclusionOpenBefore = OpenGates();
            _concluding = true;
            _message = "";
            _messageUnread = false;
            return true;
        }

        /// <summary>
        /// 결론 구슬이 문에 박히면 GateClueOrbit이 부른다. 정답의 동공 변화, 플래그, 감정을 반영하고 열린 문을 연출 차례에 넣은 뒤 미로로 돌아간다.
        /// 정답 반응은 문 열림 연출 뒤에 보이도록 미뤄 둔다. 빨간 문 질문이면 대신 결론 구슬 색으로 구슬 넣는 장면을 열고 합쳐진 단서를 단서 칸에서 뺀다.
        /// 결론 연출 상태를 사용하며, 동공, 플래그, 감정, 대화 기록, 문 열림 차례, 미뤄 둔 반응, 모드(빨간 문이면 열쇠 사용 대기와 _consumedClues)를 바꾸고 결론 연출 상태를 비운다.
        /// </summary>
        public void FinishConclusion()
        {
            if (!_concluding) return;
            DialogueScript.Choice o = _conclusionChoice;
            HashSet<MazeGate> openBefore = _conclusionOpenBefore;
            // 빨간 문이면 플래그와 반응 없이 결론 구슬 색으로 구슬 넣는 장면으로 넘어감
            DialogueScript.Node abyssNode = _conclusionAbyssNode;
            Color orbColor = ConclusionColor();
            List<string> merged = new List<string>(_conclusionClues);
            ClearConclusion();
            // 결론 구슬 모양은 돌던 결론 구슬처럼 결론 문장으로 정함
            if (abyssNode != null && StartAnswerOrb(abyssNode, o, orbColor, KeyGraphic.SeedOf(o.Text)))
            {
                // 합쳐진 구슬들은 결론 구슬 하나가 되었으므로 장면을 연 뒤 단서 칸에서 모두 뺌
                foreach (string f in merged) _consumedClues.Add(f);
                return;
            }
            if (_person != null) _person.Dilation = Mathf.Clamp01(_person.Dilation + o.Dilation);
            foreach (string f in o.Set) Flags.Set(f);
            if (o.Emotion.HasValue && _eyeEmotion != null) _eyeEmotion.Change(o.Emotion.Value, _activeCase);
            QueueOpenedGates(openBefore);
            _afterRevealResponse = o.Response ?? "";
            _afterRevealNotes = o.Dilation > 0.05f ? "\n" + Strings.Get("msg.dilation_up") : "";
            _afterRevealGoto = o.Goto;
            ResumeMaze();
        }

        /// <summary>
        /// 결론 구슬 연출 상태를 비운다.
        /// 입력값은 없으며, _concluding, _conclusionClues, _conclusionChoice, _conclusionGate, _conclusionOpenBefore, _conclusionAbyssNode를 바꾼다.
        /// </summary>
        private void ClearConclusion()
        {
            _concluding = false;
            _conclusionClues.Clear();
            _conclusionChoice = null;
            _conclusionGate = null;
            _conclusionOpenBefore = null;
            // 빨간 문 질문 장면도 비움
            _conclusionAbyssNode = null;
        }

        /// <summary>
        /// 결론 구슬의 색을 구한다. 합쳐지는 단서들의 색을 고르게 섞는다.
        /// _conclusionClues와 단서 색을 사용하며, 섞은 색(단서가 없으면 흰색)을 반환한다.
        /// </summary>
        private Color ConclusionColor()
        {
            Color sum = Color.clear;
            foreach (string f in _conclusionClues) sum += ClueColor(f);
            Color c = _conclusionClues.Count > 0 ? sum / _conclusionClues.Count : Color.white;
            c.a = 1f;
            return c;
        }

        /// <summary>
        /// 문이 열리는 연출과 기다리는 문을 모두 지운다. 붙잡아 둔 문은 열린 모양으로 돌려놓는다.
        /// _revealGate와 _revealQueue를 사용하며, 문의 Reveal과 연출 상태를 바꾼다.
        /// </summary>
        private void ClearGateReveal()
        {
            if (_revealGate != null) _revealGate.Reveal = -1f;
            foreach (MazeGate g in _revealQueue) if (g != null) g.Reveal = -1f;
            _revealQueue.Clear();
            _revealGate = null;
            _revealT = -1f;
        }

        /// <summary>
        /// 숫자키로 고른 번호를 처리한다. 공통 선택지의 번호면 처음 이야기로 돌아가고, 아니면 그 선택지를 고른다.
        /// 화면 번호 index와 공통 선택지 표시 여부를 사용하며, ReturnToStart 또는 ChooseOption이 바꾸는 상태를 바꾼다.
        /// </summary>
        private void PressChoice(int index)
        {
            if ((CanReturnToStart || CanResumeMaze) && index == CurrentChoices().Count) ChooseCommonChoice();
            else ChooseOption(index);
        }

        /// <summary>
        /// 공통 선택지를 고른다. 미로 스테이지의 대화면 미로로 돌아가고, 시작 대화면 처음 이야기로 돌아간다. UI 버튼에서 쓴다.
        /// 입력값은 없으며, ResumeMaze 또는 ReturnToStart가 바꾸는 상태를 바꾼다.
        /// </summary>
        public void ChooseCommonChoice()
        {
            // 대답 마지막 줄을 넘긴 그 누름이나, 만남 화면 밖의 누름으로 공통 선택지가 골라지지 않게 한다.
            if (_responseDoneFrame == Time.frameCount || !_acceptInput) return;
            // 조합 대화에서는 조합을 그만두고 미로로 돌아간다. 추리 질문을 지워 대화 칸이 내려가게 한다.
            if (_combineNode != null && CanResumeMaze)
            {
                _combineNode = null;
                _message = "";
                ResumeMaze();
                CombineFinished?.Invoke(null);
            }
            else if (CanResumeMaze) ResumeMaze();
            else ReturnToStart();
        }

        /// <summary>
        /// 장면에서 화면에 보일 선택지의 CSV 순번을 모은다. 이미 고른 말과 조건이 안 맞는 말은 빼고, 조건이 안 맞는 말은 가려 보이지도 않는다.
        /// node, _usedOptions, 플래그를 사용하며, 다시 채운 _visibleChoiceIndices를 반환한다.
        /// </summary>
        private List<int> VisibleChoiceIndices(DialogueScript.Node node)
        {
            _visibleChoiceIndices.Clear();
            for (int i = 0; i < node.Choices.Count; i++)
                if (!IsHiddenChoice(node, i)) _visibleChoiceIndices.Add(i);
            return _visibleChoiceIndices;
        }

        /// <summary>
        /// 장면에 화면에 보일 선택지가 하나라도 있는지 판단한다. 선택지 순번 목록을 다시 채우지 않는다.
        /// node, _usedOptions, 플래그를 사용하며, 하나라도 있으면 true를 반환한다.
        /// </summary>
        private bool HasVisibleChoice(DialogueScript.Node node)
        {
            if (node == null) return false;
            for (int i = 0; i < node.Choices.Count; i++)
                if (!IsHiddenChoice(node, i) && IsAvailable(node.Choices[i])) return true;
            return false;
        }

        /// <summary>
        /// 이미 고른 말이라 숨겨야 하는지 판단한다. 안 좋은 말과 이야기를 진행하지 않는 말은 고른 뒤 숨긴다.
        /// node와 CSV 순번 index, _usedOptions를 사용하며, 숨겨야 하면 true를 반환한다.
        /// </summary>
        private bool IsHiddenChoice(DialogueScript.Node node, int index)
        {
            // 안 좋은 말 판정을 IsWrongChoice로 모음
            // 동공만 바꾸는 좋은 말도 고른 뒤에는 숨긴다
            DialogueScript.Choice c = node.Choices[index];
            return (IsWrongChoice(c) || IsPlainChoice(c)) && _usedOptions.Contains(node.Id + ":" + index);
        }

        /// <summary>
        /// 동공만 바꾸는 좋은 말인지 판단한다. 장면 이동, 엔딩, 플래그, 감정 변화가 하나도 없어야 한다.
        /// c의 Dilation, Goto, Ending, Set, Emotion을 사용하며, 해당하면 true를 반환한다.
        /// </summary>
        private static bool IsPlainChoice(DialogueScript.Choice c)
        {
            // 신뢰와 휴식 신호를 없애며 동공 변화만 좋은 말로 보고, rest 칸은 이야기 변화로 치지 않음
            bool good = c.Dilation > 0f;
            bool story = !string.IsNullOrEmpty(c.Goto) || !string.IsNullOrEmpty(c.Ending) || c.Set.Length > 0 || c.Emotion.HasValue;
            return good && !story;
        }

        /// <summary>
        /// 안 좋은 말(동공이 줄어드는 선택지)인지 판단한다.
        /// c의 Dilation을 사용하며, 안 좋은 말이면 true를 반환한다.
        /// </summary>
        private static bool IsWrongChoice(DialogueScript.Choice c)
        {
            // 신뢰를 없애며 동공 변화만 봄
            return c.Dilation < 0f;
        }

        /// <summary>
        /// 대화 선택지를 고른다. 동공을 키우는 좋은 말은 한 번만 통한다.
        /// 마지막 번호가 뒤로가기면 이전 장면으로 돌아간다.
        /// index를 사용하며, 상대의 동공, 플래그, 감정, 문구, 대화 장면 또는 엔딩을 바꾼다.
        /// </summary>
        public void ChooseOption(int index)
        {
            // 대답 마지막 줄을 넘긴 그 누름(Enter, 패드 A)으로 다음 선택지가 골라지지 않게 한다.
            if (_mode == Mode.Ending || BlockTalkKeys || _concluding) return;
            if (_mode == Mode.Gaze) { _message = Strings.Get("msg.no_talk_in_gaze"); return; }
            DialogueScript.Node node = CurrentNode;
            if (node == null || index < 0) return;
            // 화면 번호를 CSV 순번으로 변환
            List<int> visible = VisibleChoiceIndices(node);
            if (index == visible.Count && CanGoBack) { GoBack(); return; }
            if (index >= visible.Count) return;
            int choiceIndex = visible[index];
            DialogueScript.Choice o = node.Choices[choiceIndex];
            if (!IsAvailable(o)) { _message = Strings.Get("msg.locked_choice"); return; }
            // 추리 문 앞에서는 문을 여는 답인지 가린다. 틀린 답이면 돌던 단서 구슬이 흔들린다.
            bool gateAsk = _mazeStage && node.Trigger.StartsWith(TRIGGER_GATE_QUESTION);
            bool opensAskedGate = gateAsk && Array.IndexOf(o.Set, node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length)) >= 0;
            if (gateAsk && !opensAskedGate) GateAskMisses++;

            // 같은 말을 반복해서 동공을 키울 수 없게 좋은 말은 한 번만 통한다.
            // 다른 장면으로 넘어가는 말이면 수치는 다시 주지 않고 그 장면으로만 간다 (뒤로 갔다가 다시 들어올 때).
            // 기록 키를 CSV 순번 기준으로 저장
            string key = node.Id + ":" + choiceIndex;
            // 신뢰를 없애며 동공을 키우는 말만 좋은 말로 봄
            bool helpful = o.Dilation > 0f;
            if (helpful && _usedOptions.Contains(key))
            {
                if (!string.IsNullOrEmpty(o.Goto) && string.IsNullOrEmpty(o.Ending))
                {
                    // 다른 장면으로 넘어가는 말은 다시 골라도 대화 기록에 남긴다.
                    DialogueLog.Add("", LogText(() => o.Text), true);
                    ShowResponse(o.Response, "", o.Goto);
                }
                else _message = Strings.Get("msg.already", ("name", Strings.Name(Name)));
                return;
            }
            _usedOptions.Add(key);
            // 고른 말을 대화 기록에 남긴다.
            DialogueLog.Add("", LogText(() => o.Text), true);
            // 빨간 문 질문에서 문을 여는 답을 고르면 돌던 구슬이 결론 구슬로 합쳐진 뒤 구슬 넣는 장면으로 넘어감
            if (opensAskedGate && IsAbyssQuestion(node) && StartConclusion(o))
            {
                _conclusionAbyssNode = node;
                return;
            }
            // 빨간 문 질문에서 문을 여는 답을 고르면 반응 없이 그 답의 구슬을 넣는 장면으로 넘어감
            if (opensAskedGate && StartAnswerOrb(node, o)) return;

            // 선택 전에 열려 있던 문 수를 기억
            int openBefore = OpenGateCount();
            // 신뢰와 부담감을 없애며 신뢰 적용과 부담감 증감을 지우고 동공만 바꿈
            if (_person != null) _person.Dilation = Mathf.Clamp01(_person.Dilation + o.Dilation);
            // 열쇠로 연 문 앞 대화는 대화가 끝날 때 선택지의 플래그를 켠다. 문 플래그는 열쇠가 자물쇠에 닿는 순간 이미 켜졌다.
            foreach (string f in o.Set)
            {
                if (_autoTalk) _deferredFlags.Add(f);
                else Flags.Set(f);
            }
            // 감정별 눈 변화를 끄며 선택지의 emotion 값으로 감정을 바꾸던 것을 지움
            // 결과 분기 조건이 모두 맞을 때만 엔딩으로 가고, 아니면 일반 선택지처럼 진행한다.
            if (!string.IsNullOrEmpty(o.Ending) && Flags.AllSet(o.EndingNeed)) { StartEnding(o.Ending, o.Response); return; }
            var sb = new StringBuilder();
            // 신뢰와 부담감을 없애며 신뢰·부담 안내 문구, 휴식 신호, 신뢰나 부담감으로 떠나는 결말을 지움
            // 문은 선택지가 켠 플래그로 열린다.
            if (OpenGateCount() > openBefore) sb.Append("\n" + Strings.Get("msg.gate_open"));
            if (o.Dilation > 0.05f) sb.Append("\n" + Strings.Get("msg.dilation_up"));
            if (o.Dilation < -0.05f) sb.Append("\n" + Strings.Get("msg.dilation_down"));
            // 열쇠로 연 문 앞 대화는 장면 설명, 내 말, 반응 순서로 한 줄씩 보인다. 이 줄들에는 내 말이 섞여 있어 반응만 한 번에 기록한다.
            if (_autoTalk) DialogueLog.Add(Name, LogText(() => o.Response), false, FieldNPC.PortraitOf(Name));
            string response = _autoTalk ? AutoTalkLines(node, o) : o.Response;
            ShowResponse(response, sb.ToString(), o.Goto, !_autoTalk);
        }

        /// <summary>
        /// 선택지 결과를 메시지 줄에 띄운다. 결과가 여러 줄이면 첫 줄만 띄우고 장면 이동을 마지막 줄 뒤로 미룬다.
        /// response(줄바꿈으로 나눈 결과), notes(마지막 줄 뒤에 붙일 안내 문구), gotoId, logLines(보인 줄을 대화 기록에 남길지)를 사용하며,
        /// _message, 결과 넘기기 상태, _logResponseLines, 대화 기록을 바꾸고, 한 줄이면 바로 장면 이동을 한다.
        /// </summary>
        private void ShowResponse(string response, string notes, string gotoId, bool logLines = true)
        {
            _responseLines.Clear();
            _logResponseLines = logLines;
            // 신뢰를 없애며 leave 엔딩으로 넘기던 것을 지움
            string[] lines = (response ?? "").Split('\n');
            if (lines.Length <= 1)
            {
                _message = (response ?? "") + notes;
                _messageUnread = true;
                RevealNameIfSaid();
                LogShownLine(_message);
                AfterResponse(gotoId);
                return;
            }
            _responseLines.AddRange(lines);
            _responseLines[_responseLines.Count - 1] += notes;
            _responseIndex = 0;
            _pendingGoto = gotoId;
            _message = _responseLines[0];
            RevealNameIfSaid();
            LogShownLine(_message);
        }

        /// <summary>
        /// 대화 칸에 막 보인 대답 줄을 대화 기록에 남긴다. 큰따옴표로 시작하면 손님의 말로, 아니면 서술로 남긴다.
        /// line(보인 줄, 줄바꿈 뒤에 붙은 안내 문구는 빼고 남김)과 _logResponseLines를 사용하며, 대화 기록을 바꾼다.
        /// </summary>
        private void LogShownLine(string line)
        {
            if (!_logResponseLines || string.IsNullOrEmpty(line)) return;
            string text = line.Split('\n')[0];
            if (text.Trim().Length == 0) return;
            if (IsSpokenLine(text)) DialogueLog.Add(SpeakerName, LogText(() => text), false, FieldNPC.PortraitOf(Name));
            else DialogueLog.Add("", LogText(() => text));
        }

        /// <summary>
        /// 선택지 결과를 다음 줄로 넘긴다. 마지막 줄 다음이면 미뤄 둔 장면 이동을 한다. 입력은 GameFlow가 받아서 이 메서드를 부른다.
        /// 입력값은 없으며, 결과 줄 번호와 _message, 대화 장면 또는 엔딩을 바꾼다.
        /// </summary>
        public void NextResponseLine()
        {
            if (!IsReadingResponse) return;
            if (_responseIndex < _responseLines.Count - 1)
            {
                _responseIndex++;
                _message = _responseLines[_responseIndex];
                RevealNameIfSaid();
                LogShownLine(_message);
                return;
            }
            // 마지막 줄은 메시지 줄에 남긴 채 다음 장면으로 간다. 이 줄 뒤에 띄울 상황 글이 있으면 그 글로 바꾼다.
            string gotoId = _pendingGoto;
            _responseLines.Clear();
            _pendingGoto = null;
            _responseDoneFrame = Time.frameCount;
            _messageUnread = false;
            if (_pendingSituation != null)
            {
                _message = _pendingSituation;
                _pendingSituation = null;
            }
            AfterResponse(gotoId);
        }

        /// <summary>
        /// 선택지 반응을 다 보인 뒤 다음으로 넘어간다. @maze면 미로 스테이지를 시작하고, @next면 다음 씬 요청을 켜고, 장면 id면 그 장면으로 간다.
        /// 갈 곳이 없으면 시작 대화에서는 그 장면에 머물고, 미로 스테이지의 대화에서는 미로로 돌아간다.
        /// gotoId를 사용하며, 지금 장면, 모드 또는 _nextSceneRequested를 바꾼다.
        /// </summary>
        private void AfterResponse(string gotoId)
        {
            if (_combineNode != null)
            {
                FinishCombineTalk();
                return;
            }
            if (_autoTalk)
            {
                FinishAutoTalk();
                return;
            }
            if (gotoId == DialogueScript.MazeGoto)
            {
                StartMazeStage();
                // 책상 화면의 시작 대화 끝에서 미로로 들어갈 때도 안내와 상대의 첫마디를 띄움
                ShowGazeStart(Strings.Get("msg.first_guide", _firstGuide), true);
            }
            else if (gotoId == DialogueScript.NextSceneGoto) _nextSceneRequested = true;
            else if (!string.IsNullOrEmpty(gotoId)) GoTo(gotoId);
            else if (_mazeStage && _mode == Mode.Talk) ResumeMaze();
        }

        /// <summary>
        /// 다른 장면으로 간다. 이미 지나온 장면이면 그곳까지 되감는다 (뒤로가기가 꼬이지 않게).
        /// id를 사용하며, 지금 장면과 지나온 장면 목록을 바꾼다.
        /// </summary>
        public void GoTo(string id)
        {
            DialogueScript s = Script;
            if (s == null || s.Find(id) == null) return;
            DialogueScript.Node cur = CurrentNode;
            if (cur != null && cur.Id == id) return;
            int seen = _nodeHistory.LastIndexOf(id);
            if (seen >= 0) _nodeHistory.RemoveRange(seen, _nodeHistory.Count - seen);
            else if (cur != null) _nodeHistory.Add(cur.Id);
            _currentNodeId = id;
        }

        /// <summary>
        /// 바로 전 장면으로 돌아간다 ('다른 질문을 해볼까요?').
        /// 지나온 장면 목록을 사용하며, 지금 장면과 문구를 바꾼다.
        /// </summary>
        public void GoBack()
        {
            DialogueScript s = Script;
            DialogueScript.Node node = CurrentNode;
            if (s == null || node == null) return;
            _message = string.IsNullOrEmpty(node.BackLabel) ? Strings.Get("dialogue.back", DialogueScript.DefaultBackLabel) : node.BackLabel;
            _messageUnread = true;
            if (_nodeHistory.Count > 0)
            {
                _currentNodeId = _nodeHistory[_nodeHistory.Count - 1];
                _nodeHistory.RemoveAt(_nodeHistory.Count - 1);
            }
            else _currentNodeId = s.Root != null ? s.Root.Id : "";
        }

        /// <summary>
        /// 첫 번째 선택지를 고른다. UI 버튼에서 쓰며, 만남 화면이 입력을 받지 않을 때는 무시한다.
        /// _acceptInput을 사용하며, ChooseOption(0)과 같은 상태를 바꾼다.
        /// </summary>
        public void ChooseOption0() { if (_acceptInput) ChooseOption(0); }

        /// <summary>
        /// 두 번째 선택지를 고른다. UI 버튼에서 쓰며, 만남 화면이 입력을 받지 않을 때는 무시한다.
        /// _acceptInput을 사용하며, ChooseOption(1)과 같은 상태를 바꾼다.
        /// </summary>
        public void ChooseOption1() { if (_acceptInput) ChooseOption(1); }

        /// <summary>
        /// 세 번째 선택지를 고른다. UI 버튼에서 쓰며, 만남 화면이 입력을 받지 않을 때는 무시한다.
        /// _acceptInput을 사용하며, ChooseOption(2)와 같은 상태를 바꾼다.
        /// </summary>
        public void ChooseOption2() { if (_acceptInput) ChooseOption(2); }

        /// <summary>
        /// 공통 선택지를 고르고 대화를 시작 장면으로 되돌린다. 동공, 파편, 이야기 기록은 그대로 둔다.
        /// 입력값은 없으며, 지금 장면과 지나온 장면 목록, 문구를 바꾼다.
        /// </summary>
        public void ReturnToStart()
        {
            if (!CanReturnToStart) return;
            // CSV 대화의 시작 장면으로 돌아가고 지나온 장면 목록을 비운다.
            _currentNodeId = Script.Root.Id;
            _nodeHistory.Clear();
            _message = Strings.Get("msg.return", _returnMessage);
            _messageUnread = true;
        }

        /// <summary>
        /// 지금 케이스에서 모은 파편 목록을 글로 만든다.
        /// 활성화된 파편들을 사용하며, 화면에 보일 요약 글을 반환한다.
        /// </summary>
        public string CollectedSummary()
        {
            MemoryFragment[] all = Fragments;
            string[] got = all.Where(f => f.Collected).Select(f => "· " + f.Title).ToArray();
            return Strings.Get("ui.fragments", ("got", got.Length), ("all", all.Length)) + "\n"
                + (got.Length > 0 ? string.Join("\n", got) : Strings.Get("ui.fragments_none"));
        }

        /// <summary>
        /// 만남을 시작할 때 안내 문구를 보여준다. 손님이 바로 들여다보기를 쓰면 Play 중 대화 상태일 때 시작 대화 없이 바로 미로 스테이지를 시작하고, 문구와 처음이면 상대의 첫마디를 이동을 막지 않는 한마디로 띄운다.
        /// 바로 들여다보기를 끈 손님은 처음 만날 때 먼저 하는 말(@greet)을 한 줄씩 보이고 시작 대화로 이어진다. 미로 안에서 다시 시작하면 손님과 상관없이 미로 출발 칸으로 간다.
        /// first(처음 만나는지), 지금 손님, 지금 모드, _restartToMaze를 사용하며, 문구, 결과 넘기기 상태, 미로 스테이지 여부, 모드, 이동을 막지 않는 한마디를 바꾼다.
        /// </summary>
        public void ShowEncounterGuide(bool first)
        {
            // 미로 안에서 R로 다시 시작하면 인사 없이 미로 출발 칸으로 감
            if (_activeCase != null && !_activeCase.StartInGaze && !_restartToMaze)
            {
                ShowTalkStartGuide(first);
                return;
            }
            string line = first ? Strings.Get("msg.first_guide", _firstGuide) : Strings.Get("msg.again_guide", _againGuide);
            // 시작 대화를 빼고 만남에 들어오면 바로 눈을 들여다보게 함
            if (!Application.isPlaying || _mode != Mode.Talk)
            {
                _message = line;
                return;
            }
            StartMazeStage();
            // 안내와 첫마디 띄우기를 책상 화면의 미로 시작과 함께 쓰도록 ShowGazeStart로 옮김
            ShowGazeStart(line, first);
            // 부담감을 없애며 쉬어 주고 돌아왔을 때의 부담감 감소와 문구, 쉬어 주기 승낙을 지움
        }

        /// <summary>
        /// 시작 대화부터 하는 손님의 만남 안내를 보여준다. 처음 만나는데 먼저 하는 말(@greet)이 있고 아직 시작 대화 중이면, 안내 대신 그 말을 한 줄씩 보인다.
        /// 대화 중에 나갔다 돌아오면 안내로 덮지 않고 보던 대사와 선택지를 그대로 둔다.
        /// first(처음 만나는지)와 지금 손님의 먼저 하는 말을 사용하며, 문구 또는 결과 넘기기 상태와 대화 기록을 바꾼다.
        /// </summary>
        private void ShowTalkStartGuide(bool first)
        {
            string greet = _activeCase.GreetLines;
            if (first && !_mazeStage && _mode == Mode.Talk && !string.IsNullOrEmpty(greet))
            {
                // 케이스를 불러오며 이미 먼저 하는 말을 시작했으면 다시 시작하지 않는다.
                if (IsReadingResponse) return;
                ShowGreeting(greet);
                return;
            }
            // 대화 중에 나갔다 돌아오면 안내로 덮지 않고 보던 대사와 선택지를 그대로 이어 감
            if (IsReadingResponse || !_mazeStage) return;
            _message = first ? Strings.Get("msg.first_guide", _firstGuide) : Strings.Get("msg.again_guide", _againGuide);
            _messageUnread = true;
        }

        /// <summary>
        /// 미로를 들여다보기 시작할 때 안내 한 줄을 이동을 막지 않는 한마디로 띄우고, 처음이면 상대의 첫마디(@gaze)를 그 아래에 붙인다.
        /// 상담이 시작 한마디를 끄면 아무것도 띄우지 않고 대화 칸 글을 비운다.
        /// line(안내 한 줄), first(처음 들여다보는지), 상담의 첫마디와 시작 한마디 설정을 사용하며, 한마디, 대화 기록, 이동을 막지 않는 한마디를 바꾼다.
        /// </summary>
        private void ShowGazeStart(string line, bool first)
        {
            if (_activeCase != null && !_activeCase.ShowGazeStart)
            {
                // 대화 칸을 띄우지 않고 바로 미로를 움직이게 한다.
                _message = "";
                _messageUnread = false;
                _freeMoveBark = _message;
                return;
            }
            ShowBark(line, "");
            string gaze = first && _activeCase != null ? _activeCase.GazeLine : null;
            // 첫마디를 대화 기록에 상대의 말로 남김
            if (!string.IsNullOrEmpty(gaze)) AppendBark(gaze, Name);
            _freeMoveBark = _message;
        }

        /// <summary>
        /// 상대가 먼저 하는 말을 대화 칸에 한 줄씩 보인다. 줄을 다 넘기기 전에는 선택지가 나오지 않고, 다 넘기면 시작 장면의 선택지가 나온다.
        /// greet(줄바꿈으로 나눈 말)를 사용하며, 결과 넘기기 상태, _message, 대화 기록을 바꾼다.
        /// </summary>
        private void ShowGreeting(string greet)
        {
            // 줄은 대화 칸에 보일 때마다 하나씩 대화 기록에 남는다.
            ShowResponse(greet, "", null);
        }

        /// <summary>
        /// 이름을 숨긴 동안 대화 칸의 지금 줄이 손님이 자기 이름을 말하는 줄이면 이름을 보이게 한다.
        /// _message와 지금 손님 이름을 사용하며, _nameHidden을 바꾼다.
        /// </summary>
        private void RevealNameIfSaid()
        {
            if (_nameHidden && SaysName(_message)) _nameHidden = false;
        }

        /// <summary>
        /// line이 지금 손님이 하는 말이고 그 안에 손님 이름(원래 이름이나 지금 언어 이름)이 들어 있는지 돌려준다.
        /// line과 지금 케이스의 이름을 사용하며, 이름을 말하는 줄이면 true를 반환한다.
        /// </summary>
        private bool SaysName(string line)
        {
            if (_activeCase == null || string.IsNullOrEmpty(line) || !IsSpokenLine(line)) return false;
            string name = _activeCase.PersonName;
            return line.Contains(name) || line.Contains(Strings.Name(name));
        }

        /// <summary>
        /// 상황 글을 대화 칸에 띄우는 중이면, 시작 대화에서 새로 들어선 장면의 상황 글을 대화 칸에 띄운다.
        /// 대화 칸에 아직 넘기지 않은 줄이 있으면 그 줄을 넘긴 뒤에 띄운다.
        /// SituationInDialogue, 지금 장면, _message, _messageUnread를 사용하며, _situationShownNode, _message, 결과 넘기기 상태, _pendingSituation을 바꾼다.
        /// </summary>
        private void ShowSituationInDialogue()
        {
            if (!SituationInDialogue || _mazeStage || _mode != Mode.Talk || IsReadingResponse) return;
            DialogueScript.Node node = CurrentNode;
            if (node == null || node.Id == _situationShownNode) return;
            _situationShownNode = node.Id;
            string situation = node.Situation;
            if (string.IsNullOrEmpty(situation)) return;
            if (_messageUnread && !string.IsNullOrEmpty(_message))
            {
                // 지금 줄을 한 줄짜리 결과로 다시 세워, 넘기면 상황 글로 바뀌게 한다.
                _responseLines.Clear();
                _responseLines.Add(_message);
                _responseIndex = 0;
                _pendingGoto = null;
                _pendingSituation = situation;
            }
            else _message = situation;
            _messageUnread = false;
        }

        /// <summary>
        /// 대화 칸의 줄이 손님이 소리 내어 한 말인지 판단한다. 첫 줄이 큰따옴표로 시작하면 말이다.
        /// text를 사용하며, 말이면 true를 반환한다.
        /// </summary>
        private static bool IsSpokenLine(string text)
        {
            string first = text.Split('\n')[0].TrimStart();
            return first.StartsWith("\"") || first.StartsWith("\u201C");
        }

        /// <summary>
        /// text\uC758 \uCCAB \uC904\uC774 \uC9C0\uAE08 \uC190\uB2D8 \uB300\uC0AC \uD30C\uC77C\uC5D0\uC11C \uC8FC\uC778\uACF5\uC758 \uC0DD\uAC01\uC73C\uB85C \uD45C\uC2DC\uD55C \uC904\uC778\uC9C0 \uBCF8\uB2E4. \uCCAB \uC904 \uB4A4\uC5D0 \uBD99\uB294 \uC548\uB0B4 \uBB38\uAD6C\uB294 \uBCF4\uC9C0 \uC54A\uB294\uB2E4.
        /// text\uC640 \uC9C0\uAE08 \uCF00\uC774\uC2A4\uC758 \uB300\uD654, \uC5D4\uB529 \uBB38\uAD6C\uB97C \uC0AC\uC6A9\uD558\uBA70, \uC0DD\uAC01 \uC904\uC774\uBA74 true\uB97C \uBC18\uD658\uD55C\uB2E4.
        /// </summary>
        private bool IsPlayerThought(string text)
        {
            DialogueScript script = Script;
            if (script == null || string.IsNullOrEmpty(text)) return false;
            string first = text.Split('\n')[0];
            return script.IsThought(first) || _activeCase.EndingData.IsThought(first);
        }

        /// <summary>
        /// R 키로 만남을 다시 시작한다. 미로 안에서 누르면 책상 화면이어도 인사로 돌아가지 않고 미로 출발 칸에서 바로 다시 시작한다.
        /// 지금 미로 스테이지인지를 사용하며, ResetAll이 바꾸는 상태와 _restartToMaze를 바꾼다.
        /// </summary>
        private void RestartByKey()
        {
            _restartToMaze = _mazeStage;
            ResetAll();
            _restartToMaze = false;
        }

        /// <summary>
        /// 만남을 처음 상태로 되돌린다.
        /// 입력값은 없으며, 모드와 대화 진행, 상대 상태, 안내 문구, 파편, 층 회전, 시선 위치를 초기화하고 ResetCount를 하나 늘린다.
        /// </summary>
        public void ResetAll()
        {
            // 다시 시작한 횟수를 셈
            ResetCount++;
            _mode = Mode.Talk;
            _inAbyss = false;
            _reading = false;
            _heartIndex = 0;
            _currentEnding = "";
            _endingLines = null;
            _responseLines.Clear();
            _pendingGoto = null;
            _usedOptions.Clear();
            if (_core != null) _core.ResetState();
            DialogueScript script = Script;
            _currentNodeId = script != null && script.Root != null ? script.Root.Id : "";
            _nodeHistory.Clear();
            // 이 대화의 선택지가 켜는 플래그는 만남을 다시 시작하면 끈다 (필드에서 켠 플래그는 유지).
            if (script != null) foreach (string f in script.FlagsSet()) Flags.Set(f, false);
            _message = IntroText;
            // 문을 연 뒤의 경련과 미로 변화 장면, 심연으로 빨려 들어가는 장면을 멈춤
            if (_doorFx != null) _doorFx.Stop();
            _fragmentTextShowing = false;
            // 깜빡임과 화면 회전, 벽 변화 연출을 멈추고 미로를 원래 각도로 복원
            if (_blink != null) _blink.ResetState();
            // 시작 대화부터 다시 하고, 미로 스테이지의 계기와 한마디를 지운다.
            _mazeStage = false;
            _firedTriggers.Clear();
            _pendingTriggers.Clear();
            _barkT = 0f;
            _pickedFragment = null;
            _readyGatesBefore.Clear();
            _gateHintPending = false;
            _lineQueue.Clear();
            _situationShownNode = null;
            _pendingSituation = null;
            _messageUnread = false;
            _consumedClues.Clear();
            _madeKeys.Clear();
            _madeKeyColors.Clear();
            _combineNode = null;
            _combineHintShown = false;
            IsCombining = false;
            CombineFirst = null;
            _keyTalkPending = false;
            _pendingKey = null;
            _pendingGateFlag = null;
            _pendingGateRing = -1;
            _keyGateOpened = false;
            _autoTalk = false;
            _deferredFlags.Clear();
            ClearGateReveal();
            ClearConclusion();
            _afterRevealResponse = null;
            _afterRevealNotes = null;
            _afterRevealGoto = null;
            _lastBlockedGate = null;
            _questionGate = null;
            ActiveGateQuestion = null;
            // 먼지로 사라진 문 기록과 흩어지던 먼지를 지운다.
            if (_maze != null) _maze.ClearDissolvedGates();
            // 밀려남과 초점 요동을 멈춘다.
            if (_movement != null) _movement.StopBump();
            // 부담감을 없애며 잠긴 문 접촉 횟수, 휴식 상태, 눈물 신호, 부담감 초기화를 지움
            // 감정을 시작 감정으로 되돌리고 눈 표현과 사물 표시를 맞춤
            if (_eyeEmotion != null) _eyeEmotion.ResetLook(_activeCase, _eye);
            if (_movement != null) _movement.ResetSteps();
            if (_cursor != null) _cursor.Stretch = Vector2.zero;
            // 신뢰를 없애며 동공만 초기화
            if (_person != null) _person.Dilation = 0.2f;
            // 안내 문구가 바로 미로를 시작하므로 시선을 출발 칸으로 옮긴 뒤인 맨 끝으로 옮김
            foreach (MemoryFragment f in Fragments) f.Collected = false;
            // 무늬 벽을 다시 열고 숨은 벽을 바로 숨긴다.
            _stageOverride = -1;
            if (_maze != null) { _maze.SetComplexityStage(0); _maze.ClearDiscovered(); }
            SyncHiddenWalls();
            // 기억의 자리를 지우고, 회상 뒤에 나타나는 파편을 다시 숨긴다
            ResetFlashbackFragments();
            // 병합 때 빠진 파편 퍼즐 초기화 호출을 되살림
            ResetPuzzles();
            if (_maze != null) foreach (MazeLayer l in _maze.Layers) l.Offset = 0;
            if (_cursor != null) { _cursor.SnapTo(_startRing, _startSector); _cursor.Visible = false; }
            ShowEncounterGuide(true);
        }

        /// <summary>
        /// 지금 손님 파편에 붙은 층 맞추기 퍼즐을 콜백 없이 닫고 처음 어긋난 상태로 되돌린다.
        /// _activeCase와 _puzzleFragment를 사용하며, 퍼즐 상태, _puzzleFragment, 시선 표시를 바꾼다.
        /// </summary>
        private void ResetPuzzles()
        {
            _puzzleReading = false;
            if (_puzzleFragment != null)
            {
                _puzzleFragment.Puzzle.ResetState();
                _puzzleFragment = null;
                if (_cursor != null && _mode == Mode.Gaze) _cursor.Visible = true;
            }
            if (_activeCase == null) return;
            foreach (MemoryFragment f in _activeCase.Fragments())
                if (f.Puzzle != null) f.Puzzle.ResetState();
        }

        /// <summary>
        /// 지금 손님 파편의 회상 본 상태를 지우고, _appearAfter가 있는 파편은 줍지 않은 상태로 숨긴다. 숨기기는 Play 중에만 한다.
        /// _activeCase를 사용하며, 파편의 회상 본 상태, 수집 상태, 활성 상태와 _pickupWait를 바꾼다.
        /// </summary>
        private void ResetFlashbackFragments()
        {
            _pickupWait.Clear();
            if (_activeCase == null) return;
            foreach (MemoryFragment f in _activeCase.Fragments())
            {
                f.ClearSeen();
                if (string.IsNullOrEmpty(f.AppearAfter)) continue;
                f.Collected = false;
                if (Application.isPlaying) f.Hide();
            }
        }

        // 감정

        // 내부 처리

        /// <summary>
        /// 만남 화면의 키 입력을 처리한다. 파편을 읽는 중에는 넘기기 입력만 받는다.
        /// dt를 사용하며, 시선 이동과 시선 거두기, 대화 선택, 처음부터를 실행한다.
        /// </summary>
        private void HandleInput(float dt)
        {
            Vector2 move = Vector2.zero;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (_reading)
            {
                // 찍히는 중의 Space는 GameFlow가 글자를 다 보여주는 데 쓰고, 다 찍힌 뒤의 입력으로 계속한다.
                bool next = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                            || (pad != null && pad.buttonSouth.wasPressedThisFrame);
                // 회상 방을 없애며 회상 재생 중에는 읽기를 끝내지 않던 조건을 지움
                if (next && _readT > 0.3f && !Typewriter.AnyTyping && !_typingPrev)
                {
                    _reading = false;
                    RespawnMaze();
                    FinishFragmentRead();
                }
                if (_movement != null) _movement.Steer(Vector2.zero, dt);
                return;
            }
            // 층 맞추기 퍼즐의 조작은 퍼즐이 받고, 여기서는 리셋과 다 맞춘 뒤의 파편 글, 혼잣말 넘기기만 받는다.
            // 혼잣말 대신 선택지가 있는 파편 장면이 열리면 대화 입력은 아래에서 평소처럼 받는다.
            if (IsPuzzleOpen && _mode == Mode.Gaze)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame) RestartByKey();
                bool skipLine = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
                if (_puzzleReading && skipLine && MessageHoldsMaze)
                {
                    if (Typewriter.AnyTyping) Typewriter.SkipAll();
                    else
                    {
                        _message = "";
                        ShowNextLine();
                    }
                }
                if (_movement != null) _movement.Steer(Vector2.zero, dt);
                return;
            }
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

                // 결과 줄을 넘기는 동안 숫자는 받지 않는다. 줄 넘기기는 GameFlow가 한다.
                if (kb.rKey.wasPressedThisFrame) RestartByKey();
                if (_mode == Mode.Talk && !BlockTalkKeys)
                {
                    // 공통 선택지의 번호가 바뀌므로 모든 숫자키를 같은 처리로 보냄
                    if (kb.digit1Key.wasPressedThisFrame) PressChoice(0);
                    else if (kb.digit2Key.wasPressedThisFrame) PressChoice(1);
                    else if (kb.digit3Key.wasPressedThisFrame) PressChoice(2);
                    else if (kb.digit4Key.wasPressedThisFrame) PressChoice(3);
                }
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) move += stick;
            }
            // 미로 중 대화 칸의 글은 Space(패드 A)로 넘긴다. 글이 찍히는 중이면 먼저 다 보여 준다.
            // 미로 대화의 마지막 반응 줄을 넘긴 프레임의 누름으로는 넘기지 않는다.
            bool skip = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (skip && MessageHoldsMaze && !BlockTalkKeys)
            {
                if (Typewriter.AnyTyping) Typewriter.SkipAll();
                else
                {
                    _message = "";
                    ShowNextLine();
                }
            }
            if (_movement != null) _movement.Steer(move, dt);
        }

        /// <summary>
        /// 잠긴 문에 막혔을 때 문구를 띄우고 시선을 번쩍이게 한다. 이동 컴포넌트가 문에 막히면 부른다.
        /// gate를 사용하며, 문구와 시선 번쩍임, 문 앞 대화 계기를 바꾼다.
        /// </summary>
        private void GateBlocked(MazeGate gate)
        {
            // 미로 스테이지에서는 잠긴 문에 닿아도 대화 칸을 올리지 않는다.
            if (!_mazeStage && _message != gate.LockedMessage) _message = gate.LockedMessage;
            _lastBlockedGate = gate;
            if (_movement != null) _movement.Flash(0.6f);
            // 문에서 떨어져 있다 다시 막힐 때만 새로 닿은 것으로 본다.
            if (!Application.isPlaying) return;
            bool newPush = _gateIdleT >= _gatePushGap;
            _gateIdleT = 0f;
            if (!newPush) return;
            // 빨간 문(동공 입구)은 미로에서도 새로 막힐 때 잠김 글을 이동을 막지 않는 한마디로 띄움
            if (_mazeStage && _maze != null && gate.Ring == _maze.Rings - 1)
            {
                ShowBark(gate.LockedMessage, "");
                _freeMoveBark = _message;
            }
            // 부담감을 없애며 잠긴 문 접촉 횟수 세기와 gate_push 계기를 지움
            // 문을 여는 플래그가 있는 문이면 문 앞 대화의 계기를 기다리는 줄에 넣는다.
            if (string.IsNullOrEmpty(gate.RequiredFlag)) return;
            QueueTrigger(PENDING_APPROACH + gate.RequiredFlag);
        }

        /// <summary>
        /// 잠긴 문에서 떨어져 있던 시간을 잰다.
        /// dt를 사용하며, _gateIdleT를 바꾼다.
        /// </summary>
        private void TickGatePush(float dt)
        {
            // 부담감을 없애며 접촉 횟수의 제한 시간 재기를 지움
            _gateIdleT += dt;
        }

        /// <summary>
        /// 시선이 움직인 뒤 파편에 닿았는지 확인한다.
        /// 시선 위치를 사용하며, CheckFragment가 바꾸는 상태를 바꾼다.
        /// </summary>
        private void OnMoved()
        {
            if (_mode != Mode.Gaze || _cursor == null) return;
            // 새 층에 들어설 때 띄우던 "더 깊은 곳" 문구와 층 진입 대화 계기를 지움
            CheckFragment();
        }

        /// <summary>
        /// 시선이 있는 칸의 파편을 줍는다. 회상이나 글 읽기 없이 바로 기억 목록에 들어가고, Play 모드에서는 주운 뒤 처리를 바로 한다.
        /// 시선 위치와 파편들을 사용하며, 파편의 수집 상태와 ApplyPickup이 바꾸는 상태를 바꾼다.
        /// </summary>
        private void CheckFragment()
        {
            Vector3 pos = _cursor.LocalPos;
            // 시선이 벗어난 칸의 새 파편은 다시 주울 수 있게 한다
            if (_pickupWait.Count > 0) ReleasePickupWait();
            foreach (MemoryFragment f in Fragments)
            {
                if (f.Collected || f.Ring != _cursor.Ring || f.WorldSector != _cursor.Sector) continue;
                if (Vector3.Distance(pos, _maze.CellLocal(f.Ring, f.WorldSector)) > _maze.RingWidth * 0.55f) continue;
                // 새로 나타난 파편은 시선이 그 칸을 벗어났다 다시 들어올 때 줍는다
                if (_pickupWait.Contains(f)) continue;
                // 층 맞추기 퍼즐이 붙은 파편은 퍼즐을 풀어야 줍는다. 조각은 힘이 약해 퍼즐 없이 줍고, 온전한 구슬만 퍼즐을 연다.
                if (Application.isPlaying && f.Puzzle != null && !f.Puzzle.IsSolved && CluePortion(f.Flag) >= 1f)
                {
                    OpenPuzzle(f);
                    return;
                }
                // 다 읽은 뒤 새로 이야기를 꺼낼 수 있게 된 문을 알 수 있게 줍기 전의 상태를 기억한다.
                if (Application.isPlaying)
                {
                    CollectReadyGates(_readyGatesBefore);
                    _pickedFragment = f;
                }
                f.Collected = true;
                if (Application.isPlaying) ApplyPickup(f);
            }
        }

        /// <summary>
        /// 파편의 층 맞추기 퍼즐을 파편 자리에서 연다. 여는 동안 시선을 멈추고 감춘다.
        /// f(퍼즐이 붙은 파편)를 사용하며, _puzzleFragment, 속도, 밀려남, 시선 표시, 퍼즐 상태를 바꾼다.
        /// </summary>
        private void OpenPuzzle(MemoryFragment f)
        {
            _puzzleFragment = f;
            if (_movement != null) _movement.Halt();
            if (_movement != null) _movement.StopBump();
            _cursor.Visible = false;
            f.Puzzle.Open(OnPuzzleSolved, OnPuzzleClosed, f.transform.position, f.Tint);
        }

        /// <summary>
        /// 층 맞추기 퍼즐을 다 맞춘 뒤 확대된 채로 그 파편을 줍는다. 파편 글이 대화 칸에 뜨고, 다 끝나면 TickPuzzleReading이 퍼즐을 닫는다.
        /// _puzzleFragment를 사용하며, _puzzleReading, 파편 수집 상태와 ApplyPickup이 바꾸는 상태를 바꾼다.
        /// </summary>
        private void OnPuzzleSolved()
        {
            MemoryFragment f = _puzzleFragment;
            if (f == null) return;
            CollectReadyGates(_readyGatesBefore);
            _pickedFragment = f;
            f.Collected = true;
            ApplyPickup(f);
            _puzzleReading = true;
        }

        /// <summary>
        /// 다 맞춘 퍼즐 안에서 파편 글과 혼잣말을 읽는 중이면, 남은 글과 파편 계기가 없고 대화 칸이 비었을 때 퍼즐을 닫아 눈동자 안이 파편에서 빠져나오게 한다.
        /// _puzzleReading, _lineQueue, _pendingTriggers, _message, _mode, _puzzleFragment를 사용하며, _puzzleReading과 퍼즐 단계를 바꾼다.
        /// </summary>
        private void TickPuzzleReading()
        {
            if (!_puzzleReading || _lineQueue.Count > 0 || !string.IsNullOrEmpty(_message) || _mode != Mode.Gaze) return;
            // 파편 글 뒤의 혼잣말(파편 계기)이 아직 나오지 않았으면 기다린다.
            if (_pendingTriggers.Exists(k => k.StartsWith(TRIGGER_PICKUP))) return;
            _puzzleReading = false;
            if (_puzzleFragment != null) _puzzleFragment.Puzzle.Close();
        }

        /// <summary>
        /// 층 맞추기 퍼즐이 닫힌 뒤 처리한다. 풀었으면 이미 주운 상태라 시선만 되돌리고, 그만뒀으면 시선이 칸을 벗어났다 다시 들어올 때 다시 열리게 한다.
        /// solved와 _puzzleFragment를 사용하며, _puzzleFragment, 시선 표시, _pickupWait를 바꾼다.
        /// </summary>
        private void OnPuzzleClosed(bool solved)
        {
            MemoryFragment f = _puzzleFragment;
            _puzzleFragment = null;
            if (_mode == Mode.Gaze) _cursor.Visible = true;
            if (f == null || solved) return;
            _pickupWait.Add(f);
        }

        /// <summary>
        /// 문 앞 대화에서 그 문을 여는 이야기를 꺼낼 수 있는지 판단한다. 문이 아직 닫혀 있고, gate 계기 장면에 그 플래그를 켜는 고를 수 있는 선택지가 있어야 한다.
        /// flag(문을 여는 플래그)와 지금 대화, 플래그를 사용하며, 꺼낼 수 있으면 true를 반환한다.
        /// </summary>
        private bool IsGateTalkReady(string flag)
        {
            DialogueScript.Node node = Script?.FindTrigger(TRIGGER_GATE + flag);
            return node != null && !Flags.IsOn(flag) && node.Choices.Any(c => c.Set.Contains(flag) && IsAvailable(c));
        }

        /// <summary>
        /// 방금 막힌 문의 의문 문장 장면에 선택지가 있고 문이 아직 닫혀 있으면, 그 장면으로 미로 대화를 시작한다. 의문 문장은 대화 칸에, 답은 선택지로 나온다.
        /// flag, _lastBlockedGate, gate_question 계기 장면을 사용하며, 시작했으면 true를 반환하고 모드, 지금 장면, 대화 칸 글을 바꾼다.
        /// </summary>
        private bool StartGateAsk(string flag)
        {
            DialogueScript.Node node = Script?.FindTrigger(TRIGGER_GATE_QUESTION + flag);
            if (node == null || node.Choices.Count == 0 || Flags.IsOn(flag)) return false;
            if (_lastBlockedGate == null || _lastBlockedGate.RequiredFlag != flag) return false;
            EnterMazeTalk(node);
            _message = node.Situation;
            return true;
        }

        /// <summary>
        /// 추리 질문으로 여는 문 앞 대화 중이면, 그 문을 여는 답에 필요한 단서 중 이미 모은 것을 모은다. 대화 중이 아니거나 문이 이미 열렸으면 비어 있다.
        /// 지금 장면의 gate_question 계기, 그 장면 선택지의 need와 set, 플래그를 사용하며, 매번 같은 리스트를 다시 채워 반환한다.
        /// </summary>
        public IReadOnlyList<string> GateAskClues()
        {
            _gateAskClues.Clear();
            DialogueScript.Node node = _mazeStage && _mode == Mode.Talk && !_inAbyss ? CurrentNode : null;
            if (node == null || !node.Trigger.StartsWith(TRIGGER_GATE_QUESTION)) return _gateAskClues;
            string gateFlag = node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length);
            if (Flags.IsOn(gateFlag)) return _gateAskClues;
            foreach (DialogueScript.Choice c in node.Choices)
            {
                if (Array.IndexOf(c.Set, gateFlag) < 0) continue;
                foreach (string f in c.Need)
                    if (Flags.IsOn(f) && !_gateAskClues.Contains(f)) _gateAskClues.Add(f);
            }
            return _gateAskClues;
        }

        /// <summary>
        /// 방금 막힌 문의 의문 문장을 화면 가운데에 띄운다. 그 문 옆을 떠나면 TickGateQuestion이 지운다. 처음 띄울 때만 대화 기록에 서술로 남긴다.
        /// flag, _lastBlockedGate, gate_question 계기 장면을 사용하며, ActiveGateQuestion, _questionGate, _firedTriggers, 대화 기록을 바꾼다.
        /// </summary>
        private void ShowGateQuestion(string flag)
        {
            string key = TRIGGER_GATE_QUESTION + flag;
            DialogueScript.Node node = Script?.FindTrigger(key);
            if (node == null || _lastBlockedGate == null || _lastBlockedGate.RequiredFlag != flag) return;
            if (_firedTriggers.Add(key)) DialogueLog.Add("", LogText(() => node.Situation));
            _questionGate = _lastBlockedGate;
            ActiveGateQuestion = node.Situation;
        }

        /// <summary>
        /// 시선이 의문을 띄운 문 옆 칸을 떠났거나, 미로를 움직이는 중이 아니거나, 그 문의 이야기를 꺼낼 수 있게 되면 의문 문장을 지운다.
        /// _questionGate와 시선 칸을 사용하며, ActiveGateQuestion과 _questionGate를 바꾼다.
        /// </summary>
        private void TickGateQuestion()
        {
            if (_questionGate == null) return;
            bool keep = _mazeStage && _mode == Mode.Gaze && !_inAbyss && IsNextToGate(_questionGate);
            if (keep) return;
            _questionGate = null;
            ActiveGateQuestion = null;
        }

        /// <summary>
        /// 단서 칸에 보일 단서 플래그 목록을 만든다. 주운 미로 파편(씬 순서) 뒤에 조합으로 만든 구슬(만든 순서)이 오고, 쓴 단서는 뺀다.
        /// 파편들과 _madeKeys, _consumedClues를 사용하며, 다시 채운 목록을 반환하고 _fragmentByFlag를 다시 채운다.
        /// </summary>
        public IReadOnlyList<string> Clues()
        {
            _clueList.Clear();
            _fragmentByFlag.Clear();
            foreach (MemoryFragment f in Fragments)
            {
                _fragmentByFlag[f.Flag] = f;
                if (f.Collected && !_consumedClues.Contains(f.Flag)) _clueList.Add(f.Flag);
            }
            foreach (string k in _madeKeys)
                if (!_consumedClues.Contains(k)) _clueList.Add(k);
            return _clueList;
        }

        /// <summary>
        /// 단서 플래그의 미로 파편을 찾는다. 조합으로 만든 구슬이면 null이다.
        /// flag와 _fragmentByFlag(없으면 파편들)를 사용하며, 파편 또는 null을 반환한다.
        /// </summary>
        public MemoryFragment ClueFragment(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return null;
            if (_fragmentByFlag.TryGetValue(flag, out MemoryFragment f)) return f;
            foreach (MemoryFragment m in Fragments) if (m.Flag == flag) return m;
            return null;
        }

        /// <summary>
        /// 단서의 이름을 가져온다. 파편이면 파편 이름, 조합한 구슬이면 Flags.csv의 title이다.
        /// flag를 사용하며, 이름을 반환한다.
        /// </summary>
        public string ClueTitle(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            return f != null ? f.Title : Flags.TitleOf(flag) ?? flag;
        }

        /// <summary>
        /// 단서의 설명 글을 가져온다. 파편이면 파편 글, 조합한 구슬이면 Flags.csv의 text다.
        /// flag를 사용하며, 설명 글을 반환한다.
        /// </summary>
        public string ClueText(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            return f != null ? f.Text : Flags.TextOf(flag) ?? "";
        }

        /// <summary>
        /// 단서 구슬의 색을 가져온다. 파편이면 미로 속 빛 색, 조합한 구슬이면 조합한 두 구슬 색을 섞은 색이다.
        /// flag를 사용하며, 색을 반환한다.
        /// </summary>
        public Color ClueColor(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            if (f != null) return f.Tint;
            return _madeKeyColors.TryGetValue(flag, out Color c) ? c : Color.white;
        }

        /// <summary>
        /// 지금 의문을 띄운 문을 여는 구슬의 색을 정한다. 그 구슬을 아직 만들지 않았어도 조합 장면을 거슬러 올라가 만들어질 색을 계산한다.
        /// _questionGate와 그 문의 gate 계기 장면을 사용하며, 색을 반환하고 문이 없거나 구슬을 알 수 없으면 null을 반환한다.
        /// </summary>
        public Color? ActiveGateKeyColor()
        {
            if (_questionGate == null) return null;
            DialogueScript.Choice choice = GateChoice(_questionGate.RequiredFlag, out _);
            if (choice == null || choice.Need.Length == 0) return null;
            return KeyColorOf(choice.Need[0], 0);
        }

        /// <summary>
        /// 단서 구슬의 색을 계산한다. 파편이나 이미 만든 구슬은 그 색이고, 아직 만들지 않은 구슬은 그 구슬을 만드는 조합 장면의 두 단서 색을 섞는다.
        /// flag와 depth(조합을 거슬러 올라간 횟수)를 사용하며, 색을 반환한다.
        /// </summary>
        private Color KeyColorOf(string flag, int depth)
        {
            if (ClueFragment(flag) != null || _madeKeyColors.ContainsKey(flag) || depth > 8) return ClueColor(flag);
            DialogueScript s = Script;
            if (s == null) return Color.white;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE) || !n.Choices.Exists(c => Array.IndexOf(c.Set, flag) >= 0)) continue;
                string[] pair = n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+');
                if (pair.Length == 2) return Color.Lerp(KeyColorOf(pair[0], depth + 1), KeyColorOf(pair[1], depth + 1), 0.5f);
            }
            return Color.white;
        }

        /// <summary>
        /// 단서를 구슬 홈이나 조합에 써서 단서 칸에서 사라졌는지 판단한다.
        /// flag와 _consumedClues를 사용하며, 쓴 단서면 true를 반환한다.
        /// </summary>
        public bool IsClueConsumed(string flag) => _consumedClues.Contains(flag);

        /// <summary>
        /// 장면이 빨간 문(동공 입구)의 질문 장면인지 판단한다. 미로 스테이지에서 그 문의 gate_question 계기 장면이면 빨간 문 질문이다.
        /// node와 지금 미로의 문을 사용하며, 빨간 문 질문이면 true를 반환한다.
        /// </summary>
        private bool IsAbyssQuestion(DialogueScript.Node node)
        {
            if (!_mazeStage || _maze == null || node == null || !node.Trigger.StartsWith(TRIGGER_GATE_QUESTION)) return false;
            string gateFlag = node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length);
            foreach (MazeGate g in _maze.GetComponentsInChildren<MazeGate>(false))
                if (g.Ring == _maze.Rings - 1 && g.RequiredFlag == gateFlag) return true;
            return false;
        }

        /// <summary>
        /// 답이 쓰는 구슬을 찾는다. 답의 need 가운데 단서 칸에 있는 첫 단서가 그 구슬이다.
        /// o의 need와 단서 목록을 사용하며, 구슬의 단서 플래그(없으면 null)를 반환한다.
        /// </summary>
        private string AnswerOrb(DialogueScript.Choice o)
        {
            IReadOnlyList<string> clues = Clues();
            foreach (string f in o.Need)
                if (clues.Contains(f)) return f;
            return null;
        }

        /// <summary>
        /// 빨간 문 질문에서 문을 여는 답을 고르면 대화를 닫고 그 답의 구슬을 넣는 장면을 기다리게 한다. 장면이 끝나면 StartKeyTalk가 심연으로 데려간다.
        /// node(질문 장면), o(고른 답), orbColor(넣을 구슬 색, 없으면 답이 쓰는 구슬 색), orbSeed(구슬 모양 씨앗, 없으면 답이 쓰는 구슬 씨앗), 마지막으로 막힌 문을 사용하며,
        /// 시작했으면 true를 반환하고 열쇠 사용 대기 상태와 모드를 바꾼 뒤 AnswerOrbChosen을 알린다.
        /// </summary>
        private bool StartAnswerOrb(DialogueScript.Node node, DialogueScript.Choice o, Color? orbColor = null, int? orbSeed = null)
        {
            if (!IsAbyssQuestion(node)) return false;
            string orb = AnswerOrb(o);
            if (orb == null) return false;
            string gateFlag = node.Trigger.Substring(TRIGGER_GATE_QUESTION.Length);
            _pendingKey = orb;
            _pendingGateFlag = gateFlag;
            _pendingGateRing = _maze.Rings - 1;
            _keyTalkPending = true;
            _message = "";
            ResumeMaze();
            // 결론 구슬이면 섞은 색과 결론 씨앗, 아니면 답이 쓰는 구슬의 색과 씨앗을 넘김
            AnswerOrbChosen?.Invoke(orbColor ?? ClueColor(orb), orbSeed ?? KeyGraphic.SeedOf(orb));
            return true;
        }

        /// <summary>
        /// 단서가 다른 단서와 합쳐야 하는 반쪽 구슬인지 판단한다. 어떤 combine 계기 장면의 두 단서 중 하나면 반쪽이고, 아니면 처음부터 온전한 구슬이다.
        /// flag와 대화 장면을 사용하며, 조합 재료면 true를 반환한다.
        /// </summary>
        public bool NeedsCombining(string flag)
        {
            DialogueScript s = Script;
            if (s == null || string.IsNullOrEmpty(flag)) return false;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE)) continue;
                if (Array.IndexOf(n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+'), flag) >= 0) return true;
            }
            return false;
        }

        /// <summary>
        /// 단서 구슬이 문 구슬 하나의 몇 분의 몇 조각인지 계산한다. combine 계기 장면을 따라 더는 재료가 아닌 구슬까지 올라가,
        /// 그 구슬과 이 단서에 든 바닥 단서 수의 비로 정한다.
        /// flag와 대화 장면을 사용하며, 조각 크기(0~1, 1이면 온전한 구슬)를 반환하고 계산값을 _portionCache에 기억한다.
        /// </summary>
        public float CluePortion(string flag)
        {
            DialogueScript s = Script;
            if (s == null || string.IsNullOrEmpty(flag)) return 1f;
            if (_portionScript != s)
            {
                _portionCache.Clear();
                _portionScript = s;
            }
            if (_portionCache.TryGetValue(flag, out float portion)) return portion;
            string root = flag;
            // 데이터가 돌고 돌아도 멈추게 거슬러 오르는 횟수를 막는다.
            for (int depth = 0; depth < 64; depth++)
            {
                string made = CombineResultOf(s, root);
                if (made == null) break;
                root = made;
            }
            portion = root == flag ? 1f : Mathf.Clamp01((float)LeafClueCount(s, flag, 0) / LeafClueCount(s, root, 0));
            _portionCache[flag] = portion;
            return portion;
        }

        /// <summary>
        /// 단서를 재료로 쓰는 combine 계기 장면을 찾아 그 조합으로 만들어지는 구슬을 찾는다.
        /// s(대화 장면)와 flag를 사용하며, 만들어지는 구슬 플래그를 반환한다. 재료가 아니면 null이다.
        /// </summary>
        private static string CombineResultOf(DialogueScript s, string flag)
        {
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE)) continue;
                if (Array.IndexOf(n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+'), flag) < 0) continue;
                foreach (DialogueScript.Choice c in n.Choices)
                    if (c.Set.Length > 0) return c.Set[0];
            }
            return null;
        }

        /// <summary>
        /// 구슬 하나에 든 바닥 단서(조합으로 만들지 않은 단서) 수를 센다. 조합으로 만드는 구슬이면 그 combine 계기 장면의 두 재료에 든 수를 더한다.
        /// s(대화 장면), flag, depth(거슬러 내려간 횟수)를 사용하며, 바닥 단서 수를 반환한다.
        /// </summary>
        private static int LeafClueCount(DialogueScript s, string flag, int depth)
        {
            if (depth > 64) return 1;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE) || !n.Choices.Exists(c => Array.IndexOf(c.Set, flag) >= 0)) continue;
                string[] pair = n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+');
                if (pair.Length == 2) return LeafClueCount(s, pair[0], depth + 1) + LeafClueCount(s, pair[1], depth + 1);
            }
            return 1;
        }

        /// <summary>
        /// 단서 칸의 열쇠를 지금 의문을 띄운 문의 자물쇠에 끼운다. 그 문의 gate 계기 장면에서 문 플래그를 켜는 선택지의 need에 이 열쇠가 있고, need를 모두 모았으면 맞는 열쇠다.
        /// 맞으면 문 여는 장면이 나오는 동안 움직이지 않게 하고, 열 문을 기억해 둔다. 장면이 끝나면 StartKeyTalk를 불러야 한다.
        /// flag(열쇠 단서 플래그)와 _questionGate, 대화 장면, 플래그를 사용하며, 결과를 반환하고 _keyTalkPending과 기억해 둔 열쇠와 문을 바꾼다.
        /// </summary>
        public KeyUseResult UseKey(string flag)
        {
            if (!_mazeStage || _mode != Mode.Gaze || _keyTalkPending || IsCombining || IsPuzzleOpen || IsRevealingGate || _questionGate == null || string.IsNullOrEmpty(flag)) return KeyUseResult.NoLock;
            string gateFlag = _questionGate.RequiredFlag;
            DialogueScript.Choice choice = GateChoice(gateFlag, out _);
            bool right = choice != null && !Flags.IsOn(gateFlag) && Array.IndexOf(choice.Need, flag) >= 0 && IsAvailable(choice);
            if (!right) return KeyUseResult.Wrong;
            // 맞는 열쇠라도 눈을 깜빡이거나 미로가 바뀌는 중이면 문 여는 장면과 겹치지 않게 쓰지 않음
            if (BlinkPlaying || DoorConvulsing || AbyssPulling) return KeyUseResult.Busy;
            // 열쇠는 자물쇠에 닿는 순간 문을 열며 함께 쓰므로 여기서는 맞는지만 정하고 열 문을 기억함
            _pendingKey = flag;
            _pendingGateFlag = gateFlag;
            _pendingGateRing = _questionGate.Ring;
            _keyTalkPending = true;
            if (_movement != null) _movement.Halt();
            return KeyUseResult.Right;
        }

        /// <summary>
        /// 조합 화면을 연다. 그동안 미로가 움직이지 않고 계기를 띄우지 않는다.
        /// flag(처음 고른 단서)를 사용하며, IsCombining, CombineFirst, 속도를 바꾼다.
        /// </summary>
        public void BeginCombine(string flag)
        {
            IsCombining = true;
            CombineFirst = flag;
            if (_movement != null) _movement.Halt();
        }

        /// <summary>
        /// 조합 화면을 닫는다.
        /// 입력값은 없으며, IsCombining과 CombineFirst를 바꾼다.
        /// </summary>
        public void EndCombine()
        {
            IsCombining = false;
            CombineFirst = null;
        }

        /// <summary>
        /// 두 단서의 조합 장면이 있으면 그 추리 대화를 시작한다. 질문은 대화 칸에, 답은 선택지로 나온다.
        /// a, b(두 단서 플래그)와 combine 계기 장면을 사용하며, 시작했으면 true를 반환하고 조합 대화 상태, 모드, 지금 장면, 대화 칸 글을 바꾼다.
        /// </summary>
        public bool StartCombineTalk(string a, string b)
        {
            DialogueScript s = Script;
            DialogueScript.Node node = s?.FindTrigger(TRIGGER_COMBINE + a + "+" + b) ?? s?.FindTrigger(TRIGGER_COMBINE + b + "+" + a);
            if (node == null) return false;
            _combineNode = node;
            _combineA = a;
            _combineB = b;
            // 답을 고르면 구슬 플래그가 바로 켜지므로, 새로 열 수 있게 된 문을 찾을 기준을 조합 전에 잡음
            CollectReadyGates(_readyGatesBefore);
            EnterMazeTalk(node);
            _message = node.Situation;
            return true;
        }


        /// <summary>
        /// 조합 대화의 답을 다 보인 뒤 미로로 돌아간다. 맞는 답으로 구슬 플래그가 켜졌으면 두 단서를 쓰고 새 구슬을 단서 칸에 넣는다.
        /// 새 구슬로 이야기를 꺼낼 수 있게 된 문이 생기면 안내를 붙인다.
        /// _combineNode, _combineA, _combineB와 플래그를 사용하며, 단서 목록, 구슬 색, 모드, 대화 칸 글을 바꾸고 CombineFinished를 부른다.
        /// </summary>
        private void FinishCombineTalk()
        {
            DialogueScript.Node node = _combineNode;
            _combineNode = null;
            string made = null;
            foreach (DialogueScript.Choice c in node.Choices)
                foreach (string f in c.Set)
                    if (Flags.IsOn(f) && !_madeKeys.Contains(f)) made = f;
            ResumeMaze();
            if (made != null)
            {
                _madeKeyColors[made] = Color.Lerp(ClueColor(_combineA), ClueColor(_combineB), 0.5f);
                _consumedClues.Add(_combineA);
                _consumedClues.Add(_combineB);
                _madeKeys.Add(made);
                CollectReadyGates(_readyGatesNow);
                bool newGate = _readyGatesNow.Any(g => !_readyGatesBefore.Contains(g));
                _readyGatesBefore.Clear();
                if (newGate)
                {
                    string hint = Strings.Get("msg.gate_talk_ready");
                    if (string.IsNullOrEmpty(_message)) ShowBark(hint, "");
                    else AppendBark(hint);
                }
                ClueAdded?.Invoke(made);
            }
            CombineFinished?.Invoke(made);
        }

        /// <summary>
        /// 맞는 열쇠의 문 여는 장면이 끝나는 순간 열쇠를 쓰고 문을 연다. 문은 먼지로 흩어지기 시작하고, 의문 문장을 지운 뒤 그 문의 문 앞 대화를 선택지 없이 바로 시작한다.
        /// 장면이 나오는 동안 깜빡임으로 문이 다시 만들어졌으면 같은 고리에서 같은 문 플래그를 가진 지금 문을 연다.
        /// 기억해 둔 열쇠와 문, 그 문의 gate 계기 장면을 사용하며, _consumedClues, 문 플래그, 문의 먼지, 의문 문장, 모드, 지금 장면, 자동 대화 상태를 바꾸고 문을 여는 선택지를 고른다.
        /// </summary>
        public void StartKeyTalk()
        {
            if (!_keyTalkPending) return;
            _keyTalkPending = false;
            string key = _pendingKey;
            string gateFlag = _pendingGateFlag;
            int ring = _pendingGateRing;
            _pendingKey = null;
            _pendingGateFlag = null;
            _pendingGateRing = -1;
            _questionGate = null;
            ActiveGateQuestion = null;
            DialogueScript.Choice choice = GateChoice(gateFlag, out DialogueScript.Node node);
            // 동공 입구(빨간 문)는 문 앞 대화와 먼지, 미로 변화 없이 심연으로 빨려 들어감
            // 빨간 문은 질문의 답으로 여므로 문 앞 대화 장면이 없어도 열게 함
            if (_maze != null && ring == _maze.Rings - 1)
            {
                _consumedClues.Add(key);
                Flags.Set(gateFlag);
                if (_movement != null) _movement.StopBump();
                if (_movement != null) _movement.Halt();
                if (_doorFx != null) _doorFx.StartAbyssPull();
                return;
            }
            if (choice == null) return;
            // 대화가 끝날 때 열던 문을, 열쇠가 닿는 순간 열쇠 차감과 함께 열고 먼지로 흩어지게 바꿈
            _consumedClues.Add(key);
            _keyGateOpened = true;
            MazeGate gate = FindKeyGate(gateFlag, ring);
            // 먼지는 문 쪽으로 다 다가간 뒤에 흩어지기 시작함
            if (gate == null && _maze != null) _maze.MarkGateDissolved(ring);
            // 문 앞 대화를 바로 띄우지 않고, 열쇠 사용 대기를 유지한 채 문 쪽으로 다가가 먼지가 다 흩어진 뒤 대화를 시작함
            _keyTalkPending = true;
            // 다가가는 동안 대화 칸에 남은 글이 화면을 가리지 않게 지움
            _message = "";
            if (_doorFx != null) _doorFx.BeginKeyGate(gate, gateFlag);
        }

        /// <summary>
        /// 문 쪽으로 다가가 먼지를 보여 준 뒤 문 앞 대화를 시작한다. 선택지는 문 플래그가 켜지기 전 상태로 고르고, 고른 뒤 문 플래그를 켠다.
        /// 문 연출 컴포넌트가 먼지가 다 흩어지면 부른다. gateFlag와 문 앞 대화 장면을 사용하며, _keyTalkPending, 모드, 자동 대화 상태, 플래그를 바꾼다.
        /// </summary>
        private void StartDoorTalk(string gateFlag)
        {
            _keyTalkPending = false;
            DialogueScript.Choice choice = GateChoice(gateFlag, out DialogueScript.Node node);
            if (choice == null) return;
            EnterMazeTalk(node);
            _autoTalk = true;
            _deferredFlags.Clear();
            int screenIndex = VisibleChoiceIndices(node).IndexOf(node.Choices.IndexOf(choice));
            ChooseOption(screenIndex);
            Flags.Set(gateFlag);
            if (_doorFx != null) _doorFx.OnDoorTalkStarted();
        }

        /// <summary>
        /// 지금 미로에서 고리와 문 플래그가 같은 문을 찾는다. 깜빡임으로 문 오브젝트가 다시 만들어져도 같은 자리의 문을 찾는 데 쓴다.
        /// flag(문 플래그)와 ring(문이 있는 고리)을 사용하며, 찾은 문 또는 null을 반환한다.
        /// </summary>
        private MazeGate FindKeyGate(string flag, int ring)
        {
            if (_maze == null) return null;
            foreach (MazeGate g in _maze.GetComponentsInChildren<MazeGate>(false))
                if (g.Ring == ring && g.RequiredFlag == flag) return g;
            return null;
        }

        /// <summary>
        /// 문의 gate 계기 장면에서 그 문 플래그를 켜는 선택지를 찾는다.
        /// flag와 지금 대화를 사용하며, 선택지(없으면 null)를 반환하고 그 장면을 node에 쓴다.
        /// </summary>
        private DialogueScript.Choice GateChoice(string flag, out DialogueScript.Node node)
        {
            node = Script?.FindTrigger(TRIGGER_GATE + flag);
            return node?.Choices.Find(c => Array.IndexOf(c.Set, flag) >= 0);
        }

        /// <summary>
        /// 구슬로 연 문 앞 대화의 줄을 만든다. 장면 설명, 따옴표로 묶은 내 말, 반응 줄 순서다.
        /// node의 장면 설명과 o의 글과 반응을 사용하며, 줄바꿈으로 이은 글을 반환한다.
        /// </summary>
        private static string AutoTalkLines(DialogueScript.Node node, DialogueScript.Choice o)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(node.Situation)) lines.Add(node.Situation);
            lines.Add("\"" + o.Text + "\"");
            if (!string.IsNullOrEmpty(o.Response)) lines.Add(o.Response);
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 열쇠로 연 문 앞 대화가 끝났을 때 미뤄 둔 플래그를 켜고 미로로 돌아간다. 열쇠로 문을 열었거나 새로 열린 문이 있으면 한마디로 알린다.
        /// _deferredFlags와 _keyGateOpened를 사용하며, 플래그, 자동 대화 상태, _keyGateOpened, 모드, 대화 칸 글을 바꾼다.
        /// </summary>
        private void FinishAutoTalk()
        {
            _autoTalk = false;
            int openBefore = OpenGateCount();
            foreach (string f in _deferredFlags) Flags.Set(f);
            _deferredFlags.Clear();
            ResumeMaze();
            // 문은 열쇠가 닿는 순간 이미 열렸으므로, 열쇠로 연 문도 대화 뒤에 열렸다고 알림
            bool keyOpened = _keyGateOpened;
            _keyGateOpened = false;
            // 문이 열렸으면 바로 알리지 않고 눈이 경련하다 감기며 미로가 바뀐 뒤에 알림
            if (!keyOpened && OpenGateCount() <= openBefore) return;
            if (_doorFx != null) _doorFx.OnDoorTalkFinished();
        }

        /// <summary>
        /// 문을 연 뒤 눈이 경련하기 시작할 때 문 연출 컴포넌트가 부른다. 밀려남을 멈추고, 문 앞 대화의 마지막 글이 남지 않게 대화 칸을 비운다.
        /// 입력값은 없으며, 이동 컴포넌트의 밀려남과 _message를 바꾼다.
        /// </summary>
        private void OnDoorChangeStart()
        {
            if (_movement != null) _movement.StopBump();
            _message = "";
        }

        /// <summary>
        /// 문을 연 뒤의 장면이 끝나면 문 연출 컴포넌트가 부른다. 문이 열렸다는 한마디를 이동을 막지 않게 띄운다.
        /// 입력값은 없으며, 대화 칸 글과 _freeMoveBark를 바꾼다.
        /// </summary>
        private void ShowDoorOpenedBark()
        {
            ShowBark(Strings.Get("msg.gate_open"), "");
            // 장면이 끝나면 바로 문 자리를 지나갈 수 있도록 이 한마디는 이동을 막지 않게 한다.
            _freeMoveBark = _message;
        }

        /// <summary>
        /// 시선이 있는 칸의 안쪽이나 바깥쪽 원호가 그 문인지 판단한다.
        /// gate와 시선의 고리, 칸을 사용하며, 문 옆 칸이면 true를 반환한다.
        /// </summary>
        private bool IsNextToGate(MazeGate gate)
        {
            int ring = _cursor.Ring;
            int sector = _cursor.Sector;
            if (_maze.IsArcOpen(ring, sector, out MazeGate inner) && inner == gate) return true;
            return ring > 0 && _maze.IsArcOpen(ring - 1, sector, out MazeGate outer) && outer == gate;
        }

        /// <summary>
        /// 지금 이야기를 꺼낼 수 있는 문의 플래그를 모은다.
        /// 지금 대화의 gate 계기 장면들을 사용하며, into를 다시 채운다.
        /// </summary>
        private void CollectReadyGates(HashSet<string> into)
        {
            into.Clear();
            DialogueScript s = Script;
            if (s == null) return;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_GATE)) continue;
                string flag = n.Trigger.Substring(TRIGGER_GATE.Length);
                if (IsGateTalkReady(flag)) into.Add(flag);
            }
        }

        /// <summary>
        /// 새로 주운 파편의 파편 계기를 기다리는 줄에 넣는다. 이 파편으로 새로 이야기를 꺼낼 수 있게 된 문이 있으면 안내를 붙이게 한다.
        /// _pickedFragment와 줍기 전의 문 상태를 사용하며, _pickedFragment, _gateHintPending, _pendingTriggers를 바꾼다.
        /// </summary>
        private void FinishFragmentRead()
        {
            MemoryFragment f = _pickedFragment;
            _pickedFragment = null;
            if (f == null) return;
            CollectReadyGates(_readyGatesNow);
            _gateHintPending = _readyGatesNow.Any(g => !_readyGatesBefore.Contains(g));
            _readyGatesBefore.Clear();
            QueueTrigger(TRIGGER_PICKUP + f.Flag);
        }

        /// <summary>
        /// 미로 스테이지의 계기를 기다리는 줄에 넣는다. 이미 줄에 있으면 넣지 않는다.
        /// key와 _mazeStage를 사용하며, _pendingTriggers를 바꾼다.
        /// </summary>
        private void QueueTrigger(string key)
        {
            if (!_mazeStage || _pendingTriggers.Contains(key)) return;
            _pendingTriggers.Add(key);
        }

        /// <summary>
        /// 미로를 움직이는 중이고 읽기, 깜빡임, 열쇠 끼우기, 심연이 아니면 기다리는 계기를 하나 꺼내 장면을 띄운다.
        /// 잠긴 문 계기는 단서를 다 모았으면 gate, 아니면 gate_wait 장면이 된다. 파편 계기에는 새로 열린 문 안내를 붙인다.
        /// _pendingTriggers와 지금 상태를 사용하며, _pendingTriggers, _gateHintPending과 FireTrigger가 바꾸는 상태를 바꾼다.
        /// </summary>
        private void ProcessTriggers()
        {
            // 대화 칸에 글이 떠 있는 동안에는 그 글이 끝날 때까지 기다린다.
            // 회상 방을 없애며 회상 재생 중 조건을 지우고, 열쇠가 자물쇠로 날아가는 동안에도 기다리게 함
            // 문을 연 뒤 경련하는 동안에도 대화 계기를 띄우지 않고 기다림
            if (_pendingTriggers.Count == 0 || !_mazeStage || _mode != Mode.Gaze || _inAbyss || _reading || BlinkPlaying || DoorConvulsing || AbyssPulling || _keyTalkPending || IsCombining) return;
            string key = _pendingTriggers[0];
            // 문에 닿은 계기는 움직여도 되는 한마디(빨간 문 잠김 글 등)가 떠 있어도 기다리지 않고 의문 문장을 띄움
            bool approachOverBark = key.StartsWith(PENDING_APPROACH) && _message == _freeMoveBark;
            if (MessageHoldsMaze && !approachOverBark) return;
            _pendingTriggers.RemoveAt(0);
            if (key.StartsWith(PENDING_APPROACH))
            {
                string flag = key.Substring(PENDING_APPROACH.Length);
                // 의문 문장 장면에 선택지가 있는 문은 그 질문에 답해야 열린다.
                if (StartGateAsk(flag)) return;
                // 잠긴 문에 닿으면 의문 문장과 구슬 홈이 나오고, 문 앞 대화는 맞는 구슬을 써야 나온다.
                ShowGateQuestion(flag);
                if (!IsGateTalkReady(flag)) FireTrigger(TRIGGER_GATE_WAIT + flag, true);
                return;
            }
            // 부담감을 없애며 gate_push 계기의 반복 허용을 지움
            bool fired = FireTrigger(key, true);
            if (!key.StartsWith(TRIGGER_PICKUP) || !_gateHintPending) return;
            _gateHintPending = false;
            // 파편 장면이 대화를 시작했으면 안내는 붙이지 않는다.
            if (_mode != Mode.Gaze) return;
            string hint = Strings.Get("msg.gate_talk_ready");
            if (fired) AppendBark(hint);
            else ShowBark(hint, "");
        }

        /// <summary>
        /// 계기에 맞는 장면을 찾아 한마디로 보이거나 대화를 시작한다.
        /// key와 once(이미 나온 계기면 다시 띄우지 않을지)를 사용하며, 장면을 띄웠으면 true를 반환하고 _firedTriggers와 모드 또는 한마디를 바꾼다.
        /// </summary>
        private bool FireTrigger(string key, bool once)
        {
            DialogueScript.Node node = Script?.FindTrigger(key);
            if (node == null || (once && _firedTriggers.Contains(key))) return false;
            _firedTriggers.Add(key);
            if (node.IsBark) ShowBark(node.Situation, node.Speaker);
            else EnterMazeTalk(node);
            return true;
        }

        /// <summary>
        /// 한마디를 대화 칸에 띄우고 대화 기록에 남긴다. 글자 수에 비례한 시간이 지나면 대화 칸에서 지운다.
        /// text(이름 칸을 채우기 전 글)와 speaker(비면 서술, player면 주인공, 그 밖에는 인물 이름)를 사용하며, _message, _barkText, _barkT, 대화 기록을 바꾼다.
        /// </summary>
        private void ShowBark(string text, string speaker)
        {
            _message = text;
            _barkText = text;
            _barkT = _barkBaseSeconds + _barkSecondsPerChar * text.Length;
            if (string.IsNullOrEmpty(speaker)) DialogueLog.Add("", LogText(() => text));
            else if (speaker == DialogueScript.PlayerSpeaker) DialogueLog.Add("", LogText(() => text), true);
            else DialogueLog.Add(speaker, LogText(() => text), false, FieldNPC.PortraitOf(speaker));
        }

        /// <summary>
        /// 떠 있는 한마디 아래에 서술 한 줄을 더하고, 머무는 시간을 그만큼 늘린다.
        /// line과 speaker(말한 사람, 비면 서술)를 사용하며, _message, _barkText, _barkT, 대화 기록을 바꾼다.
        /// </summary>
        private void AppendBark(string line, string speaker = "")
        {
            _message += "\n" + line;
            _barkText = _message;
            _barkT += _barkSecondsPerChar * line.Length;
            // 말한 사람이 있으면 기록에 이름과 얼굴을 붙임
            DialogueLog.Add(speaker, LogText(() => line), false, string.IsNullOrEmpty(speaker) ? null : FieldNPC.PortraitOf(speaker));
        }

        /// <summary>
        /// 미로를 움직이는 동안 대화 칸의 글이 머무는 시간을 줄이고, 다 지나면 지운다. 한마디가 아닌 글(층 안내, 잠긴 문 문구, 반응)도 새로 바뀌면 글자 수에 맞춰 시간을 잰다.
        /// 미로 스테이지가 아니거나, 대화 중이거나, 파편을 읽는 중에는 지우지 않는다.
        /// dt를 사용하며, _barkT, _barkText, _message를 바꾼다.
        /// </summary>
        private void TickBark(float dt)
        {
            if (!_mazeStage || _mode != Mode.Gaze || _reading || string.IsNullOrEmpty(_message))
            {
                _barkT = 0f;
                _barkText = null;
                return;
            }
            if (_message != _barkText)
            {
                _barkText = _message;
                _barkT = _barkBaseSeconds + _barkSecondsPerChar * _message.Length;
            }
            _barkT -= dt;
            if (_barkT > 0f) return;
            _message = "";
            _barkText = null;
            ShowNextLine();
        }

        /// <summary>
        /// 주운 파편의 글을 문장마다 나눠 조사 글로 차례에 넣고 첫 문장을 대화 칸에 띄운다.
        /// f의 글을 사용하며, _lineQueue와 대화 칸 글을 바꾼다.
        /// </summary>
        private void QueueInvestigation(MemoryFragment f)
        {
            string text = f.Text;
            if (string.IsNullOrEmpty(text)) return;
            // 대화 칸에 두 줄 안으로 들어가도록 문장 끝과 줄바꿈마다 나눈다.
            foreach (string line in Regex.Split(text.Replace("\\n", "\n").Trim(), @"(?<=[.!?…])\s+|\n+"))
                if (line.Trim().Length > 0) _lineQueue.Enqueue(line.Trim());
            // 파편 글이 다 닫히면 깜빡임 시간을 처음부터 세도록 표시함
            _fragmentTextShowing = _lineQueue.Count > 0;
            ShowNextLine();
        }

        /// <summary>
        /// 차례를 기다리는 조사 글이 있으면 다음 글을 서술 한마디로 띄운다.
        /// _lineQueue를 사용하며, _lineQueue와 대화 칸 글, 대화 기록을 바꾼다.
        /// </summary>
        private void ShowNextLine()
        {
            if (_lineQueue.Count > 0) ShowBark(_lineQueue.Dequeue(), "");
        }

        // 회상 방을 없애며 회상 다시 재생의 가능 여부, 재생, 끝 처리를 지움

        /// <summary>
        /// 시선이 칸을 벗어난 새로 나타난 파편을 다시 주울 수 있게 한다.
        /// 시선 칸과 _pickupWait를 사용하며, _pickupWait에서 시선이 없는 칸의 파편을 뺀다.
        /// </summary>
        private void ReleasePickupWait()
        {
            _pickupWait.RemoveAll(f => f == null || f.Ring != _cursor.Ring || f.WorldSector != _cursor.Sector);
        }

        /// <summary>
        /// 파편을 주운 뒤 처리를 바로 한다. 회상 대본의 감정 변화, 이 파편 뒤에 나타나는 파편, 기억의 자리 표시, 조사 글, 파편 계기를 처리한다.
        /// f와 회상 대본의 emotion_after를 사용하며, _emotion, 추가 파편 표시, 파편의 기억의 자리 표시, 조사 글 차례, 기다리는 계기를 바꾼다.
        /// </summary>
        private void ApplyPickup(MemoryFragment f)
        {
            // 감정별 눈 변화를 끄며 파편 뒤 감정을 바꾸던 것을 지움
            ShowFragmentsAfter(f.Flag);
            f.MarkSeen(_seenMarkColor);
            QueueInvestigation(f);
            QueueCombineHint();
            FinishFragmentRead();
            ClueAdded?.Invoke(f.Flag);
        }

        /// <summary>
        /// 조합할 수 있는 두 단서를 이 만남에서 처음 모았으면, 파편 글 뒤에 단서 칸을 열어 조합하라는 안내를 한 번 붙인다.
        /// 대화의 combine 계기, 플래그, 만든 구슬 목록, _combineHintShown을 사용하며, _lineQueue와 _combineHintShown을 바꾼다.
        /// </summary>
        private void QueueCombineHint()
        {
            if (_combineHintShown || Script == null) return;
            foreach (DialogueScript.Node node in Script.Nodes)
            {
                if (!node.Trigger.StartsWith(TRIGGER_COMBINE)) continue;
                string[] pair = node.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+');
                if (pair.Length != 2 || !Flags.IsOn(pair[0]) || !Flags.IsOn(pair[1])) continue;
                if (_consumedClues.Contains(pair[0]) || _consumedClues.Contains(pair[1])) continue;
                _combineHintShown = true;
                _lineQueue.Enqueue(Strings.Get("msg.combine_hint"));
                return;
            }
        }

        /// <summary>
        /// _appearAfter가 flag인 지금 손님의 파편을 미로에 나타낸다. 시선이 서 있는 칸에 나타난 파편은 시선이 그 칸을 벗어날 때까지 줍지 않는다.
        /// flag와 _activeCase를 사용하며, 파편의 활성 상태와 _pickupWait를 바꾼다.
        /// </summary>
        private void ShowFragmentsAfter(string flag)
        {
            if (_activeCase == null || string.IsNullOrEmpty(flag)) return;
            foreach (MemoryFragment f in _activeCase.Fragments())
            {
                if (f.AppearAfter != flag || f.gameObject.activeSelf) continue;
                f.Appear();
                // 나타난 파편과 자리를 Console에 남겨, 미로에서 보이지 않을 때 원인을 찾을 수 있게 한다.
                Debug.Log($"[파편] '{f.Title}' 나타남 (고리 {f.Ring}, 칸 {f.WorldSector}, 켜짐 {f.gameObject.activeInHierarchy})", f);
                // 시선이 서 있는 칸에 나타난 파편만 줍기를 미룬다
                if (f.Ring == _cursor.Ring && f.WorldSector == _cursor.Sector) _pickupWait.Add(f);
            }
        }

        /// <summary>
        /// 미로의 가장 안쪽을 지나 동공(심연)으로 들어선다. 여기서부턴 벽이 없다.
        /// 입력값은 없으며, _inAbyss와 문구를 바꾼다.
        /// </summary>
        private void EnterAbyss()
        {
            _inAbyss = true;
            _message = AbyssText;
        }

        /// <summary>
        /// 엔딩에서 보여줄 줄 목록을 만든다.
        /// e와 prefix, AfterLineInEnding, 지금 손님의 이어지는 상담을 사용하며, 앞줄 + 엔딩 대사 (+ 엔딩 뒤 대사) 목록을 반환한다.
        /// </summary>
        private List<string> BuildEndingLines(EndingDef e, string prefix)
        {
            var list = new List<string>();
            // 직접 엔딩 선택지의 결과가 여러 줄이면 한 줄씩 넘긴다.
            if (!string.IsNullOrEmpty(prefix)) foreach (string l in prefix.Split('\n')) if (l.Length > 0) list.Add(l);
            if (e != null)
            {
                if (e.Lines != null) foreach (string l in e.Lines) if (!string.IsNullOrEmpty(l)) list.Add(l);
                // 책상 화면에서는 엔딩 뒤 대사도 같은 대화 칸에서 마지막 줄로 보인다. 이어지는 상담이 있으면 원래처럼 보이지 않는다.
                bool continues = _activeCase != null && _activeCase.ContinueAfter(e.Id) != null;
                if (AfterLineInEnding && !continues && !string.IsNullOrEmpty(e.AfterLine)) list.Add(e.AfterLine);
            }
            else if (!string.IsNullOrEmpty(_endingText)) list.Add(_endingText);
            if (list.Count == 0) list.Add("…");
            return list;
        }

        /// <summary>
        /// 지금 엔딩 줄을 문구로 띄운다.
        /// _heartIndex를 사용하며, _message를 바꾼다.
        /// </summary>
        private void ShowHeartLine()
        {
            List<string> l = EndingLines;
            _message = l[Mathf.Clamp(_heartIndex, 0, l.Count - 1)];
            // 엔딩 줄을 서술로 대화 기록에 남긴다. 남길 때의 손님으로 채운다.
            string line = _message;
            DialogueLog.Add("", LogText(() => line));
        }

        /// <summary>
        /// 지금 장면이 마지막으로 기록한 장면과 다르면 그 장면의 상황 문구를 대화 기록에 남긴다.
        /// CurrentNode와 _loggedNode를 사용하며, DialogueLog와 _loggedNode를 바꾼다.
        /// </summary>
        private void LogSituation()
        {
            DialogueScript.Node node = CurrentNode;
            if (node == null || node == _loggedNode) return;
            _loggedNode = node;
            DialogueLog.Add("", LogText(() => node.Situation));
        }
    }
}
