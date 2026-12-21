using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

using Object = UnityEngine.Object;

namespace EyeMaze
{
    /// <summary>
    /// 필드 ↔ 만남(눈동자 미로) 흐름.
    /// 필드에서는 이동하고 Space / Enter로 말을 걸거나 살펴본다.
    /// 말을 걸면 그 사람에게 줌인한 뒤 암전되고 눈 화면으로 들어간다. 만남에서 Q는 자리 떠나기(진행 유지)다.
    /// 에디트 모드에서는 GameFlow 인스펙터의 버튼으로 필드 화면과 만남 화면을 오갈 수 있다.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public enum State { Field, ZoomIn, Encounter, ZoomOut, Dive, SceneOut, GameOver }

        [Header("연결")]
        [SerializeField, FormerlySerializedAs("cam")] private Camera _cam;
        [SerializeField, FormerlySerializedAs("director")] private EyeMazeDirector _director;
        [Tooltip("눈 화면의 기준 (눈 오브젝트)")]
        [SerializeField, FormerlySerializedAs("eyeAnchor")] private Transform _eyeAnchor;
        [Tooltip("지정하면 필드에서 걷는 대신 책상에 앉은 1인칭 화면에서 대상을 고른다. 비우면 필드를 쓴다")]
        [SerializeField] private DeskView _deskView;
        [Tooltip("화면을 어둡게 하며 다음 씬을 불러오는 컴포넌트")]
        [SerializeField] private SceneTransition _transition;

