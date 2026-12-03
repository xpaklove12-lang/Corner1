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
        public enum State { Field, ZoomIn, Encounter, ZoomOut, Dive, SceneOut }

        // 앞 씬이 눈으로 파고들며 이 씬을 불렀는지. 씬을 불러오기 직전에 켜고, 불러온 씬의 Start에서 읽고 끈다.
        private static bool _enterMazeOnLoad;
        // 앞 씬이 어두운 화면으로 이 씬을 불렀는지. 불러온 씬은 어둠에서 밝아지며 시작한다.
        private static bool _fadeInOnLoad;

        [Header("연결")]
        [SerializeField, FormerlySerializedAs("cam")] private Camera _cam;
        [SerializeField, FormerlySerializedAs("room")] private FieldRoom _room;
        [SerializeField, FormerlySerializedAs("player")] private FieldPlayer _player;
        [SerializeField, FormerlySerializedAs("director")] private EyeMazeDirector _director;
        [Tooltip("눈 화면의 기준 (눈 오브젝트)")]
        [SerializeField, FormerlySerializedAs("eyeAnchor")] private Transform _eyeAnchor;
        [Tooltip("지정하면 필드에서 걷는 대신 책상에 앉은 1인칭 화면에서 대상을 고른다. 비우면 필드를 쓴다")]
        [SerializeField] private DeskView _deskView;

        [Header("시작")]
        [Tooltip("지정하면 Play를 시작하자마자 필드를 건너뛰고 이 사람과의 만남 화면으로 들어간다. 비우면 필드에서 시작한다")]
        [SerializeField] private FieldNPC _startEncounterNpc;
        // 시작 독백이 끝나면 상대가 저절로 들어오는 설정 추가
        [Tooltip("시작 독백이 끝나면 방에 들어오는 사람. 비우면 아무도 들어오지 않는다")]
        [SerializeField] private FieldNPC _arrivesAfterMonologue;
        [Tooltip("시작 독백이 끝나고 그 사람이 들어오기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _arriveDelaySeconds = 0.8f;

        [Header("다음 씬")]
        [Tooltip("대화에서 goto가 @next인 선택지의 반응을 다 넘기면 불러올 씬 이름. 빌드 설정에 들어 있어야 한다")]
        [SerializeField] private string _nextScene;
        [Tooltip("다음 씬으로 넘어가기 전에 화면이 완전히 어두워지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _nextSceneFadeSeconds = 1.5f;
        [Tooltip("앞 씬에서 눈으로 파고들어 이 씬으로 넘어오면, 시작 대화 없이 이 사람의 미로에서 바로 시작한다. 비우면 넘어와도 평소처럼 시작한다")]
        [SerializeField] private FieldNPC _mazeHandoffNpc;
        [Tooltip("이 id의 엔딩을 다 넘기면 돌아가지 않고 화면이 어두워지며 다음 씬을 불러온다. 비우면 엔딩 뒤 지금처럼 돌아간다")]
        [SerializeField] private string _nextSceneEnding;

        // 엔딩 뒤 손님이 나가고 혼자 남아 상담 기록을 쓰는 설정 추가
        [Header("혼자 남은 시간")]
        [Tooltip("책상 화면에서 상담을 마친 엔딩 뒤 손님이 방을 나가고 혼자 남는다. 끄면 엔딩 뒤 손님이 그대로 앉아 있다")]
        [SerializeField] private bool _guestLeavesAfterEnding;
        [Tooltip("혼자 남은 시간에 상담 기록을 쓰는 홀로그램. 다 쓰면 다음 씬을 부르고, 다음 씬이 없으면 화면이 어두워지며 끝난다")]
        [SerializeField] private HologramUI _hologram;

        [Header("상태")]
        [SerializeField, FormerlySerializedAs("state")] private State _state = State.Field;
        [SerializeField, FormerlySerializedAs("currentNpc")] private FieldNPC _currentNpc;
        [SerializeField, FormerlySerializedAs("fieldText"), TextArea(2, 4)] private string _fieldText;
        [SerializeField, FormerlySerializedAs("showingText")] private bool _showingText;

        [Header("카메라")]
        [SerializeField, FormerlySerializedAs("fieldCamSize")] private float _fieldCamSize = 4.5f;
        [SerializeField, FormerlySerializedAs("followAmount"), Range(0f, 1f)] private float _followAmount = 0.25f;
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

        [Header("대화 상자")]
        [Tooltip("지금 텍스트 상자에 보여줄 초상화 (없으면 글만)")]
        [SerializeField, FormerlySerializedAs("fieldPortrait")] private Sprite _fieldPortrait;

        [NonSerialized] private float _timer;
        [NonSerialized] private float _fadeTarget;
        [NonSerialized] private Vector3 _zoomFrom;
        [NonSerialized] private float _zoomFromSize;
        [NonSerialized] private bool _returnResolved;
        [NonSerialized] private List<string> _convLines;
        [NonSerialized] private string _convSpeaker;
        [NonSerialized] private List<string> _convSpeakers;
        [NonSerialized] private List<Sprite> _convPortraits;
        [NonSerialized] private int _convIndex;
        [NonSerialized] private Action _convDone;
        // 문이 열리는 연출로 카메라를 눈 화면 자리에서 옮겼는지
        [NonSerialized] private bool _gateCamMoved;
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

        public State CurrentState { get => _state; set => _state = value; }
        public Camera Cam => _cam;
        public FieldPlayer Player => _player;
        public EyeMazeDirector Director => _director;
        public FieldNPC CurrentNpc => _currentNpc;
        public string FieldText => _fieldText;
        public bool ShowingText => _showingText;
        public Sprite FieldPortrait => _fieldPortrait;
        public float Fade => _fade;
        public FieldInteractable Nearest { get; private set; }
        public bool UsesDeskView => _deskView != null;

        private Vector3 EyeCamPos => _eyeAnchor != null ? _eyeAnchor.position + (Vector3)_eyeCamOffset : Vector3.zero;

        // 상담 기록 홀로그램이 보일 때와 큰 창을 열 수 있는 때 추가
        /// <summary>책상 방이 화면에 보여 홀로그램을 보일 때인지 (눈 속 미로 화면에서는 false)</summary>
        public bool HologramShown => _deskView != null && (_state == State.Field || DeskTalk || _state == State.Dive || _state == State.SceneOut);

        /// <summary>홀로그램 큰 창을 열 수 있는 때인지. 거짓말 순간, 눈으로 들어가는 중, 화면 전환, 시작 독백 중에는 false</summary>
        public bool HologramCanOpen => _deskView != null && !_recordEnded && !OpeningMonologue.IsPlaying && _fade < 0.5f
                                       && (_state == State.Field || (DeskTalk && !_director.AtMazeEntry));

        // 홀로그램이 대화 칸이 떠 있는 동안 반투명해지도록 대화 칸 표시 여부 추가
        /// <summary>책상 방에서 대화 칸(상담 대화나 필드 글 상자)이 떠 있는지</summary>
        public bool DialogueBoxShown => DeskTalk || (_deskView != null && _showingText);

        /// <summary>책상 화면에서 미로에 들어가기 전의 시작 대화 중인지</summary>
        private bool DeskTalk => _deskView != null && _director != null && !_director.MazeStage && _state == State.Encounter;

        private Vector3 FieldCamTarget
        {
            get
            {
                if (_deskView != null) return _deskView.transform.position;
                Vector2 c = _room != null ? (Vector2)_room.transform.position : Vector2.zero;
                Vector2 p = _player != null ? _player.Position : c;
                return Vector2.Lerp(c, p, _followAmount);
            }
        }

        void Start()
        {
            if (!Application.isPlaying) return;
            if (_director != null) _director.AcceptInput = _state == State.Encounter;
            if (_director != null) _director.AfterLineInEnding = _deskView != null;
            if (_state == State.Field) PlaceCamera(FieldCamTarget, _fieldCamSize);
            // 앞 씬에서 눈으로 파고들어 넘어왔으면 어두운 화면에서 첫 프레임을 기다렸다가 미로로 들어간다.
            bool handoff = _enterMazeOnLoad;
            _enterMazeOnLoad = false;
            bool arrived = _fadeInOnLoad;
            _fadeInOnLoad = false;
            if (handoff && _mazeHandoffNpc != null)
            {
                _mazeHandoffPending = true;
                _fade = 1f;
                return;
            }
            // 앞 씬에서 어두운 화면으로 넘어왔으면 어둠에서 밝아지며 시작한다.
            if (arrived) _fade = 1f;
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
            if (_director != null) _director.SituationInDialogue = DeskTalk;
            // 책상 화면에서는 손님이 눈앞에 있으므로, 걸어 들어올 때부터 눈으로 파고들 때까지 얼굴 칸을 숨긴다.
            if (_director != null) _director.ClientFaceHidden = _deskView != null && !_director.MazeStage;
            if (_deskView != null) _deskView.UpdateThought(DeskTalk && _director.ShowingPlayerThought, dt);
            if (OpeningMonologue.IsPlaying)
            {
                // 시작 독백 중에는 아무것도 움직이지 않는다.
                if (_player != null) _player.Stop();
                return;
            }
            // 시작 독백이 끝나면 정해 둔 사람을 들어오게 하는 처리 추가
            TickArrival(dt);
            // 기록을 다 써서 끝났으면 입력을 받지 않고 화면을 어둡게 하는 처리 추가
            if (_recordEnded)
            {
                _fade = Mathf.MoveTowards(_fade, 1f, dt / _nextSceneFadeSeconds);
                return;
            }

            bool interact = false;
            bool leave = false;
            Vector2 move = Vector2.zero;
            // 대화 기록 창이 열려 있으면 키 입력을 처리하지 않는다.
            // 파편 요약 패널이나 상황 창이 열려 있어도 키 입력을 처리하지 않는다.
            // 호출 홀로그램이 열려 있으면 칸을 클릭해서만 고른다. 상담 기록 홀로그램 큰 창이 열려 있을 때도 막는다.
            bool blocked = DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput || CallHologram.BlocksInput || HologramUI.BlocksInput;
            Keyboard kb = blocked ? null : Keyboard.current;
            Gamepad pad = blocked ? null : Gamepad.current;
            if (kb != null)
            {
                // 상호작용과 대사 넘기기는 Space로 한다. 만남 화면의 Space는 엔딩 대사, 선택지 결과 줄 넘기기, 파편 읽기에서만 넘기기로 쓴다.
                bool endingLines = _state == State.Encounter && _director != null && (_director.CurrentMode == EyeMazeDirector.Mode.Ending || _director.IsReadingResponse);
                bool readingLines = _state == State.Encounter && _director != null && _director.IsReading;
                bool spaceAdvance = kb.spaceKey.wasPressedThisFrame && (_state == State.Field || endingLines);
                interact = kb.enterKey.wasPressedThisFrame || spaceAdvance;
                leave = kb.qKey.wasPressedThisFrame;
                bool skip = kb.xKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || spaceAdvance
                            || (readingLines && kb.spaceKey.wasPressedThisFrame);
                if (skip && Typewriter.AnyTyping) { Typewriter.SkipAll(); interact = false; }
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            }
            if (pad != null)
            {
                Vector2 s = pad.leftStick.ReadValue();
                if (s.sqrMagnitude > 0.04f) move += s;
                if (_state == State.Field && pad.buttonSouth.wasPressedThisFrame) interact = true;
                // 선택지 결과 줄은 패드 아래 버튼으로도 넘긴다.
                if (_state == State.Encounter && _director != null && _director.IsReadingResponse && pad.buttonSouth.wasPressedThisFrame) interact = true;
                if (pad.buttonEast.wasPressedThisFrame) leave = true;
            }
            // 회상 방을 없애며 회상 중 패드 글 넘기기와 Q 막기를 지움

            switch (_state)
            {
                case State.Field:
                    if (_director != null && _director.AcceptInput) _director.AcceptInput = false;
                    if (_showingText)
                    {
                        Nearest = null;
                        if (interact) AdvanceText();
                    }
                    else if (CallHologram.BlocksInput)
                    {
                        Nearest = null;
                    }
                    else if (FieldCutscene.IsPlaying)
                    {
                        // 컷신 중에는 움직이지 않고 지켜본다.
                        Nearest = null;
                        if (_player != null) _player.Stop();
                    }
                    else if (_deskView != null)
                    {
                        // 손님이 막 자리에 앉았으면 바로 시작 대화로 들어간다.
                        FieldNPC seated = _deskView.TakeSeatedGuest();
                        if (seated != null)
                        {
                            Nearest = null;
                            BeginEncounter(seated);
                            break;
                        }
                        // 손님이 다 나가 방이 비면 혼자 남은 시간을 시작하는 처리 추가
                        FieldNPC left = _deskView.TakeLeftGuest();
                        if (left != null) BeginAloneTime(left);
                        // 책상 화면에서는 걷지 않고, 마우스로 가리킨 대상이나 지금 쓸 수 있는 대상을 고른다.
                        Nearest = _deskView.Pick(out bool clicked);
                        // 다른 창이 입력을 막는 동안에는 마우스 클릭으로 책상 대상을 고르지 않는 조건 추가
                        if ((interact || (clicked && !blocked)) && Nearest != null) Nearest.Interact(this);
                    }
                    else
                    {
                        if (_player != null) _player.Steer(move, dt);
                        Nearest = FindNearest();
                        if (interact && Nearest != null) Nearest.Interact(this);
                    }
                    // 상담 기록 모니터가 확대 중이면 카메라를 모니터에 맡기는 조건 추가
                    if (_cam != null && !HologramUI.IsOpen)
                    {
                        Vector3 t = FieldCamTarget;
                        Vector3 cp = Vector3.Lerp(_cam.transform.position, new Vector3(t.x, t.y, _cam.transform.position.z), 1f - Mathf.Exp(-6f * dt));
                        _cam.transform.position = cp;
                        _cam.orthographicSize = _fieldCamSize;
                    }
                    break;

                case State.ZoomIn:
                    _timer += dt / Mathf.Max(0.05f, _zoomDuration);
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_timer));
                    if (_cam != null && _currentNpc != null)
                    {
                        Vector3 target = _currentNpc.transform.position;
                        _cam.transform.position = Vector3.Lerp(_zoomFrom, new Vector3(target.x, target.y, _zoomFrom.z), e);
                        _cam.orthographicSize = Mathf.Lerp(_zoomFromSize, _zoomInSize, e);
                    }
                    _fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, _timer));
                    if (_timer >= 1f) { _fade = 1f; EnterEncounterNow(); }
                    break;

                case State.Encounter:
                    _fade = Mathf.MoveTowards(_fade, _fadeTarget, _fadeSpeed * dt);
                    if (_director != null && _director.NextSceneRequested)
                    {
                        BeginNextScene();
                        break;
                    }
                    UpdateGateRevealCamera();
                    if (DeskTalk)
                    {
                        // 책상 화면의 시작 대화. 거짓말 순간에는 주변이 어두워지며 얼굴로 천천히 다가가고, Space를 기다린다.
                        bool lie = _director.AtMazeEntry && !Typewriter.AnyTyping;
                        _deskView.UpdateLieMoment(lie, dt);
                        FollowDeskTalkCamera(dt);
                        if (lie && interact)
                        {
                            BeginDive();
                            break;
                        }
                    }
                    if (_director != null)
                    {
                        if (_director.CurrentMode == EyeMazeDirector.Mode.Ending && interact)
                        {
                            if (_director.HeartFinished) FinishEnding();
                            else _director.NextHeartLine();
                        }
                        else if (_director.IsReadingResponse && interact) _director.NextResponseLine();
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
                    if (_cam != null)
                    {
                        Vector3 eye = _deskView.GuestEyePosition;
                        _cam.transform.position = Vector3.Lerp(_zoomFrom, new Vector3(eye.x, eye.y, _zoomFrom.z), d);
                        _cam.orthographicSize = Mathf.Lerp(_zoomFromSize, _deskView.DiveSize, d);
                    }
                    _fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, _timer));
                    if (_timer >= 1f) FinishDive();
                    break;

                case State.SceneOut:
                    _fade = Mathf.MoveTowards(_fade, 1f, dt / _nextSceneFadeSeconds);
                    if (_fade >= 1f)
                    {
                        _enterMazeOnLoad = !_leavingAfterEnding;
                        _fadeInOnLoad = true;
                        SceneManager.LoadScene(_nextScene);
                    }
                    break;
            }

            if (_state == State.Field) _fade = Mathf.MoveTowards(_fade, _fadeTarget, _fadeSpeed * dt);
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
            _director.AcceptInput = true;
            _director.LoadCase(FindCase(_currentNpc));
            _director.StartMazeNow();
            PlaceCamera(EyeCamPos, _eyeCamSize);
            if (_cam != null) _cam.backgroundColor = _encounterBackground;
            _fade = 1f;
            _fadeTarget = 0f;
        }

        /// <summary>
        /// 대화나 엔딩이 다음 씬을 요청하면 입력을 막고 화면을 어둡게 하기 시작한다. 다 어두워지면 SceneOut 상태에서 씬을 불러온다.
        /// 입력값은 없으며, 흐름 상태와 디렉터 입력을 바꾼다.
        /// </summary>
        private void BeginNextScene()
        {
            _state = State.SceneOut;
            _director.AcceptInput = false;
        }

        // 혼자 남은 시간 시작과 끝 메서드 추가
        /// <summary>
        /// 손님이 나가 방이 비면 혼자 남은 시간을 시작한다. 홀로그램이 그 손님의 상담 기록을 다 쓰면 FinishAloneTime을 부른다.
        /// left(방금 나간 손님)와 _hologram을 사용하며, 홀로그램의 혼자 남은 시간 상태를 바꾼다. 홀로그램이 없으면 바로 끝낸다.
        /// </summary>
        private void BeginAloneTime(FieldNPC left)
        {
            if (_hologram != null) _hologram.BeginAloneTime(left, FinishAloneTime);
            else FinishAloneTime();
        }

        /// <summary>
        /// 혼자 남은 시간의 기록을 다 쓰면 다음으로 넘어간다. 다음 씬이 있으면 그 씬을 부르고, 없으면 화면이 어두워지며 끝난다.
        /// 다음 씬으로 이어지는 엔딩(_nextSceneEnding)을 정해 두었으면 그 엔딩으로 끝났을 때만 다음 씬을 부른다.
        /// _nextScene, _nextSceneEnding, 디렉터의 지금 엔딩을 사용하며, _leavingAfterEnding과 흐름 상태, 또는 _recordEnded를 바꾼다.
        /// </summary>
        private void FinishAloneTime()
        {
            EndingDef ending = _director != null ? _director.CurrentEnding : null;
            bool endingMatches = string.IsNullOrEmpty(_nextSceneEnding) || (ending != null && ending.Id == _nextSceneEnding);
            if (!string.IsNullOrEmpty(_nextScene) && endingMatches)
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
        /// 디렉터의 지금 상담과 엔딩, _nextScene, _nextSceneEnding, _guestLeavesAfterEnding을 사용하며, _continueCase, _leavingAfterEnding, 흐름 상태를 바꾼다.
        /// </summary>
        private void FinishEnding()
        {
            ClientCase current = _director.ActiveCase;
            EndingDef ending = _director.CurrentEnding;
            // 엔딩 뒤 손님이 나가면 기록을 쓴 뒤 다음 씬을 부르므로 여기서 바로 부르지 않는 조건 추가
            bool leaves = _deskView != null && _guestLeavesAfterEnding;
            if (!leaves && ending != null && !string.IsNullOrEmpty(_nextScene) && !string.IsNullOrEmpty(_nextSceneEnding) && ending.Id == _nextSceneEnding)
            {
                _leavingAfterEnding = true;
                BeginNextScene();
                return;
            }
            _continueCase = current != null && ending != null ? current.ContinueAfter(ending.Id) : null;
            BeginReturn(_continueCase == null);
        }

        // 시작 독백 뒤 상대가 들어오는 메서드 추가
        /// <summary>
        /// 시작 독백이 끝나고 쉬는 시간이 지나면 정해 둔 사람을 방에 들어오게 한다.
        /// dt, _arrivesAfterMonologue, _arriveDelaySeconds를 사용하며, 들어오면 그 사람의 Present를 켜고 _arrived를 켠다.
        /// </summary>
        private void TickArrival(float dt)
        {
            if (_arrived || _arrivesAfterMonologue == null) return;
            _arriveTimer += dt;
            if (_arriveTimer < _arriveDelaySeconds) return;
            _arrived = true;
            _arrivesAfterMonologue.Present = true;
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

        // 필드 글 상자

        /// <summary>
        /// 여러 줄 대화를 연다. Space로 한 줄씩 넘기고, 마지막 줄 다음 Space에서 닫히며 done이 불린다.
        /// speaker, portrait, lines, done을 사용하며, 글 상자 상태와 초상화를 바꾸고 플레이어를 멈춘다.
        /// </summary>
        public void ShowConversation(string speaker, Sprite portrait, List<string> lines, Action done)
        {
            _convLines = lines != null && lines.Count > 0 ? lines : new List<string> { "…" };
            _convSpeaker = speaker;
            _convSpeakers = null;
            _convPortraits = null;
            _convIndex = 0;
            _convDone = done;
            _fieldPortrait = portrait;
            _showingText = true;
            ShowConvLine();
            if (_player != null) _player.Stop();
        }

        /// <summary>
        /// 줄마다 말하는 사람과 초상화가 다른 대화를 연다 (필드 대화 CSV용).
        /// speakers, portraits, lines(같은 길이), done을 사용하며, 글 상자 상태를 바꾸고 플레이어를 멈춘다.
        /// </summary>
        public void ShowConversationLines(List<string> speakers, List<Sprite> portraits, List<string> lines, Action done)
        {
            ShowConversation(speakers != null && speakers.Count > 0 ? speakers[0] : null,
                portraits != null && portraits.Count > 0 ? portraits[0] : null, lines, done);
            _convSpeakers = speakers;
            _convPortraits = portraits;
            ShowConvLine();
        }

        /// <summary>
        /// 대화를 다음 줄로 넘기고, 마지막 줄이면 닫는다.
        /// 입력값은 없으며, 닫힐 때 완료 콜백을 부른다.
        /// </summary>
        public void AdvanceText()
        {
            if (_convLines != null && _convIndex < _convLines.Count - 1)
            {
                _convIndex++;
                ShowConvLine();
                return;
            }
            Action done = _convDone;
            CloseText();
            done?.Invoke();
        }

        /// <summary>
        /// 글 상자를 닫는다.
        /// 입력값은 없으며, 글과 초상화, 대화 상태를 비운다.
        /// </summary>
        public void CloseText()
        {
            _showingText = false;
            _fieldText = "";
            _fieldPortrait = null;
            _convLines = null;
            _convSpeakers = null;
            _convPortraits = null;
            _convDone = null;
        }

        /// <summary>
        /// 플레이어가 상호작용할 수 있는 가장 가까운 대상을 찾는다.
        /// 플레이어 위치와 각 대상의 상호작용 거리를 사용하며, 찾은 대상 또는 null을 반환한다.
        /// </summary>
        public FieldInteractable FindNearest()
        {
            if (_player == null) return null;
            Transform scope = _player.transform.parent;
            FieldInteractable[] all = scope != null ? scope.GetComponentsInChildren<FieldInteractable>(false)
                                                    : Object.FindObjectsByType<FieldInteractable>(FindObjectsSortMode.None);
            FieldInteractable best = null;
            float bestD = float.MaxValue;
            foreach (FieldInteractable it in all)
            {
                if (!it.Available) continue;
                float d = it.DistanceTo(_player.Position, _player.Radius, _player.SideView);
                if (d > it.InteractRange || d >= bestD) continue;
                best = it;
                bestD = d;
            }
            return best;
        }

        // 화면 전환

        /// <summary>
        /// 사람의 눈 속으로 들어가기 시작한다. Play 모드에서는 줌인 연출을 거치고, 에디트 모드에서는 바로 들어간다.
        /// npc를 사용하며, 현재 상대와 흐름 상태를 바꾼다.
        /// </summary>
        public void BeginEncounter(FieldNPC npc)
        {
            if (_state != State.Field) return;
            _currentNpc = npc;
            if (_player != null) _player.Stop();
            CloseText();
            // 책상 화면에서는 눈으로 줌인하지 않고 그 자리에서 시작 대화를 연다.
            if (!Application.isPlaying || _deskView != null) { EnterEncounterNow(Application.isPlaying); return; }
            _state = State.ZoomIn;
            _timer = 0f;
            _zoomFrom = _cam != null ? _cam.transform.position : Vector3.zero;
            _zoomFromSize = _cam != null ? _cam.orthographicSize : _fieldCamSize;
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
                _director.AcceptInput = true;
                if (_director.CurrentMode == EyeMazeDirector.Mode.Gaze) _director.ExitGaze("");
            }
            // 이 사람의 상담 케이스를 불러온다. 이미 이 사람의 상담(이어지는 상담 포함)을 불러왔으면 진행 상황을 유지한다.
            if (_director != null && _currentNpc != null)
            {
                ClientCase active = _director.ActiveCase;
                ClientCase c = FindCase(_currentNpc);
                if (c != null && (active == null || active.Npc != _currentNpc)) _director.LoadCase(c);
            }
            // 책상 화면의 시작 대화는 책상 앞에서, 그 밖에는 눈 화면에서 한다.
            // 책상 화면에서 손님이 앉아 넘어올 때는 바로 옮기지 않고 대화 중 따라가기로 부드럽게 옮긴다.
            if (DeskTalk)
            {
                if (!easeDeskCamera) PlaceCamera(_deskView.TalkCamPosition, _deskView.TalkCamSize);
            }
            else
            {
                PlaceCamera(EyeCamPos, _eyeCamSize);
                if (_cam != null) _cam.backgroundColor = _encounterBackground;
            }
            // 엔딩 뒤 이어지는 상담은 처음 만남처럼 그 상담의 먼저 하는 말로 시작한다.
            bool first = _continuing || _currentNpc == null || !_currentNpc.Met;
            _continuing = false;
            if (_currentNpc != null && Application.isPlaying) _currentNpc.Met = true;
            if (_director != null && Application.isPlaying) _director.ShowEncounterGuide(first);
            _fadeTarget = 0f;
        }

        /// <summary>
        /// 책상 화면의 시작 대화 중 카메라를 대화 자리로 부드럽게 옮긴다. 거짓말 순간에는 얼굴로 천천히 다가간다.
        /// dt와 책상 화면의 대화 카메라 자리, 얼굴 자리, 다가간 정도를 사용하며, 카메라 위치와 크기를 바꾼다.
        /// </summary>
        private void FollowDeskTalkCamera(float dt)
        {
            if (_cam == null) return;
            float push = _deskView.LiePush;
            Vector3 face = _deskView.FacePosition;
            Vector3 target = Vector3.Lerp(_deskView.TalkCamPosition, new Vector3(face.x, face.y, 0f), push);
            float size = Mathf.Lerp(_deskView.TalkCamSize, _deskView.SlowPushSize, push);
            // 다가가는 중에는 연출 곡선을 그대로 따르고, 그 밖에는 대화 자리로 부드럽게 옮긴다.
            float k = push > 0f ? 1f : 1f - Mathf.Exp(-_deskView.TalkCamFollowSpeed * dt);
            Vector3 p = _cam.transform.position;
            _cam.transform.position = Vector3.Lerp(p, new Vector3(target.x, target.y, p.z), k);
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, size, k);
        }

        /// <summary>
        /// 거짓말 순간에 Space를 눌러 손님 그림의 눈으로 줌인하기 시작한다.
        /// 지금 카메라 위치와 크기를 사용하며, 흐름 상태를 Dive로 바꾸고 디렉터 입력을 막는다.
        /// </summary>
        private void BeginDive()
        {
            _state = State.Dive;
            _timer = 0f;
            _zoomFrom = _cam != null ? _cam.transform.position : Vector3.zero;
            _zoomFromSize = _cam != null ? _cam.orthographicSize : _fieldCamSize;
            if (_director != null) _director.AcceptInput = false;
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
                _director.AcceptInput = true;
                _director.NextResponseLine();
                // 다음 씬으로 넘어가는 거짓말이면 어두운 화면 그대로 다음 씬을 불러온다.
                if (_director.NextSceneRequested)
                {
                    _fade = 1f;
                    BeginNextScene();
                    return;
                }
            }
            PlaceCamera(EyeCamPos, _eyeCamSize);
            if (_cam != null) _cam.backgroundColor = _encounterBackground;
            _fade = 1f;
            _fadeTarget = 0f;
        }

        /// <summary>
        /// 필드의 사람에 해당하는 상담 케이스를 찾는다. 한 사람에게 상담이 여럿이면 순서(order)가 가장 앞선 상담을 고른다.
        /// npc를 사용하며, 찾은 ClientCase 또는 null을 반환한다.
        /// </summary>
        public static ClientCase FindCase(FieldNPC npc)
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
            if (_director != null) _director.AcceptInput = false;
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
                _director.AcceptInput = false;
                if (_director.CurrentMode == EyeMazeDirector.Mode.Gaze) _director.ExitGaze("");
            }
            PlaceCamera(FieldCamTarget, _fieldCamSize);
            if (_cam != null) _cam.backgroundColor = _fieldBackground;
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
                EndingDef ending = _director != null ? _director.CurrentEnding : null;
                if (ending != null && !string.IsNullOrEmpty(ending.AfterLine)) _currentNpc.LineAfterResolved = ending.AfterLine;
                // 책상 화면에서는 엔딩 뒤 대사를 엔딩의 마지막 줄로 이미 보였으므로 필드 글 상자를 띄우지 않는다.
                if (_deskView == null) ShowConversation(_currentNpc.DisplayName, _currentNpc.Portrait, new List<string> { _currentNpc.LineAfterResolved }, null);
                // 엔딩 뒤 손님이 방을 나가게 하는 처리 추가
                if (_deskView != null && _guestLeavesAfterEnding) _currentNpc.Present = false;
            }
            // 부담감을 없애며 쉬어 주고 돌아왔을 때 내담자의 리액션을 보여 주던 것을 지움
            _returnResolved = false;
        }

        /// <summary>
        /// 지금 대화 줄을 글 상자 문자열로 만든다.
        /// _convLines, _convIndex, _convSpeaker를 사용하며, _fieldText를 바꾼다.
        /// </summary>
        private void ShowConvLine()
        {
            int i = Mathf.Clamp(_convIndex, 0, _convLines.Count - 1);
            string line = _convLines[i];
            if (_convSpeakers != null && i < _convSpeakers.Count) _convSpeaker = _convSpeakers[i];
            if (_convPortraits != null && i < _convPortraits.Count) _fieldPortrait = _convPortraits[i];
            // 화면에는 현재 언어 이름을 보이고, 기록과 초상화는 원래 이름으로 둔다.
            _fieldText = string.IsNullOrEmpty(_convSpeaker) ? line : $"{Strings.Name(_convSpeaker)}\n{line}";
            // 글 상자에 나온 줄을 얼굴과 함께 대화 기록에 남긴다. 같은 줄을 다시 보여줘도 한 번만 남는다.
            DialogueLog.Add(_convSpeaker, line, false, string.IsNullOrEmpty(_convSpeaker) ? null : _fieldPortrait);
        }

        /// <summary>
        /// 문이 열리는 연출 동안 카메라를 눈 화면 자리에서 열릴 문 쪽으로 옮기고 확대한다. 연출이 끝나면 눈 화면 자리로 돌려놓는다.
        /// 디렉터의 GateRevealZoom, GateRevealTarget, 눈 화면 카메라 설정, _gateCloseUpSize를 사용하며, 카메라 위치와 크기, _gateCamMoved를 바꾼다.
        /// </summary>
        private void UpdateGateRevealCamera()
        {
            if (_cam == null || _director == null) return;
            float zoom = _director.GateRevealZoom;
            if (zoom <= 0f && !_gateCamMoved) return;
            Vector3 target = _director.GateRevealTarget;
            PlaceCamera(Vector3.Lerp(EyeCamPos, new Vector3(target.x, target.y, 0f), zoom), Mathf.Lerp(_eyeCamSize, _gateCloseUpSize, zoom));
            _gateCamMoved = zoom > 0f;
        }

        /// <summary>
        /// 카메라 위치와 크기를 정한다.
        /// pos, size를 사용하며, 카메라 Transform과 orthographicSize를 바꾼다.
        /// </summary>
        private void PlaceCamera(Vector3 pos, float size)
        {
            if (_cam == null) return;
            _cam.transform.position = new Vector3(pos.x, pos.y, _cam.transform.position.z);
            _cam.orthographicSize = size;
        }
    }
}
