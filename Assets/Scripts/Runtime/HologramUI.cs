using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 책상 오른쪽 상담 기록 홀로그램.
    /// 받침 위 작은 창과 누르면 펼쳐지는 큰 창에 고른 사람의 얼굴, 기본 정보, 상담 기록을 보인다.
    /// 상대가 나가 혼자 남은 시간에는 아무 키나 눌러 상담 기록을 써 넣게 하고, 다 쓰면 알려 준다. 켜고 끈 상태는 씬을 넘어가도 이어진다.
    /// </summary>
    public class HologramUI : MonoBehaviour
    {
        /// <summary>책상 손님과 그 사람의 홀로그램 정보 짝.</summary>
        [Serializable]
        private class GuestProfile
        {
            [SerializeField] private FieldNPC _guest;
            [SerializeField] private HologramProfile _profile;

            public FieldNPC Guest => _guest;
            public HologramProfile Profile => _profile;
        }

        /// <summary>큰 창에서 사람을 고르는 칸 하나. 만난 사람 수만큼 켠다.</summary>
        [Serializable]
        private class PersonTab
        {
            [SerializeField] private Button _button;
            [SerializeField] private Image _frame;
            [SerializeField] private Text _label;

            public Button Button => _button;
            public Image Frame => _frame;
            public Text Label => _label;
        }

        /// <summary>큰 창을 열 때 펼쳐지는 판 한 장. 오른쪽 아래를 붙박은 채 장마다 왼쪽 위가 펼쳐진다.</summary>
        [Serializable]
        private class OpenPanel
        {
            [SerializeField] private RectTransform _rect;
            [Tooltip("이 판이 처음 보이는 장 (1부터 센다)")]
            [SerializeField, Min(1)] private int _firstFrame = 1;
            [Tooltip("장마다 왼쪽 위가 다 펼친 자리에서 오른쪽 아래로 들어간 거리 (화면 px). 장 수보다 짧으면 나머지 장은 다 펼친 크기다")]
            [SerializeField] private Vector2[] _frameInsets = new Vector2[0];

            private Vector2 _fullSize;

            /// <summary>
            /// 프리팹에 놓인 크기를 다 펼친 크기로 기억한다.
            /// _rect의 sizeDelta를 사용하며, _fullSize를 바꾼다.
            /// </summary>
            public void SaveFullSize()
            {
                _fullSize = _rect.sizeDelta;
            }

            /// <summary>
            /// 여는 움직임의 장에 맞춰 판을 보이거나 감추고 크기를 맞춘다.
            /// frame(1부터, 다 열렸으면 장 수보다 큰 값), _firstFrame, _frameInsets를 사용하며, _rect의 켜짐과 크기를 바꾼다.
            /// </summary>
            public void Apply(int frame)
            {
                bool shown = frame >= _firstFrame;
                if (_rect.gameObject.activeSelf != shown) _rect.gameObject.SetActive(shown);
                if (!shown) return;
                Vector2 inset = frame - 1 < _frameInsets.Length ? _frameInsets[frame - 1] : Vector2.zero;
                _rect.sizeDelta = _fullSize - inset;
            }
        }

        // 여러 상담 칸의 글을 한 줄로 이을 때 칸 사이에 넣는 글자. 화면에는 나오지 않는다.
        private const char SLOT_BREAK = '\f';

        private static readonly int BLUR_ID = Shader.PropertyToID("_Blur");

        private static int _closedFrame = -1;

        [Header("연결")]
        [Tooltip("책상 화면 흐름. 창을 보일 때와 열 수 있는 때, 화면 어두움을 읽는다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("받침 자리를 화면 자리로 바꿀 카메라")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("홀로그램 캔버스 전체의 투명도. 화면이 어두워지면 함께 어두워진다")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("이 씬의 책상 손님과 그 사람의 홀로그램 정보. 손님이 방에 들어오면 만난 사람이 된다")]
        [SerializeField] private GuestProfile[] _guests = new GuestProfile[0];

        [Header("받침")]
        [Tooltip("마우스로 이 그림 영역을 누르면 홀로그램을 켜고 끈다")]
        [SerializeField] private Renderer _switchArea;
        [Tooltip("받침의 상태 불빛")]
        [SerializeField] private SpriteRenderer _baseLight;
        [Tooltip("판 빛, 판 반사, 책상 빛. 켜고 끌 때와 대화 칸이 떠 있을 때 투명도가 바뀐다")]
        [SerializeField] private SpriteRenderer[] _lightLayers = new SpriteRenderer[0];
        [Tooltip("작은 창이 떠 있을 자리. 작은 창 아래 가운데가 여기에 붙는다. 받침 판 위에 둔다")]
        [SerializeField] private Transform _windowAnchor;
        [SerializeField] private Color _lightOnColor = new Color(0.65f, 1f, 0.95f, 1f);
        [SerializeField] private Color _lightOffColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        [Tooltip("혼자 남았는데 꺼져 있을 때 불빛이 한 번 깜빡이는 시간 (초)")]
        [SerializeField] private float _lightBlinkSeconds = 0.8f;

        [Header("작은 창")]
        [SerializeField] private RectTransform _smallWindow;
        [Tooltip("작은 창 전체의 투명도와 눌림. 켜고 끌 때 함께 바뀐다")]
        [SerializeField] private CanvasGroup _smallGroup;
        [Tooltip("누르면 큰 창이 열린다")]
        [SerializeField] private Button _smallButton;
        [SerializeField] private Image _smallFace;
        [SerializeField] private Text _smallName;
        [Tooltip("새로 쓸 기록이 있으면 깜빡이는 표시")]
        [SerializeField] private Text _smallNewMark;
        [Tooltip("새 기록 표시가 한 번 깜빡이는 시간 (초)")]
        [SerializeField] private float _newMarkBlinkSeconds = 0.9f;
        [Tooltip("대화 칸이 떠 있는 동안 작은 창과 받침 불빛의 투명도 (1이면 그대로)")]
        [SerializeField, Range(0f, 1f)] private float _talkAlpha = 0.7f;
        [Tooltip("대화 칸이 뜨고 닫힐 때 투명도가 바뀌는 시간 (초)")]
        [SerializeField] private float _talkFadeSeconds = 0.25f;
        [Tooltip("대화 칸이 떠 있는 동안 흐리게 할 홀로그램 글")]
        [SerializeField] private Text[] _blurTexts = new Text[0];
        [Tooltip("글을 흐리게 하는 재질 (EyeMaze/UI Blur Text). Play 때 사본을 만들어 쓴다")]
        [SerializeField] private Material _blurTextMaterial;
        [Tooltip("대화 칸이 떠 있는 동안 글이 번지는 폭 (글꼴 그림 픽셀)")]
        [SerializeField] private float _talkBlur = 1.5f;

        [Header("큰 창")]
        [Tooltip("큰 창 전체. 화면을 덮는 투명한 가림과 창을 자식으로 둔다")]
        [SerializeField] private GameObject _bigWindow;
        [Tooltip("판들을 담는 자리. 작은 창의 오른쪽 아래에 붙고, 판과 글은 이 점을 기준으로 놓인다")]
        [SerializeField] private RectTransform _bigPanel;
        [Tooltip("열 때 펼쳐지는 판. 뒤 판, 가운데 판, 앞 판 순서로 둔다")]
        [SerializeField] private OpenPanel[] _openPanels = new OpenPanel[0];
        [Tooltip("여는 움직임의 장 수. 마지막 장이 지나면 얼굴과 글이 나타난다")]
        [SerializeField, Min(1)] private int _openFrameCount = 6;
        [Tooltip("여는 움직임 한 장이 머무는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _openFrameSeconds = 0.06f;
        [Tooltip("여는 움직임 첫 장에서 작은 창이 눌려 내려가는 거리 (화면 px)")]
        [SerializeField] private Vector2 _smallPressOffset = new Vector2(0f, -4f);
        [Tooltip("판이 다 펼쳐진 뒤 나타나는 얼굴, 글, 버튼 묶음")]
        [SerializeField] private CanvasGroup[] _contentGroups = new CanvasGroup[0];
        [SerializeField] private Image _bigFace;
        [SerializeField] private Text _bigName;
        [Tooltip("기본 정보 항목 이름 (직책, 성별, 키). 정보 줄에서 두 칸 띄움 앞의 글이다")]
        [SerializeField] private Text[] _infoLabels = new Text[0];
        [Tooltip("기본 정보 값. 정보 줄에서 두 칸 띄움 뒤의 글이다")]
        [SerializeField] private Text[] _infoValues = new Text[0];
        [Tooltip("큰 창 아래 조작 안내")]
        [SerializeField] private Text _bigHint;
        [Tooltip("만난 사람을 고르는 칸. 만난 사람 수만큼 앞에서부터 켠다")]
        [SerializeField] private PersonTab[] _tabs = new PersonTab[0];
        [SerializeField] private Color _tabColor = new Color(0.55f, 1f, 0.95f, 0.12f);
        [SerializeField] private Color _tabSelectedColor = new Color(0.55f, 1f, 0.95f, 0.45f);

        [Header("기록 판")]
        [Tooltip("기록 칸을 끌어 내리는 영역. 판 높이는 고정이고, 넘치는 칸은 이 안에서 끌기, 휠, ↑↓로 내린다")]
        [SerializeField] private ScrollRect _recordScroll;
        [Tooltip("끌어 내리는 영역의 가림. 잘리는 쪽에만 글이 흐려지게 한다")]
        [SerializeField] private RectMask2D _recordMask;
        [Tooltip("상담 칸 글. 상담 한 번에 한 칸이고, 채운 칸만 보인다")]
        [SerializeField] private Text[] _recordSlots = new Text[0];
        [Tooltip("칸 안 줄 시작 사이 간격 (화면 px)")]
        [SerializeField] private float _slotLinePitch = 48f;
        [Tooltip("칸 한 줄의 글 상자 높이 (화면 px). 칸의 마지막 줄은 이 높이만큼 차지한다")]
        [SerializeField] private float _slotLineBox = 33f;
        [Tooltip("앞 칸의 마지막 줄 상자 끝에서 다음 칸 시작까지 비우는 거리 (화면 px)")]
        [SerializeField] private float _slotGap = 32f;
        [Tooltip("영역 위 끝에서 첫 칸까지, 마지막 칸에서 영역 아래 끝까지 비우는 거리 (화면 px)")]
        [SerializeField] private float _recordPad = 8f;
        [Tooltip("잘리는 쪽 끝에서 글이 흐려지는 거리 (화면 px)")]
        [SerializeField, Min(0)] private int _edgeFade = 16;
        [Tooltip("↑↓ 키 한 번에 내리는 거리 (화면 px). 기록을 쓰는 동안은 ↑↓도 쓰기로 친다")]
        [SerializeField] private float _keyScrollStep = 48f;
        [Tooltip("쓰는 자리를 알리는 빛 점 글자")]
        [SerializeField] private string _cursorMark = "·";

        [Header("쓰기")]
        [Tooltip("키를 한 번 누를 때 써지는 글자 수 (띄어쓰기와 줄바꿈은 세지 않는다)")]
        [SerializeField, Min(1)] private int _charsPerPress = 1;
        [Tooltip("키를 누르고 있으면 이 시간 (초) 뒤부터 이어 써진다")]
        [SerializeField] private float _holdDelay = 0.4f;
        [Tooltip("키를 누르고 있을 때 1초에 써지는 글자 수")]
        [SerializeField] private float _holdCharsPerSecond = 6f;
        [Tooltip("글자 하나가 빛 점처럼 깜빡이며 다 나타나기까지의 시간 (초)")]
        [SerializeField] private float _dotSeconds = 0.35f;

        [Header("켜고 끄기")]
        [Tooltip("켜고 끌 때 창이 빛 점처럼 깜빡이며 나타나고 사라지는 시간 (초)")]
        [SerializeField] private float _switchSeconds = 0.35f;

        [Header("기록 안내")]
        [Tooltip("혼자 남았는데 꺼진 채로 오래 있으면 화면 아래에 뜨는 한 줄")]
        [SerializeField] private Text _needHint;
        [Tooltip("아무것도 하지 않고 이만큼 (초) 지나면 안내가 뜬다")]
        [SerializeField] private float _needHintDelay = 5f;

        private readonly StringBuilder _sb = new StringBuilder();
        private bool[] _guestWasPresent;
        private HologramProfile _selected;
        private HologramProfile _aloneProfile;
        private Action _onRecordDone;
        private Material _blurMaterial;
        private float[] _appearTimes = new float[0];
        private float _onT = 1f;
        private float _openTime;
        private Vector2 _smallRestPosition;
        private HologramProfile _layoutProfile;
        private string _layoutText;
        private int[] _slotStart = new int[0];
        private float[] _slotTop = new float[0];
        private float[] _slotHeight = new float[0];
        private float _contentHeight;
        private int _writingSlot = -1;
        private readonly TextGenerator _measure = new TextGenerator();
        private float _talkT;
        private float _savedTimeScale = 1f;
        private float _holdTimer;
        private float _holdCarry;
        private float _idleTimer;
        private bool _alone;
        private bool _mouseTyping;

        /// <summary>큰 창이 열려 있는지</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>큰 창이 열려 있거나 이번 프레임에 닫혔으면 true. 닫는 키가 같은 프레임에 게임 입력으로 쓰이지 않게 한다</summary>
        public static bool BlocksInput => IsOpen || Time.frameCount == _closedFrame;

        /// <summary>대화 칸이 떠 있어 작은 창과 받침 불빛을 반투명하게 할 때 곱할 투명도</summary>
        private float TalkAlpha => Mathf.Lerp(1f, _talkAlpha, _talkT);

        /// <summary>혼자 남은 시간에 지금 고른 사람의 기록을 쓸 수 있는지</summary>
        private bool Writable => _alone && _selected != null && _selected == _aloneProfile;

        /// <summary>여는 움직임의 지금 장 (1부터)</summary>
        private int OpenFrame => Mathf.FloorToInt(_openTime / _openFrameSeconds) + 1;

        /// <summary>판이 다 펼쳐져 얼굴과 글이 보이는지</summary>
        private bool OpenDone => OpenFrame > _openFrameCount;

        void Awake()
        {
            _guestWasPresent = new bool[_guests.Length];
            _onT = HologramRecords.On ? 1f : 0f;
            _smallButton.onClick.AddListener(TryOpen);
            for (int i = 0; i < _tabs.Length; i++)
            {
                int index = i;
                _tabs[i].Button.onClick.AddListener(() => SelectMet(index));
            }
            // 재질 애셋을 바꾸지 않게 사본을 만들어 홀로그램 글에 씌운다.
            _blurMaterial = new Material(_blurTextMaterial);
            foreach (Text text in _blurTexts) text.material = _blurMaterial;
            foreach (OpenPanel panel in _openPanels) panel.SaveFullSize();
            _smallRestPosition = _smallWindow.anchoredPosition;
            _bigWindow.SetActive(false);
            _needHint.enabled = false;
        }

        void OnDestroy()
        {
            // 큰 창이 열린 채로 씬이 바뀌면 멈춘 시간을 되돌린다.
            if (IsOpen)
            {
                IsOpen = false;
                Time.timeScale = _savedTimeScale;
            }
            Destroy(_blurMaterial);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TrackGuests();
            bool shown = _flow.HologramShown;
            if (!shown && IsOpen) Close();
            if (!IsOpen) _selected = DefaultSelection();

            ReadToggle(shown);
            _onT = Mathf.MoveTowards(_onT, HologramRecords.On ? 1f : 0f, dt / Mathf.Max(0.01f, _switchSeconds));
            _talkT = Mathf.MoveTowards(_talkT, _flow.DialogueBoxShown ? 1f : 0f, dt / Mathf.Max(0.01f, _talkFadeSeconds));
            _blurMaterial.SetFloat(BLUR_ID, _talkBlur * _talkT);
            if (_onT <= 0f && IsOpen) Close();
            _group.alpha = shown ? 1f - _flow.Fade : 0f;

            UpdateSmallWindow(shown);
            UpdateBaseLight();
            UpdateNeedHint(dt);
            if (IsOpen) UpdateBigWindow(dt);
            else if (shown) ReadOpenKey();
        }

        void LateUpdate()
        {
            // 카메라 뷰포트 좌표를 앵커로 쓰면 도트 화면 여부와 관계없이 받침 위에 맞는다.
            Vector2 anchor = ViewportOf(_windowAnchor);
            SetAnchor(_smallWindow, anchor);
            // 여는 움직임 첫 장에서는 작은 창이 눌려 내려간다.
            _smallWindow.anchoredPosition = _smallRestPosition + (IsOpen && OpenFrame == 1 ? _smallPressOffset : Vector2.zero);
            if (!IsOpen) return;

            // 판들은 작은 창 오른쪽 아래에 붙은 점을 기준으로 놓이고, 판마다 그 근처를 붙박은 채 펼쳐진다.
            SetAnchor(_bigPanel, anchor);
            _bigPanel.anchoredPosition = _smallRestPosition + new Vector2(_smallWindow.rect.width * (1f - _smallWindow.pivot.x), -_smallWindow.rect.height * _smallWindow.pivot.y);
        }

        /// <summary>
        /// 월드 위치를 화면 비율 좌표로 바꾼다.
        /// target과 _worldCamera를 사용하며, 화면 왼쪽 아래 0, 오른쪽 위 1인 좌표를 반환한다.
        /// </summary>
        private Vector2 ViewportOf(Transform target)
        {
            Vector3 vp = _worldCamera.WorldToViewportPoint(target.position);
            return new Vector2(vp.x, vp.y);
        }

        /// <summary>
        /// UI 요소의 앵커를 한 점으로 맞춘다.
        /// rect와 anchor를 사용하며, 값이 다를 때만 rect의 앵커를 바꾼다.
        /// </summary>
        private static void SetAnchor(RectTransform rect, Vector2 anchor)
        {
            if (rect.anchorMin == anchor && rect.anchorMax == anchor) return;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
        }

        /// <summary>
        /// Play를 새로 시작할 때 창 상태를 처음으로 돌린다.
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
        /// leftGuest와 done을 사용하며, _alone, _aloneProfile, _onRecordDone을 바꾼다. 홀로그램 정보가 없거나 이미 다 쓴 사람이면 바로 done을 부른다.
        /// </summary>
        public void BeginAloneTime(FieldNPC leftGuest, Action done)
        {
            HologramProfile profile = ProfileOf(leftGuest);
            // 상담을 마칠 때마다 기록 판의 칸이 하나씩 열린다.
            HologramRecords.AddConsultation(profile);
            if (profile == null || profile.SlotText(HologramRecords.Consulted(profile) - 1).Length == 0)
            {
                // 짝지은 정보나 요약 글이 없으면 쓸 것이 없으므로 알리고 넘어간다.
                Debug.LogWarning($"[HologramUI] '{leftGuest.name}'의 상담 기록 글이 없어 기록 없이 넘어간다. 손님과 홀로그램 정보 짝, 글 key를 확인한다.", this);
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
            _aloneProfile = profile;
            _onRecordDone = done;
            _idleTimer = 0f;
        }

        /// <summary>
        /// 큰 창을 열 수 있으면 연다. 보일 사람이 있고, 켜져 있고, 책상 화면에서 열 수 있는 때이고, 다른 창이 열려 있지 않아야 한다.
        /// _selected, HologramRecords.On, _onT, 흐름 상태, 다른 창의 입력 막기를 사용하며, 열면 IsOpen, _openTime, 시간 흐름을 바꾼다.
        /// </summary>
        private void TryOpen()
        {
            if (IsOpen || _selected == null || !HologramRecords.On || _onT < 1f || !_flow.HologramCanOpen) return;
            if (DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput) return;
            IsOpen = true;
            _bigWindow.SetActive(true);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _holdTimer = 0f;
            _holdCarry = 0f;
            _mouseTyping = false;
            _openTime = 0f;
            ApplyOpenLook();
            ResetAppearTimes();
            _recordScroll.content.anchoredPosition = Vector2.zero;
            // 연 프레임에 프리팹에 저장된 사람 칸이 그대로 보이지 않게 바로 그린다.
            DrawBigWindow();
            // 패드의 확인 버튼이 창 안의 버튼을 누르지 않게 고른 버튼을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// 큰 창을 닫고 멈춘 시간을 되돌린다. 혼자 남은 시간의 기록을 다 썼으면 기록이 끝났다고 알린다.
        /// _savedTimeScale을 사용하며, IsOpen, _closedFrame, 시간 흐름을 바꾼다.
        /// </summary>
        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _closedFrame = Time.frameCount;
            _bigWindow.SetActive(false);
            Time.timeScale = _savedTimeScale;
            if (_alone && RecordComplete(_aloneProfile)) FinishRecord();
        }

        /// <summary>
        /// 혼자 남은 시간을 끝내고 기록이 끝났다고 알린다.
        /// _onRecordDone을 사용하며, _alone, _aloneProfile, _onRecordDone을 비운다.
        /// </summary>
        private void FinishRecord()
        {
            _alone = false;
            _aloneProfile = null;
            Action done = _onRecordDone;
            _onRecordDone = null;
            done?.Invoke();
        }

        /// <summary>
        /// 손님이 방에 막 들어왔으면 그 사람을 만난 사람으로 적는다.
        /// _guests와 손님의 Present를 사용하며, HologramRecords의 만난 사람과 _guestWasPresent를 바꾼다.
        /// </summary>
        private void TrackGuests()
        {
            for (int i = 0; i < _guests.Length; i++)
            {
                bool present = _guests[i].Guest.Present;
                if (present && !_guestWasPresent[i]) HologramRecords.Meet(_guests[i].Profile);
                _guestWasPresent[i] = present;
            }
        }

        /// <summary>
        /// 창을 닫아 둔 동안 보일 사람을 정한다. 방에 있는 사람, 혼자 남은 시간의 사람, 가장 최근에 만난 사람 순서로 고른다.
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
        /// 손님에 짝지은 홀로그램 정보를 찾는다.
        /// guest와 _guests를 사용하며, 찾은 정보(없으면 null)를 반환한다.
        /// </summary>
        private HologramProfile ProfileOf(FieldNPC guest)
        {
            foreach (GuestProfile g in _guests)
                if (g.Guest == guest) return g.Profile;
            return null;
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
        /// 켜고 끄는 입력을 읽는다. 패드 X, 받침 스위치 클릭으로 켜고 끈다. 키보드는 기록을 쓰다 글자 키에 꺼지지 않게 켜고 끄는 키를 두지 않는다.
        /// shown, 마우스·패드 입력, _switchArea를 사용하며, HologramRecords.On을 바꾼다.
        /// </summary>
        private void ReadToggle(bool shown)
        {
            if (!shown || OpeningMonologue.IsPlaying || DialogueLog.BlocksInput) return;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            bool toggle = pad != null && pad.buttonWest.wasPressedThisFrame;
            if (!toggle && mouse != null && mouse.leftButton.wasPressedThisFrame && OverSwitch(mouse)) toggle = true;
            if (!toggle) return;
            HologramRecords.On = !HologramRecords.On;
            _idleTimer = 0f;
            if (!HologramRecords.On) Close();
        }

        /// <summary>
        /// 큰 창을 여는 패드 버튼을 읽는다. 패드 Y로 연다. 키보드는 다른 키를 치다 창이 열리지 않게 여는 키를 두지 않는다.
        /// 패드 입력을 사용하며, 누르면 TryOpen을 부른다.
        /// </summary>
        private void ReadOpenKey()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.buttonNorth.wasPressedThisFrame) TryOpen();
        }

        /// <summary>
        /// 작은 창에 고른 사람의 얼굴, 이름, 새 기록 표시를 보이고, 켜고 끌 때 빛 점처럼 깜빡이며 나타나고 사라지게 한다.
        /// 큰 창이 열려 있으면 감추고, 대화 칸이 떠 있으면 반투명하게 한다.
        /// shown, _selected, _onT, TalkAlpha, 혼자 남은 시간 상태를 사용하며, 작은 창의 그림, 글, 투명도, 눌림을 바꾼다.
        /// </summary>
        private void UpdateSmallWindow(bool shown)
        {
            // 큰 창이 열리면 첫 장에서만 눌린 작은 창이 보이고, 그 뒤로는 판이 펼쳐지므로 감춘다.
            _smallGroup.alpha = IsOpen && OpenFrame > 1 ? 0f : SwitchAlpha(_onT) * TalkAlpha;
            _smallGroup.blocksRaycasts = shown && _onT >= 1f && !IsOpen;
            _smallFace.sprite = _selected != null ? _selected.SmallPhoto : null;
            _smallFace.enabled = _smallFace.sprite != null;
            _smallName.text = _selected != null ? _selected.DisplayName : "";
            bool newRecord = _alone && !RecordComplete(_aloneProfile);
            _smallNewMark.text = Strings.Get("holo.new_record");
            _smallNewMark.enabled = newRecord && Mathf.Repeat(Time.unscaledTime, _newMarkBlinkSeconds) < _newMarkBlinkSeconds * 0.6f;
        }

        /// <summary>
        /// 받침 불빛을 켜짐 상태에 맞춘다. 혼자 남아 쓸 기록이 있는데 꺼져 있으면 깜빡인다.
        /// 판 빛, 판 반사, 책상 빛은 켜고 끌 때 함께 나타나고 사라지며, 대화 칸이 떠 있으면 반투명해진다.
        /// HologramRecords.On, 혼자 남은 시간 상태, _lightBlinkSeconds, _onT, TalkAlpha를 사용하며, _baseLight와 _lightLayers의 색을 바꾼다.
        /// </summary>
        private void UpdateBaseLight()
        {
            bool waiting = _alone && !HologramRecords.On;
            bool lit = HologramRecords.On || (waiting && Mathf.Repeat(Time.unscaledTime, _lightBlinkSeconds) < _lightBlinkSeconds * 0.5f);
            _baseLight.color = lit ? _lightOnColor : _lightOffColor;
            float layerAlpha = SwitchAlpha(_onT) * TalkAlpha;
            foreach (SpriteRenderer layer in _lightLayers)
            {
                Color color = layer.color;
                color.a = layerAlpha;
                layer.color = color;
            }
        }

        /// <summary>
        /// 혼자 남았는데 꺼진 채로 아무것도 하지 않고 기다리면 기록 안내 한 줄을 띄운다. 켜면 안내를 거둔다.
        /// dt, 입력, _needHintDelay를 사용하며, _idleTimer와 _needHint를 바꾼다.
        /// </summary>
        private void UpdateNeedHint(float dt)
        {
            bool waiting = _alone && !HologramRecords.On;
            if (!waiting)
            {
                _idleTimer = 0f;
                _needHint.enabled = false;
                return;
            }
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if ((kb != null && kb.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame)) _idleTimer = 0f;
            else _idleTimer += dt;
            if (_idleTimer >= _needHintDelay) _needHint.enabled = true;
            _needHint.text = Strings.Get("holo.need_record");
        }

        /// <summary>
        /// 열린 큰 창을 한 프레임 진행한다. 창을 늘리고, 닫기와 사람 고르기 입력을 읽고, 다 늘어났고 쓸 수 있으면 쓰기 입력을 읽고, 창의 글을 갱신한다.
        /// dt, 입력을 사용하며, _openTime, 고른 사람, 쓴 글자 수, 창의 글과 그림을 바꾼다. 다 써도 플레이어가 닫을 때까지 창을 그대로 둔다.
        /// </summary>
        private void UpdateBigWindow(float dt)
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            // 닫기는 Esc, 패드 B, 닫기 버튼으로만 한다.
            bool close = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (close)
            {
                Close();
                return;
            }
            int step = 0;
            if ((kb != null && kb.leftArrowKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame)) step = -1;
            if ((kb != null && kb.rightArrowKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame)) step = 1;
            if (step != 0) StepSelection(step);

            _openTime += dt;
            ApplyOpenLook();
            bool writing = Writable && !RecordComplete(_selected);
            if (OpenDone && writing) ReadTyping(dt, kb, pad);
            DrawBigWindow();
            UpdateRecordScroll(kb, OpenDone && !writing);
        }

        /// <summary>
        /// 쓰기 입력을 읽는다. 새로 누른 키, 버튼이 아닌 곳의 클릭, 패드 A는 한 번에 정한 글자 수를 쓰고, 누르고 있으면 천천히 이어 쓴다.
        /// dt, kb, pad, 마우스, _charsPerPress, _holdDelay, _holdCharsPerSecond를 사용하며, 쓴 글자 수와 누름 시간을 바꾼다.
        /// </summary>
        private void ReadTyping(float dt, Keyboard kb, Gamepad pad)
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
            // 받침 스위치를 누른 클릭은 켜고 끄기로, 넘치는 기록 판 위의 클릭은 끌어 내리기로 쓰므로 쓰기로 치지 않는다.
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOnButton(mouse) && !OverSwitch(mouse) && !OverScrollingRecord(mouse))
            {
                press = true;
                _mouseTyping = true;
            }
            if (pad != null && pad.buttonSouth.wasPressedThisFrame) press = true;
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
            holding |= _mouseTyping || (pad != null && pad.buttonSouth.isPressed);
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
        /// 마우스가 창 안의 버튼(사람 칸) 위에 있는지 확인한다. 버튼을 누른 클릭은 쓰기로 치지 않는다.
        /// mouse와 EventSystem을 사용하며, 버튼 위면 true를 반환한다.
        /// </summary>
        private static bool PointerOnButton(Mouse mouse)
        {
            EventSystem system = EventSystem.current;
            if (system == null) return false;
            var data = new PointerEventData(system) { position = mouse.position.ReadValue() };
            var hits = new List<RaycastResult>();
            system.RaycastAll(data, hits);
            foreach (RaycastResult hit in hits)
                if (hit.gameObject.GetComponentInParent<Selectable>() != null) return true;
            return false;
        }

        /// <summary>
        /// 고른 사람의 기록을 정한 글자 수만큼 더 쓴다. 띄어쓰기와 줄바꿈은 세지 않고 함께 넘긴다.
        /// count를 사용하며, 쓴 글자 수와 글자가 나타난 시각을 바꾼다.
        /// </summary>
        private void Type(int count)
        {
            string full = FullRecord(_selected);
            int written = HologramRecords.Written(_selected);
            if (written >= full.Length) return;
            EnsureAppearTimes(full.Length);
            int target = written;
            int added = 0;
            while (target < full.Length && added < count)
            {
                char c = full[target++];
                if (c != ' ' && c != '\n' && c != SLOT_BREAK) added++;
            }
            while (target < full.Length && (full[target] == ' ' || full[target] == '\n' || full[target] == SLOT_BREAK)) target++;
            float now = Time.unscaledTime;
            for (int i = written; i < target; i++) _appearTimes[i] = now;
            HologramRecords.SetWritten(_selected, target);
            _idleTimer = 0f;
        }

        /// <summary>
        /// 다른 만난 사람으로 고른 사람을 옮긴다.
        /// step(-1 앞, 1 뒤)과 HologramRecords.Met을 사용하며, _selected와 글자 나타난 시각을 바꾼다.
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
            ResetAppearTimes();
        }

        /// <summary>
        /// 사람 칸을 눌러 그 사람을 고른다.
        /// index(칸 순서)와 HologramRecords.Met을 사용하며, _selected와 글자 나타난 시각을 바꾼다.
        /// </summary>
        private void SelectMet(int index)
        {
            if (!IsOpen || index >= HologramRecords.Met.Count) return;
            _selected = HologramRecords.Met[index];
            ResetAppearTimes();
        }

        /// <summary>
        /// 큰 창의 얼굴, 이름, 기본 정보, 기록, 사람 칸, 조작 안내를 고른 사람에 맞게 그린다.
        /// _selected, 쓴 글자 수, 글자 나타난 시각, 혼자 남은 시간 상태를 사용하며, 큰 창의 그림과 글을 바꾼다.
        /// </summary>
        private void DrawBigWindow()
        {
            _bigFace.sprite = _selected != null ? _selected.Photo : null;
            _bigFace.enabled = _bigFace.sprite != null;
            _bigName.text = _selected != null ? _selected.DisplayName : "";
            DrawInfo();
            DrawRecord();
            _bigHint.text = Strings.Get(Writable ? "holo.write_hint" : "holo.view_hint");

            IReadOnlyList<HologramProfile> met = HologramRecords.Met;
            for (int i = 0; i < _tabs.Length; i++)
            {
                // 만난 사람이 한 명이면 이름표가 곧 그 사람이므로 고르는 칸을 두지 않는다.
                bool on = met.Count > 1 && i < met.Count;
                if (_tabs[i].Button.gameObject.activeSelf != on) _tabs[i].Button.gameObject.SetActive(on);
                if (!on) continue;
                _tabs[i].Label.text = met[i].DisplayName;
                _tabs[i].Frame.color = met[i] == _selected ? _tabSelectedColor : _tabColor;
            }
        }

        /// <summary>
        /// 기본 정보 줄을 항목 이름과 값으로 나눠 그린다. 한 줄은 "항목  값"처럼 두 칸을 띄워 적는다.
        /// _selected의 기본 정보, _infoLabels, _infoValues를 사용하며, 항목 이름과 값 글을 바꾼다.
        /// </summary>
        private void DrawInfo()
        {
            string[] lines = _selected != null ? _selected.InfoText().Split('\n') : new string[0];
            for (int i = 0; i < _infoLabels.Length; i++)
            {
                string line = i < lines.Length ? lines[i] : "";
                int cut = line.IndexOf("  ", StringComparison.Ordinal);
                _infoLabels[i].text = cut >= 0 ? line.Substring(0, cut).Trim() : "";
                _infoValues[i].text = cut >= 0 ? line.Substring(cut).Trim() : line.Trim();
            }
        }

        /// <summary>
        /// 기록 판의 칸을 그린다. 쓴 글자가 있는 칸과 지금 쓰는 칸만 보이고, 막 쓴 글자는 빛 점이 찍히듯 깜빡이며 나타난다.
        /// _selected, 쓴 글자 수, 칸 자리, _appearTimes를 사용하며, 칸 글과 켜짐, _writingSlot을 바꾼다.
        /// </summary>
        private void DrawRecord()
        {
            string full = _selected != null ? FullRecord(_selected) : "";
            int written = _selected != null ? Mathf.Min(HologramRecords.Written(_selected), full.Length) : 0;
            bool writable = Writable && written < full.Length;
            _writingSlot = -1;
            if (written == 0 && !writable)
            {
                // 쓴 기록이 없으면 첫 칸 자리에 빈 기록 안내를 보인다.
                string empty = Strings.Get("holo.record_empty");
                if (_layoutProfile != _selected || _layoutText != empty) LayoutSlots(empty);
                for (int i = 0; i < _recordSlots.Length; i++) SetSlot(i, i == 0, empty);
                return;
            }
            if (_layoutProfile != _selected || _layoutText != full) LayoutSlots(full);
            EnsureAppearTimes(full.Length);
            for (int i = 0; i < _recordSlots.Length; i++)
            {
                bool exists = i < _slotStart.Length;
                int length = exists ? SlotLength(full, i) : 0;
                int local = exists ? Mathf.Clamp(written - _slotStart[i], 0, length) : 0;
                bool writingHere = writable && exists && written >= _slotStart[i] && written <= _slotStart[i] + length;
                if (writingHere) _writingSlot = i;
                bool on = exists && (local > 0 || writingHere);
                SetSlot(i, on, on ? SlotDisplay(full, _slotStart[i], local, writingHere) : "");
            }
        }

        /// <summary>
        /// 칸 하나를 켜거나 끄고, 켜면 자리와 글을 맞춘다.
        /// index, on, text, _slotTop을 사용하며, 칸 글의 켜짐, 자리, 글을 바꾼다.
        /// </summary>
        private void SetSlot(int index, bool on, string text)
        {
            Text slot = _recordSlots[index];
            if (slot.gameObject.activeSelf != on) slot.gameObject.SetActive(on);
            if (!on) return;
            Vector2 pos = slot.rectTransform.anchoredPosition;
            slot.rectTransform.anchoredPosition = new Vector2(pos.x, -_slotTop[index]);
            slot.text = text;
        }

        /// <summary>
        /// 칸마다 다 쓴 글 기준으로 줄 수를 재어 자리와 높이를 정한다. 쓰는 동안 칸이 움직이지 않게 다 쓴 글로 잰다.
        /// full(칸 나눔 글자로 이은 글), _recordSlots, 칸 간격 값을 사용하며, 칸 자리 표와 끌어 내릴 내용 높이를 바꾼다.
        /// </summary>
        private void LayoutSlots(string full)
        {
            _layoutProfile = _selected;
            _layoutText = full;
            string[] parts = full.Split(SLOT_BREAK);
            _slotStart = new int[parts.Length];
            _slotTop = new float[parts.Length];
            _slotHeight = new float[parts.Length];
            float y = _recordPad;
            int start = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                Text measureText = _recordSlots[Mathf.Min(i, _recordSlots.Length - 1)];
                int lines = Mathf.Max(1, LineCount(measureText, parts[i]));
                _slotStart[i] = start;
                _slotTop[i] = y;
                _slotHeight[i] = (lines - 1) * _slotLinePitch + _slotLineBox;
                y += _slotHeight[i] + _slotGap;
                start += parts[i].Length + 1;
            }
            _contentHeight = y - _slotGap + _recordPad;
            RectTransform content = _recordScroll.content;
            content.sizeDelta = new Vector2(content.sizeDelta.x, _contentHeight);
        }

        /// <summary>
        /// 글이 칸 너비에서 몇 줄로 나뉘는지 잰다.
        /// text(칸 글 설정)와 line을 사용하며, 줄 수를 반환한다.
        /// </summary>
        private int LineCount(Text text, string line)
        {
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(text.rectTransform.rect.width, 0f));
            _measure.Populate(line, settings);
            return _measure.lineCount;
        }

        /// <summary>
        /// 칸 하나의 글자 수를 구한다.
        /// full과 index, _slotStart를 사용하며, 칸 나눔 글자를 뺀 그 칸의 글자 수를 반환한다.
        /// </summary>
        private int SlotLength(string full, int index)
        {
            int end = index + 1 < _slotStart.Length ? _slotStart[index + 1] - 1 : full.Length;
            return end - _slotStart[index];
        }

        /// <summary>
        /// 칸 하나에 보일 글을 만든다. 쓴 글자까지만 보이고, 막 쓴 글자는 밝기가 들쭉날쭉하게 오르다가 자리를 잡는다. 쓰는 칸이면 끝에 깜빡이는 빛 점을 붙인다.
        /// full, start, written(칸 안에서 쓴 글자 수), cursor, _appearTimes, _dotSeconds, 칸 글 색을 사용하며, 서식이 든 글을 반환한다.
        /// </summary>
        private string SlotDisplay(string full, int start, int written, bool cursor)
        {
            float now = Time.unscaledTime;
            Color baseColor = _recordSlots[0].color;
            _sb.Clear();
            for (int i = start; i < start + written; i++)
            {
                char c = full[i];
                float age = now - _appearTimes[i];
                if (c == '\n' || age >= _dotSeconds)
                {
                    _sb.Append(c);
                    continue;
                }
                float p = Mathf.Clamp01(age / Mathf.Max(0.01f, _dotSeconds));
                float flicker = Mathf.Repeat(i * 0.618f + age * 23f, 1f) > 0.4f ? 1f : 0.35f;
                Color c2 = baseColor;
                c2.a *= p * flicker;
                _sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(c2)).Append('>').Append(c).Append("</color>");
            }
            if (cursor && Mathf.Repeat(now, 0.8f) < 0.5f) _sb.Append(_cursorMark);
            return _sb.ToString();
        }

        /// <summary>
        /// 기록 판을 끌어 내리는 위치를 맞춘다. 쓰는 동안은 쓰는 칸이 보이게 따라가고 끌거나 휠로 내릴 수 없다. 쓰지 않을 때는 끌기, 휠, ↑↓로 내린다. 잘리는 쪽 끝에만 글이 흐려지게 한다.
        /// kb, keysScroll(↑↓로 내릴 수 있는지), _writingSlot, 칸 자리, _keyScrollStep, _edgeFade를 사용하며, 끌 수 있는지, 내용 위치, 가림의 흐림 범위를 바꾼다.
        /// </summary>
        private void UpdateRecordScroll(Keyboard kb, bool keysScroll)
        {
            RectTransform content = _recordScroll.content;
            float view = _recordScroll.viewport.rect.height;
            float max = Mathf.Max(0f, _contentHeight - view);
            // 쓰는 동안은 끌 수 없게 해서 판 위 클릭도 쓰기로 친다.
            _recordScroll.vertical = max > 0f && _writingSlot < 0;
            float y = content.anchoredPosition.y;
            if (keysScroll && kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame) y -= _keyScrollStep;
                if (kb.downArrowKey.wasPressedThisFrame) y += _keyScrollStep;
            }
            if (_writingSlot >= 0 && _writingSlot < _slotTop.Length)
            {
                // 쓰는 칸 전체가 영역 안에 들어오게 따라간다.
                float bottom = _slotTop[_writingSlot] + _slotHeight[_writingSlot] + _recordPad;
                if (bottom - y > view) y = bottom - view;
                if (_slotTop[_writingSlot] - _recordPad < y) y = _slotTop[_writingSlot] - _recordPad;
            }
            y = Mathf.Clamp(y, 0f, max);
            if (!Mathf.Approximately(y, content.anchoredPosition.y)) content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);

            // 잘리지 않는 쪽은 가림을 흐림 거리만큼 밖으로 넓혀 흐려지지 않게 한다.
            bool clipTop = y > 0.5f;
            bool clipBottom = y < max - 0.5f;
            _recordMask.softness = new Vector2Int(0, _edgeFade);
            _recordMask.padding = new Vector4(0f, clipBottom ? 0f : -_edgeFade, 0f, clipTop ? 0f : -_edgeFade);
        }

        /// <summary>
        /// 마우스가 넘쳐서 끌어 내릴 수 있는 기록 판 위에 있는지 확인한다.
        /// mouse, _recordScroll을 사용하며, 끌 수 있는 판 위면 true를 반환한다.
        /// </summary>
        private bool OverScrollingRecord(Mouse mouse)
        {
            if (!_recordScroll.vertical) return false;
            Canvas canvas = _recordScroll.viewport.GetComponentInParent<Canvas>();
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(_recordScroll.viewport, mouse.position.ReadValue(), cam);
        }

        /// <summary>
        /// 글자 나타난 시각 표의 길이를 맞춘다. 새로 늘어난 칸은 이미 나타난 글자로 둔다.
        /// length를 사용하며, _appearTimes를 바꾼다.
        /// </summary>
        private void EnsureAppearTimes(int length)
        {
            if (_appearTimes.Length == length) return;
            int old = _appearTimes.Length;
            Array.Resize(ref _appearTimes, length);
            for (int i = old; i < length; i++) _appearTimes[i] = float.NegativeInfinity;
        }

        /// <summary>
        /// 모든 글자를 이미 나타난 글자로 둔다. 창을 다시 열거나 사람을 바꾸면 다 쓴 글이 바로 보이게 한다.
        /// 입력값은 없으며, _appearTimes를 바꾼다.
        /// </summary>
        private void ResetAppearTimes()
        {
            for (int i = 0; i < _appearTimes.Length; i++) _appearTimes[i] = float.NegativeInfinity;
        }

        /// <summary>
        /// 켜고 끄는 중의 창 투명도를 구한다. 다 켜지거나 꺼진 때는 그대로이고, 그 사이에는 빛 점처럼 깜빡인다.
        /// t(0 꺼짐 ~ 1 켜짐)를 사용하며, 투명도를 반환한다.
        /// </summary>
        private static float SwitchAlpha(float t)
        {
            if (t <= 0f || t >= 1f) return t;
            float flicker = Mathf.Repeat(Time.unscaledTime * 31f, 1f) > 0.5f ? 1f : 0.4f;
            return t * flicker;
        }

        /// <summary>
        /// 여는 움직임의 장에 맞춰 판을 펼친다. 판이 다 펼쳐진 뒤에 얼굴과 글, 버튼이 나타난다.
        /// _openTime, _openPanels, _contentGroups를 사용하며, 판의 켜짐과 크기, 묶음의 투명도와 눌림을 바꾼다.
        /// </summary>
        private void ApplyOpenLook()
        {
            int frame = OpenDone ? int.MaxValue : OpenFrame;
            foreach (OpenPanel panel in _openPanels) panel.Apply(frame);
            foreach (CanvasGroup group in _contentGroups)
            {
                group.alpha = OpenDone ? 1f : 0f;
                group.blocksRaycasts = OpenDone;
            }
        }

        /// <summary>
        /// 마우스가 받침 스위치 그림 영역 안에 있는지 확인한다.
        /// mouse와 _switchArea를 사용하며, 안이면 true를 반환한다.
        /// </summary>
        private bool OverSwitch(Mouse mouse)
        {
            return _switchArea.bounds.Contains(MouseWorld(mouse));
        }

        /// <summary>
        /// 마우스의 화면 위치를 월드 좌표로 바꾼다. 카메라가 낮은 해상도 텍스처에 그려도 화면 비율로 계산한다.
        /// mouse와 _worldCamera를 사용하며, 월드 좌표(z는 받침 스위치와 같은 깊이)를 반환한다.
        /// </summary>
        private Vector3 MouseWorld(Mouse mouse)
        {
            Vector2 m = mouse.position.ReadValue();
            Vector3 v = new Vector3(m.x / Mathf.Max(1, Screen.width), m.y / Mathf.Max(1, Screen.height), 0f);
            Vector3 p = _worldCamera.ViewportToWorldPoint(v);
            p.z = _switchArea.bounds.center.z;
            return p;
        }
    }
}