        [Header("시작")]
        [Tooltip("지정하면 Play를 시작하자마자 필드를 건너뛰고 이 사람과의 만남 화면으로 들어간다. 비우면 필드에서 시작한다")]
        [SerializeField] private Client _startEncounterNpc;
        // 시작 독백이 끝나면 상대가 저절로 들어오는 설정 추가
        [Tooltip("시작 독백이 끝나면 방에 들어오는 사람. 비우면 아무도 들어오지 않는다")]
        [SerializeField] private Client _arrivesAfterMonologue;
        [Tooltip("시작 독백이 끝나고 그 사람이 들어오기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _arriveDelaySeconds = 0.8f;
        // 상대가 들어오기 전에 문 열리는 소리를 낼 앞당김 시간 추가
        [Tooltip("그 사람이 들어오기 시작하기 몇 초 전에 문 열리는 소리를 낼지. 소리 파일에서 문이 다 열리는 순간까지의 길이로 맞춘다")]
        [SerializeField, Min(0f)] private float _doorSoundLeadSeconds = 0.56f;
        [Tooltip("지정하면 그 사람이 들어오기 전에 이 문 Animator의 상태를 한 번 재생하고, 정한 만큼 진행되면 들어온다. 문 소리는 문이 움직이기 시작할 때 낸다. 비우면 문 없이 들어온다")]
        [SerializeField] private Animator _arrivalDoor;
        [Tooltip("Bool을 켜면 재생되는 문 Animator 상태 이름. 이 상태의 진행도로 들어오고 나가는 때를 정한다")]
        [SerializeField] private string _arrivalDoorState = "OpenDoor";
        [Tooltip("문 애니메이션이 이만큼 진행되면 들어오기 시작한다 (0~1, 1이면 다 끝난 뒤)")]
        [SerializeField, Range(0f, 1f)] private float _arrivalDoorEnterAt = 1f;
        [Tooltip("문 Animator에서 켜면 문 애니메이션이 한 번 재생되는 Bool 파라미터 이름. 애니메이션이 시작되면 다시 끈다")]
        [SerializeField] private string _doorOpenBool = "OnCharIn";
        [Tooltip("켜면 엔딩 뒤 손님이 나갈 때(혼자 남은 시간의 '손님이 나간다'가 켜진 씬) 문 애니메이션을 재생하고, 문이 열리면 손님이 나간다")]
        [SerializeField] private bool _doorOpensOnLeave;
        [Tooltip("나갈 때 문 애니메이션이 이만큼 진행되면(문이 다 열리면) 손님이 나가기 시작한다 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _leaveDoorExitAt = 0.4f;

        [Header("다음 씬")]
        [Tooltip("앞 씬에서 눈으로 파고들어 이 씬으로 넘어오면, 시작 대화 없이 이 사람의 미로에서 바로 시작한다. 비우면 넘어와도 평소처럼 시작한다")]
        [SerializeField] private Client _mazeHandoffNpc;
        [Tooltip("이 id의 엔딩을 다 넘기면 돌아가지 않고 화면이 어두워지며 다음 씬을 불러온다. 비우면 엔딩 뒤 지금처럼 돌아간다")]
        [SerializeField] private string _nextSceneEnding;
        [Tooltip("앞 씬에서 어두운 화면 없이 밀려나듯 넘어왔을 때 첫 화면이 당겨진 채 흔들리다 자리 잡는 반동")]
        [SerializeField] private ArrivalKnockback _arrivalKnockback = new ArrivalKnockback();

        [Header("상담 실패")]
        [Tooltip("이 id의 엔딩을 다 넘기면 돌아가지 않고 상담을 실패로 적은 뒤 실패 씬으로 간다. 비우면 실패 엔딩이 없다")]
        [SerializeField] private string _failEnding = "fail";
        [Tooltip("실패 엔딩 뒤에 불러올 실패 씬 이름. 빌드 설정에 들어 있어야 한다. 비우면 실패 엔딩도 다른 엔딩처럼 돌아간다")]
        [SerializeField] private string _failScene;
        [Tooltip("실패 씬에서 상담 기록을 다 쓴 뒤 띄우는 게임오버 창. 실패한 씬에서 넘어왔을 때만 뜬다. 비우면 창 없이 넘어간다")]
        [SerializeField] private GameOverWindow _gameOver;

        // 엔딩 뒤 손님이 나가고 혼자 남아 상담 기록을 쓰는 설정 추가
        [Header("혼자 남은 시간")]
        [Tooltip("책상 화면에서 상담을 마친 엔딩 뒤 손님이 방을 나가고 혼자 남는다. 끄면 엔딩 뒤 손님이 그대로 앉아 있다")]
        [SerializeField] private bool _guestLeavesAfterEnding;
        [Tooltip("혼자 남은 시간에 상담 기록을 쓰는 홀로그램. 다 쓰면 다음 씬을 부르고, 다음 씬이 없으면 화면이 어두워지며 끝난다")]
        // 상담 기록 모니터 화면 클래스 이름을 MonitorUI로 바꿈
        [SerializeField] private MonitorUI _hologram;
        [Tooltip("기록을 다 써 저장하면 모니터를 닫지 않고 확대 화면을 그대로 둔 채 기록이 끝났다고 본다. 그 위로 어두워지는 일은 ReturnToTitle이 맡는다")]
        [SerializeField] private bool _keepMonitorWhenRecorded;
        [Tooltip("이 씬에서 쓰는 상담 기록은 언제나 실패 기록이다. 실패 뒤에만 오는 씬에서 켠다. 앞 씬을 거치지 않고 이 씬에서 바로 시작해도 실패 기록을 쓴다")]
        [SerializeField] private bool _recordAsFailed;

        [Header("상태")]
        [SerializeField, FormerlySerializedAs("state")] private State _state = State.Field;
        [SerializeField, FormerlySerializedAs("currentNpc")] private Client _currentNpc;

        [Header("카메라")]
        [SerializeField, FormerlySerializedAs("fieldCamSize")] private float _fieldCamSize = 4.5f;
        [Tooltip("눈 화면 카메라 크기 (눈이 대화 칸 위 빈자리에 들어가는 크기)")]
        [SerializeField, FormerlySerializedAs("eyeCamSize")] private float _eyeCamSize = 6.6f;
        [SerializeField, FormerlySerializedAs("eyeCamOffset")] private Vector2 _eyeCamOffset = new Vector2(0f, -2.1f);
        [Tooltip("문이 열리는 연출에서 문을 크게 비출 때의 카메라 크기 (orthographicSize)")]
        [SerializeField] private float _gateCloseUpSize = 2.4f;
        [SerializeField, FormerlySerializedAs("fieldBackground")] private Color _fieldBackground = Color.black;
        [SerializeField, FormerlySerializedAs("encounterBackground")] private Color _encounterBackground = Color.black;
        [SerializeField, FormerlySerializedAs("zoomInSize")] private float _zoomInSize = 1.1f;
        [SerializeField, FormerlySerializedAs("zoomDuration")] private float _zoomDuration = 0.7f;
        [SerializeField, FormerlySerializedAs("fadeSpeed")] private float _fadeSpeed = 3f;

        [Header("연출")]
        [SerializeField, FormerlySerializedAs("fade"), Range(0f, 1f)] private float _fade;

        // 필드 글 상자와 카메라 움직임
        [NonSerialized] private readonly FieldConversation _conversation = new FieldConversation();
        [NonSerialized] private FlowCamera _flowCamera;
        [NonSerialized] private float _timer;
        [NonSerialized] private float _fadeTarget;
        // 앞 씬에서 어두운 화면으로 넘어와 씬 전환의 시간에 맞춰 밝아지는 중인지
        [NonSerialized] private bool _arrivalFading;
        [NonSerialized] private bool _returnResolved;
        // 엔딩 뒤 돌아오자마자 이어서 시작할 상담과, 그 상담을 처음 만남으로 열지
        [NonSerialized] private ClientCase _continueCase;
        [NonSerialized] private bool _continuing;
        // 첫 프레임에 이어받은 미로로 들어가야 하는지. 디렉터의 Start가 시선을 시작 칸에 놓은 뒤에 들어가려고 미룬다.
        [NonSerialized] private bool _mazeHandoffPending;
        // 엔딩 뒤에 다음 씬으로 넘어가는 중인지. 이때는 불러온 씬에서 미로를 이어받지 않는다.
        [NonSerialized] private bool _leavingAfterEnding;
        // 혼자 남은 시간의 기록을 다 써서 다음 씬 없이 화면이 어두워지며 끝났는지 표시 추가
        [NonSerialized] private bool _recordEnded;
        // 시작 독백이 끝난 뒤 들어올 사람을 기다린 시간과 들어왔는지 표시 추가
        [NonSerialized] private float _arriveTimer;
        [NonSerialized] private bool _arrived;
        [NonSerialized] private bool _resumeDeskTalk;
        [NonSerialized] private bool _waitingForChip;
        // 문 열리는 소리를 냈는지 표시 추가
        [NonSerialized] private bool _doorSounded;
        // 들어오기 전 문 애니메이션이 재생 중인지
        [NonSerialized] private bool _doorOpening;
        // 문이 열리기를 기다렸다가 나갈 손님
        [NonSerialized] private Client _leavingThroughDoor;
        // 지금 문 애니메이션이 한 번이라도 재생 상태에 들어갔는지
        [NonSerialized] private bool _doorSeenPlaying;
        // 눈 속으로 빨려 들어가는 연출의 진행도 (0~1)
        [NonSerialized] private float _diveProgress;
        // 지난 프레임에 책상 화면을 보였는지. 다음 씬으로 어두워지는 동안 이 값을 그대로 둔다.
        [NonSerialized] private bool _deskShownBeforeLeave;
        // 이 씬에 들어올 때의 플래그와 상담 기록. 다시 하기를 고르면 이 상태로 되돌린다.
        [NonSerialized] private HashSet<string> _entryFlags;
        [NonSerialized] private HologramRecords.State _entryRecords;

        public State CurrentState { get => _state; set => _state = value; }
        public Camera Cam => _cam;
        public EyeMazeDirector Director => _director;
        public Client CurrentNpc => _currentNpc;
        /// <summary>필드 글 상자의 대화</summary>
        public FieldConversation Conversation => _conversation;
        public float Fade => _fade;
        /// <summary>앞 씬에서 밀려나듯 넘어온 첫 화면을 덮는 번쩍임. 알파가 덮는 정도다</summary>
        public Color ArrivalCover => _arrivalKnockback.Cover;
        /// <summary>혼자 남은 시간의 기록을 다 쓰고 다음 씬 없이 끝나, 화면이 어두워지는 중이거나 다 어두워졌는지</summary>
        public bool RecordEnded => _recordEnded;
        public FieldInteractable Nearest { get; private set; }
        public bool UsesDeskView => _deskView != null;

        private FlowCamera FlowCam => _flowCamera ??= new FlowCamera(_cam);

        private Vector3 EyeCamPos => _eyeAnchor != null ? _eyeAnchor.position + (Vector3)_eyeCamOffset : Vector3.zero;

        // 상담 기록 홀로그램이 보일 때와 큰 창을 열 수 있는 때 추가
        /// <summary>책상 방이 화면에 보여 홀로그램을 보일 때인지 (눈 속 미로 화면에서는 false)</summary>
        public bool HologramShown => _deskView != null && (_state == State.Field || DeskTalk || _state == State.Dive || _state == State.SceneOut);

        /// <summary>모니터 상담 호출로 다른 씬에 넘어갈 수 있는지. 필드 상태이고 기록이 끝나 떠나는 중이 아닐 때다</summary>
        public bool CanLeaveByCall => _state == State.Field && !_recordEnded && !_leavingAfterEnding;

        /// <summary>홀로그램 큰 창을 열 수 있는 때인지. 거짓말 순간, 눈으로 들어가는 중, 화면 전환, 시작 독백, 손님이 나가는 중에는 false</summary>
        public bool HologramCanOpen => _deskView != null && !_recordEnded && !OpeningMonologue.IsPlaying && _fade < 0.5f
                                       && _leavingThroughDoor == null && !_deskView.GuestLeaving
                                       && (_state == State.Field || (DeskTalk && !_director.Dialogue.AtMazeEntry));

        // 홀로그램이 대화 칸이 떠 있는 동안 반투명해지도록 대화 칸 표시 여부 추가
        /// <summary>책상 방에서 대화 칸(상담 대화나 필드 글 상자)이 떠 있는지</summary>
        public bool DialogueBoxShown => DeskTalk || (_deskView != null && _conversation.Showing);

        /// <summary>책상 화면에서 미로에 들어가기 전의 시작 대화 중인지</summary>
        private bool DeskTalk => _deskView != null && _director != null && !_director.MazeStage && _state == State.Encounter;

        /// <summary>책상 화면의 필드에서 글 상자 줄이 떠 있어 그 줄을 상담 대화 칸에 보이는 중인지</summary>
        public bool DeskFieldTalk => _deskView != null && _director != null && _state == State.Field && _conversation.Showing;

        private Vector3 FieldCamTarget
        {
            get
            {
                // 책상 화면이 없으면 원점을 비춘다.
                return _deskView != null ? _deskView.transform.position : Vector3.zero;
            }
        }

        void Start()
        {
            if (!Application.isPlaying) return;
            _entryFlags = Flags.Snapshot();
            _entryRecords = HologramRecords.Snapshot();
            if (_director != null) _director.SetInputEnabled(_state == State.Encounter);
            if (_director != null) _director.UseDeskView(_deskView != null);
            if (_state == State.Field) FlowCam.Place(FieldCamTarget, _fieldCamSize);
            // 앞 씬에서 눈으로 파고들어 넘어왔으면 어두운 화면에서 첫 프레임을 기다렸다가 미로로 들어간다.
            bool resumeDesk = SceneTransition.ReturningToDesk;
            bool arrived = SceneTransition.ConsumeArrival(out bool handoff);
            // 앞 씬에서 밀려나듯 넘어왔으면 어둠 없이 첫 화면이 반동하며 시작한다.
            if (SceneTransition.ArrivedKnockedBack) _arrivalKnockback.Begin();
            if (handoff && _mazeHandoffNpc != null)
            {
                _mazeHandoffPending = true;
                _fade = 1f;
                return;
            }
            // 앞 씬에서 어두운 화면으로 넘어왔으면 어둠에서 밝아지며 시작한다.
            if (arrived)
            {
                _fade = 1f;
                _arrivalFading = true;
            }
            if (resumeDesk && _arrivesAfterMonologue != null)
            {
                _arrived = true;
                _resumeDeskTalk = true;
                _arrivesAfterMonologue.Present = true;
                _arrivesAfterMonologue.Met = true;
                _arrivesAfterMonologue.Resolved = true;
                return;
            }
            // 시험용으로 지정한 사람이 있으면 필드 없이 그 사람의 만남 화면에서 시작한다.
            if (_startEncounterNpc != null)
            {
                _currentNpc = _startEncounterNpc;
                EnterEncounterNow();
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            // 책상 화면의 시작 대화에서는 상황 글을 대화 칸에 띄우고, 주인공의 생각이 떠 있는 동안 손님 그림을 어둡게 한다.
            if (_mazeHandoffPending)
            {
                _mazeHandoffPending = false;
                EnterHandoffMaze();
            }
            // 눈으로 파고드는 동안에도 책상 화면이 보이므로 대화 칸을 책상 대화 모양으로 둠
            if (_director != null) _director.SetDeskTalk(DeskTalk || _state == State.Dive || DeskFieldTalk);
            // 책상 화면의 필드 글 상자 줄은 상담 대화와 같은 대화 칸에 보인다.
            if (_director != null) _director.SetDeskFieldLine(DeskFieldTalk ? _conversation.Line : "", _conversation.Speaker,
                DeskFieldTalk && _conversation.Choosing ? _conversation : null);
            if (_deskView != null)
            {
                _deskView.UpdateThought(DeskTalk && _director.Judge.ShowingPlayerThought, dt);
                if (DeskTalk) _deskView.ShowExpression(_director.Dialogue.Expression);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DaltonJump.Target == DaltonStep.Greeting && _arrivesAfterMonologue != null)
            {
                DaltonJump.Clear();
                OpeningMonologue.SkipImmediate();
            }
#endif
            if (OpeningMonologue.IsPlaying)
            {
                // 시작 독백 중에는 다른 입력을 받지 않는다. 독백이 어둠을 맡았으므로 독백 뒤에는 원래 속도로 밝아진다.
                _arrivalFading = false;
                return;
            }
            // 시작 독백이 끝나면 정해 둔 사람을 들어오게 하는 처리 추가
            TickArrival(dt);
            if (_waitingForChip && _conversation.AtLastLine)
            {
                _waitingForChip = false;
                SceneManager.LoadSceneAsync("DaltonMedicine", LoadSceneMode.Additive);
            }
            TickLeaveDoor();
            // 기록을 다 써서 끝났으면 입력을 받지 않고 화면을 어둡게 하는 처리 추가
            if (_recordEnded)
            {
                _fade = Mathf.MoveTowards(_fade, 1f, dt / _transition.FadeSeconds);
                return;
            }

            bool interact = false;
            bool leave = false;
            // 대화 기록 창이 열려 있으면 키 입력을 처리하지 않는다.
            // 파편 요약 패널이나 상황 창이 열려 있어도 키 입력을 처리하지 않는다.
            // 호출 홀로그램이 열려 있으면 칸을 클릭해서만 고른다. 상담 기록 홀로그램 큰 창이 열려 있을 때도 막는다.
            // 대화 칸을 내린 동안에는 글 넘기기와 상호작용을 받지 않음
            bool blocked = ModalInput.Blocks(Modal.Encounter | Modal.Call) || DialogueHide.IsHidden;
            Keyboard kb = blocked ? null : Keyboard.current;
            Gamepad pad = blocked ? null : Gamepad.current;
            // 선택지를 고른 그 누름은 대답 첫 줄을 넘기거나 다 보여 주는 데 쓰지 않는다.
            bool justChose = _state == State.Encounter && _director != null && _director.Dialogue.ResponseJustBegan;
            if (kb != null)
            {
                // 상호작용과 대사 넘기기는 Space로 한다. 만남 화면의 Space는 엔딩 대사, 선택지 결과 줄 넘기기, 파편 읽기에서만 넘기기로 쓴다.
                bool endingLines = !justChose && _state == State.Encounter && _director != null && (_director.CurrentMode == EyeMazeDirector.Mode.Ending || _director.Dialogue.IsReadingResponse);
                bool readingLines = _state == State.Encounter && _director != null && _director.Judge.IsReading;
                bool spaceAdvance = kb.spaceKey.wasPressedThisFrame && (_state == State.Field || endingLines);
                // 상담실 대화 칸이 떠 있으면 Enter는 내리기에만 씀
                bool enter = kb.enterKey.wasPressedThisFrame && !justChose && !DialogueHide.OwnsEnter;
                interact = enter || spaceAdvance;
                leave = kb.qKey.wasPressedThisFrame;
                bool skip = kb.xKey.wasPressedThisFrame || enter || spaceAdvance
                            || (readingLines && kb.spaceKey.wasPressedThisFrame);
                if (skip && Typewriter.AnyTyping) { Typewriter.SkipAll(); interact = false; }
            }
            if (pad != null)
            {
                if (_state == State.Field && pad.buttonSouth.wasPressedThisFrame) interact = true;
                // 선택지 결과 줄은 패드 아래 버튼으로도 넘긴다.
                if (_state == State.Encounter && _director != null && _director.Dialogue.IsReadingResponse && !justChose && pad.buttonSouth.wasPressedThisFrame) interact = true;
                if (pad.buttonEast.wasPressedThisFrame) leave = true;
                // 글이 찍히는 중의 패드 A는 키보드처럼 글을 다 보여 주는 데만 쓴다.
                if (pad.buttonSouth.wasPressedThisFrame && !justChose && Typewriter.AnyTyping) { Typewriter.SkipAll(); interact = false; }
            }
            // 마우스 클릭은 찍히는 글을 다 보여 주고, 다 찍힌 글 상자, 엔딩 줄, 대답 줄은 넘김
            if (!blocked && AdvanceClick.PressedThisFrame())
            {
                if (Typewriter.AnyTyping) { Typewriter.SkipAll(); interact = false; }
                else if (_state == State.Field && _conversation.Showing) interact = true;
                else if (_state == State.Encounter && _director != null && !justChose
                         && (_director.CurrentMode == EyeMazeDirector.Mode.Ending || _director.Dialogue.IsReadingResponse)) interact = true;
            }
            // 회상 방을 없애며 회상 중 패드 글 넘기기와 Q 막기를 지움

            // 줌이나 씬 전환 같은 다른 연출이 어둠을 맡으면 그 뒤에는 원래 속도로 밝아진다.
            if (_state != State.Field && _state != State.Encounter) _arrivalFading = false;

            switch (_state)
            {
                case State.Field:
                    if (_director != null && _director.AcceptInput) _director.SetInputEnabled(false);
                    if (_resumeDeskTalk)
                    {
                        Nearest = null;
                        if (_fade <= 0f) ResumeDeskTalk();
                    }
                    else if (_conversation.Showing)
                    {
                        Nearest = null;
                        if (_conversation.Choosing)
                        {
                            if (kb != null && !DialogueHide.IsHidden)
                            {
                                if (kb.digit1Key.wasPressedThisFrame) _conversation.Choose(0);
                                else if (kb.digit2Key.wasPressedThisFrame) _conversation.Choose(1);
                            }
                        }
                        else if (interact)
                        {
                            // 필드 글 상자의 줄을 넘기는 순간 넘김 소리를 낸다.
                            GameSound.Play(SoundCue.Advance);
                            _conversation.Advance();
                        }
                    }
                    else if (ModalInput.Blocks(Modal.Call))
                    {
                        Nearest = null;
                    }
                    else if (_deskView != null)
                    {
                        // 손님이 막 자리에 앉았으면 바로 시작 대화로 들어간다.
                        Client seated = _deskView.TakeSeatedGuest();
                        if (seated != null)
                        {
                            Nearest = null;
                            BeginEncounter(seated);
                            break;
                        }
                        // 손님이 다 나가 방이 비면 혼자 남은 시간을 시작하는 처리 추가
                        Client left = _deskView.TakeLeftGuest();
                        if (left != null) BeginAloneTime(left);
                        // 책상 화면에서는 걷지 않고, 마우스로 가리킨 대상이나 지금 쓸 수 있는 대상을 고른다.
                        Nearest = _deskView.Pick(out bool clicked);
                        // 다른 창이 입력을 막는 동안에는 마우스 클릭으로 책상 대상을 고르지 않는 조건 추가
                        if ((interact || (clicked && !blocked)) && Nearest != null) Nearest.Interact(this);
                    }
                    // 책상 화면이 없는 씬에서는 고를 대상이 없다.
                    else Nearest = null;
                    // 상담 기록 모니터가 확대 중이면 카메라를 모니터에 맡긴다.
                    if (!MonitorUI.IsOpen) FlowCam.Follow(FieldCamTarget, _fieldCamSize, dt);
                    break;

                case State.ZoomIn:
                    _timer += dt / Mathf.Max(0.05f, _zoomDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_timer));
                    if (_currentNpc != null) FlowCam.ZoomToward(_currentNpc.transform.position, _zoomInSize, e);
                    _fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, _timer));
                    if (_timer >= 1f) { _fade = 1f; EnterEncounterNow(); }
                    break;

                case State.Encounter:
                    _fade = Mathf.MoveTowards(_fade, _fadeTarget, FadeSpeed() * dt);
                    if (_director != null && _director.NextSceneRequested)
                    {
                        BeginNextScene();
                        break;
                    }
                    if (_director != null) FlowCam.FollowGateReveal(EyeCamPos, _eyeCamSize, _gateCloseUpSize, _director.Gates.RevealZoom, _director.Gates.RevealTarget);
                    if (DeskTalk)
                    {
                        // 책상 화면의 시작 대화. 거짓말 순간에는 주변이 어두워지며 얼굴로 천천히 다가가고, Space를 기다린다.
                        bool lie = _director.Dialogue.AtMazeEntry && !Typewriter.AnyTyping;
                        _deskView.UpdateLieMoment(lie, dt);
                        FlowCam.FollowDeskTalk(_deskView, dt);
                        if (lie && interact)
                        {
                            BeginDive();
                            break;
                        }
                    }
                    if (_director != null)
                    {
                        // 엔딩 줄이나 대답 줄을 넘기는 순간 넘김 소리를 낸다.
                        if (interact && (_director.CurrentMode == EyeMazeDirector.Mode.Ending || _director.Dialogue.IsReadingResponse)) GameSound.Play(SoundCue.Advance);
                        if (_director.CurrentMode == EyeMazeDirector.Mode.Ending && interact)
                        {
                            if (_director.Ending.HeartFinished) FinishEnding();
                            else _director.Ending.NextHeartLine();
                        }
                        else if (_director.Dialogue.IsReadingResponse && interact) _director.Dialogue.NextResponseLine();
                        // 시작 대화 중 Q는 바로 나간다. 미로 스테이지에서는 자리를 뜰 수 없다.
                        else if (_director.CurrentMode == EyeMazeDirector.Mode.Talk && !_director.MazeStage && leave) LeaveTalk();
                    }
                    break;

                case State.ZoomOut:
                    _fade = Mathf.MoveTowards(_fade, 1f, _fadeSpeed * dt);
                    if (_fade >= 1f) ReturnToFieldNow();
                    break;

                case State.Dive:
                    _timer += dt / Mathf.Max(0.05f, _zoomDuration);
                    float d = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_timer));
                    FlowCam.ZoomToward(_deskView.GuestEyePosition, _deskView.DiveSize, d);
                    _diveProgress = d;
                    _fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, _timer));
                    if (_timer >= 1f) FinishDive();
                    break;

