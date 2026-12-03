using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 책상 오른쪽 모니터의 상담 기록 화면.
    /// 모니터 화면에 고른 사람의 얼굴, 이름, 기본 정보, 상담 기록과 이번 상담의 구슬을 보인다. 모니터를 누르면 카메라가 다가가 확대한다.
    /// 상대가 나가 혼자 남은 시간에는 확대한 화면에서 아무 키나 눌러 상담 기록을 써 넣게 하고, 다 쓰면 알려 준다.
    /// </summary>
    public class HologramUI : MonoBehaviour
    {
        /// <summary>책상 손님과 그 사람의 기록 정보 짝.</summary>
        [Serializable]
        private class GuestProfile
        {
            [SerializeField] private FieldNPC _guest;
            [SerializeField] private HologramProfile _profile;

            public FieldNPC Guest => _guest;
            public HologramProfile Profile => _profile;
        }

        /// <summary>사람 고르는 줄의 칸 하나. 만난 사람이 둘 이상일 때 만난 사람 수만큼 켠다.</summary>
        [Serializable]
        private class PersonTab
        {
            [SerializeField] private RectTransform _root;
            [SerializeField] private Image _face;
            [SerializeField] private Text _label;
            [SerializeField] private Image _underline;

            public RectTransform Root => _root;
            public Image Face => _face;
            public Text Label => _label;
            public Image Underline => _underline;
        }

        /// <summary>기록 목록의 상담 칸 하나. 뿌리를 머리말 잉크 위 끝에 두고, 머리말, 오른쪽 상태 글, 본문, 아래 구분선을 담는다.</summary>
        [Serializable]
        private class RecordBlock
        {
            [SerializeField] private RectTransform _root;
            [SerializeField] private Text _title;
            [SerializeField] private Text _status;
            [Tooltip("본문 줄들의 뿌리. 첫 줄 잉크 위 끝에 둔다")]
            [SerializeField] private RectTransform _bodyRow;
            [SerializeField] private Text _body;
            [SerializeField] private RectTransform _divider;

            public RectTransform Root => _root;
            public Text Title => _title;
            public Text Status => _status;
            public RectTransform BodyRow => _bodyRow;
            public Text Body => _body;
            public RectTransform Divider => _divider;
        }

        /// <summary>기록을 쓰는 동안 밝기가 바뀌는 고정 요소 하나와 볼 때, 쓸 때의 색.</summary>
        [Serializable]
        private class Tone
        {
            [SerializeField] private Graphic _target;
            [SerializeField] private Color _view = Color.white;
            [SerializeField] private Color _write = Color.white;

            /// <summary>
            /// 요소의 색을 볼 때나 쓸 때의 색으로 맞춘다.
            /// writing, _view, _write를 사용하며, _target의 색을 바꾼다.
            /// </summary>
            public void Apply(bool writing)
            {
                Color c = writing ? _write : _view;
                if (_target.color != c) _target.color = c;
            }
        }

        /// <summary>모니터 확대 단계.</summary>
        private enum ZoomPhase
        {
            Closed,
            Opening,
            Open,
            Closing,
        }

        // 여러 상담 칸의 글을 한 줄로 이을 때 칸 사이에 넣는 글자. 화면에는 나오지 않는다.
        private const char SLOT_BREAK = '\f';
        // 기본 정보 줄에서 항목 사이에 넣는 글.
        private const string INFO_JOIN = "    ·    ";
        // 구슬 제목 앞에 붙이는 글.
        private const string CLUE_MARK = "· ";

        private static int _closedFrame = -1;

        [Header("연결")]
        [Tooltip("책상 화면 흐름. 화면을 보일 때와 열 수 있는 때, 화면 어두움, 카메라를 읽는다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("이 씬의 책상 손님과 그 사람의 기록 정보. 손님이 방에 들어오면 만난 사람이 된다")]
        [SerializeField] private GuestProfile[] _guests = new GuestProfile[0];

        [Header("모니터")]
        [Tooltip("모니터 그림. 이 그림 영역 안을 누르면 확대한다")]
        [SerializeField] private SpriteRenderer _monitorBody;
        [Tooltip("방 안 모니터 화면 구멍에 놓인 화면. 확대할 때 카메라가 이 가운데로 다가간다")]
        [SerializeField] private RectTransform _roomScreen;
        [Tooltip("프로그램 화면을 렌더 텍스처에 그리는 카메라. 책상 화면이 보일 때만 켠다")]
        [SerializeField] private Camera _screenCamera;

        [Header("확대")]
        [Tooltip("확대 화면과 기록 안내 글을 담은 캔버스 전체의 투명도. 화면이 어두워지면 함께 어두워진다")]
        [SerializeField] private CanvasGroup _overlayGroup;
        [Tooltip("확대가 끝날 때 겹치는 모니터 테두리와 1배 화면")]
        [SerializeField] private CanvasGroup _zoomGroup;
        [Tooltip("확대 화면 안의 1배 프로그램 화면. 사람 칸 클릭 위치를 이 안의 좌표로 바꾼다")]
        [SerializeField] private RectTransform _zoomScreen;
        [Tooltip("카메라가 모니터로 다가가거나 돌아오는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _zoomSeconds = 0.4f;
        [Tooltip("다가간 뒤 모니터 화면 구멍이 화면 높이에서 차지하는 비율. 확대 테두리 그림의 화면 구멍(990/1080)과 맞춘다")]
        [SerializeField, Range(0.1f, 1f)] private float _zoomScreenFill = 0.9166667f;
        [Tooltip("다가가는 움직임의 이 지점부터 확대 테두리가 겹치기 시작한다 (0~1)")]
        [SerializeField, Range(0f, 0.99f)] private float _bezelFadeFrom = 0.8f;

        private ZoomPhase _zoomPhase;
        private float _zoomT;
        private Vector3 _camFromPos;
        private float _camFromSize;
        private Vector3 _camToPos;
        private float _camToSize;

        [Header("프로그램 화면")]
        [Tooltip("사진, 이름, 기본 정보, 기록 머리글 묶음. 고른 사람이 없으면 끈다")]
        [SerializeField] private GameObject _personPanel;
        [Tooltip("기록 목록과 쓰는 칸 묶음. 고른 사람이 없으면 끈다")]
        [SerializeField] private GameObject _recordPanel;
        [SerializeField] private Image _photo;
        [Tooltip("사진이 없는 사람에게 보일 어두운 얼굴")]
        [SerializeField] private Sprite _unknownPhoto;
        [Tooltip("작은 얼굴이 없는 사람에게 보일 어두운 얼굴")]
        [SerializeField] private Sprite _unknownAvatar;
        [Tooltip("사진 아래 상담 수와 기록 수")]
        [SerializeField] private Text _summary;
        [SerializeField] private Text _name;
        [SerializeField] private Text _info;
        [Tooltip("기록 머리글 옆 기록 수")]
        [SerializeField] private Text _recordCount;
        [Tooltip("아래 줄 오른쪽 사람 순번")]
        [SerializeField] private Text _personIndex;
        [Tooltip("아래 줄의 ← → 사람 고르기 안내. 기록을 쓰는 동안에는 숨긴다")]
        [SerializeField] private GameObject _viewControls;
        [Tooltip("기록을 쓰는 동안 밝기가 바뀌는 고정 요소")]
        [SerializeField] private Tone[] _tones = new Tone[0];
        [Tooltip("사람 고르는 줄의 칸. 만난 사람이 둘 이상이면 앞에서부터 켠다")]
        [SerializeField] private PersonTab[] _tabs = new PersonTab[0];
        [SerializeField] private Font _tabFont;
        [SerializeField] private Font _tabSelectedFont;
        [SerializeField] private Color _tabColor = new Color32(129, 129, 129, 255);
        [SerializeField] private Color _tabSelectedColor = new Color32(215, 215, 215, 255);

        [Header("기록 목록")]
        [Tooltip("목록 내용. 넘치면 위로 옮겨 맨 아래를 보인다. 안의 좌표는 프로그램 화면 좌표와 같게 둔다")]
        [SerializeField] private RectTransform _listContent;
        [Tooltip("목록 내용이 프로그램 화면 좌표와 맞도록 놓인 기본 자리")]
        [SerializeField] private Vector2 _listContentBase = new Vector2(-600f, 368f);
        [Tooltip("상담 칸. 다 쓴 칸과 진행 중인 칸에 앞에서부터 쓴다")]
        [SerializeField] private RecordBlock[] _blocks = new RecordBlock[0];
        [Tooltip("기록도 구슬도 없을 때의 안내 글")]
        [SerializeField] private GameObject _emptyText;
        [Tooltip("목록이 위로 옮겨졌을 때 위 끝을 가리는 그림")]
        [SerializeField] private GameObject _fadeTop;
        [SerializeField] private GameObject _scrollTrack;
        [SerializeField] private RectTransform _scrollHandle;
        [Tooltip("첫 상담 칸 머리말 잉크 위 끝 y (프로그램 화면 좌표, 아래로 +)")]
        [SerializeField] private float _listTop = 376f;
        [Tooltip("목록이 보이는 영역의 위 끝과 아래 끝 y")]
        [SerializeField] private Vector2 _listView = new Vector2(377f, 902f);
        [Tooltip("보기 상태에서 마우스 휠 한 칸에 목록이 움직이는 양")]
        [SerializeField, Min(1f)] private float _wheelStep = 50f;
        [Tooltip("머리말 잉크 위 끝에서 본문 첫 줄 잉크 위 끝까지")]
        [SerializeField] private float _titleToBody = 52f;
        [Tooltip("본문 줄 잉크 위 끝 사이 간격")]
        [SerializeField] private float _linePitch = 50f;
        [Tooltip("본문 한 줄의 잉크 높이")]
        [SerializeField] private float _lineInk = 30f;
        [Tooltip("앞 칸 마지막 줄 잉크 아래 끝에서 다음 칸 머리말 잉크 위 끝까지")]
        [SerializeField] private float _blockGap = 90f;
        [SerializeField] private Color _blockTitleColor = new Color32(165, 165, 165, 255);
        [SerializeField] private Color _blockBodyColor = new Color32(213, 213, 213, 255);
        [SerializeField] private Color _blockStatusColor = new Color32(115, 115, 115, 255);
        [Tooltip("기록을 쓰는 동안 지난 칸의 색")]
        [SerializeField] private Color _blockTitleDim = new Color32(82, 82, 82, 255);
        [SerializeField] private Color _blockBodyDim = new Color32(106, 106, 106, 255);
        [SerializeField] private Color _blockStatusDim = new Color32(58, 58, 58, 255);

        [Header("쓰는 칸")]
        [SerializeField] private RectTransform _editBox;
        [SerializeField] private Text _editTitle;
        [Tooltip("흐린 구슬 줄의 뿌리. 첫 줄 잉크 위 끝에 둔다")]
        [SerializeField] private RectTransform _editMaterialRow;
        [SerializeField] private Text _editMaterial;
        [Tooltip("써지는 글의 뿌리. 첫 줄 잉크 위 끝에 둔다")]
        [SerializeField] private RectTransform _editBodyRow;
        [SerializeField] private Text _editBody;
        [Tooltip("쓰는 자리 표시. 써진 글 끝에서 깜빡인다")]
        [SerializeField] private RectTransform _cursor;
        [SerializeField] private Text _charCount;
        [Tooltip("쓰는 칸 안쪽 여백")]
        [SerializeField] private float _editPadding = 24f;
        [Tooltip("쓰는 칸 아래 끝 y. 목록이 넘치면 이 자리에 맞춰 위로 옮긴다")]
        [SerializeField] private float _editBottom = 888f;
        [Tooltip("지난 기록이 있을 때 쓰는 칸의 가장 작은 높이")]
        [SerializeField] private float _editMinHeight = 230f;
        [Tooltip("쓰는 칸 높이 = 이 값 + 줄 간격 × (구슬 줄 + 써지는 줄)")]
        [SerializeField] private float _editBaseHeight = 112f;
        [Tooltip("마지막 글자와 쓰는 자리 표시 사이")]
        [SerializeField] private float _cursorGap = 3f;
        [Tooltip("글자 수 칸에 보이는 한도")]
        [SerializeField, Min(1)] private int _charLimit = 120;

        [Header("쓰기")]
        [Tooltip("키를 한 번 누를 때 써지는 글자 수 (띄어쓰기와 줄바꿈은 세지 않는다)")]
        [SerializeField, Min(1)] private int _charsPerPress = 2;
        [Tooltip("키를 누르고 있으면 이 시간 (초) 뒤부터 이어 써진다")]
        [SerializeField] private float _holdDelay = 0.4f;
        [Tooltip("키를 누르고 있을 때 1초에 써지는 글자 수")]
        [SerializeField] private float _holdCharsPerSecond = 6f;

        [Header("기록 안내")]
        [Tooltip("혼자 남아 기록을 다 쓰기 전에 다른 행동을 하려 하면 화면 아래에 뜨는 한 줄")]
        [SerializeField] private Text _needHint;
        [Tooltip("안내가 떠 있는 시간 (초)")]
        [SerializeField, Min(0.1f)] private float _needHintSeconds = 2.5f;

        [Header("상태")]
        private readonly List<string> _clues = new List<string>();
        private readonly Vector3[] _corners = new Vector3[4];
        private TextGenerator _measure;
        private bool[] _guestWasPresent;
        private ClientCase[] _guestCases;
        private HologramProfile _selected;
        private HologramProfile _aloneProfile;
        private Action _onRecordDone;
        private float _savedTimeScale = 1f;
        private float _holdTimer;
        private float _holdCarry;
        private float _hintTimer;
        private float _viewScroll;
        private bool _alone;
        private bool _writingStarted;
        private bool _mouseTyping;

        /// <summary>모니터가 확대돼 있거나 다가가고 돌아오는 중인지. 이 동안 게임이 멈추고 카메라는 모니터가 맡는다</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>모니터가 확대돼 있거나 이번 프레임에 닫혔으면 true. 닫는 키가 같은 프레임에 게임 입력으로 쓰이지 않게 한다</summary>
        public static bool BlocksInput => IsOpen || Time.frameCount == _closedFrame;

        /// <summary>혼자 남은 시간에 지금 고른 사람의 기록을 쓸 수 있는지</summary>
        private bool Writable => _alone && _selected != null && _selected == _aloneProfile;

        /// <summary>지금 쓰는 칸을 보이는지. 혼자 남아 모니터를 열어 쓰기 시작했고 아직 다 쓰지 않았을 때다</summary>
        private bool WritingNow => Writable && _writingStarted && !RecordComplete(_selected);

        void Awake()
        {
            _guestWasPresent = new bool[_guests.Length];
            _guestCases = new ClientCase[_guests.Length];
            for (int i = 0; i < _guests.Length; i++) _guestCases[i] = GameFlow.FindCase(_guests[i].Guest);
            _measure = new TextGenerator();
            _zoomGroup.alpha = 0f;
            _zoomGroup.gameObject.SetActive(false);
            _needHint.enabled = false;
        }

        void OnDestroy()
        {
            // 확대한 채로 씬이 바뀌면 멈춘 시간을 되돌린다.
            if (IsOpen)
            {
                IsOpen = false;
                Time.timeScale = _savedTimeScale;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TrackGuests();
            NoteClues();
            bool shown = _flow.HologramShown;
            if (_screenCamera.enabled != shown) _screenCamera.enabled = shown;
            if (!shown && IsOpen) EndZoom();
            if (!IsOpen) _selected = DefaultSelection();
            _overlayGroup.alpha = shown ? 1f - _flow.Fade : 0f;

            bool clickedMonitor = false;
            if (shown && !IsOpen) clickedMonitor = ReadMonitorClick();
            if (clickedMonitor) TryOpen();
            UpdateNeedHint(dt, clickedMonitor);
            if (IsOpen) UpdateZoom(dt);
            if (shown) DrawProgram();
        }

        /// <summary>
        /// Play를 새로 시작할 때 확대 상태를 처음으로 돌린다.
        /// 입력값은 없으며, IsOpen과 _closedFrame을 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false;
            _closedFrame = -1;
        }

        /// <summary>
        /// 상대가 나가 혼자 남은 시간을 시작한다. 그 사람의 기록을 써야 할 사람으로 두고, 다 쓰면 done을 부른다.
        /// leftGuest와 done을 사용하며, _alone, _aloneProfile, _onRecordDone을 바꾼다. 기록 정보가 없거나 이미 다 쓴 사람이면 바로 done을 부른다.
        /// </summary>
        public void BeginAloneTime(FieldNPC leftGuest, Action done)
        {
            HologramProfile profile = ProfileOf(leftGuest);
            // 상담을 마칠 때마다 기록의 칸이 하나씩 열린다.
            HologramRecords.AddConsultation(profile);
            if (profile == null || profile.SlotText(HologramRecords.Consulted(profile) - 1).Length == 0)
            {
                // 짝지은 정보나 요약 글이 없으면 쓸 것이 없으므로 알리고 넘어간다.
                Debug.LogWarning($"[HologramUI] '{leftGuest.name}'의 상담 기록 글이 없어 기록 없이 넘어간다. 손님과 기록 정보 짝, 글 key를 확인한다.", this);
                done?.Invoke();
                return;
            }
            if (RecordComplete(profile))
            {
                done?.Invoke();
                return;
            }
            HologramRecords.Meet(profile);
            _alone = true;
            _writingStarted = false;
            _aloneProfile = profile;
            _onRecordDone = done;
            _hintTimer = 0f;
        }

        /// <summary>
        /// 이번 프레임에 모니터 그림을 눌렀는지 확인한다.
        /// 마우스와 _monitorBody의 영역, 흐름의 카메라를 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        private bool ReadMonitorClick()
        {
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame && MouseOnMonitor(mouse);
        }

        /// <summary>
        /// 마우스가 모니터 그림 위에 있는지 확인한다.
        /// mouse, 흐름의 카메라, _monitorBody의 영역을 사용하며, 위에 있으면 true를 반환한다.
        /// </summary>
        private bool MouseOnMonitor(Mouse mouse)
        {
            Vector2 m = mouse.position.ReadValue();
            Vector3 p = _flow.Cam.ScreenToWorldPoint(new Vector3(m.x, m.y, 0f));
            Bounds b = _monitorBody.bounds;
            return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
        }

        /// <summary>
        /// 모니터를 확대할 수 있으면 카메라가 다가가기 시작한다. 보일 사람이 있고, 책상 화면에서 열 수 있는 때이고, 대화 칸과 다른 창이 떠 있지 않아야 한다.
        /// _selected, 흐름 상태, 다른 창의 입력 막기, 방 안 화면 자리를 사용하며, IsOpen, 시간 흐름, 카메라의 출발과 목표, 쓰기 시작 여부, 목록을 올려 본 양을 바꾼다.
        /// </summary>
        private void TryOpen()
        {
            if (IsOpen || _selected == null || !_flow.HologramCanOpen || _flow.DialogueBoxShown) return;
            if (DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput) return;
            IsOpen = true;
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _holdTimer = 0f;
            _holdCarry = 0f;
            _mouseTyping = false;
            _hintTimer = 0f;
            _viewScroll = 0f;
            // 혼자 남아 모니터를 열면 이번 상담 기록 쓰기가 시작된다.
            if (Writable) _writingStarted = true;

            Camera cam = _flow.Cam;
            _camFromPos = cam.transform.position;
            _camFromSize = cam.orthographicSize;
            _roomScreen.GetWorldCorners(_corners);
            Vector3 center = (_corners[0] + _corners[2]) * 0.5f;
            _camToPos = new Vector3(center.x, center.y, _camFromPos.z);
            _camToSize = (_corners[1].y - _corners[0].y) / _zoomScreenFill * 0.5f;
            _zoomPhase = ZoomPhase.Opening;
            _zoomT = 0f;
            _zoomGroup.alpha = 0f;
            _zoomGroup.gameObject.SetActive(true);
            // 쓰기로 치는 Enter나 Space가 다른 UI 버튼을 누르지 않게 고른 버튼을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// 확대 단계를 한 프레임 진행한다. 다가가거나 돌아오는 동안 카메라를 옮기고, 확대가 끝난 동안에는 입력을 읽는다.
        /// dt와 _zoomPhase를 사용하며, 카메라, 확대 단계, 기록 상태를 바꾼다.
        /// </summary>
        private void UpdateZoom(float dt)
        {
            switch (_zoomPhase)
            {
                case ZoomPhase.Opening:
                    _zoomT = Mathf.Min(1f, _zoomT + dt / _zoomSeconds);
                    ApplyZoom(_zoomT);
                    if (_zoomT >= 1f) _zoomPhase = ZoomPhase.Open;
                    break;
                case ZoomPhase.Open:
                    ReadOpenInput(dt);
                    break;
                case ZoomPhase.Closing:
                    _zoomT = Mathf.Max(0f, _zoomT - dt / _zoomSeconds);
                    ApplyZoom(_zoomT);
                    if (_zoomT <= 0f) EndZoom();
                    break;
            }
        }

        /// <summary>
        /// 다가간 정도에 맞춰 카메라 자리와 크기를 정하고, 끝 무렵에 확대 테두리를 겹친다.
        /// t(0 방 화면, 1 확대 끝), 카메라의 출발과 목표, _bezelFadeFrom을 사용하며, 카메라와 _zoomGroup의 투명도를 바꾼다.
        /// </summary>
        private void ApplyZoom(float t)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            Camera cam = _flow.Cam;
            cam.transform.position = Vector3.Lerp(_camFromPos, _camToPos, e);
            // 배율이 고르게 커지도록 크기의 역수를 섞는다.
            cam.orthographicSize = 1f / Mathf.Lerp(1f / _camFromSize, 1f / _camToSize, e);
            _zoomGroup.alpha = Mathf.InverseLerp(_bezelFadeFrom, 1f, e);
        }

        /// <summary>
        /// 확대를 끝내고 방 화면으로 돌린다. 카메라와 멈춘 시간을 되돌리고, 혼자 남은 시간의 기록을 다 썼으면 기록이 끝났다고 알린다.
        /// 카메라의 출발 자리, _savedTimeScale을 사용하며, 카메라, IsOpen, _closedFrame, 시간 흐름, 확대 화면 켜짐을 바꾼다.
        /// </summary>
        private void EndZoom()
        {
            if (!IsOpen) return;
            Camera cam = _flow.Cam;
            cam.transform.position = _camFromPos;
            cam.orthographicSize = _camFromSize;
            _zoomPhase = ZoomPhase.Closed;
            _zoomGroup.alpha = 0f;
            _zoomGroup.gameObject.SetActive(false);
            IsOpen = false;
            _closedFrame = Time.frameCount;
            Time.timeScale = _savedTimeScale;
            if (_alone && RecordComplete(_aloneProfile)) FinishRecord();
        }

        /// <summary>
        /// 혼자 남은 시간을 끝내고 기록이 끝났다고 알린다.
        /// _onRecordDone을 사용하며, _alone, _aloneProfile, _writingStarted, _onRecordDone을 비운다.
        /// </summary>
        private void FinishRecord()
        {
            _alone = false;
            _writingStarted = false;
            _aloneProfile = null;
            Action done = _onRecordDone;
            _onRecordDone = null;
            done?.Invoke();
        }

        /// <summary>
        /// 손님이 방에 막 들어왔으면 그 사람을 만난 사람으로 적고, 방에 있는 손님의 이름을 숨기지 않는 때가 되면 이름을 아는 것으로 적는다.
        /// _guests와 손님의 Present, NameHiddenNow를 사용하며, HologramRecords의 만난 사람·이름을 아는 사람과 _guestWasPresent를 바꾼다.
        /// </summary>
        private void TrackGuests()
        {
            for (int i = 0; i < _guests.Length; i++)
            {
                bool present = _guests[i].Guest.Present;
                if (present && !_guestWasPresent[i]) HologramRecords.Meet(_guests[i].Profile);
                if (present && !NameHiddenNow(i)) HologramRecords.KnowName(_guests[i].Profile);
                _guestWasPresent[i] = present;
            }
        }

        /// <summary>
        /// 이 씬 손님들의 구슬 플래그 중 켜진 것을 켜진 순서대로 적는다.
        /// _guests의 상담 칸별 구슬 목록과 Flags를 사용하며, HologramRecords의 구슬 순서를 바꾼다.
        /// </summary>
        private void NoteClues()
        {
            foreach (GuestProfile g in _guests)
            {
                for (int slot = 0; slot < g.Profile.SlotCount; slot++)
                    foreach (string id in g.Profile.SlotClues(slot))
                        if (Flags.IsOn(id)) HologramRecords.NoteClue(id);
            }
        }

        /// <summary>
        /// 손님의 이름을 대화창이 숨기는 때인지 돌려준다. 이 손님의 상담이 진행 중이면 대화창의 이름 숨김을 그대로 따르고, 아직 대화 전이면 첫 상담이 자기소개 전에 이름을 숨기는지를 따른다.
        /// index(_guests의 자리), _guestCases, 디렉터의 지금 상담과 이름 숨김 상태를 사용하며, 숨기는 때면 true를 반환한다.
        /// </summary>
        private bool NameHiddenNow(int index)
        {
            EyeMazeDirector director = _flow.Director;
            ClientCase active = director.ActiveCase;
            // 이어지는 상담도 대화창과 같게 보이도록 진행 중인 상담을 먼저 본다.
            if (active != null && active.Npc == _guests[index].Guest) return director.NameHidden;
            ClientCase first = _guestCases[index];
            return first != null && first.HideNameUntilIntro;
        }

        /// <summary>
        /// 기록 화면에 보일 사람 이름을 돌려준다. 아직 이름을 모르는 사람은 대화창과 같은 ???로 보인다.
        /// profile과 HologramRecords의 이름을 아는 사람을 사용하며, 이름 글을 반환한다.
        /// </summary>
        private string NameOf(HologramProfile profile)
        {
            return HologramRecords.NameKnown(profile) ? profile.DisplayName : Strings.UNKNOWN_SPEAKER;
        }

        /// <summary>
        /// 확대하지 않은 동안 보일 사람을 정한다. 방에 있는 사람, 혼자 남은 시간의 사람, 가장 최근에 만난 사람 순서로 고른다.
        /// _guests, _alone, _aloneProfile, HologramRecords.LastMet을 사용하며, 고른 사람(없으면 null)을 반환한다.
        /// </summary>
        private HologramProfile DefaultSelection()
        {
            foreach (GuestProfile g in _guests)
                if (g.Guest.Present) return g.Profile;
            if (_alone) return _aloneProfile;
            return HologramRecords.LastMet;
        }

        /// <summary>
        /// 손님에 짝지은 기록 정보를 찾는다.
        /// guest와 _guests를 사용하며, 찾은 정보(없으면 null)를 반환한다.
        /// </summary>
        private HologramProfile ProfileOf(FieldNPC guest)
        {
            foreach (GuestProfile g in _guests)
                if (g.Guest == guest) return g.Profile;
            return null;
        }

        /// <summary>
        /// 사람이 지금 이 방에 있는지 확인한다. 방에 있으면 진행 중인 상담이 하나 더 있는 것으로 센다.
        /// profile과 _guests를 사용하며, 방에 있으면 true를 반환한다.
        /// </summary>
        private bool InRoom(HologramProfile profile)
        {
            foreach (GuestProfile g in _guests)
                if (g.Profile == profile && g.Guest.Present) return true;
            return false;
        }

        /// <summary>
        /// 사람의 기록을 끝까지 썼는지 확인한다.
        /// profile과 쓴 글자 수를 사용하며, 다 썼으면 true를 반환한다.
        /// </summary>
        private static bool RecordComplete(HologramProfile profile)
        {
            return profile != null && HologramRecords.Written(profile) >= FullRecord(profile).Length;
        }

        /// <summary>
        /// 사람과 마친 상담 수만큼 열린 칸의 글을 칸 나눔 글자로 이어 가져온다.
        /// profile과 HologramRecords.Consulted를 사용하며, 이은 글을 반환한다.
        /// </summary>
        private static string FullRecord(HologramProfile profile)
        {
            return profile.RecordText(HologramRecords.Consulted(profile), SLOT_BREAK);
        }

        /// <summary>
        /// 열린 칸 중 끝까지 쓴 칸 수를 센다. 앞 칸부터 차례로 쓰므로 처음으로 덜 쓴 칸 앞까지다.
        /// profile, 마친 상담 수, 쓴 글자 수를 사용하며, 다 쓴 칸 수를 반환한다.
        /// </summary>
        private static int DoneSlots(HologramProfile profile)
        {
            int written = HologramRecords.Written(profile);
            int open = Mathf.Min(HologramRecords.Consulted(profile), profile.SlotCount);
            int end = -1;
            for (int i = 0; i < open; i++)
            {
                end += profile.SlotText(i).Length + 1;
                if (written < end) return i;
            }
            return open;
        }

        /// <summary>
        /// 칸 하나가 이은 글에서 시작하는 자리를 구한다.
        /// profile과 slot을 사용하며, 시작 글자 자리를 반환한다.
        /// </summary>
        private static int SlotStart(HologramProfile profile, int slot)
        {
            int start = 0;
            for (int i = 0; i < slot; i++) start += profile.SlotText(i).Length + 1;
            return start;
        }

        /// <summary>
        /// 상담 칸 하나에서 생긴 구슬 제목을 생긴 순서대로 모은다.
        /// profile, slot, Flags, HologramRecords의 구슬 순서를 사용하며, _clues를 "· 제목" 글로 채운다.
        /// </summary>
        private void CollectClues(HologramProfile profile, int slot)
        {
            _clues.Clear();
            string[] ids = profile.SlotClues(slot);
            var on = new List<string>();
            foreach (string id in ids)
                if (Flags.IsOn(id)) on.Add(id);
            // 켜진 것을 본 순서대로 놓고, 같은 순간에 켜진 것은 적어 둔 목록 순서를 따른다.
            on.Sort((a, b) =>
            {
                int byRank = HologramRecords.ClueRank(a).CompareTo(HologramRecords.ClueRank(b));
                return byRank != 0 ? byRank : Array.IndexOf(ids, a).CompareTo(Array.IndexOf(ids, b));
            });
            foreach (string id in on) _clues.Add(CLUE_MARK + (Flags.TitleOf(id) ?? id));
        }

        /// <summary>
        /// 혼자 남아 기록을 다 쓰기 전에 모니터 말고 다른 행동을 하려 하면 기록 안내 한 줄을 잠깐 띄운다. 기다리기만 해서는 띄우지 않는다.
        /// dt, clickedMonitor, 키와 마우스 입력, _needHintSeconds를 사용하며, _hintTimer와 _needHint를 바꾼다.
        /// </summary>
        private void UpdateNeedHint(float dt, bool clickedMonitor)
        {
            bool waiting = _alone && !IsOpen && !RecordComplete(_aloneProfile);
            if (!waiting)
            {
                _hintTimer = 0f;
                if (_needHint.enabled) _needHint.enabled = false;
                return;
            }
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool keyAction = kb != null && kb.anyKey.wasPressedThisFrame;
            bool clickAction = mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) && !clickedMonitor;
            if (keyAction || clickAction) _hintTimer = _needHintSeconds;
            else _hintTimer = Mathf.Max(0f, _hintTimer - dt);
            _needHint.text = Strings.Get("holo.need_record");
            bool on = _hintTimer > 0f;
            if (_needHint.enabled != on) _needHint.enabled = on;
        }

        /// <summary>
        /// 확대가 끝난 화면의 입력을 읽는다. Esc는 돌아오기, ← →와 사람 칸 클릭은 사람 고르기, 마우스 휠은 기록 목록 올려 보기이고, 쓸 수 있으면 쓰기 입력을 읽는다.
        /// dt와 입력을 사용하며, 확대 단계, 고른 사람, 목록을 올려 본 양, 쓴 글자 수를 바꾼다. 다 써도 플레이어가 닫을 때까지 확대를 그대로 둔다.
        /// </summary>
        private void ReadOpenInput(float dt)
        {
            Keyboard kb = Keyboard.current;
            // 닫기는 Esc로만 한다.
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                _zoomPhase = ZoomPhase.Closing;
                return;
            }
            int step = 0;
            if (kb != null && kb.leftArrowKey.wasPressedThisFrame) step = -1;
            if (kb != null && kb.rightArrowKey.wasPressedThisFrame) step = 1;
            if (step != 0) StepSelection(step);
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                int tab = TabUnderMouse(mouse);
                if (tab >= 0) SelectMet(tab);
            }
            // 휠을 위로 굴리면 지난 칸 쪽으로 올라간다. 끝 값은 목록을 그릴 때 내용 높이로 막는다.
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (wheel != 0f) _viewScroll = Mathf.Max(0f, _viewScroll + Mathf.Sign(wheel) * _wheelStep);

            if (Writable && !RecordComplete(_selected)) ReadTyping(dt, kb);
        }

        /// <summary>
        /// 쓰기 입력을 읽는다. 새로 누른 키와 사람 칸이 아닌 곳의 클릭은 한 번에 정한 글자 수를 쓰고, 누르고 있으면 천천히 이어 쓴다.
        /// dt, kb, 마우스, _charsPerPress, _holdDelay, _holdCharsPerSecond를 사용하며, 쓴 글자 수와 누름 시간을 바꾼다.
        /// </summary>
        private void ReadTyping(float dt, Keyboard kb)
        {
            Mouse mouse = Mouse.current;
            bool press = false;
            if (kb != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.wasPressedThisFrame || !TypingKey(key.keyCode)) continue;
                    press = true;
                    break;
                }
            }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && TabUnderMouse(mouse) < 0)
            {
                press = true;
                _mouseTyping = true;
            }
            if (press)
            {
                Type(_charsPerPress);
                _holdTimer = 0f;
                _holdCarry = 0f;
                return;
            }

            bool holding = false;
            if (kb != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.isPressed || !TypingKey(key.keyCode)) continue;
                    holding = true;
                    break;
                }
            }
            if (mouse == null || !mouse.leftButton.isPressed) _mouseTyping = false;
            holding |= _mouseTyping;
            if (!holding)
            {
                _holdTimer = 0f;
                _holdCarry = 0f;
                return;
            }
            _holdTimer += dt;
            if (_holdTimer < _holdDelay) return;
            _holdCarry += _holdCharsPerSecond * dt;
            while (_holdCarry >= 1f && !RecordComplete(_selected))
            {
                _holdCarry -= 1f;
                Type(1);
            }
        }

        /// <summary>
        /// 키가 쓰기로 치는 키인지 확인한다. 닫는 키, 사람 고르는 키, 보조 키는 치지 않는다.
        /// key를 사용하며, 쓰기로 치면 true를 반환한다.
        /// </summary>
        private static bool TypingKey(Key key)
        {
            switch (key)
            {
                case Key.Escape:
                case Key.LeftArrow:
                case Key.RightArrow:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftMeta:
                case Key.RightMeta:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// 마우스 아래에 있는 사람 칸을 찾는다. 사람 칸은 렌더 텍스처 위에 있으므로 확대 화면 안의 자리를 프로그램 화면 좌표로 바꿔 판정한다.
        /// mouse, _zoomScreen, _screenCamera, 켜진 사람 칸을 사용하며, 칸 순서(없으면 -1)를 반환한다.
        /// </summary>
        private int TabUnderMouse(Mouse mouse)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_zoomScreen, mouse.position.ReadValue(), null, out Vector2 local)) return -1;
            Rect r = _zoomScreen.rect;
            Vector2 uv = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) return -1;
            Vector2 screenPoint = new Vector2(uv.x * _screenCamera.pixelWidth, uv.y * _screenCamera.pixelHeight);
            for (int i = 0; i < _tabs.Length; i++)
            {
                if (!_tabs[i].Root.gameObject.activeSelf) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(_tabs[i].Root, screenPoint, _screenCamera)) return i;
            }
            return -1;
        }

        /// <summary>
        /// 고른 사람의 기록을 정한 글자 수만큼 더 쓴다. 띄어쓰기와 줄바꿈은 세지 않고 함께 넘긴다.
        /// count를 사용하며, 쓴 글자 수를 바꾼다.
        /// </summary>
        private void Type(int count)
        {
            string full = FullRecord(_selected);
            int written = HologramRecords.Written(_selected);
            if (written >= full.Length) return;
            int target = written;
            int added = 0;
            while (target < full.Length && added < count)
            {
                char c = full[target++];
                if (c != ' ' && c != '\n' && c != SLOT_BREAK) added++;
            }
            while (target < full.Length && (full[target] == ' ' || full[target] == '\n' || full[target] == SLOT_BREAK)) target++;
            HologramRecords.SetWritten(_selected, target);
        }

        /// <summary>
        /// 다른 만난 사람으로 고른 사람을 옮긴다.
        /// step(-1 앞, 1 뒤)과 HologramRecords.Met을 사용하며, _selected를 바꾼다.
        /// </summary>
        private void StepSelection(int step)
        {
            IReadOnlyList<HologramProfile> met = HologramRecords.Met;
            if (met.Count == 0) return;
            int index = 0;
            for (int i = 0; i < met.Count; i++)
                if (met[i] == _selected) index = i;
            index = (index + step + met.Count) % met.Count;
            _selected = met[index];
        }

        /// <summary>
        /// 사람 칸을 눌러 그 사람을 고른다.
        /// index(칸 순서)와 HologramRecords.Met을 사용하며, _selected를 바꾼다.
        /// </summary>
        private void SelectMet(int index)
        {
            if (!IsOpen || index >= HologramRecords.Met.Count) return;
            _selected = HologramRecords.Met[index];
        }

        /// <summary>
        /// 프로그램 화면을 고른 사람에 맞게 그린다. 방 안 작은 화면과 확대 화면은 같은 그림이다.
        /// _selected, 쓴 글자 수, 쓰기 상태, 만난 사람을 사용하며, 프로그램 화면의 글, 그림, 켜짐, 자리를 바꾼다.
        /// </summary>
        private void DrawProgram()
        {
            HologramProfile p = _selected;
            bool any = p != null;
            SetActive(_personPanel, any);
            SetActive(_recordPanel, any);
            if (_personIndex.enabled != any) _personIndex.enabled = any;
            bool writing = any && WritingNow;
            SetActive(_viewControls, !writing);
            DrawTabs();
            if (!any) return;

            foreach (Tone tone in _tones) tone.Apply(writing);
            _photo.sprite = p.Photo != null ? p.Photo : _unknownPhoto;
            _name.text = NameOf(p);
            _info.text = string.Join(INFO_JOIN, p.InfoText().Split('\n'));
            int done = DoneSlots(p);
            int consults = HologramRecords.Consulted(p) + (InRoom(p) ? 1 : 0);
            _summary.text = Strings.Get("holo.summary", ("consults", Mathf.Max(consults, done)), ("records", done));
            _recordCount.text = done.ToString();
            IReadOnlyList<HologramProfile> met = HologramRecords.Met;
            int index = 0;
            for (int i = 0; i < met.Count; i++)
                if (met[i] == p) index = i;
            _personIndex.text = $"{index + 1} / {Mathf.Max(1, met.Count)}";
            DrawRecords(p, done, writing);
        }

        /// <summary>
        /// 기록 목록을 그린다. 다 쓴 칸을 위에서부터 쌓고, 쓰는 동안이면 그 아래에 쓰는 칸을, 아니면 구슬이 생긴 진행 중인 칸을 놓는다. 넘치면 맨 아래 칸이 보이게 목록을 올리고, 휠로 올려 본 양만큼 덜 올린다.
        /// p, done(다 쓴 칸 수), writing, _viewScroll을 사용하며, 상담 칸, 쓰는 칸, 빈 기록 안내, 스크롤 표시와 _viewScroll의 범위를 바꾼다.
        /// </summary>
        private void DrawRecords(HologramProfile p, int done, bool writing)
        {
            float y = _listTop;
            float lastBottom = _listTop;
            int used = 0;
            for (int i = 0; i < done && used < _blocks.Length; i++)
            {
                RecordBlock block = _blocks[used++];
                lastBottom = PlaceBlock(block, y, i, Strings.Get("holo.slot_done"), p.SlotText(i), writing);
                y = lastBottom + _blockGap;
            }

            CollectClues(p, done);
            // 내용 아래 끝은 마지막 칸 글의 아래 끝이다. 다음 칸 앞 간격은 넣지 않는다.
            float contentBottom = lastBottom;
            if (writing)
            {
                float top = done > 0 ? y - _editPadding : _listTop;
                float height = DrawEditBox(p, done, top);
                contentBottom = top + height;
            }
            else if (_clues.Count > 0 && used < _blocks.Length)
            {
                RecordBlock block = _blocks[used++];
                contentBottom = PlaceBlock(block, y, done, Strings.Get("holo.in_progress"), string.Join("\n", _clues), false);
            }
            // 구분선은 뒤에 상담 칸이 이어질 때만 보인다. 쓰는 칸 위는 칸 면이 경계가 된다.
            for (int i = 0; i < used; i++) SetActive(_blocks[i].Divider.gameObject, i < used - 1);
            SetActive(_editBox.gameObject, writing);
            SetActive(_emptyText, !writing && used == 0);
            for (int i = used; i < _blocks.Length; i++) SetActive(_blocks[i].Root.gameObject, false);

            // 넘치면 맨 아래(최근 칸)를 기본으로 보인다. 쓰는 동안은 늘 맨 아래이고, 확대해 볼 때만 휠로 올려 본다.
            float maxScroll = Mathf.Max(0f, contentBottom - (writing ? _editBottom : _listView.y));
            if (writing || !IsOpen) _viewScroll = 0f;
            _viewScroll = Mathf.Min(_viewScroll, maxScroll);
            float scroll = maxScroll - _viewScroll;
            _listContent.anchoredPosition = _listContentBase + new Vector2(0f, scroll);
            SetActive(_fadeTop, scroll > 0f);
            SetActive(_scrollTrack, maxScroll > 0f);
            if (maxScroll > 0f)
            {
                // 손잡이 길이는 보이는 높이와 내용 높이의 비로, 자리는 올려 본 양의 비로 정한다.
                float view = _listView.y - _listView.x;
                float handle = Mathf.Round(view * view / (view + maxScroll));
                float handleTop = Mathf.Round((view - handle) * scroll / maxScroll);
                _scrollHandle.sizeDelta = new Vector2(_scrollHandle.sizeDelta.x, handle);
                _scrollHandle.anchoredPosition = new Vector2(_scrollHandle.anchoredPosition.x, -handleTop);
            }
        }

        /// <summary>
        /// 상담 칸 하나를 머리말 잉크 위 끝 y에 놓고 글을 채운다.
        /// block, inkTop, slot(몇 번째 상담, 0부터), status, body, dim(쓰는 동안 흐리게)을 사용하며, 칸의 자리, 글, 색을 바꾸고 본문 마지막 줄 잉크 아래 끝 y를 반환한다.
        /// </summary>
        private float PlaceBlock(RecordBlock block, float inkTop, int slot, string status, string body, bool dim)
        {
            SetActive(block.Root.gameObject, true);
            block.Root.anchoredPosition = new Vector2(block.Root.anchoredPosition.x, -inkTop);
            block.BodyRow.anchoredPosition = new Vector2(block.BodyRow.anchoredPosition.x, -_titleToBody);
            block.Title.text = Strings.Get("holo.slot_title", ("n", slot + 1));
            block.Status.text = status;
            block.Body.text = body;
            block.Title.color = dim ? _blockTitleDim : _blockTitleColor;
            block.Status.color = dim ? _blockStatusDim : _blockStatusColor;
            block.Body.color = dim ? _blockBodyDim : _blockBodyColor;
            int lines = Mathf.Max(1, LineCount(block.Body, body));
            float bottom = inkTop + _titleToBody + _linePitch * (lines - 1) + _lineInk;
            block.Divider.anchoredPosition = new Vector2(block.Divider.anchoredPosition.x, -(bottom - inkTop + _blockGap * 0.5f));
            return bottom;
        }

        /// <summary>
        /// 쓰는 칸을 top에 놓고 머리말, 흐린 구슬 줄, 써진 글, 깜빡이는 쓰는 자리, 글자 수를 채운다.
        /// p, slot(쓰는 상담 칸), top, _clues, 쓴 글자 수를 사용하며, 쓰는 칸의 자리, 크기, 글을 바꾸고 칸 높이를 반환한다.
        /// </summary>
        private float DrawEditBox(HologramProfile p, int slot, float top)
        {
            string full = FullRecord(p);
            int start = SlotStart(p, slot);
            int written = Mathf.Clamp(HologramRecords.Written(p) - start, 0, Mathf.Max(0, full.Length - start));
            string typed = full.Substring(start, written).TrimEnd(SLOT_BREAK);

            _editTitle.text = Strings.Get("holo.slot_title", ("n", slot + 1));
            _editMaterial.text = string.Join("\n", _clues);
            SetActive(_editMaterialRow.gameObject, _clues.Count > 0);
            float firstLine = _editPadding + _titleToBody;
            _editMaterialRow.anchoredPosition = new Vector2(_editMaterialRow.anchoredPosition.x, -firstLine);
            float bodyTop = firstLine + _linePitch * _clues.Count;
            _editBodyRow.anchoredPosition = new Vector2(_editBodyRow.anchoredPosition.x, -bodyTop);
            _editBody.text = typed;

            // 글자 수는 쓰기와 같은 단위로 띄어쓰기와 줄바꿈을 빼고 센다. 키 한 번에 _charsPerPress만큼 오른다.
            int typedChars = 0;
            foreach (char c in typed)
                if (c != '\n' && c != ' ') typedChars++;
            _charCount.text = Strings.Get("holo.char_count", ("written", typedChars), ("limit", _charLimit));

            Vector2 caret = CaretOf(_editBody, typed, out int typedLines);
            _cursor.anchoredPosition = new Vector2(_editBodyRow.anchoredPosition.x + caret.x, -(bodyTop + caret.y));
            bool blinkOn = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;
            SetActive(_cursor.gameObject, blinkOn);

            float height = slot > 0
                ? Mathf.Max(_editMinHeight, _editBaseHeight + _linePitch * (_clues.Count + typedLines))
                : _editBottom - top;
            _editBox.anchoredPosition = new Vector2(_editBox.anchoredPosition.x, -top);
            _editBox.sizeDelta = new Vector2(_editBox.sizeDelta.x, height);
            return height;
        }

        /// <summary>
        /// 써진 글 끝의 쓰는 자리를 구한다. 글을 그 Text 설정으로 줄을 나눠 보고 마지막 글자 오른쪽에 둔다.
        /// text(글 상자), typed(써진 글), _linePitch, _cursorGap을 사용하며, 첫 줄 잉크 위 끝 기준 자리(오른쪽 +, 아래 +)와 줄 수를 반환한다.
        /// </summary>
        private Vector2 CaretOf(Text text, string typed, out int lines)
        {
            lines = 1;
            if (typed.Length == 0) return Vector2.zero;
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(text.rectTransform.rect.width, 0f));
            _measure.Populate(typed, settings);
            IList<UILineInfo> lineInfos = _measure.lines;
            IList<UICharInfo> chars = _measure.characters;
            lines = Mathf.Max(1, lineInfos.Count);
            int last = typed.Length - 1;
            if (typed[last] == '\n') return new Vector2(0f, _linePitch * (lines - 1));
            int line = 0;
            for (int i = 0; i < lineInfos.Count; i++)
                if (lineInfos[i].startCharIdx <= last) line = i;
            float scale = Mathf.Max(0.0001f, settings.scaleFactor);
            float x = last < chars.Count ? (chars[last].cursorPos.x + chars[last].charWidth) / scale : 0f;
            return new Vector2(text.rectTransform.anchoredPosition.x + x + _cursorGap, _linePitch * line);
        }

        /// <summary>
        /// 글이 Text의 폭에서 몇 줄이 되는지 센다.
        /// text(글 상자)와 value를 사용하며, 줄 수를 반환한다.
        /// </summary>
        private int LineCount(Text text, string value)
        {
            if (string.IsNullOrEmpty(value)) return 1;
            _measure.Populate(value, text.GetGenerationSettings(new Vector2(text.rectTransform.rect.width, 0f)));
            return _measure.lineCount;
        }

        /// <summary>
        /// 사람 고르는 줄을 그린다. 만난 사람이 둘 이상일 때만 만난 사람 수만큼 칸을 켜고, 고른 사람 칸에 밑줄을 긋는다.
        /// HologramRecords.Met과 _selected를 사용하며, 사람 칸의 켜짐, 얼굴, 이름, 글꼴, 색, 밑줄을 바꾼다.
        /// </summary>
        private void DrawTabs()
        {
            IReadOnlyList<HologramProfile> met = HologramRecords.Met;
            for (int i = 0; i < _tabs.Length; i++)
            {
                PersonTab tab = _tabs[i];
                // 만난 사람이 한 명이면 큰 이름이 곧 그 사람이므로 고르는 줄을 두지 않는다.
                bool on = _selected != null && met.Count > 1 && i < met.Count;
                SetActive(tab.Root.gameObject, on);
                if (!on) continue;
                bool chosen = met[i] == _selected;
                tab.Face.sprite = met[i].Avatar != null ? met[i].Avatar : _unknownAvatar;
                tab.Label.text = NameOf(met[i]);
                tab.Label.font = chosen ? _tabSelectedFont : _tabFont;
                tab.Label.color = chosen ? _tabSelectedColor : _tabColor;
                SetActive(tab.Underline.gameObject, chosen);
            }
        }

        /// <summary>
        /// 오브젝트의 켜짐이 다를 때만 바꾼다.
        /// target과 on을 사용하며, target의 켜짐을 바꾼다.
        /// </summary>
        private static void SetActive(GameObject target, bool on)
        {
            if (target.activeSelf != on) target.SetActive(on);
        }
    }
}
