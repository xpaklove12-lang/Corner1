using System.Collections.Generic;

using UnityEngine.Localization;
using UnityEngine.Serialization;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 대화 흐름: 먼저 하는 말 → 대화 장면과 선택지 → 엔딩.
    /// 디렉터는 씬 연결과 Inspector 값을 갖고, 일을 나눠 맡은 클래스(EncounterContext)를 만들어 Update 순서와 다시 하기 순서만 정한다.
    /// Play 모드에서는 1~4로 대화를 고르고, R로 처음부터 한다.
    /// </summary>
    [ExecuteAlways]
    public class EyeMazeDirector : MonoBehaviour, IEncounterSetup, IDialogueHost
    {
        // 값은 씬과 프리팹에 저장된 모드 번호와 맞춘다.
        public enum Mode { Talk = 0, Ending = 2 }

        [Header("번역")]
        [SerializeField] private LocalizedString _backLabel = new LocalizedString();
        [SerializeField] private LocalizedString _lockedChoice = new LocalizedString();
        [SerializeField] private LocalizedString _already = new LocalizedString();
        [SerializeField] private LocalizedString _dilationUp = new LocalizedString();
        [SerializeField] private LocalizedString _dilationDown = new LocalizedString();
        [SerializeField] private LocalizedString _endingSituation = new LocalizedString();

        [Header("연결")]
        [SerializeField, FormerlySerializedAs("person")] private Person _person;
        [Tooltip("키 입력을 받을지. 필드 화면에 있을 땐 GameFlow가 끈다")]
        [SerializeField, FormerlySerializedAs("acceptInput")] private bool _acceptInput = true;
        [Tooltip("조건과 번역 문구가 연결된 플래그 정의")]
        [SerializeField, InspectorName("플래그 정의")] private FlagDefinitions _flagsCsv;

        [Header("상태")]
        [SerializeField] private EncounterState _state = new EncounterState();

        [Header("이야기")]
        [Tooltip("첫 노드가 아닐 때 맨 마지막에 보이는 공통 선택지. 고르면 첫 노드로 돌아간다")]
        [SerializeField] private LocalizedString _returnText = new LocalizedString();
        [Tooltip("공통 선택지를 고른 뒤 보이는 문구")]
        [SerializeField] private LocalizedString _returnMessage = new LocalizedString();
        [SerializeField, FormerlySerializedAs("introMessage"), TextArea(2, 4)] private string _introMessage = "";
        private string _idleSituation = "";
        [SerializeField] private LocalizedString _endingText = new LocalizedString();

        [Header("결말")]
        [Tooltip("이 손님의 결말들. 특정 선택지를 고르면 끝난다")]
        [SerializeField, FormerlySerializedAs("endings")] private List<EndingDef> _endings = new List<EndingDef>();
        [Tooltip("지금 진행 중인 엔딩 id")]
        [SerializeField, FormerlySerializedAs("currentEnding")] private string _currentEnding;

        [Header("상담 케이스")]
        [Tooltip("지금 불러온 손님")]
        [SerializeField, FormerlySerializedAs("activeCase")] private ClientCase _activeCase;

        // 일을 나눠 맡은 클래스들. 처음 쓸 때 만든다.
        private EncounterContext _ctx;

        private EncounterContext Ctx => _ctx ??= new EncounterContext(this, _state, ResetAll);
        // 대화 화면에 만남 상태를 넘기는 클래스. 에디트 모드 미리보기에서도 쓰므로 처음 쓸 때 만든다.
        private EncounterDialogueHost _dialogueHost;
        private EncounterDialogueHost DialogueHost => _dialogueHost ??= new EncounterDialogueHost(this);

        // 일을 나눠 맡은 클래스
        /// <summary>상황 판단</summary>
        public EncounterJudge Judge => Ctx.Judge;
        /// <summary>지금 손님과 손님별 문구</summary>
        public ClientSession Client => Ctx.Client;
        /// <summary>대화 칸 글</summary>
        public EncounterMessages Messages => Ctx.Messages;
        /// <summary>대화 장면과 선택지</summary>
        public DialogueRunner Dialogue => Ctx.Dialogue;
        /// <summary>만남 시작 안내</summary>
        public EncounterGuide Guide => Ctx.Guide;
        /// <summary>엔딩</summary>
        public AbyssEnding Ending => Ctx.Ending;

        // 씬 부품과 자주 보는 상태
        public Person Person => _person;
        public Mode CurrentMode => _state.Mode;
        public bool AcceptInput => _acceptInput;
        /// <summary>시작 대화의 반응을 다 보여 주고 다음 씬으로 넘어가기를 요청했는지</summary>
        public bool NextSceneRequested => _state.NextSceneRequested;
        /// <summary>상담을 처음부터 다시 시작한 횟수. 바뀌면 남아 있던 화면 연출을 지운다.</summary>
        public int ResetCount => _state.ResetCount;
        /// <summary>시작 대화의 장면 상황 글을 가운데 상황 창 대신 대화 칸에 한 줄로 띄울지</summary>
        public bool SituationInDialogue => _state.SituationInDialogue;

        // 대화 화면이 보는 상태와 고르기
        bool IDialogueHost.AcceptInput => _acceptInput;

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
        /// 선택지 끝의 구슬 아이콘을 칠한다. 단서 구슬이 없어 아이콘을 숨긴다.
        /// orb, flag를 사용하며, orb의 표시 여부를 바꾼다.
        /// </summary>
        void IDialogueHost.PaintOrb(KeyGraphic orb, string flag) => DialogueHost.PaintOrb(orb, flag);

        /// <summary>
        /// 대화 화면에서 고른 선택지를 대화 진행에 넘긴다.
        /// index를 사용하며, DialogueRunner.ChooseOption이 바꾸는 상태를 바꾼다.
        /// </summary>
        void IDialogueHost.ChooseOption(int index) => Dialogue.ChooseOption(index);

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
        bool IEncounterSetup.AcceptInput { get => _acceptInput; set => _acceptInput = value; }
        ClientCase IEncounterSetup.ActiveCase { get => _activeCase; set => _activeCase = value; }
        List<EndingDef> IEncounterSetup.Endings { get => _endings; set => _endings = value; }
        string IEncounterSetup.CurrentEnding { get => _currentEnding; set => _currentEnding = value; }
        LocalizedString IEncounterSetup.BackLabel => _backLabel;
        LocalizedString IEncounterSetup.LockedChoice => _lockedChoice;
        LocalizedString IEncounterSetup.Already => _already;
        LocalizedString IEncounterSetup.DilationUp => _dilationUp;
        LocalizedString IEncounterSetup.DilationDown => _dilationDown;
        internal LocalizedString EndingSituation => _endingSituation;
        string IEncounterSetup.ReturnText => (_returnText.IsEmpty ? "" : _returnText.GetLocalizedString());
        string IEncounterSetup.ReturnMessage => (_returnMessage.IsEmpty ? "" : _returnMessage.GetLocalizedString());
        string IEncounterSetup.IntroMessage { get => _introMessage; set => _introMessage = value; }
        string IEncounterSetup.IdleSituation { get => _idleSituation; set => _idleSituation = value; }
        string IEncounterSetup.EndingText => (_endingText.IsEmpty ? "" : _endingText.GetLocalizedString());

        void OnValidate()
        {
            Flags.LoadDefinitions(_flagsCsv);
        }

        void Start()
        {
            if (!Application.isPlaying) return;
            // 씬에 저장된 상담으로 시작해도 자기소개 전 이름 숨김이 켜지게 한다.
            Client.ResetNameHidden();
            // 씬에 저장된 상담은 LoadCase를 거치지 않으므로 인물 이름도 Play 시작 때 그 상담의 이름으로 맞춘다.
            if (_activeCase != null && _person != null) _person.DisplayName = _activeCase.PersonName;
        }

        void OnEnable()
        {
            Flags.Values = Client.FlagValue;
            Flags.LoadDefinitions(_flagsCsv);
        }

        void Update()
        {
            if (!Application.isPlaying) return;

            // 만남 중 장면이 바뀌면 그 장면의 상황 문구를 대화 기록에 남긴다. 대답 줄을 넘기는 중이면 다 넘긴 뒤에 남긴다.
            if (_acceptInput && _state.Mode == Mode.Talk && !Dialogue.IsReadingResponse) Dialogue.LogSituation();

            // 필드 화면이거나 대화 기록, 상황 창, 홀로그램 큰 창이 열려 있으면 입력을 받지 않는다.
            if (!_acceptInput || ModalInput.Blocks(Modal.Encounter))
            {
                _state.TypingPrev = Typewriter.AnyTyping;
                return;
            }
            Dialogue.ShowSituationInDialogue();
            Ctx.Input.Handle();
            _state.TypingPrev = Typewriter.AnyTyping;
        }

        // 바깥에서 바꾸는 상태

        /// <summary>
        /// 키 입력을 받을지 정한다. 필드 화면에 있거나 장면이 바뀌는 동안 GameFlow가 끈다.
        /// on을 사용하며, _acceptInput을 바꾼다.
        /// </summary>
        public void SetInputEnabled(bool on) => _acceptInput = on;

        /// <summary>
        /// 이 씬이 책상 화면을 쓰는지 알린다. 켜면 엔딩 뒤 대사를 엔딩 마지막 줄로 띄운다.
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
        public void SetDeskFieldLine(string line, string speaker) => DialogueHost.SetFieldLine(line, speaker);

        /// <summary>
        /// 손님 한 명의 데이터(대화와 결말)를 불러오고 처음 상태로 되돌린다.
        /// c를 사용하며, 지금 손님과 손님별 설정, 만남 전체를 바꾼다.
        /// </summary>
        public void LoadCase(ClientCase c)
        {
            if (c == null) return;
            Client.Load(c);
            ResetAll();
        }

        /// <summary>
        /// 만남을 처음 상태로 되돌린다. 나눈 클래스를 차례로 되돌린 뒤 만남 안내를 띄운다.
        /// 입력값은 없으며, 모드와 대화 진행, 상대 상태, 안내 문구를 초기화하고 ResetCount를 하나 늘린다.
        /// </summary>
        public void ResetAll()
        {
            EncounterContext ctx = Ctx;
            _state.ResetCount++;
            _state.Mode = Mode.Talk;
            ctx.Ending.Reset();
            ctx.Dialogue.Reset();
            ctx.Messages.Reset(ctx.Client.IntroText);
            if (_person != null) _person.Dilation = 0.2f;
            ctx.Guide.ShowEncounterGuide(true);
        }
    }
}
