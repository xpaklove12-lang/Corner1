using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 흐름: 시작 대화 → 미로 스테이지(미로 탐색, 기억 파편 모으기, 문 앞과 파편 뒤의 대화) → 더 깊은 층 → 심연.
    /// 디렉터는 씬 연결과 Inspector 값을 갖고, 일을 나눠 맡은 클래스(EncounterContext)를 만들어 Update 순서와 다시 하기 순서만 정한다.
    /// Play 모드에서는 WASD / 방향키 / 왼쪽 스틱으로 이동하고, 1~4로 대화를 고르고, R로 처음부터 한다.
    /// 에디트 모드에서는 디렉터 인스펙터의 버튼으로 같은 조작을 한다.
    /// </summary>
    [ExecuteAlways]
    public class EyeMazeDirector : MonoBehaviour, IGazeContext, IEncounterSetup, IDialogueHost
    {
        public enum Mode { Talk, Gaze, Ending }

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
        [Tooltip("깊이 옵션을 켠 미로에서 동공에 닿으면 다음 깊이로 파고드는 장면. 비워 두면 장면 없이 바로 다음 깊이로 간다")]
        [SerializeField] private EyeMazeDive _dive;

        [Header("상태")]
        [SerializeField] private EncounterState _state = new EncounterState();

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
        [Tooltip("진짜 결말에 꼭 필요한 기억 파편. 파편에 닿았을 때 이 파편을 주웠으면 truth, 아니면 half 엔딩 (없으면 늘 truth). 케이스를 불러오면 회차 CSV의 key_flag로 찾은 파편으로 바뀐다")]
        [SerializeField, FormerlySerializedAs("keyFragment")] private MemoryFragment _keyFragment;
        [Tooltip("지금 진행 중인 엔딩 id")]
        [SerializeField, FormerlySerializedAs("currentEnding")] private string _currentEnding;

        [Header("상담 케이스")]
        [Tooltip("지금 눈 속에 불러온 손님")]
        [SerializeField, FormerlySerializedAs("activeCase")] private ClientCase _activeCase;

        [Header("파편 읽은 뒤")]
        [Tooltip("파편을 다 읽고 나면 지금 층을 뺀 나머지 층의 벽을 무작위로 다시 만든다 (멈춰 있는 동안 길을 외우지 못하게)")]
        [SerializeField, FormerlySerializedAs("respawnMazeAfterReading")] private bool _respawnMazeAfterReading = true;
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

        // 일을 나눠 맡은 클래스들. 처음 쓸 때 만든다.
        private EncounterContext _ctx;
        // 눈꺼풀 값을 전달할 눈 그림
        private EyeVisual _eye;

        private EncounterContext Ctx => _ctx ??= new EncounterContext(this, _state, ResetAll);
        // 대화 화면에 만남 상태를 넘기는 클래스. 에디트 모드 미리보기에서도 쓰므로 처음 쓸 때 만든다.
        private EncounterDialogueHost _dialogueHost;
        private EncounterDialogueHost DialogueHost => _dialogueHost ??= new EncounterDialogueHost(this);
        internal string DeskFieldLine => DialogueHost.FieldLine;

        // 일을 나눠 맡은 클래스
        /// <summary>상황 판단(움직여도 되는지, 단서 칸을 열어도 되는지 등)</summary>
        public EncounterJudge Judge => Ctx.Judge;
        /// <summary>지금 손님과 손님별 문구</summary>
        public ClientSession Client => Ctx.Client;
        /// <summary>대화 칸 글</summary>
        public EncounterMessages Messages => Ctx.Messages;
        /// <summary>대화 장면과 선택지</summary>
        public DialogueRunner Dialogue => Ctx.Dialogue;
        /// <summary>만남 시작 안내</summary>
        public EncounterGuide Guide => Ctx.Guide;
        /// <summary>미로 들여다보기</summary>
        public MazeExplorer Explorer => Ctx.Explorer;
        /// <summary>기억 파편 줍기</summary>
        public FragmentPickup Fragments => Ctx.Fragments;
        /// <summary>문 질문과 결론 구슬</summary>
        public GateInquiry Inquiry => Ctx.Inquiry;
        /// <summary>문 열림</summary>
        public GateOpening Gates => Ctx.Gates;
        /// <summary>단서 조합</summary>
        public CombineTalk Combine => Ctx.Combine;
        /// <summary>열쇠로 문 열기</summary>
        public KeyGate Keys => Ctx.Keys;
        /// <summary>심연과 엔딩</summary>
        public AbyssEnding Ending => Ctx.Ending;
        /// <summary>단서 칸에 든 단서(주운 파편과 조합한 구슬)</summary>
        public ClueInventory Inventory => Ctx.Inventory;

        // 씬 부품과 자주 보는 상태
        public IrisMaze Maze => _maze;
        public GazeCursor Cursor => _cursor;
        public Person Person => _person;
        /// <summary>동공 한가운데의 가장 반짝이는 파편</summary>
        public CoreFragment Core => _core;
        /// <summary>시선 이동과 칸 단위 이동 설정을 맡는 컴포넌트</summary>
        public EyeMazeMovement Movement => _movement;
        /// <summary>문을 연 뒤의 화면 연출을 맡는 컴포넌트</summary>
        public EyeMazeDoorFx DoorFx => _doorFx;
        /// <summary>손님 감정과 눈 표현을 맡는 컴포넌트</summary>
        public EyeMazeEmotion EyeEmotion => _eyeEmotion;
        /// <summary>눈 깜빡임과 미로 회전을 맡는 컴포넌트</summary>
        public EyeMazeBlink Blink => _blink;
        /// <summary>들여다보는 동안 깜빡임 시간을 멈춘 상태인지</summary>
        public bool BlinkPaused => _state.BlinkPaused;
        public Mode CurrentMode => _state.Mode;
        public bool AcceptInput => _acceptInput;
        /// <summary>시작 대화가 끝나 미로 스테이지에 들어와 있는지</summary>
        public bool MazeStage => _state.MazeStage;
        /// <summary>시작 대화의 반응을 다 보여 주고 다음 씬으로 넘어가기를 요청했는지</summary>
        public bool NextSceneRequested => _state.NextSceneRequested;
        /// <summary>상담을 처음부터 다시 시작한 횟수. 바뀌면 남아 있던 화면 연출을 지운다.</summary>
        public int ResetCount => _state.ResetCount;
        /// <summary>시작 대화의 장면 상황 글을 가운데 상황 창 대신 대화 칸에 한 줄로 띄울지</summary>
        public bool SituationInDialogue => _state.SituationInDialogue;

        // 이동, 깜빡임, 문 연출 컴포넌트가 보는 상태
        bool IGazeContext.Gazing => _state.Gazing;
        bool IGazeContext.SteerBlocked => Judge.SteerBlocked;
        bool IGazeContext.InAbyss => Judge.InAbyss;
        bool IGazeContext.IsReading => Judge.IsReading;

        // 대화 화면이 보는 상태와 고르기
        bool IDialogueHost.AcceptInput => _acceptInput || DialogueHost.Question != null;

        /// <summary>
        /// 대화 화면에 보일 내용을 채운다. EncounterDialogueHost에 넘긴다.
        /// view를 사용하며, view의 칸들을 바꾼다.
        /// </summary>
        void IDialogueHost.FillView(DialogueView view) => DialogueHost.FillView(view);

        /// <summary>
        /// 공용 문구 속 이름과 대명사를 지금 손님에 맞춘다.
        /// text를 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        string IDialogueHost.Personalize(string text) => DialogueHost.Personalize(text);

        /// <summary>
        /// 선택지 끝의 구슬 아이콘을 단서 칸의 그 단서 모양으로 칠한다.
        /// orb, flag를 사용하며, orb의 모양을 바꾼다.
        /// </summary>
        void IDialogueHost.PaintOrb(KeyGraphic orb, string flag) => DialogueHost.PaintOrb(orb, flag);

        /// <summary>
        /// 대화 화면에서 고른 선택지를 대화 진행에 넘긴다.
        /// index를 사용하며, DialogueRunner.ChooseOption이 바꾸는 상태를 바꾼다.
        /// </summary>
        void IDialogueHost.ChooseOption(int index)
        {
            if (DialogueHost.Question != null) DialogueHost.Question.Choose(index);
            else Dialogue.ChooseOption(index);
        }

        /// <summary>
        /// 대화 화면에서 고른 공통 선택지를 대화 진행에 넘긴다.
        /// 입력값은 없으며, DialogueRunner.ChooseCommonChoice가 바꾸는 상태를 바꾼다.
        /// </summary>
        void IDialogueHost.ChooseCommonChoice() => Dialogue.ChooseCommonChoice();

        /// <summary>
        /// 대화 칸이 다 올라왔는지와 선택지가 다 나타났는지를 받는다.
        /// boxRaised, choicesReady를 사용하며, 한마디 시간과 숫자키를 받을지를 바꾼다.
        /// </summary>
        void IDialogueHost.ReportView(bool boxRaised, bool choicesReady) => DialogueHost.ReportView(boxRaised, choicesReady);

        // 나눈 클래스가 읽는 씬 연결과 Inspector 값
        Object IEncounterSetup.Owner => this;
        EyeMazeEmotion IEncounterSetup.EyeEmotion => _eyeEmotion;
        EyeMazeBlink IEncounterSetup.Blink => _blink;
        EyeMazeDive IEncounterSetup.Dive => _dive;
        GateClueOrbit IEncounterSetup.ClueOrbit => _clueOrbit;
        bool IEncounterSetup.AcceptInput { get => _acceptInput; set => _acceptInput = value; }
        ClientCase IEncounterSetup.ActiveCase { get => _activeCase; set => _activeCase = value; }
        List<EndingDef> IEncounterSetup.Endings { get => _endings; set => _endings = value; }
        MemoryFragment IEncounterSetup.KeyFragment { get => _keyFragment; set => _keyFragment = value; }
        string IEncounterSetup.CurrentEnding { get => _currentEnding; set => _currentEnding = value; }
        string IEncounterSetup.ReturnText => _returnText;
        string IEncounterSetup.ReturnMessage => _returnMessage;
        string IEncounterSetup.IntroMessage { get => _introMessage; set => _introMessage = value; }
        string IEncounterSetup.FirstGuide => _firstGuide;
        string IEncounterSetup.AgainGuide => _againGuide;
        string IEncounterSetup.IdleSituation { get => _idleSituation; set => _idleSituation = value; }
        string IEncounterSetup.EndingText => _endingText;
        string IEncounterSetup.AbyssMessage { get => _abyssMessage; set => _abyssMessage = value; }
        float IEncounterSetup.BarkBaseSeconds => _barkBaseSeconds;
        float IEncounterSetup.BarkSecondsPerChar => _barkSecondsPerChar;
        bool IEncounterSetup.RespawnMazeAfterReading => _respawnMazeAfterReading;
        Color IEncounterSetup.SeenMarkColor => _seenMarkColor;
        float IEncounterSetup.HiddenWallRevealSeconds => _hiddenWallRevealSeconds;
        float IEncounterSetup.GatePushGap => _gatePushGap;
        float IEncounterSetup.TalkWallAlpha => _talkWallAlpha;
        int IEncounterSetup.StartRing => _startRing;
        int IEncounterSetup.StartSector => _startSector;

        /// <summary>문이 열리는 연출의 단계별 시간. Inspector 값으로 매번 만들어 Play 중 바꾼 값도 바로 반영한다.</summary>
        GateReveal.Timing IEncounterSetup.RevealTiming => new GateReveal.Timing
        {
            Lower = _gateRevealLowerSeconds,
            Approach = _gateRevealApproachSeconds,
            Hold = _gateRevealHoldSeconds,
            Vanish = _gateRevealVanishSeconds,
            After = _gateRevealAfterSeconds,
            Return = _gateRevealReturnSeconds,
        };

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
            if (!Application.isPlaying) return;
            // 씬에 저장된 시선 위치와 무관하게 Play는 시작 칸에서 시작한다. 미로 없이 시작 대화만 하는 책상 씬에는 시선과 미로가 없다.
            if (_cursor != null) _cursor.SnapTo(_startRing, _startSector);
            // 씬에 저장된 상담으로 시작해도 자기소개 전 이름 숨김이 켜지게 한다.
            Client.ResetNameHidden();
            // 씬에 저장된 상담은 LoadCase를 거치지 않으므로 인물 이름도 Play 시작 때 그 상담의 이름으로 맞춘다.
            if (_activeCase != null && _person != null) _person.DisplayName = _activeCase.PersonName;
            // 씬에 저장된 상담은 LoadCase를 거치지 않으므로 Play 시작 때 그 상담의 시작 감정으로 맞추고, 층 문 플래그가 들어간 미로로 새로 만든다.
            if (_eyeEmotion != null) _eyeEmotion.ResetLook(_activeCase, _eye);
            if (_activeCase != null && _maze != null) Explorer.RebuildMaze(_activeCase, true);
            // 처음부터 의심이 풀려 있는 손님은 숨은 벽을 번쩍이지 않고 바로 보인다.
            Explorer.SyncHiddenWalls();
        }

        void OnEnable()
        {
            Strings.Load(_stringsCsv);
            Flags.Values = Client.FlagValue;
            Flags.LoadDefinitions(_flagsCsv);
            // 회상 대본을 Flags.csv와 같은 때에 읽는다
            FlashbackScript.Load(_flashbacksCsv);
            BindParts(true);
        }

        void OnDisable() => BindParts(false);

        /// <summary>
        /// 시선 이동, 깜빡임, 문 연출 컴포넌트에 만남 상태를 넘기고 그 알림을 나눈 클래스에 잇거나 끊는다.
        /// on을 사용하며, 각 컴포넌트의 상태 참조와 이벤트 구독을 바꾼다. 없는 컴포넌트는 건너뛴다.
        /// </summary>
        private void BindParts(bool on)
        {
            if (_movement != null)
            {
                _movement.Bind(this);
                _movement.Moved -= Fragments.CheckFragment;
                _movement.GateBlocked -= Explorer.GateBlocked;
                _movement.EnteredAbyss -= Ending.EnterAbyss;
                _movement.EnteredPupil -= Explorer.DiveDeeper;
                _movement.CoreTouched -= Ending.TouchCore;
                if (on)
                {
                    _movement.Moved += Fragments.CheckFragment;
                    _movement.GateBlocked += Explorer.GateBlocked;
                    _movement.EnteredAbyss += Ending.EnterAbyss;
                    _movement.EnteredPupil += Explorer.DiveDeeper;
                    _movement.CoreTouched += Ending.TouchCore;
                }
            }
            if (_blink != null) _blink.Bind(this);
            if (_dive != null)
            {
                _dive.Bind(this);
                _dive.Finished -= OnDiveFinished;
                if (on) _dive.Finished += OnDiveFinished;
            }
            if (_doorFx != null)
            {
                _doorFx.Bind(this);
                _doorFx.DoorOpened -= Keys.ShowDoorOpenedBark;
                _doorFx.DoorTalkReady -= Keys.StartDoorTalk;
                _doorFx.ChangeStarted -= Keys.OnDoorChangeStart;
                _doorFx.CoreTouched -= Ending.TouchCore;
                if (on)
                {
                    _doorFx.DoorOpened += Keys.ShowDoorOpenedBark;
                    _doorFx.DoorTalkReady += Keys.StartDoorTalk;
                    _doorFx.ChangeStarted += Keys.OnDoorChangeStart;
                    _doorFx.CoreTouched += Ending.TouchCore;
                }
            }
        }

        void Update()
        {
            Explorer.ApplyWallAlpha();
            if (_movement != null) _movement.ApplyCursorColor(Application.isPlaying);

            if (!Application.isPlaying)
            {
                if (_blink != null && _blink.Amount != 0f) _blink.Amount = 0f;
                return;
            }

            // 만남 중 장면이 바뀌면 그 장면의 상황 문구를 대화 기록에 남긴다. 대답 줄을 넘기는 중이면 다 넘긴 뒤에 남긴다.
            // 미로를 걷는 동안에는 장면 글이 화면에 없으므로 대화 중일 때만 남긴다.
            if (_acceptInput && _state.Mode == Mode.Talk && !Dialogue.IsReadingResponse) Dialogue.LogSituation();

            float dt = Time.deltaTime;
            if (_movement != null) _movement.TickFlash(dt);
            Messages.TickBark(dt);
            Fragments.TickPuzzleReading();
            Inquiry.TickGateQuestion();
            // 새로 열린 문이 있으면 화면이 그 문으로 다가가 문이 사라지는 연출을 진행하고, 끝나면 미뤄 둔 정답 반응을 보인다.
            Gates.TickReveal(dt);
            Explorer.TickHiddenWalls(dt);

            // 감기, 완전히 감김, 뜨기 순서로 진행하고, 문을 연 뒤의 경련과 다가가기, 심연으로 빨려 들어가기를 진행한 뒤 눈꺼풀과 감정을 눈 그림에 전달한다.
            if (_blink != null) _blink.TickRecover(dt);
            if (_doorFx != null) _doorFx.Tick(dt);
            if (_dive != null) _dive.Tick(dt);
            if (_blink != null) _blink.Advance(dt);
            if (_eye == null && _maze != null) _eye = _maze.GetComponentInParent<EyeVisual>();
            if (_eye != null) _eye.Closed = _blink != null ? _blink.Amount : 0f;
            if (_eyeEmotion != null) _eyeEmotion.Tick(dt, _state.Mode == Mode.Gaze, _eye);
            // 지금 상대의 핵심 감정 색을 미로에 넘겨 안쪽 깊이일수록 그 색으로 짙어지게 한다.
            if (Application.isPlaying && _maze != null) _maze.EmotionTint = Client.ActiveCase != null ? Client.ActiveCase.MazeColor : (Color?)null;

            // 벽에 부딪힌 뒤 밀려남, 대기 시간, 초점 요동과 잠긴 문에서 떨어져 있던 시간, 파편을 읽은 뒤의 벽 변화, 깜빡임 시간을 진행한다.
            if (_movement != null) _movement.Tick(dt);
            Explorer.TickGatePush(dt);
            if (_blink != null) _blink.TickRespawnEffect(dt);
            Explorer.TickBlinkTime(dt);
            if (_state.Reading) _state.ReadT += dt;

            // 필드 화면이거나 대화 기록, 파편 요약, 상황 창, 홀로그램 큰 창이 열려 있거나, 문 열림과 결론 구슬 연출 중에는 입력을 받지 않는다.
            if (!_acceptInput || ModalInput.Blocks(Modal.Encounter) || Judge.ScenePlaying)
            {
                if (_movement != null) _movement.Halt();
                _state.TypingPrev = Typewriter.AnyTyping;
                return;
            }
            Dialogue.ShowSituationInDialogue();
            Ctx.Triggers.Process();
            Ctx.Input.Handle(dt);
            _state.TypingPrev = Typewriter.AnyTyping;
        }

        // 바깥에서 바꾸는 상태

        /// <summary>
        /// 키 입력을 받을지 정한다. 필드 화면에 있거나 장면이 바뀌는 동안 GameFlow가 끈다.
        /// on을 사용하며, _acceptInput을 바꾼다.
        /// </summary>
        public void SetInputEnabled(bool on) => _acceptInput = on;

        /// <summary>
        /// 다음 깊이에 다 들어오면 깜빡임 시간을 처음부터 센다. 들어오자마자 깜빡이지 않게 한다.
        /// 입력값은 없으며, 깜빡임 컴포넌트의 깜빡임 시간을 바꾼다. 깜빡임 컴포넌트가 없으면 건너뛴다.
        /// </summary>
        private void OnDiveFinished()
        {
            if (_blink != null) _blink.RestartInterval();
        }

        /// <summary>
        /// 들여다보는 동안 깜빡임 시간을 세지 않게 하거나 다시 세게 한다.
        /// paused를 사용하며, 깜빡임 일시 정지 상태를 바꾼다.
        /// </summary>
        public void SetBlinkPaused(bool paused) => _state.BlinkPaused = paused;

        /// <summary>
        /// 단서 칸을 키로 다루는 동안 시선 이동을 멈춘다.
        /// browsing을 사용하며, 상태의 PanelBrowsing을 바꾼다.
        /// </summary>
        public void SetPanelBrowsing(bool browsing) => _state.PanelBrowsing = browsing;

        /// <summary>
        /// 이 씬이 책상 화면을 쓰는지 알린다. 켜면 미로 전까지 얼굴 칸을 숨기고, 엔딩 뒤 대사를 엔딩 마지막 줄로 띄운다.
        /// on을 사용하며, 책상 화면 여부를 바꾼다.
        /// </summary>
        public void UseDeskView(bool on) => _state.DeskView = on;

        /// <summary>
        /// 책상 화면의 시작 대화 중인지 알린다. 켜져 있으면 장면 상황 글을 상황 창 대신 대화 칸에 띄운다.
        /// on을 사용하며, SituationInDialogue를 바꾼다.
        /// </summary>
        public void SetDeskTalk(bool on) => _state.SituationInDialogue = on;

        /// <summary>
        /// 책상 화면의 필드 글 상자에 떠 있는 줄을 대화 칸에 보이도록 넘긴다. 줄이 비어 있으면 대화 칸은 만남 내용을 그대로 보인다.
        /// line(원래 글)과 speaker(말하는 사람의 원래 이름, 주인공 줄이면 빈 글)를 사용하며, 대화 화면에 넘길 필드 줄을 바꾼다.
        /// </summary>
        public void SetDeskFieldLine(string line, string speaker, FieldConversation question = null) =>
            DialogueHost.SetFieldLine(line, speaker, question);

        /// <summary>
        /// 눈을 들여다보기 시작하거나 시선을 거둔다. 들여다보기 버튼이 부른다.
        /// 입력값은 없으며, MazeExplorer.ToggleGaze가 바꾸는 상태를 바꾼다.
        /// </summary>
        public void ToggleGaze() => Explorer.ToggleGaze();

        /// <summary>
        /// 손님 한 명의 데이터(대화/파편/결말/미로)를 불러오고 처음 상태로 되돌린다.
        /// c를 사용하며, 지금 손님과 손님별 설정, 파편 묶음의 활성 상태, 미로, 만남 전체를 바꾼다.
        /// </summary>
        public void LoadCase(ClientCase c)
        {
            if (c == null) return;
            Client.Load(c);
            if (_maze != null) Explorer.RebuildMaze(c, Application.isPlaying || _maze.Seed != c.MazeSeed);
            ResetAll();
        }

        /// <summary>
        /// 만남을 처음 상태로 되돌린다. 나눈 클래스를 차례로 되돌린 뒤 시선을 출발 칸으로 옮기고 만남 안내를 띄운다.
        /// 입력값은 없으며, 모드와 대화 진행, 상대 상태, 안내 문구, 파편, 층 회전, 시선 위치를 초기화하고 ResetCount를 하나 늘린다.
        /// </summary>
        public void ResetAll()
        {
            EncounterContext ctx = Ctx;
            _state.ResetCount++;
            _state.Mode = Mode.Talk;
            _state.InAbyss = false;
            _state.Reading = false;
            ctx.Ending.Reset();
            ctx.Dialogue.Reset();
            if (_core != null) _core.ResetState();
            ctx.Messages.Reset(ctx.Client.IntroText);
            // 문을 연 뒤의 장면과 깜빡임, 화면 회전, 벽 변화 연출을 멈추고 미로를 원래 각도로 복원한다.
            if (_doorFx != null) _doorFx.Stop();
            if (_blink != null) _blink.ResetState();
            // 파고드는 장면을 멈추고 첫째 깊이로 돌아간다.
            if (_dive != null) _dive.Stop();
            if (_maze != null) _maze.Depth = 0;
            // 시작 대화부터 다시 하고, 미로 스테이지의 계기와 단서, 조합, 열쇠, 문 질문을 지운다.
            _state.MazeStage = false;
            ctx.Triggers.Reset();
            ctx.Fragments.ForgetPicked();
            ctx.Inventory.Clear();
            ctx.Combine.Reset();
            ctx.Keys.Reset();
            ctx.Gates.Reset();
            ctx.Inquiry.Reset();
            // 먼지로 사라진 문 기록과 흩어지던 먼지를 지우고, 밀려남을 멈춘다.
            if (_maze != null) _maze.ClearDissolvedGates();
            ctx.StopBump();
            // 감정을 시작 감정으로, 동공을 처음 크기로 되돌린다.
            if (_eyeEmotion != null) _eyeEmotion.ResetLook(_activeCase, _eye);
            if (_movement != null) _movement.ResetSteps();
            if (_cursor != null) _cursor.Stretch = Vector2.zero;
            if (_person != null) _person.Dilation = 0.2f;
            // 파편과 무늬 벽, 숨은 벽, 기억의 자리, 퍼즐, 층 회전을 되돌리고 시선을 출발 칸으로 옮긴 뒤 안내를 띄운다.
            ctx.Fragments.UncollectAll();
            ctx.Explorer.ResetMazeLook();
            ctx.Fragments.ResetFlashbackFragments();
            ctx.Fragments.ResetPuzzles();
            ctx.Explorer.ResetPosition();
            ctx.Guide.ShowEncounterGuide(true);
        }
    }
}