                case State.SceneOut:
                    // 씬 전환 컴포넌트가 어둡게 한 정도를 화면 전환 그림에 그대로 쓴다.
                    _fade = _transition.Fade;
                    break;
            }

            if (_state == State.Field) _fade = Mathf.MoveTowards(_fade, _fadeTarget, FadeSpeed() * dt);
        }

        /// <summary>상담실이 밝아지면 돌아온 손님의 대본에서 후속 장면을 찾아 화자별 대화를 한 번 연다.</summary>
        private void ResumeDeskTalk()
        {
            _resumeDeskTalk = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DaltonJump.Target >= DaltonStep.Mix)
            {
                SceneManager.LoadSceneAsync("DaltonMedicine", LoadSceneMode.Additive);
                return;
            }
#endif
            DialogueScript script = FindCase(_arrivesAfterMonologue)?.Script;
            DialogueScript.Node scene = script?.FindTrigger("iris:desk");
            if (scene == null) return;

            List<string> speakers = scene.SituationLines.ConvertAll(line =>
                script.IsThought(line) ? DialogueScript.PlayerSpeaker : scene.Speaker);
            _conversation.ShowLines(speakers, null, scene.SituationLines, null);
            _waitingForChip = true;
        }

        /// <summary>주입 뒤 작별 인사를 마친 달튼을 퇴장시켜 책상 화면이 퇴장 완료를 알리게 한다.</summary>
        internal void EndDaltonTreatment() => _arrivesAfterMonologue.Present = false;

        /// <summary>
        /// 필드와 만남 화면에서 어두운 정도가 목표로 움직이는 속도(초당)를 정한다. 앞 씬에서 넘어와 밝아지는 동안은 씬 전환의 시간에 맞춰 천천히 밝아진다.
        /// _arrivalFading, _fade, _fadeTarget, _transition의 시간, _fadeSpeed를 사용하며, 다 밝아졌거나 다시 어두워지기 시작하면 _arrivalFading을 끈다.
        /// </summary>
        private float FadeSpeed()
        {
            if (_arrivalFading && (_fade <= 0f || _fadeTarget > 0f)) _arrivalFading = false;
            return _arrivalFading ? 1f / _transition.FadeSeconds : _fadeSpeed;
        }

        // 모니터 확대가 계산 전에 책상 카메라 자리를 잡는 입구 추가
        /// <summary>
        /// 책상 화면 카메라를 지금 바로 템플릿 자리에 놓는다. 이번 프레임의 필드 따라가기로 밀린 자리를 되돌릴 때 쓴다.
        /// _deskView의 카메라 템플릿과 시선 이동 거리를 사용하며, 카메라 자리와 설정을 바꾼다.
        /// </summary>
        public void SnapDeskCamera()
        {
            if (_deskView == null) return;
            FlowCam.SetDeskView(_deskView.ViewCamera, _deskView.ViewRendererIndex, _deskView.ViewCameraOffset);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || _deskView == null) return;
            // 책상 화면이 보이는 동안만 원근 카메라를 쓰고, 독백, 눈 화면, 미로, 줌 연출에서는 원래 카메라로 돌린다.
            // 독백의 검은 화면이 걷히기 시작하면 책상 화면이 비쳐 보이므로 그때부터 원근 카메라를 쓴다.
            // 눈 속으로 빨려 들어가는 동안에도 원근 카메라로 다가가고, 화면이 다 어두워져 미로로 넘어갈 때 원래 카메라로 돌린다.
            // 미로 전 대화에서 실패해 게임오버 창이 뜬 동안에도 책상 화면을 그대로 보인다.
            bool deskGameOver = _state == State.GameOver && _director != null && !_director.MazeStage;
            bool deskShown = (_state == State.Field || DeskTalk || _state == State.Dive || deskGameOver) && (!OpeningMonologue.IsPlaying || OpeningMonologue.IsFinishing);
            // 다음 씬으로 어두워지는 동안에는 떠나기 직전의 화면을 그대로 두어, 카메라가 원래 시점으로 튀지 않게 한다.
            if (_state == State.SceneOut) deskShown = _deskShownBeforeLeave;
            _deskShownBeforeLeave = deskShown;
            FlowCam.SetDeskView(deskShown ? _deskView.ViewCamera : null, _deskView.ViewRendererIndex, _deskView.ViewCameraOffset);
            if (deskShown && _state == State.Dive)
                FlowCam.DiveDeskView(_deskView.GuestEyePosition, _deskView.DiveSize / Mathf.Max(0.01f, _fieldCamSize), _diveProgress);
            // 책상 화면 카메라는 매 프레임 템플릿으로 다시 맞춰지므로 반동을 그 위에 얹는다.
            _arrivalKnockback.Apply(deskShown ? _cam : null, Time.deltaTime);
        }

        /// <summary>
        /// 앞 씬에서 이어받은 사람의 상담을 불러와 시작 대화 없이 미로 스테이지로 바로 들어간다.
        /// _mazeHandoffNpc와 눈 화면 카메라 설정을 사용하며, 흐름 상태, 지금 상대, 디렉터 상담과 모드, 카메라, 암전 목표를 바꾼다.
        /// </summary>
        private void EnterHandoffMaze()
        {
            _currentNpc = _mazeHandoffNpc;
            _currentNpc.Present = true;
            _currentNpc.Met = true;
            _state = State.Encounter;
            _director.SetInputEnabled(true);
            _director.LoadCase(FindCase(_currentNpc));
            _director.Explorer.StartMazeNow();
            FlowCam.Place(EyeCamPos, _eyeCamSize);
            FlowCam.SetBackground(_encounterBackground);
            _fade = 1f;
            _fadeTarget = 0f;
        }

        /// <summary>
        /// 대화나 엔딩이 다음 씬을 요청하면 입력을 막고 씬 전환 컴포넌트에 다음 씬을 부르게 한다. 엔딩 뒤가 아니면 다음 씬에서 미로로 바로 들어간다.
        /// _leavingAfterEnding과 _fade를 사용하며, 흐름 상태와 디렉터 입력, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void BeginNextScene()
        {
            _state = State.SceneOut;
            _director.SetInputEnabled(false);
            _transition.Begin(_fade, !_leavingAfterEnding);
        }

        // 혼자 남은 시간 시작과 끝 메서드 추가
        /// <summary>
        /// 손님이 나가 방이 비면 혼자 남은 시간을 시작한다. 그 손님의 상담에 혼자 남은 독백이 있으면 필드 글 상자로 한 줄씩 보인 뒤 시작한다.
        /// left(방금 나간 손님)와 그 상담의 독백을 사용하며, 글 상자 상태를 바꾸거나 기록 기다리기를 시작한다.
        /// </summary>
        private void BeginAloneTime(Client left)
        {
            if (_hologram != null && _hologram.TryBeginDaltonRecord(left)) return;
            ClientCase leftCase = FindCase(left);
            string alone = leftCase != null ? leftCase.AloneLines : null;
            if (string.IsNullOrEmpty(alone))
            {
                WaitForRecord(left);
                return;
            }
            // 독백을 다 넘겨야 기록을 기다리므로, 독백 중의 Space가 기록 안내를 띄우지 않는다.
            _conversation.Show(null, null, new List<string>(alone.Split('\n')),() => WaitForRecord(left));
        }

        /// <summary>
        /// 혼자 남아 상담 기록을 기다리기 시작한다. 기록을 다 쓰면 첫 상담의 작성자를 열거나 FinishAloneTime을 부른다.
        /// left(방금 나간 손님), _hologram, _recordAsFailed를 사용하며, 홀로그램의 혼자 남은 시간 상태와 이번 상담 칸의 실패 표시를 바꾼다. 홀로그램이 없으면 바로 끝낸다.
        /// </summary>
        private void WaitForRecord(Client left)
        {
            // 실패 뒤에만 오는 씬이면 이제 열릴 상담 칸을 실패로 적어, 앞 씬을 거치지 않아도 실패 기록을 쓰게 한다.
            if (_recordAsFailed && _hologram != null)
            {
                HologramProfile profile = _hologram.ProfileOf(left);
                HologramRecords.MarkFailed(profile, HologramRecords.Consulted(profile));
            }
            if (_hologram != null && _hologram.HasFollowUp(left))
            {
                CounselRetry.Forget();
                _hologram.BeginAloneTime(left, _hologram.ShowAuthor, stayWhenRecorded: true);
                return;
            }
            // 실패한 씬에서 넘어온 실패 씬이면 기록을 다 쓰는 대로 모니터를 닫아 게임오버 창으로 잇는다.
            // 기록 뒤 모니터를 그대로 두는 씬이면 다 쓰는 대로 닫지 않고 기록 끝을 알린다.
            bool failRetry = _gameOver != null && CounselRetry.HasScene;
            if (_hologram != null) _hologram.BeginAloneTime(left, FinishAloneTime, failRetry, _keepMonitorWhenRecorded);
            else FinishAloneTime();
        }

        /// <summary>호출한 담당자가 도착하면 복도 발소리를 내고 빈 상담실에서 입실 안내 대사를 연다.</summary>
        public void AnnounceVisitor()
        {
            GameSound.Play(SoundCue.FootstepsOutside);
            _conversation.Show(null, null, new List<string> { Strings.Get("notes.outside") }, InviteVisitor);
        }

        /// <summary>발소리 안내를 넘기면 금속 문을 두드리는 소리를 내고 입실 대사를 필드에 표시한다.</summary>
        private void InviteVisitor()
        {
            GameSound.Play(SoundCue.MetalTap);
            _conversation.Show(null, null, new List<string> { Strings.Get("notes.arrived"), Strings.Get("notes.allow") }, null);
        }

        /// <summary>
        /// 모니터 상담 호출로 다른 씬에 넘어가기 시작한다. 엔진 소리를 잦아들게 하고 화면을 어둡게 하며 sceneName 씬을 부른다.
        /// sceneName과 _fade를 사용하며, 흐름 상태와 씬 전환 상태를 바꾼다. 필드 상태가 아니면 아무것도 하지 않는다.
        /// </summary>
        public void BeginCallScene(string sceneName)
        {
            if (!CanLeaveByCall) return;
            GameSound.StopLoop(SoundLoop.RoomEngine, _transition.FadeSeconds);
            _state = State.SceneOut;
            _transition.BeginLoad(sceneName, _fade, false);
        }

        /// <summary>
        /// 혼자 남은 시간의 기록을 다 쓰면 다음으로 넘어간다. 다음 씬이 있으면 그 씬을 부르고, 없으면 화면이 어두워지며 끝난다.
        /// 다음 씬으로 이어지는 엔딩(_nextSceneEnding)을 정해 두었으면 그 엔딩으로 끝났을 때만 다음 씬을 부른다.
        /// 다음 씬이 정해져 있는지, _nextSceneEnding, 디렉터의 지금 엔딩을 사용하며, _leavingAfterEnding과 흐름 상태, 또는 _recordEnded를 바꾼다.
        /// </summary>
        private void FinishAloneTime()
        {
            // 실패한 씬에서 넘어온 실패 씬이면 기록을 다 쓴 뒤 게임오버 창으로 다시 할지 묻는다.
            if (_gameOver != null && CounselRetry.HasScene)
            {
                ShowGameOver();
                return;
            }
            ContinueAfterRecord();
        }

        /// <summary>
        /// 기록을 다 쓴 뒤 다음으로 넘어간다. 다음 씬이 있으면 그 씬을 부르고, 없으면 화면이 어두워지며 끝난다.
        /// 다음 씬이 정해져 있는지, _nextSceneEnding, 디렉터의 지금 엔딩을 사용하며, _leavingAfterEnding과 흐름 상태, 또는 _recordEnded를 바꾼다.
        /// </summary>
        private void ContinueAfterRecord()
        {
            // 화면이 어두워지는 시간 동안 엔진 소리를 잦아들게 한다.
            GameSound.StopLoop(SoundLoop.RoomEngine, _transition.FadeSeconds);
            EndingDef ending = _director != null ? _director.Ending.CurrentEnding : null;
            bool endingMatches = string.IsNullOrEmpty(_nextSceneEnding) || (ending != null && ending.Id == _nextSceneEnding);
            if (_transition.HasNextScene && endingMatches)
            {
                _leavingAfterEnding = true;
                BeginNextScene();
                return;
            }
            _recordEnded = true;
            Nearest = null;
        }

        /// <summary>
        /// 엔딩 대사를 다 넘긴 뒤 돌아간다. 이 엔딩 뒤에 이어지는 상담이 있으면 돌아온 자리에서 그 상담을 바로 시작하도록 표시한다.
        /// 다음 씬으로 이어지는 엔딩(_nextSceneEnding)이면 돌아가지 않고 다음 씬을 부르기 시작한다. 엔딩 뒤 손님이 나가게 해 두었으면 돌아가서 기록을 쓴 뒤 부른다.
        /// 디렉터의 지금 상담과 엔딩, 다음 씬이 정해져 있는지, _nextSceneEnding, _guestLeavesAfterEnding을 사용하며, _continueCase, _leavingAfterEnding, 흐름 상태를 바꾼다.
        /// </summary>
        private void FinishEnding()
        {
            ClientCase current = _director.Client.ActiveCase;
            EndingDef ending = _director.Ending.CurrentEnding;
            if (ending != null && !string.IsNullOrEmpty(_failEnding) && ending.Id == _failEnding && !string.IsNullOrEmpty(_failScene))
            {
                ProceedAfterFail();
                return;
            }
            // 엔딩 뒤 손님이 나가면 기록을 쓴 뒤 다음 씬을 부르므로 여기서 바로 부르지 않는 조건 추가
            bool leaves = _deskView != null && _guestLeavesAfterEnding;
            if (!leaves && ending != null && _transition.HasNextScene && !string.IsNullOrEmpty(_nextSceneEnding) && ending.Id == _nextSceneEnding)
            {
                _leavingAfterEnding = true;
                BeginNextScene();
                return;
            }
            _continueCase = current != null && ending != null ? current.ContinueAfter(ending.Id) : null;
            BeginReturn(_continueCase == null);
        }

        /// <summary>
        /// 실패 씬에서 기록을 다 쓴 뒤 입력을 막고 게임오버 창을 띄운다.
        /// _gameOver를 사용하며, 흐름 상태와 디렉터 입력을 바꾼다.
        /// </summary>
        private void ShowGameOver()
        {
            _state = State.GameOver;
            if (_director != null) _director.SetInputEnabled(false);
            _gameOver.Open(RetryCounsel);
        }

        /// <summary>
        /// 실패가 난 씬에 들어올 때의 플래그와 상담 기록으로 되돌리고, 그 씬을 처음부터 다시 부른다.
        /// CounselRetry가 기억한 씬과 상태, _fade를 사용하며, 플래그, 상담 기록, 흐름 상태, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void RetryCounsel()
        {
            GameSound.StopLoop(SoundLoop.RoomEngine, _transition.FadeSeconds);
            string scene = CounselRetry.Restore(out bool enterMaze);
            _state = State.SceneOut;
            _transition.BeginLoad(scene, _fade, enterMaze);
        }

        /// <summary>
        /// 실패 엔딩 뒤 이번 상담을 실패로 기록하고, 이 씬과 들어올 때의 상태를 기억한 뒤 실패 씬을 부른다. 실패 씬이 없으면 화면이 어두워지며 끝난다.
        /// 지금 상대의 기록 정보와 마친 상담 수, _entryFlags, _entryRecords, _failScene, _fade를 사용하며, 상담 기록의 실패 칸, 기억한 실패 씬, 흐름 상태, 씬 전환 상태를 바꾼다.
        /// </summary>
        private void ProceedAfterFail()
        {
            HologramProfile profile = _hologram != null ? _hologram.ProfileOf(_currentNpc) : null;
            // 실패 씬에서 손님이 나가면 이번 상담 칸이 열리므로 그 칸을 실패로 적는다.
            HologramRecords.MarkFailed(profile, HologramRecords.Consulted(profile));
            _director.SetInputEnabled(false);
            if (string.IsNullOrEmpty(_failScene))
            {
                _recordEnded = true;
                _state = State.Field;
                return;
            }
            CounselRetry.Remember(SceneManager.GetActiveScene().name, SceneTransition.ArrivedIntoMaze, _entryFlags, _entryRecords);
            _state = State.SceneOut;
            _transition.BeginLoad(_failScene, _fade, false);
        }

        // 시작 독백 뒤 상대가 들어오는 메서드 추가
        /// <summary>
        /// 시작 독백이 끝나고 쉬는 시간이 지나면 정해 둔 사람을 방에 들어오게 한다.
        /// 문이 없으면 들어오기 _doorSoundLeadSeconds 전에 문 열리는 소리를 한 번 낸다. 문이 있으면 문 Animator의 Bool을 켜 문 애니메이션을 재생하고 소리를 낸 뒤, _arrivalDoorEnterAt만큼 진행되면 들어오게 한다.
        /// dt와 입장 설정으로 도착을 처리한다. 이미 자리에 있는 손님은 독백이 끝나자마자 대화를 시작한다.
        /// </summary>
        private void TickArrival(float dt)
        {
            if (_arrived || _arrivesAfterMonologue == null) return;
            if (_arrivesAfterMonologue.Present && _deskView != null)
            {
                _arrived = true;
                BeginEncounter(_arrivesAfterMonologue);
                return;
            }
            if (_doorOpening)
            {
                if (DoorProgress() < _arrivalDoorEnterAt) return;
                _doorOpening = false;
                _arrived = true;
                _arrivesAfterMonologue.Present = true;
                return;
            }
            _arriveTimer += dt;
            // 문이 다 열리는 순간이 들어오기 시작하는 순간과 맞도록 문 소리를 앞당겨 내는 처리 추가
            if (_arrivalDoor == null && !_doorSounded && _arriveTimer >= _arriveDelaySeconds - _doorSoundLeadSeconds)
            {
                _doorSounded = true;
                GameSound.Play(SoundCue.DoorOpen);
            }
            if (_arriveTimer < _arriveDelaySeconds) return;
            if (_arrivalDoor != null)
            {
                // 문을 한 번 재생하고, 문이 움직이기 시작할 때 소리를 낸다.
                _doorOpening = true;
                StartDoor();
                return;
            }
            _arrived = true;
            _arrivesAfterMonologue.Present = true;
        }

        /// <summary>
        /// 문 Animator의 Bool을 켜 문 애니메이션을 한 번 시작하고 문 소리를 낸다.
        /// _arrivalDoor와 _doorOpenBool을 사용하며, _doorSeenPlaying을 지운다.
        /// </summary>
        private void StartDoor()
        {
            _doorSeenPlaying = false;
            _arrivalDoor.SetBool(_doorOpenBool, true);
            GameSound.Play(SoundCue.DoorOpen);
        }

        /// <summary>
        /// 시작한 문 애니메이션의 진행도를 구한다. 문 상태에 들어가면 Bool을 다시 꺼 애니메이션이 끝나면 닫힌 상태로 돌아가게 한다.
        /// _arrivalDoor, _arrivalDoorState, _doorOpenBool을 사용하며, 시작 전 0, 재생 중 진행도, 끝난 뒤 1을 반환하고 _doorSeenPlaying을 바꾼다.
        /// </summary>
        private float DoorProgress()
        {
            AnimatorStateInfo door = _arrivalDoor.GetCurrentAnimatorStateInfo(0);
            if (door.IsName(_arrivalDoorState))
            {
                _doorSeenPlaying = true;
                _arrivalDoor.SetBool(_doorOpenBool, false);
                return door.normalizedTime;
            }
            return _doorSeenPlaying ? 1f : 0f;
        }

        /// <summary>
        /// 엔딩 뒤 나갈 손님이 문이 열리기를 기다리는 중이면, 문이 _leaveDoorExitAt만큼 열렸을 때 나가게 한다.
        /// _leavingThroughDoor와 문 진행도를 사용하며, 그 손님의 Present를 끄고 _leavingThroughDoor를 지운다.
        /// </summary>
        private void TickLeaveDoor()
        {
            if (_leavingThroughDoor == null || DoorProgress() < _leaveDoorExitAt) return;
            _leavingThroughDoor.Present = false;
            _leavingThroughDoor = null;
        }

        /// <summary>
        /// 대화 중 자리를 뜬다.
        /// 입력값은 없으며, 화면 상태를 바꾼다.
        /// </summary>
        private void LeaveTalk()
        {
            // 부담감을 없애며 휴식 신호를 쉬어 주기로 기록하던 것을 지움
            BeginReturn(false);
        }

        // 화면 전환

        /// <summary>
        /// 사람의 눈 속으로 들어가기 시작한다. Play 모드에서는 줌인 연출을 거치고, 에디트 모드에서는 바로 들어간다.
        /// npc를 사용하며, 현재 상대와 흐름 상태를 바꾼다.
        /// </summary>
        public void BeginEncounter(Client npc)
        {
            if (_state != State.Field) return;
            _currentNpc = npc;
            _conversation.Close();
            // 책상 화면에서는 눈으로 줌인하지 않고 그 자리에서 시작 대화를 연다.
            if (!Application.isPlaying || _deskView != null) { EnterEncounterNow(Application.isPlaying); return; }
            _state = State.ZoomIn;
            _timer = 0f;
            FlowCam.BeginZoom(_fieldCamSize);
        }

        /// <summary>
        /// 바로 만남 화면으로 바꾼다. 에디트 모드 버튼과 줌인 끝에서 쓴다.
        /// 현재 상대와 easeDeskCamera(책상 화면 대화 자리로 카메라를 부드럽게 옮길지)를 사용하며, 카메라와 디렉터, 상담 케이스, 안내 문구를 바꾼다.
        /// </summary>
        public void EnterEncounterNow(bool easeDeskCamera = false)
        {
            _state = State.Encounter;
            if (_director != null)
            {
                // Update 맨 앞에서 알린 값은 만남 전 상태라, 같은 프레임의 대화 화면이 책상 대화로 보도록 바로 다시 알린다.
                _director.SetDeskTalk(DeskTalk);
                _director.SetInputEnabled(true);
                if (_director.CurrentMode == EyeMazeDirector.Mode.Gaze) _director.Explorer.ExitGaze("");
            }
            // 이 사람의 상담 케이스를 불러온다. 이미 이 사람의 상담(이어지는 상담 포함)을 불러왔으면 진행 상황을 유지한다.
            if (_director != null && _currentNpc != null)
            {
                ClientCase active = _director.Client.ActiveCase;
                ClientCase c = FindCase(_currentNpc);
                if (c != null && (active == null || active.Npc != _currentNpc)) _director.LoadCase(c);
            }
            // 책상 화면의 시작 대화는 책상 앞에서, 그 밖에는 눈 화면에서 한다.
            // 책상 화면에서 손님이 앉아 넘어올 때는 바로 옮기지 않고 대화 중 따라가기로 부드럽게 옮긴다.
            if (DeskTalk)
            {
                if (!easeDeskCamera) FlowCam.Place(_deskView.TalkCamPosition, _deskView.TalkCamSize);
            }
            else
            {
                FlowCam.Place(EyeCamPos, _eyeCamSize);
                FlowCam.SetBackground(_encounterBackground);
            }
            // 엔딩 뒤 이어지는 상담은 처음 만남처럼 그 상담의 먼저 하는 말로 시작한다.
            bool first = _continuing || _currentNpc == null || !_currentNpc.Met;
            _continuing = false;
            if (_currentNpc != null && Application.isPlaying) _currentNpc.Met = true;
            if (_director != null && Application.isPlaying) _director.Guide.ShowEncounterGuide(first);
            _fadeTarget = 0f;
        }

        /// <summary>
        /// 거짓말 순간에 Space를 눌러 손님 그림의 눈으로 줌인하기 시작한다.
        /// 지금 카메라 위치와 크기를 사용하며, 흐름 상태를 Dive로 바꾸고 디렉터 입력을 막는다.
        /// </summary>
        private void BeginDive()
        {
            _state = State.Dive;
            _timer = 0f;
            _diveProgress = 0f;
            FlowCam.BeginZoom(_fieldCamSize);
            if (_director != null) _director.SetInputEnabled(false);
            // 방 소리를 담은 눈 속으로 들어가는 소리를 내고, 깔린 엔진과 공기 소리는 짧게 줄여 그 소리에 넘겨준다.
            GameSound.Play(SoundCue.Dive);
            GameSound.StopLoop(SoundLoop.RoomEngine, GameSound.DiveRoomHandoffSeconds);
            GameSound.StopLoop(SoundLoop.RoomAir, GameSound.DiveRoomHandoffSeconds);
        }

        /// <summary>
        /// 눈으로의 줌인이 끝나면 거짓말 반응을 넘겨 미로 스테이지를 시작하고 눈 화면으로 바꾼다.
        /// 디렉터와 눈 화면 카메라 설정을 사용하며, 흐름 상태, 카메라, 어둠 연출, 암전 목표를 바꾼다.
        /// </summary>
        private void FinishDive()
        {
            _state = State.Encounter;
            _deskView.UpdateLieMoment(false, 0f);
            if (_director != null)
            {
                _director.SetInputEnabled(true);
                _director.Dialogue.NextResponseLine();
                // 다음 씬으로 넘어가는 거짓말이면 어두운 화면 그대로 다음 씬을 불러온다.
                if (_director.NextSceneRequested)
                {
                    _fade = 1f;
                    BeginNextScene();
                    return;
                }
            }
            FlowCam.Place(EyeCamPos, _eyeCamSize);
            FlowCam.SetBackground(_encounterBackground);
            _fade = 1f;
            _fadeTarget = 0f;
        }

        /// <summary>
        /// 필드의 사람에 해당하는 상담 케이스를 찾는다. 한 사람에게 상담이 여럿이면 순서(order)가 가장 앞선 상담을 고른다.
        /// npc를 사용하며, 찾은 ClientCase 또는 null을 반환한다.
        /// </summary>
        public static ClientCase FindCase(Client npc)
        {
            if (npc == null) return null;
            ClientCase best = null;
            foreach (ClientCase c in FindObjectsByType<ClientCase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.Npc == npc && (best == null || c.Order < best.Order)) best = c;
            return best;
        }

        /// <summary>
        /// 필드로 돌아가기 시작한다. Play 모드에서는 암전 연출을 거친다.
        /// resolved(상담이 끝났는지)를 사용하며, 흐름 상태와 디렉터 입력을 바꾼다.
        /// </summary>
        public void BeginReturn(bool resolved)
        {
            if (_state != State.Encounter) return;
            _returnResolved = resolved;
            // 책상 화면의 시작 대화에서 자리를 뜨면 같은 방이므로 암전 없이 돌아간다.
            if (!Application.isPlaying || DeskTalk) { ReturnToFieldNow(); return; }
            _state = State.ZoomOut;
            _fadeTarget = 1f;
            if (_director != null) _director.SetInputEnabled(false);
        }

        /// <summary>
        /// 바로 필드 화면으로 바꾼다. 에디트 모드 버튼과 줌아웃 끝에서 쓴다.
        /// 상담이 끝났으면 상대를 해결 상태로 바꾸고, 책상 화면이 아니면 결말 뒤 대사를 필드 글 상자로 띄운다.
        /// </summary>
        public void ReturnToFieldNow()
        {
            _state = State.Field;
            if (_director != null)
            {
                _director.SetInputEnabled(false);
                if (_director.CurrentMode == EyeMazeDirector.Mode.Gaze) _director.Explorer.ExitGaze("");
            }
            FlowCam.Place(FieldCamTarget, _fieldCamSize);
            FlowCam.SetBackground(_fieldBackground);
            // 거짓말 순간에 자리를 떠도 어두워진 주변이 남지 않게 한다.
            if (_deskView != null) _deskView.UpdateLieMoment(false, 0f);
            _fadeTarget = 0f;
            // 엔딩 뒤 이어지는 상담이 있으면 결말 뒤 대사 없이 같은 사람과 그 상담을 바로 시작한다.
            if (_continueCase != null && _currentNpc != null && Application.isPlaying)
            {
                ClientCase next = _continueCase;
                _continueCase = null;
                _returnResolved = false;
                if (_director != null) _director.LoadCase(next);
                _continuing = true;
                BeginEncounter(_currentNpc);
                return;
            }
            _continueCase = null;
            if (_returnResolved && _currentNpc != null)
            {
                _currentNpc.Resolved = true;
                // 엔딩 뒤 손님이 방을 나가게 하는 처리 추가
                if (_deskView != null && _guestLeavesAfterEnding)
                {
                    // 문을 쓰면 문을 먼저 열고, 문이 열린 뒤에 손님이 나간다.
                    if (_arrivalDoor != null && _doorOpensOnLeave && Application.isPlaying)
                    {
                        _leavingThroughDoor = _currentNpc;
                        StartDoor();
                    }
                    else _currentNpc.Present = false;
                }
            }
            // 부담감을 없애며 쉬어 주고 돌아왔을 때 내담자의 리액션을 보여 주던 것을 지움
            _returnResolved = false;
        }

    }
}
