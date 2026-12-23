using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>
    /// 책상 위의 기계눈 판독기. 기계눈이 하나씩 들어와 안에 차고, 창에는 한 번에 하나만 보인다. 단추로 눈 넘기기, 창에 다가가 미로로 잇기, 미로에서 돌아와 물러나기, 주인을 찾은 눈들을 내보내고 새 눈을 받기를 맡는다.
    /// 고르기 입력은 책상 화면이 고른 대상으로 받고, 책상 카메라가 자리를 잡은 뒤에 시선을 판독기 쪽으로 돌린다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class EyeReader : FieldInteractable
    {
        /// <summary>판독기가 지금 하는 일</summary>
        private enum Phase { Empty, Loading, Idle, Open, Entering, Leaving, Unloading, Removed, Locked, Revealing }

        [Header("연결")]
        [Tooltip("책상 화면의 게임 흐름. 카메라와 씬 넘기기를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("판독기 안의 기계눈. 순서가 눈 번호다. 나중에 받는 새 눈은 맨 뒤에 둔다")]
        [SerializeField] private EyeSocket[] _sockets = new EyeSocket[0];
        [Tooltip("위의 기계눈 가운데 뒤에서 몇 개를 나중에 따로 받을지. 앞의 눈들이 나간 뒤에 들어온다. 0이면 모두 처음에 들어온다")]
        [SerializeField, Min(0)] private int _laterEyes;
        [Tooltip("그 뒤 동료가 면담 기록과 함께 가져오는 눈의 수. 눈 목록의 맨 끝에서 이만큼이다. 0이면 가져오지 않는다")]
        [SerializeField, Min(0)] private int _recordEyes;
        [Tooltip("기계눈을 고르면 부를 미로 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _mazeScene;
        [Tooltip("처음 온 눈들이 기계에 든 채로 시작할지. 끄면 화면이 밝아진 뒤 하나씩 들어온다")]
        [SerializeField] private bool _startsLoaded;
        [Tooltip("투입구로 받은 눈을 플레이어가 직접 넣을지. 켜면 처음 온 눈을 넣을 때까지 기계가 비어 있다")]
        [SerializeField] private bool _loadsByHand;
        [Tooltip("연습할 때 들여다보는 교보재. 눈 번호에 들지 않고, 연습하는 동안에만 창에서 고를 수 있다. 교보재가 없는 씬은 비워 둔다")]
        [SerializeField] private EyeSocket _sample;
        [Tooltip("맞은 이름을 입력했을 때의 장면. 비우면 장면 없이 승인만 잠깐 알린다")]
        [SerializeField] private NameFoundMoment _nameFound;
        [Tooltip("이름을 찾은 순간의 장면 뒤에 이어지는 까마귀의 메시지. 비우면 장면이 끝나고 바로 판독기를 쓴다")]
        [SerializeField] private CrowMessage _crowMessage;

        [Tooltip("눈을 넘기는 단추들")]
        [SerializeField] private EyeReaderButton[] _buttons = new EyeReaderButton[0];
        [Tooltip("몇 번째 눈이 보이는지 알리는 작은 등. 순서가 눈 번호다. 나중에 받는 눈은 등이 없어도 된다")]
        [SerializeField] private SpriteRenderer[] _lamps = new SpriteRenderer[0];
        [Tooltip("작은 등마다 놓인 등 자리 그림. 작은 등과 같은 순서로 넣고, 지금 기계에 든 눈들의 자리만 보인다")]
        [SerializeField] private SpriteRenderer[] _lampSockets = new SpriteRenderer[0];

        [Header("기계눈 들어오기")]
        [Tooltip("화면이 밝아지고 나서 첫 눈이 들어오기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _loadDelaySeconds = 1.2f;
        [Tooltip("한 눈이 들어오고 다음 눈으로 넘어가기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _loadGapSeconds = 0.15f;
        [Tooltip("눈 하나가 자리로 내려오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _loadSeconds = 0.4f;
        [Tooltip("주인을 찾은 눈들이 위로 나가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _unloadSeconds = 0.8f;
        [Tooltip("기계눈이 들어오는 동안 깜빡이는 기계 표시등")]
        [SerializeField] private SpriteRenderer _signal;
        [Tooltip("표시등이 초당 깜빡이는 횟수")]
        [SerializeField, Min(0f)] private float _signalRate = 1.4f;

        [Header("눈 넘기기")]
        [Tooltip("안에서 이웃한 두 눈 사이의 거리. 창의 지름보다 넉넉히 넓어야 한 번에 하나만 보인다")]
        [SerializeField, Min(0.1f)] private float _spacing = 4.2f;
        [Tooltip("다음 눈이 창에 들어오는 빠르기. 작을수록 빠르다(초)")]
        [SerializeField, Min(0.01f)] private float _turnSeconds = 0.12f;
        [Tooltip("보이는 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampSelected = 1f;
        [Tooltip("보고 온 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampDone = 0.45f;
        [Tooltip("이름을 맞힌 눈의 등 밝기. 보이지 않을 때의 것이고, 보이는 동안에는 보이는 눈의 밝기를 쓴다. 색은 이름 판정의 승인 색이다")]
        [SerializeField, Range(0f, 1f)] private float _lampApproved = 0.6f;
        [Tooltip("아직 보지 않은 눈의 등 밝기")]
        [SerializeField, Range(0f, 1f)] private float _lampIdle = 0.12f;

        [Header("불빛")]
        [Tooltip("보이는 눈의 렌즈 불빛 세기")]
        [SerializeField, Range(0f, 1f)] private float _selectedLight = 0.8f;
        [Tooltip("보이는 눈을 가리켰을 때 불빛이 더 밝아지는 정도")]
        [SerializeField, Range(0f, 1f)] private float _hoverLight = 0.15f;
        [Tooltip("눈 안에 마음의 목소리가 떠 있는 동안의 불빛 세기 (원래 세기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _speakingLight = 0.3f;

        [Header("이름 판정")]
        [Tooltip("명단에서 고른 이름이 입력을 기다리는 동안 깜빡이고, 승인되면 계속 켜져 있는 렌즈 불빛 색")]
        [SerializeField] private Color _approvedColor = new Color(0.3f, 1f, 0.55f);
        [Tooltip("거부됐을 때 깜빡이는 렌즈 불빛 색")]
        [SerializeField] private Color _deniedColor = new Color(1f, 0.16f, 0.12f);
        [Tooltip("승인된 눈의 렌즈 불빛 세기")]
        [SerializeField, Range(0f, 1f)] private float _approvedLight = 1f;
        [Tooltip("이름을 골라 둔 동안 초록 불빛이 초당 깜빡이는 횟수")]
        [SerializeField, Min(0f)] private float _choosingRate = 1.4f;
        [Tooltip("이름을 골라 둔 동안 초록 불빛이 가장 약할 때의 비율")]
        [SerializeField, Range(0f, 1f)] private float _choosingLow = 0.15f;
        [Tooltip("거부됐을 때 빨간 불빛이 초당 깜빡이는 횟수")]
        [SerializeField, Min(0f)] private float _deniedRate = 4f;
        [Tooltip("승인이나 거부를 알리는 시간(초). 그동안에는 다시 입력할 수 없다")]
        [SerializeField, Min(0.1f)] private float _verdictSeconds = 1.6f;

        [Header("시선")]
        [Tooltip("판독기로 다가갔을 때 카메라가 옮겨 갈 자리. 책상보다 위에 둔다. 높이가 달라도 기계는 정면으로 보인다")]
        [SerializeField] private Transform _viewPoint;
        [Tooltip("판독기로 다가갔을 때 화면 가운데에 올 자리")]
        [SerializeField] private Transform _focusPoint;
        [Tooltip("판독기로 다가갔을 때의 시야각")]
        [SerializeField, Range(1f, 90f)] private float _focusFov = 33f;
        [Tooltip("시선이 다가가거나 물러나는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _focusSeconds = 0.8f;
        [Tooltip("명단을 볼 때 시선이 오른쪽으로 옮겨 가는 거리. 기록부를 볼 때는 같은 거리만큼 왼쪽으로 옮겨 간다")]
        [SerializeField] private float _rosterShift = 3.3f;
        [Tooltip("명단 쪽으로 옮겨 가거나 돌아오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _rosterSeconds = 0.5f;
        [Tooltip("다가갔을 때 판독기 뒤의 방을 어둡게 하는 그림")]
        [SerializeField] private SpriteRenderer _roomShade;
        [Tooltip("다가갔을 때 방이 가장 어두울 때의 불투명도")]
        [SerializeField, Range(0f, 1f)] private float _roomShadeAlpha = 0.6f;

        [Header("들어가기")]
        [Tooltip("눈의 창에 다가갔을 때 카메라가 놓일 자리와 방향. 창이 화면 한가운데에 오고 미로 씬의 렌즈와 같은 크기로 보여야 이어져 보인다")]
        [SerializeField] private Transform _enterPoint;
        [Tooltip("눈의 창에 다가갔을 때의 시야각")]
        [SerializeField, Range(1f, 90f)] private float _enterFov = 31.8f;
        [Tooltip("다가가거나 물러나는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _enterSeconds = 1.6f;
        [Tooltip("다 다가갔을 때 기계눈 그림의 크기. 렌즈 안쪽이 창을 꽉 채워야 하고, 미로 씬의 렌즈 그림과 같아야 이어져 보인다")]
        [SerializeField, Min(0.01f)] private float _enterScale = 1.547f;
        [Tooltip("다가가는 동안 이만큼 지나면 렌즈 안의 불빛을 끈다")]
        [SerializeField, Range(0f, 1f)] private float _enterLightOff = 0.45f;
        [Tooltip("눈의 창으로 다가가는 동안 창 둘레의 기계를 검게 가리는 그림. 기계와 글보다 앞, 눈보다 뒤에 그려야 한다")]
        [SerializeField] private SpriteRenderer _machineShade;
        [Tooltip("눈의 창으로 다가가는 동안 사라지는 유리 반사 그림")]
        [SerializeField] private SpriteRenderer _glass;
        [Tooltip("들어가는 동안 함께 옅어지는 이 방의 화면 색감. 미로 씬과 색이 이어지게 한다")]
        [SerializeField] private Volume[] _roomLooks = new Volume[0];

        [Header("돌아옴")]
        [Tooltip("미로에서 돌아온 첫 화면의 렌즈 불빛 세기. 미로의 흐려진 렌즈 안과 밝기를 맞춘다")]
        [SerializeField, Range(0f, 1f)] private float _returnLight = 0.15f;

        private Phase _phase = Phase.Empty;
        private float _timer;
        private float _focus;
        // 옆 창 쪽으로 옮겨 간 정도. 명단 쪽이 1, 기록부 쪽이 -1이다
        private float _roster;
        private bool _rosterView;
        private bool _voiceView;
        private bool _interviewView;
        private bool _ledgerView;
        private float _enter;
        // 미로 씬으로 바꾸라고 이미 알렸는지
        private bool _cut;
        // 창에서 기계눈 대신 교보재를 보는 중인지. 연습하라고 내준 때부터 미로에서 돌아와 물러날 때까지다
        private bool _atSample;
        // 교보재를 보고 와서 그 이름을 적는 중인지와, 맞는 이름을 입력했는지
        private bool _naming;
        private bool _sampleApproved;
        private float _signalAlpha;
        // 씬에 정해 둔 유리 반사의 불투명도
        private float _glassAlpha;
        private float _signalTimer;
        // 지금 기계에 드는 눈들의 첫 번호와 수. 처음 온 눈들이거나 나중에 받은 눈들이다.
        private int _first;
        private int _batch;
        // 이 번호보다 앞의 눈까지 기계에 들어왔다
        private int _loaded;
        // 동료가 와 있어 판독기를 쓸 수 없는지
        private bool _held;
        // 창에 보이는 눈 번호
        private int _selected;
        // 넘긴 칸을 모두 더한 값. 마지막 눈에서 첫 눈으로도 같은 방향으로 이어 돌기 위해 번호로 줄이지 않고 둔다.
        private int _turnTarget;
        private float _turn;
        private float _turnVelocity;
        // 이름을 맞히기 전 작은 등의 색. 씬에 저장된 색이다
        private Color[] _lampColors;
        // 카메라가 담는 범위를 위아래로 옮겨 두었는지
        private bool _viewShifted;
        // 물러나기 입력을 다른 곳에서 이미 쓴 프레임
        private int _skipBackFrame = -1;
        // 명단에서 고른 이름이 입력을 기다리는지와, 그때부터 흐른 시간
        private bool _choosing;
        private float _choosingTime;
        // 보이는 눈 안에 마음의 목소리가 떠 있는지
        private bool _speaking;
        // 목소리에 맞춰 떨리는 불빛의 세기. 1이면 떨리지 않는다
        private float _speakingPulse = 1f;
        // 승인이나 거부를 알리는 남은 시간
        private float _verdictLeft;
        // 이름을 찾은 순간의 장면이 정한, 눈으로 다가간 정도와 둘레의 어둠, 이름을 찾았다는 불빛을 켤지
        private float _revealNear;
        private float _revealShade;
        private bool _revealLit;
        // 지금 장면이 이름을 맞히기 전에 보는 죽기 전 기억인지
        private bool _remembering;
        // 까마귀의 메시지가 보이는 눈에 입히는 불빛 색과 그 세기(0이면 입히지 않는다)
        private Color _revealTint;
        private float _revealTintAmount;

        public override bool Available => _focus <= 0f && ((_phase == Phase.Idle && !_held) || CanInsert);
        public override string Verb => Strings.Get("verb.use");

        /// <summary>빈 기계에 책상의 병에 든 눈을 넣을 수 있는 때인지</summary>
        public bool CanInsert => _phase == Phase.Removed && ParcelProgress.Eye == ParcelProgress.EyeStage.OnDesk;
        /// <summary>눈을 고르거나 판독기 화면을 만질 수 있는 때인지. 판독기나 창으로 다가가거나 물러나는 중이면 거짓이다</summary>
        public bool CanOperate => _phase == Phase.Open && _focus >= 1f;
        /// <summary>눈을 넘기거나 명단을 꺼낼 수 있는 때인지. 교보재로 연습할 때는 거짓이다</summary>
        public bool CanBrowse => CanOperate && !_atSample;
        /// <summary>단서 화면과 명단을 쓸 수 있는 때인지. 교보재로 연습할 때는 보고 와서 이름을 적는 동안에만 참이다</summary>
        public bool CanUseScreen => CanOperate && (!_atSample || _naming);
        /// <summary>보고 온 교보재의 이름을 적는 때인지. 맞는 이름을 입력해 승인 알림이 끝날 때까지다</summary>
        public bool IsNaming => _naming;
        /// <summary>창의 눈 속으로 들어가는 중인지</summary>
        public bool IsEntering => _phase == Phase.Entering;
        /// <summary>눈의 창으로 다가간 정도. 판독기 앞이면 0, 미로로 이어지는 자리면 1이다</summary>
        public float EnterAmount => Mathf.SmoothStep(0f, 1f, _enter);
        /// <summary>시선이 판독기에서 다 물러나 책상 화면으로 돌아와 있는지</summary>
        public bool IsAtDesk => _focus <= 0f;
        /// <summary>미로에서 돌아와 눈의 창에서 물러나는 중인지</summary>
        public bool IsLeaving => _phase == Phase.Leaving;
        /// <summary>지금 창에 보이는 눈 번호</summary>
        public int Selected => _selected;
        /// <summary>창에 보일 눈이 기계에 들어와 있는지</summary>
        public bool HasEye => _selected < _loaded;
        /// <summary>지금 받은 눈들이 모두 기계에 들어와 자리를 잡았는지. 들어오거나 나가는 중이면 거짓이다</summary>
        public bool IsFilled => _loaded == _first + _batch && _phase != Phase.Loading && _phase != Phase.Unloading;
        /// <summary>창에서 옆으로 넘겨 볼 다른 눈이 있는지</summary>
        public bool HasNeighbors => _batch > 1;
        /// <summary>동료가 와 있거나 이름을 찾은 순간의 장면이 나와 판독기를 쓸 수 없는지. 그동안 옆 창들이 들어간다</summary>
        public bool IsHeld => _held || IsRevealing;
        /// <summary>시선이 판독기 앞에 다 다가가 있는지</summary>
        public bool IsFacing => _focus >= 1f;
        /// <summary>터미널에서 보내 판정을 기다리거나 알리는 중인 이름. 없으면 null이다</summary>
        public string PresentedName { get; private set; }
        /// <summary>이름을 찾은 순간의 장면이나 죽기 전 기억이 나오는 중인지</summary>
        public bool IsRevealing => _phase == Phase.Revealing;
        /// <summary>판독기를 들여다보는 모습 그대로 멈춰 물러날 수도, 눈을 고를 수도 없는지</summary>
        public bool IsLocked => _phase == Phase.Locked;
        /// <summary>새 눈을 받을 때가 됐는지. 처음 온 눈들의 주인을 모두 맞혔고, 승인 알림이 끝났고, 새 눈을 아직 받지 않았을 때다</summary>
        public bool NeedsNewEye => _laterEyes > 0 && !EyeReaderProgress.ReceivedNewEye && !ShowsVerdict && AllApproved();
        /// <summary>눈들을 내보내거나 새 눈이 들어오는 움직임이 끝났는지</summary>
        public bool IsSwapDone => EyeReaderProgress.ReceivedNewEye && _phase != Phase.Unloading && _phase != Phase.Loading;
        /// <summary>동료가 음성추출 모듈을 가져올 때가 됐는지. 명단에 없는 눈의 해당 없음을 봤고 모듈이 아직 없을 때다</summary>
        public bool NeedsVoiceModule => EyeReaderProgress.FoundUnlisted && !EyeReaderProgress.HasVoiceModule;
        /// <summary>새 눈들의 주인을 모두 찾아 동료가 다시 찾아올 때가 됐는지. 새 눈이 다 들어와 있고, 승인 알림이 끝났고, 아직 찾아오지 않았을 때다</summary>
        public bool NeedsVisitAfterVoices => IsSwapDone && !EyeReaderProgress.VisitedAfterVoices && !ShowsVerdict && AllApproved();
        /// <summary>동료가 면담 기록과 눈들을 가져올 때가 됐는지. 앞의 눈들을 찾은 뒤 찾아왔던 동료가 나갔고, 아직 받지 않았을 때다</summary>
        public bool NeedsRecords => _recordEyes > 0 && EyeReaderProgress.VisitedAfterVoices && !EyeReaderProgress.ReceivedRecords && !_held;
        /// <summary>면담 기록의 눈들의 주인을 모두 찾아 동료가 다시 찾아올 때가 됐는지. 눈들이 다 들어와 있고, 승인 알림이 끝났고, 아직 찾아오지 않았을 때다</summary>
        public bool NeedsVisitAfterRecords => EyeReaderProgress.ReceivedRecords && IsSwapDone && !EyeReaderProgress.VisitedAfterRecords && !ShowsVerdict && AllApproved();
        /// <summary>지금 기계에 든 눈들의 첫 번호</summary>
        public int FirstEye => _first;
        /// <summary>지금 기계에 드는 눈의 수</summary>
        public int EyeCount => _batch;
        /// <summary>이번 프레임의 물러나기 입력을 다른 곳에서 이미 썼는지</summary>
        public bool IsBackUsed => _skipBackFrame == Time.frameCount;
        /// <summary>처음 온 눈들 다음에 받는 새 눈의 수</summary>
        public int LaterEyeCount => _laterEyes;
        /// <summary>면담 기록과 함께 받는 눈의 수</summary>
        public int RecordEyeCount => _recordEyes;
        /// <summary>판독기의 눈 자리 수</summary>
        public int SocketCount => _sockets.Length;
        /// <summary>지금 보이는 눈에서 차례로 푸는 미로들</summary>
        public RingMazeStage[] SelectedMazes => _sockets[_selected].Mazes;
        /// <summary>지금 보이는 눈에서 미로 대신 차례로 푸는 한붓그리기들. 미로를 푸는 눈은 비어 있다</summary>
        public IrisStrokeStage[] SelectedStrokes => _sockets[_selected].Strokes;
        /// <summary>지금 보이는 눈에서 미로와 한붓그리기 대신 모으는 감각 조각들. 정해지지 않은 눈은 null이다</summary>
        public SenseSet SelectedSenses => _sockets[_selected].Senses;
        /// <summary>지금 보이는 눈의 단서 문구</summary>
        public string[] SelectedClues => Facing.Clues;
        /// <summary>지금 보이는 눈에서 판마다 얻는 조각 플래그</summary>
        public string[] SelectedFragments => Facing.Fragments;
        /// <summary>지금 보이는 눈의 주인이 명단에 없는지</summary>
        public bool SelectedUnlisted => string.IsNullOrEmpty(_sockets[_selected].Owner);
        /// <summary>지금 보이는 눈에 정해 둔 진짜 주인 이름. 명단에 없는 사람일 수도 있고, 정하지 않았으면 빈 글이다</summary>
        public string SelectedTrueOwner => _sockets[_selected].Owner;
        /// <summary>지금 보이는 눈을 보고 돌아왔는지. 돌아온 첫 화면부터 참이다</summary>
        public bool SelectedSeen => EyeReaderProgress.IsDone(_selected);
        /// <summary>지금 보이는 눈의 주인을 맞혀 승인됐는지</summary>
        public bool SelectedApproved => _naming ? _sampleApproved : IsApproved(_selected);
        /// <summary>지금 보이는 눈이 이름보다 시신을 먼저 찾아야 하는 눈인지</summary>
        public bool SelectedBodyFirst => !_naming && _sockets[_selected].BodyCase != null;
        /// <summary>지금 보이는 눈의 시신을 아직 조사하지 않아 이름을 보낼 수 없는지</summary>
        public bool SelectedNeedsBody => SelectedBodyFirst && !CrowCaseProgress.IsBodyExamined(_sockets[_selected].BodyCase);
        /// <summary>지금 보이는 눈의 주인으로 적은 이름. 아직 맞히지 않았으면 빈 글이다</summary>
        public string SelectedOwner => !_naming ? EyeReaderProgress.OwnerOf(_selected) : _sampleApproved ? _sample.Owner : "";
        /// <summary>방금 입력한 이름의 승인이나 거부를 알리는 중인지. 이름을 찾은 순간의 장면이 나오는 동안에도 참이고, 이름을 맞히기 전의 죽기 전 기억에서는 거짓이다. 승인인지는 SelectedApproved로 안다</summary>
        public bool ShowsVerdict => _verdictLeft > 0f || (IsRevealing && !_remembering);
        /// <summary>눈 오른쪽 창에 마음의 소리 대신 얻은 조각의 목록을 보일지. 조각이 있는 눈을 보고 왔을 때다</summary>
        public bool ShowsFragments => (_naming || (HasEye && SelectedSeen)) && SelectedFragments.Length > 0;

        /// <summary>지금 보이는 눈의 마음의 소리. 들여다보기 전과 뒤가 다르고, 미로에서 돌아와 다 물러날 때까지는 들여다보기 전의 것이다</summary>
        public string SelectedVoice => SelectedSeen && !IsLeaving ? _sockets[_selected].SeenVoice : _sockets[_selected].Voice;

        /// <summary>넘기던 눈이 창 가운데에 멈췄는지</summary>
        private bool IsSettled => Mathf.Approximately(_turn, _turnTarget);
        /// <summary>창으로 다가가거나 물러날 때 보고 있는 눈. 연습이면 교보재다</summary>
        private EyeSocket Facing => _atSample ? _sample : _sockets[_selected];

        void Awake()
        {
            // 다른 컴포넌트가 Start에서 지금 든 눈들의 번호를 쓰므로 먼저 정한다.
            PickBatch();
        }

        void Start()
        {
            _signalAlpha = _signal.color.a;
            _glassAlpha = _glass.color.a;
            _lampColors = System.Array.ConvertAll(_lamps, lamp => lamp.color);
            // 이미 받은 눈이 있으면 미로에 다녀온 것이므로 들어오는 장면을 되풀이하지 않는다.
            if (EyeReaderProgress.TakeReturned(out int returned))
            {
                _selected = returned;
                _turnTarget = returned - _first;
                _turn = _turnTarget;
                _loaded = _first + _batch;
                BeginLeaving();
            }
            // 연습하고 돌아왔으면 교보재에서 물러난다. 기계눈은 아직 들어오지 않았다.
            else if (_sample != null && EyeReaderProgress.Briefing == EyeReaderProgress.BriefingStage.Practicing)
            {
                _atSample = true;
                // 주인이 정해진 교보재는 이름까지 맞혀야 연습이 끝난다.
                _naming = _sample.Owner.Length > 0;
                BeginLeaving();
            }
            else if (_loadsByHand && !EyeReaderProgress.ReceivedFirstEyes) _phase = Phase.Removed;
            else if (_startsLoaded) StartLoaded();
            for (int i = 0; i < _sockets.Length; i++) _sockets[i].SetLoaded(i >= _first && i < _loaded ? 1f : 0f);
            PaintAlpha(_signal, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            switch (_phase)
            {
                case Phase.Empty: TickEmpty(dt); break;
                case Phase.Loading: TickLoading(dt); break;
                case Phase.Unloading: TickUnloading(dt); break;
                case Phase.Open: TickOpen(); break;
                case Phase.Entering: TickEntering(dt); break;
                case Phase.Leaving: TickLeaving(dt); break;
            }

            bool near = _phase == Phase.Open || _phase == Phase.Locked || _phase == Phase.Entering || _phase == Phase.Leaving || IsRevealing;
            _focus = Mathf.MoveTowards(_focus, near ? 1f : 0f, dt / _focusSeconds);
            _roster = Mathf.MoveTowards(_roster, (_phase == Phase.Open || _phase == Phase.Locked) ? SideTarget() : 0f, dt / _rosterSeconds);
            TickTurn(dt);
            _verdictLeft = Mathf.Max(0f, _verdictLeft - dt);
            if (_sampleApproved && _verdictLeft <= 0f) EndNaming();
            _choosingTime = _choosing ? _choosingTime + dt : 0f;

            for (int i = 0; i < _sockets.Length; i++)
            {
                EyeSocket socket = _sockets[i];
                TintLight(socket, IsApproved(i), i == _selected && !_atSample);
                socket.Tick(IsPointed(socket), LightOf(i), dt);
            }
            if (_sample != null)
            {
                if (_naming) TintLight(_sample, _sampleApproved, true);
                else _sample.ClearTint();
                _sample.Tick(IsPointed(_sample), SampleLight(), dt);
            }
        }

        void LateUpdate()
        {
            Camera cam = _flow.Cam;
            if (_focus > 0f) AimCamera(cam);
            else if (_viewShifted)
            {
                cam.ResetProjectionMatrix();
                _viewShifted = false;
            }
            float enter = Mathf.SmoothStep(0f, 1f, _enter);
            for (int i = 0; i < _sockets.Length; i++) _sockets[i].Place(i == _selected && !_atSample ? enter : 0f, _enterScale);
            if (_sample != null) _sample.Place(_atSample ? enter : 0f, _enterScale);
            PaintAlpha(_roomShade, Mathf.Lerp(Mathf.SmoothStep(0f, 1f, _focus) * _roomShadeAlpha, 1f, enter));
            PaintAlpha(_machineShade, Mathf.Max(enter, _revealShade));
            PaintAlpha(_glass, _glassAlpha * (1f - enter));
        }

        /// <summary>
        /// 판독기로 다가가기 시작한다. 기계가 비어 있고 책상에 병이 있으면 다가가지 않고 병의 눈을 넣는다.
        /// flow는 쓰지 않으며, _phase나 기계에 드는 눈을 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow)
        {
            if (CanInsert) InsertEye();
            else _phase = Phase.Open;
        }

        /// <summary>
        /// 그 눈을 지금 누를 수 있는지 알려 준다. 창 가운데에 멈춘, 아직 보지 않은 눈만 누를 수 있다. 연습할 때는 교보재만 누를 수 있고, 보고 온 교보재는 누를 수 없다.
        /// socket과 CanOperate, 보이는 눈, _atSample, _naming을 사용하며, 누를 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanPick(EyeSocket socket) =>
            CanOperate && socket == Facing && (_atSample ? !_naming : IsSettled && !EyeReaderProgress.IsDone(_selected));

        /// <summary>
        /// 판독기 앞에서 그 대상을 가리키고 있는지 알려 준다.
        /// target을 사용하며, 가리키고 있으면 true를 반환한다.
        /// </summary>
        public bool IsPointed(FieldInteractable target) => _phase == Phase.Open && _flow.Nearest == target;

        /// <summary>
        /// 안의 기계눈을 돌려 다음 눈이 창에 나오게 한다. 마지막 눈 다음은 첫 눈이다.
        /// step(왼쪽은 -1, 오른쪽은 1)을 사용하며, 보이는 눈과 같은 방향 단추의 눌린 모습을 바꾼다.
        /// </summary>
        public void Turn(int step)
        {
            TurnTo(_turnTarget + step);
            foreach (EyeReaderButton button in _buttons)
                if (button.Step == step) button.ShowPress();
            GameSound.Play(SoundCue.CursorMove);
        }

        /// <summary>
        /// 보이는 눈의 주인 이름을 입력해 판정받는다. 진짜 주인일 때만 이름이 적힌다.
        /// owner(명단의 원래 이름)와 _naming을 사용하며, 적은 이름과 판정을 알리는 상태를 바꾸고 승인됐으면 true를 반환한다.
        /// </summary>
        public bool SubmitOwner(string owner)
        {
            bool approved = owner == Facing.Owner;
            if (_naming)
            {
                // 교보재는 눈 번호도 마지막 순간도 없으므로 승인만 알린다.
                _sampleApproved = approved;
                _verdictLeft = _verdictSeconds;
            }
            else ShowVerdict(approved, owner);
            return approved;
        }

        /// <summary>
        /// 이름을 적는 창이 직접 판정한 결과를 보이는 눈으로 알린다. 맞았으면 그 눈에 주인을 적고, 이름을 찾은 순간의 장면이 있으면 시작한다.
        /// approved와 owner(적을 주인 이름)를 사용하며, _verdictLeft나 _phase와 적은 이름을 바꾼다.
        /// </summary>
        public void ShowVerdict(bool approved, string owner)
        {
            if (approved) EyeReaderProgress.SetOwner(_selected, owner);
            if (approved && _nameFound != null) BeginReveal(owner);
            else _verdictLeft = _verdictSeconds;
        }

        /// <summary>
        /// 터미널에서 보낸 이름을 판정하러 판독기로 다가간다. 판정이 끝날 때까지 판독기를 만질 수 없다.
        /// owner(명단의 원래 이름)를 사용하며, PresentedName과 _phase를 바꾼다.
        /// </summary>
        public void PresentName(string owner)
        {
            PresentedName = owner;
            _phase = Phase.Locked;
        }

        /// <summary>
        /// 보낸 이름의 판정을 다 알린 뒤 판독기를 다시 만질 수 있게 한다.
        /// 입력값은 없으며, PresentedName과 _phase를 바꾼다.
        /// </summary>
        public void EndPresenting()
        {
            PresentedName = null;
            if (_phase == Phase.Locked) _phase = Phase.Open;
        }

        /// <summary>
        /// 교보재의 이름 적기를 끝내고 책상까지 물러나, 동료와의 장면이 이어지게 한다.
        /// 입력값은 없으며, _naming, _sampleApproved, _atSample, _phase를 바꾼다.
        /// </summary>
        private void EndNaming()
        {
            _naming = false;
            _sampleApproved = false;
            _atSample = false;
            _phase = Phase.Empty;
        }

        /// <summary>
        /// 이름을 찾은 순간의 장면을 시작한다. 끝날 때까지 판독기를 쓸 수 없다. 죽기 전 기억을 이미 본 눈이면 기억은 되풀이하지 않는다.
        /// owner(주인 이름)와 보이는 눈, 기억을 봤는지를 사용하며, _phase를 바꾼다.
        /// </summary>
        private void BeginReveal(string owner)
        {
            _phase = Phase.Revealing;
            _nameFound.Begin(_sockets[_selected], owner, !EyeReaderProgress.IsMemorySeen(_selected));
        }

        /// <summary>
        /// 이름을 맞히기 전에 죽기 전 기억을 보이기 시작한다. 끝날 때까지 판독기를 쓸 수 없다.
        /// 보이는 눈을 사용하며, _phase와 _remembering을 바꾼다.
        /// </summary>
        private void BeginMemory()
        {
            _phase = Phase.Revealing;
            _remembering = true;
            _nameFound.BeginMemory(_sockets[_selected]);
        }

        /// <summary>
        /// 이름을 찾은 순간의 장면이 지금 화면을 어떻게 보일지 정한다.
        /// near(눈으로 다가간 정도, 0~1), shade(둘레의 어둠, 0~1), lit(이름을 찾았다는 불빛을 켤지)을 사용하며, _revealNear, _revealShade, _revealLit을 바꾼다.
        /// </summary>
        public void SetRevealLook(float near, float shade, bool lit)
        {
            _revealNear = near;
            _revealShade = shade;
            _revealLit = lit;
        }

        /// <summary>
        /// 장면이 보이는 눈의 불빛을 다른 색으로 물들인다. 까마귀의 메시지가 홍채를 붉게 할 때 쓴다.
        /// color와 amount(0이면 원래 불빛, 1이면 그 색)를 사용하며, _revealTint와 _revealTintAmount를 바꾼다.
        /// </summary>
        public void SetRevealTint(Color color, float amount)
        {
            _revealTint = color;
            _revealTintAmount = amount;
        }

        /// <summary>
        /// 이름을 찾은 순간의 장면이나 죽기 전 기억을 끝내고 판독기를 다시 쓸 수 있게 한다. 이름을 맞힌 눈에 까마귀의 메시지가 남아 있으면 메시지를 먼저 보이고, 메시지가 끝나면 다시 불린다.
        /// 보이는 눈 번호와 _remembering, _crowMessage를 사용하며, _phase와 기억을 봤다는 기록, 장면이 정한 화면 값을 바꾼다.
        /// </summary>
        public void EndReveal()
        {
            if (_remembering)
            {
                _remembering = false;
                EyeReaderProgress.MarkMemorySeen(_selected);
            }
            else if (_crowMessage != null && _crowMessage.Begin(_selected)) return;
            _phase = Phase.Open;
            SetRevealLook(0f, 0f, false);
        }

        /// <summary>
        /// 명단에서 고른 이름이 입력을 기다리는지 정한다. 기다리는 동안 보이는 눈이 초록으로 깜빡인다.
        /// on을 사용하며, _choosing을 바꾼다.
        /// </summary>
        public void SetChoosing(bool on) => _choosing = on;

        /// <summary>
        /// 보이는 눈 안에 마음의 목소리가 떠 있는지 정한다. 떠 있는 동안 글이 보이도록 불빛을 낮춘다.
        /// on을 사용하며, _speaking을 바꾼다.
        /// </summary>
        public void SetSpeaking(bool on) => _speaking = on;

        /// <summary>
        /// 목소리가 떠 있는 눈의 불빛이 목소리에 맞춰 떨리게 한다.
        /// pulse(0이면 꺼짐, 1이면 그대로)를 사용하며, _speakingPulse를 바꾼다.
        /// </summary>
        public void SetSpeakingPulse(float pulse) => _speakingPulse = pulse;

        /// <summary>
        /// 시선을 명단 쪽으로 옮길지 정한다. 눈 속으로 들어가거나 물러나면 저절로 돌아온다.
        /// on을 사용하며, _rosterView를 바꾼다.
        /// </summary>
        public void SetRosterView(bool on) => _rosterView = on;

        /// <summary>
        /// 시선을 음성 기록 쪽으로 옮길지 정한다. 명단과 같은 자리를 보고, 눈 속으로 들어가거나 물러나면 저절로 돌아온다.
        /// on을 사용하며, _voiceView를 바꾼다.
        /// </summary>
        public void SetVoiceView(bool on) => _voiceView = on;

        /// <summary>
        /// 시선을 면담 기록 쪽으로 옮길지 정한다. 명단과 같은 자리를 보고, 눈 속으로 들어가거나 물러나면 저절로 돌아온다.
        /// on을 사용하며, _interviewView를 바꾼다.
        /// </summary>
        public void SetInterviewView(bool on) => _interviewView = on;

        /// <summary>
        /// 시선을 오른쪽의 발견한 눈 기록부 쪽으로 옮길지 정한다. 눈 속으로 들어가거나 물러나면 저절로 돌아온다.
        /// on을 사용하며, _ledgerView를 바꾼다.
        /// </summary>
        public void SetLedgerView(bool on) => _ledgerView = on;

        /// <summary>
        /// 그 눈 자리의 기계눈 칸을 알려 준다.
        /// index(판독기 안의 눈 번호)를 사용하며, 기계눈 칸을 반환한다.
        /// </summary>
        public EyeSocket SocketAt(int index) => _sockets[index];

        /// <summary>
        /// 그 눈이 지금 기계에 들어와 있는지 알려 준다.
        /// index와 _first, _loaded를 사용하며, 들어와 있으면 true를 반환한다.
        /// </summary>
        public bool IsLoadedEye(int index) => index >= _first && index < _loaded;

        /// <summary>
        /// 이번 프레임의 물러나기 입력을 다른 곳에서 썼다고 알려, 판독기에서 물러나지 않게 한다.
        /// 입력값은 없으며, _skipBackFrame을 바꾼다.
        /// </summary>
        public void SkipBack() => _skipBackFrame = Time.frameCount;

        /// <summary>
        /// 창에 보이는 눈 속으로 들어가기 시작한다. 교보재는 눈 번호가 없으므로 들어간 눈으로 기억하지 않는다.
        /// socket과 _mazeScene, _atSample을 사용하며, _phase와 들어간 눈 기억, 씬 전환 상태를 바꾼다.
        /// </summary>
        public void Choose(EyeSocket socket)
        {
            _phase = Phase.Entering;
            if (!_atSample) EyeReaderProgress.Enter(System.Array.IndexOf(_sockets, socket));
            _flow.PrepareCutScene(_mazeScene);
        }

        /// <summary>
        /// 지금 받은 눈들이 이미 다 들어와 있는 책상 화면으로 시작한다. 밖에서는 씬이 열린 뒤 Start가 돌기 전에 부른다.
        /// _first와 _batch를 사용하며, _loaded와 _phase를 바꾼다.
        /// </summary>
        public void StartLoaded()
        {
            _loaded = _first + _batch;
            _phase = Phase.Idle;
        }

        /// <summary>
        /// 교보재로 연습할 수 있게 내준다. 그 뒤로 책상에서 판독기를 고르고, 다가가 창의 교보재를 들여다볼 수 있다.
        /// 입력값은 없으며, _atSample과 _phase를 바꾼다.
        /// </summary>
        public void OfferSample()
        {
            _atSample = true;
            _phase = Phase.Idle;
        }

        /// <summary>
        /// 동료가 와 있는 동안 판독기를 쓰지 못하게 하거나 다시 쓰게 한다. 다가가 있었으면 멈춰 둔 것까지 풀고 책상으로 물러난다.
        /// held를 사용하며, _held와 _phase를 바꾼다.
        /// </summary>
        public void SetHeld(bool held)
        {
            _held = held;
            if (held && (_phase == Phase.Open || _phase == Phase.Locked)) _phase = Phase.Idle;
        }

        /// <summary>
        /// 판독기를 들여다보는 모습 그대로 멈추고 입력을 받지 않는다. 동료가 찾아와 SetHeld를 부를 때까지 풀리지 않는다.
        /// 입력값은 없으며, _phase를 바꾼다.
        /// </summary>
        public void Lock() => _phase = Phase.Locked;

        /// <summary>
        /// 주인을 찾은 눈들을 내보내기 시작한다. 다 나가면 새 눈을 받을 때까지 기계가 비어 있다. 이미 내보냈으면 그대로 둔다.
        /// 새 눈을 받았다는 기억과 _phase를 사용하며, _phase와 _timer를 바꾼다.
        /// </summary>
        public void RemoveEyes()
        {
            if (!EyeReaderProgress.ReceivedNewEye) BeginUnloading();
        }

        /// <summary>
        /// 기계에 든 눈들을 내보내기 시작한다. 이미 내보내는 중이거나 비어 있으면 그대로 둔다.
        /// 입력값은 없으며, _phase와 _timer를 바꾼다.
        /// </summary>
        private void BeginUnloading()
        {
            if (_phase == Phase.Unloading || _phase == Phase.Removed) return;
            _phase = Phase.Unloading;
            _timer = 0f;
        }

        /// <summary>
        /// 책상의 병에 든 눈을 빈 기계에 넣는다. 처음 온 눈을 넣은 적이 있으면 새 눈이다.
        /// 처음 온 눈을 넣었다는 기억을 사용하며, 눈을 받았다는 기억들과 드는 눈들, _phase, _timer를 바꾼다.
        /// </summary>
        private void InsertEye()
        {
            ParcelProgress.Eye = ParcelProgress.EyeStage.None;
            if (EyeReaderProgress.ReceivedFirstEyes) EyeReaderProgress.ReceivedNewEye = true;
            else EyeReaderProgress.ReceivedFirstEyes = true;
            GameSound.Play(SoundCue.DoorOpen);
            LoadNewEye();
        }

        /// <summary>
        /// 면담 기록과 함께 온 눈들을 받는다. 앞의 눈들을 다 내보낸 뒤에 들어온다. 이미 받았으면 그대로 둔다.
        /// 입력값은 없으며, 면담 기록의 눈들을 받았다는 기억과 _phase, _timer를 바꾼다.
        /// </summary>
        public void ReceiveRecordEyes()
        {
            if (EyeReaderProgress.ReceivedRecords) return;
            EyeReaderProgress.ReceivedRecords = true;
            BeginUnloading();
        }

        /// <summary>
        /// 빈 기계에 새 눈이 들어오기 시작하게 한다.
        /// 새 눈을 받았다는 기억을 사용하며, 드는 눈들과 _phase, _timer를 바꾼다.
        /// </summary>
        private void LoadNewEye()
        {
            PickBatch();
            _phase = Phase.Loading;
            _timer = 0f;
        }

        /// <summary>
        /// 새 눈과 면담 기록의 눈을 받았는지에 맞춰 기계에 드는 눈들을 정한다.
        /// 받았다는 기억들과 _laterEyes, _recordEyes를 사용하며, _first, _batch와 아직 들어오지 않은 상태의 _loaded, 보이는 눈을 바꾼다.
        /// </summary>
        private void PickBatch()
        {
            int records = _sockets.Length - _recordEyes;
            int early = records - _laterEyes;
            _first = EyeReaderProgress.ReceivedRecords ? records : EyeReaderProgress.ReceivedNewEye ? early : 0;
            _batch = EyeReaderProgress.ReceivedRecords ? _recordEyes : EyeReaderProgress.ReceivedNewEye ? _laterEyes : early;
            _loaded = _first;
            _turn = 0f;
            _turnVelocity = 0f;
            TurnTo(0);
        }

        /// <summary>
        /// 지금 기계에 든 눈들의 주인을 모두 맞혔는지 본다.
        /// _first, _batch와 적은 이름을 사용하며, 모두 맞혔으면 true를 반환한다.
        /// </summary>
        private bool AllApproved()
        {
            for (int i = _first; i < _first + _batch; i++)
                if (!IsApproved(i)) return false;
            return true;
        }

        /// <summary>
        /// 든 눈들을 위로 내보내고, 다 나가면 기계를 비워 둔다. 그사이에 새 눈을 받았으면 이어서 들어오게 한다.
        /// dt와 _unloadSeconds, 새 눈을 받았다는 기억을 사용하며, 눈이 들어온 정도와 _timer, 다 나가면 _loaded와 _phase를 바꾼다.
        /// </summary>
        private void TickUnloading(float dt)
        {
            _timer += dt;
            float left = 1f - Mathf.Clamp01(_timer / _unloadSeconds);
            for (int i = _first; i < _first + _batch; i++) _sockets[i].SetLoaded(left);
            if (left > 0f) return;
            _loaded = _first;
            _phase = Phase.Removed;
            if (EyeReaderProgress.ReceivedNewEye) LoadNewEye();
        }

        /// <summary>
        /// 눈의 창에 다 다가간 모습에서 물러나기 시작한다.
        /// 보고 있는 눈과 _returnLight를 사용하며, _phase와 _focus, _enter, 방의 색감, 그 눈의 불빛을 바꾼다.
        /// </summary>
        private void BeginLeaving()
        {
            _phase = Phase.Leaving;
            _focus = 1f;
            _enter = 1f;
            PaintRoomLooks();
            Facing.SnapLight(_returnLight);
        }

        /// <summary>
        /// 시선이 판독기 앞에 와 있으면 눈의 창으로 다가가며 방의 색감을 걷어 내고, 다 다가가면 미로 씬으로 바로 잇는다.
        /// dt, _focus, _enterSeconds를 사용하며, _enter와 색감의 세기, _cut, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void TickEntering(float dt)
        {
            if (_focus < 1f) return;
            if (_enter <= 0f) GameSound.Play(SoundCue.Dive);
            _enter = Mathf.MoveTowards(_enter, 1f, dt / _enterSeconds);
            PaintRoomLooks();
            // 다 다가간 모습이 한 번은 그려진 뒤에 바꾸도록 불빛까지 꺼졌는지 본다.
            if (!_cut && _enter >= 1f && Facing.IsLightOff) _cut = _flow.TryCutScene();
        }

        /// <summary>
        /// 미로에서 돌아와 눈의 창에서 판독기 앞으로 물러나며 방의 색감을 되돌린다. 교보재에서 물러났으면 판독기 앞에서 이름을 적고, 적을 이름이 없는 교보재면 책상까지 물러난다. 시신을 먼저 찾는 눈이면 다 물러난 뒤 죽기 전 기억을 보인다.
        /// dt, _enterSeconds, _atSample, _naming을 사용하며, _enter와 색감의 세기, 다 물러나면 _phase와 _atSample을 바꾼다.
        /// </summary>
        private void TickLeaving(float dt)
        {
            _enter = Mathf.MoveTowards(_enter, 0f, dt / _enterSeconds);
            PaintRoomLooks();
            if (_enter > 0f) return;
            _phase = _atSample && !_naming ? Phase.Empty : Phase.Open;
            bool sample = _atSample;
            if (!_naming) _atSample = false;
            if (!sample && _nameFound != null && SelectedBodyFirst && !EyeReaderProgress.IsMemorySeen(_selected)) BeginMemory();
        }

        /// <summary>
        /// 창에 다가간 만큼 방의 화면 색감을 옅게 한다.
        /// _enter와 _roomLooks를 사용하며, 색감의 세기를 바꾼다.
        /// </summary>
        private void PaintRoomLooks()
        {
            foreach (Volume look in _roomLooks) look.weight = 1f - Mathf.SmoothStep(0f, 1f, _enter);
        }

        /// <summary>
        /// 화면이 밝아진 뒤 쉬는 시간이 지나면 기계눈이 들어오게 한다.
        /// dt, 흐름의 어두운 정도, _loadDelaySeconds를 사용하며, _timer와 _phase를 바꾼다.
        /// </summary>
        private void TickEmpty(float dt)
        {
            if (_flow.Fade > 0f) return;
            _timer += dt;
            if (_timer < _loadDelaySeconds) return;
            _timer = 0f;
            _phase = Phase.Loading;
            GameSound.Play(SoundCue.DoorOpen);
        }

        /// <summary>
        /// 기계눈을 창으로 하나 내리고 옆으로 넘기기를 되풀이해 기계를 채운다. 그동안 표시등을 깜빡인다.
        /// dt, _loadGapSeconds, _loadSeconds를 사용하며, 눈이 들어온 정도, 보이는 눈, 표시등, 다 채우면 _phase를 바꾼다.
        /// </summary>
        private void TickLoading(float dt)
        {
            _signalTimer += dt;
            PaintAlpha(_signal, _signalAlpha * (0.5f - 0.5f * Mathf.Cos(_signalTimer * _signalRate * 2f * Mathf.PI)));
            if (!IsSettled) return;
            if (_loaded == _first + _batch && _selected == _first)
            {
                _phase = Phase.Idle;
                PaintAlpha(_signal, 0f);
                return;
            }
            _timer += dt;
            if (_selected == _loaded)
            {
                float load = Mathf.Clamp01(_timer / _loadSeconds);
                _sockets[_loaded].SetLoaded(load);
                if (load < 1f) return;
                _loaded++;
                GameSound.Play(SoundCue.OrbSeat);
            }
            if (_timer < _loadSeconds + _loadGapSeconds) return;
            _timer = 0f;
            // 마지막 눈까지 채우고 한 칸 더 넘기면 첫 눈으로 돌아온다.
            TurnTo(_turnTarget + 1);
        }

        /// <summary>
        /// 보일 눈을 정하고 그쪽으로 돌기 시작한다.
        /// target(넘긴 칸을 모두 더한 값)을 사용하며, _turnTarget과 _selected를 바꾸고 알리던 판정을 끝낸다.
        /// </summary>
        private void TurnTo(int target)
        {
            _turnTarget = target;
            _selected = _first + (int)Mathf.Repeat(target, _batch);
            _verdictLeft = 0f;
        }

        /// <summary>
        /// 안의 기계눈을 보일 눈 쪽으로 돌리고 작은 등을 칠한다. 이름을 맞힌 눈의 등은 초록으로 켠다. 등 자리는 지금 기계에 든 눈들의 것만 보인다.
        /// dt, _turnTarget, _turnSeconds, _spacing, _first, _batch, 적은 이름을 사용하며, _turn과 눈마다의 가로 자리, 등의 색과 밝기, 등 자리가 보이는지를 바꾼다.
        /// </summary>
        private void TickTurn(float dt)
        {
            _turn = Mathf.SmoothDamp(_turn, _turnTarget, ref _turnVelocity, _turnSeconds, Mathf.Infinity, dt);
            if (Mathf.Abs(_turn - _turnTarget) < 0.005f) _turn = _turnTarget;
            float half = _batch * 0.5f;
            for (int i = _first; i < _first + _batch; i++)
                _sockets[i].SetSlide((Mathf.Repeat(i - _first - _turn + half, _batch) - half) * _spacing);
            for (int i = 0; i < _lamps.Length; i++)
            {
                // 넘길 눈이 없으면 몇 번째인지 알릴 것도 없으므로 등을 모두 끈다.
                bool lit = HasNeighbors && i >= _first && i < _loaded;
                // 이름을 찾은 순간의 장면에서는 눈에 불이 들어올 때 등도 함께 바뀐다.
                bool approved = IsApproved(i) && !(IsRevealing && i == _selected && !_revealLit);
                float lamp = !lit ? 0f : i == _selected ? _lampSelected : approved ? _lampApproved : EyeReaderProgress.IsDone(i) ? _lampDone : _lampIdle;
                Color color = approved ? _approvedColor : _lampColors[i];
                color.a = lamp;
                _lamps[i].color = color;
            }
            for (int i = 0; i < _lampSockets.Length; i++) _lampSockets[i].enabled = i >= _first && i < _first + _batch;
        }

        /// <summary>
        /// 그 눈의 렌즈 불빛이 향할 세기를 정한다. 다가가서 보는 눈만 켜고, 가리키면 조금 더 밝게 한다. 주인을 맞힌 눈은 승인된 세기로 켠다. 목소리가 떠 있는 동안에는 낮춘다. 이름을 찾은 순간의 장면에서는 이름이 맞았다고 알릴 때까지 끈다. 눈 속으로 들어가는 중에는 끈다.
        /// index와 _phase, 보이는 눈, _enter, _speaking을 사용하며, 세기(0~1)를 반환한다.
        /// </summary>
        private float LightOf(int index)
        {
            if (_phase == Phase.Entering && _enter > _enterLightOff) return 0f;
            if (!IsShown(index) || (IsRevealing && !_revealLit)) return 0f;
            float light = IsApproved(index) ? _approvedLight : _selectedLight + (IsPointed(_sockets[index]) ? _hoverLight : 0f);
            return _speaking ? light * _speakingLight : light;
        }

        /// <summary>
        /// 교보재의 렌즈 불빛이 향할 세기를 정한다. 연습하라고 내준 때부터 켜서 책상에서도 눈에 띄게 하고, 가리키면 조금 더 밝게 한다. 들어가느라 창에 가까워지면 끈다. 이름을 맞히면 승인된 세기로 켜고, 목소리가 떠 있는 동안에는 낮춘다.
        /// _atSample, _phase, _enter, _enterLightOff, _sampleApproved, _speaking을 사용하며, 세기(0~1)를 반환한다.
        /// </summary>
        private float SampleLight()
        {
            if (!_atSample || (_phase == Phase.Entering && _enter > _enterLightOff)) return 0f;
            float light = _sampleApproved ? _approvedLight : _selectedLight + (IsPointed(_sample) ? _hoverLight : 0f);
            return _speaking ? light * _speakingLight : light;
        }

        /// <summary>
        /// 그 눈의 주인을 맞혔는지 알려 준다. 맞힌 이름만 적히므로 적은 이름이 있는지로 안다.
        /// index와 적은 이름을 사용하며, 맞혔으면 true를 반환한다.
        /// </summary>
        private static bool IsApproved(int index) => EyeReaderProgress.OwnerOf(index).Length > 0;

        /// <summary>
        /// 그 눈의 렌즈 불빛 색을 정한다. 장면이 물들인 눈은 그 색으로, 승인된 눈은 초록으로 켜 두고, 거부된 동안은 빨강으로, 이름을 골라 둔 동안은 초록으로 깜빡인다.
        /// socket과 approved(주인을 맞혔는지), shown(창에 보이는 눈인지), 장면이 물들인 색, _verdictLeft, _choosingTime, 색과 깜빡임 설정을 사용하며, 그 눈의 불빛 색과 깜빡임을 바꾼다.
        /// </summary>
        private void TintLight(EyeSocket socket, bool approved, bool shown)
        {
            if (shown && IsRevealing && _revealTintAmount > 0f)
                socket.SetTint(Color.Lerp(_approvedColor, _revealTint, _revealTintAmount), 1f);
            else if (approved) socket.SetTint(_approvedColor, 1f);
            else if (shown && ShowsVerdict)
                socket.SetTint(_deniedColor, Mathf.Repeat((_verdictSeconds - _verdictLeft) * _deniedRate, 1f) < 0.5f ? 1f : 0f);
            else if (shown && _choosing)
                socket.SetTint(_approvedColor, Mathf.Lerp(_choosingLow, 1f, 0.5f + 0.5f * Mathf.Cos(_choosingTime * _choosingRate * 2f * Mathf.PI)));
            else if (shown && _speaking) socket.SetPulse(_speakingPulse);
            else socket.ClearTint();
        }

        /// <summary>
        /// 판독기 앞에서 그 눈이 창 가운데에 멈춰 보이는지 알려 준다.
        /// index, _phase, 보이는 눈, _atSample을 사용하며, 보이면 true를 반환한다.
        /// </summary>
        private bool IsShown(int index) => !_atSample && index == _selected && IsSettled && (_phase == Phase.Open || _phase == Phase.Locked || _phase == Phase.Entering || _phase == Phase.Leaving || IsRevealing);

        /// <summary>
        /// 왼쪽과 오른쪽 키(A, D, 화살표, 패드 십자 키)로 눈을 넘긴다. 교보재로 연습할 때나 다른 창이 열려 있으면 받지 않는다.
        /// 키보드와 패드 입력을 사용하며, 보이는 눈을 바꾼다.
        /// </summary>
        private void ReadSelectKeys()
        {
            if (!CanBrowse || !HasNeighbors || ModalInput.Blocks(Modal.Encounter | Modal.Call)) return;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            int step = 0;
            if (keyboard != null && (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)) step--;
            if (keyboard != null && (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)) step++;
            if (pad != null && pad.dpad.left.wasPressedThisFrame) step--;
            if (pad != null && pad.dpad.right.wasPressedThisFrame) step++;
            if (step != 0) Turn(step);
        }

        /// <summary>
        /// 판독기 앞에서 눈 고르기와 물러나기 입력을 읽는다.
        /// 고르기 키와 물러나기 입력을 사용하며, 보이는 눈과 _phase를 바꾼다.
        /// </summary>
        private void TickOpen()
        {
            if (!CanOperate) return;
            ReadSelectKeys();
            if (!IsBackUsed && BackPressed()) _phase = Phase.Idle;
        }

        /// <summary>
        /// 물러나기(오른쪽 클릭, Esc, 패드 오른쪽 버튼)를 이번 프레임에 눌렀는지 본다. 다른 창이 열려 있으면 받지 않는다.
        /// 마우스, 키보드, 패드 입력을 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        public static bool BackPressed()
        {
            if (ModalInput.Blocks(Modal.Encounter | Modal.Call)) return false;
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (mouse != null && mouse.rightButton.wasPressedThisFrame)
                   || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                   || (pad != null && pad.buttonEast.wasPressedThisFrame);
        }

        /// <summary>
        /// 책상 카메라를 판독기 앞으로 옮기며 시야를 좁힌다. 카메라가 책상을 지나지 않게 위에 둔 채, 고개를 숙이지 않고 담는 범위만 아래로 옮겨 기계를 정면으로 보인다. 명단을 보는 동안에는 옆으로 더 옮기고, 눈 속으로 들어갈 때는 눈의 창 바로 앞까지 가고, 이름을 찾은 순간에는 그 길의 중간까지 간다.
        /// cam, _viewPoint, _focusPoint, _enterPoint, _focus, _roster, _enter, _revealNear를 사용하며, 카메라의 자리와 회전, 시야각, 담는 범위와 _viewShifted를 바꾼다.
        /// </summary>
        private void AimCamera(Camera cam)
        {
            float focus = Mathf.SmoothStep(0f, 1f, _focus);
            Transform t = cam.transform;
            // 둘러보느라 옮겨 간 거리는 다가간 뒤에도 그대로 남긴다.
            t.position += (_viewPoint.position - _flow.DeskCameraPosition) * focus;
            t.rotation = Quaternion.Slerp(t.rotation, transform.rotation, focus);
            t.position += t.right * (_rosterShift * Mathf.Sign(_roster) * Mathf.SmoothStep(0f, 1f, Mathf.Abs(_roster)) * focus);
            float size = Mathf.Lerp(HalfTan(cam.fieldOfView), HalfTan(_focusFov), focus);
            float enter = Mathf.SmoothStep(0f, 1f, Mathf.Max(_enter, _revealNear));
            t.SetPositionAndRotation(Vector3.Lerp(t.position, _enterPoint.position, enter), Quaternion.Slerp(t.rotation, _enterPoint.rotation, enter));
            size = Mathf.Lerp(size, HalfTan(_enterFov), enter);
            cam.fieldOfView = 2f * Mathf.Atan(size) * Mathf.Rad2Deg;

            Vector3 aim = Quaternion.Inverse(transform.rotation) * (_focusPoint.position - _viewPoint.position);
            cam.ResetProjectionMatrix();
            Matrix4x4 projection = cam.projectionMatrix;
            projection.m12 = aim.y / (aim.z * size) * focus * (1f - enter);
            cam.projectionMatrix = projection;
            _viewShifted = true;
        }

        /// <summary>
        /// 시선이 옮겨 갈 옆 창 쪽을 구한다. 명단이나 음성 기록, 면담 기록, 기록부를 보면 오른쪽이다.
        /// _rosterView, _voiceView, _interviewView, _ledgerView를 사용하며, 1(오른쪽)이나 0(가운데)을 반환한다.
        /// </summary>
        private float SideTarget() => _rosterView || _voiceView || _interviewView || _ledgerView ? 1f : 0f;

        /// <summary>
        /// 시야각 절반의 탄젠트를 구한다. 화면에 담기는 크기에 비례한다.
        /// fov(도)를 사용하며, 탄젠트 값을 반환한다.
        /// </summary>
        private static float HalfTan(float fov) => Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);

        /// <summary>
        /// 그림의 불투명도를 정한다.
        /// target과 alpha를 사용하며, 그 그림의 색을 바꾼다.
        /// </summary>
        private static void PaintAlpha(SpriteRenderer target, float alpha)
        {
            Color color = target.color;
            if (Mathf.Approximately(color.a, alpha)) return;
            color.a = alpha;
            target.color = color;
        }
    }
}
