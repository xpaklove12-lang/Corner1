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
    /// 상대가 나가 혼자 남은 시간에는 빛 자판으로 상담 기록을 써 넣게 하고, 다 쓰면 알려 준다. 켜고 끈 상태는 씬을 넘어가도 이어진다.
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

        /// <summary>빛 자판 그림 속 키 하나의 자리. 자판 그림 왼쪽 아래 0, 오른쪽 위 1인 비율로 적는다.</summary>
        [Serializable]
        private class KeyArea
        {
            [SerializeField] private Key _key;
            [SerializeField] private Rect _area;

            public Key Key => _key;
            public Rect Area => _area;
        }

        private static readonly int BLUR_ID = Shader.PropertyToID("_Blur");

        private static readonly Key[] LETTER_KEYS =
        {
            Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L, Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.P,
            Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M,
        };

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
        [Tooltip("빛 자판을 비추는 받침 앞면 렌즈 자리. 자판 위 가운데가 여기에 붙는다")]
        [SerializeField] private Transform _lensAnchor;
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
        [Tooltip("작은 창 자리에서 늘어나는 창. 오른쪽 아래가 작은 창의 오른쪽 아래에 붙은 채 위와 왼쪽으로 커진다")]
        [SerializeField] private RectTransform _bigPanel;
        [Tooltip("늘어나는 창의 틀. 늘어나는 동안은 빈 틀, 다 늘어나면 칸이 그려진 틀을 보인다")]
        [SerializeField] private Image _bigFrame;
        [SerializeField] private Sprite _growFrameSprite;
        [SerializeField] private Sprite _fullFrameSprite;
        [Tooltip("다 늘어난 뒤 나타나는 글, 얼굴, 버튼")]
        [SerializeField] private CanvasGroup _bigContent;
        [Tooltip("다 늘어난 창의 크기")]
        [SerializeField] private Vector2 _bigSize = new Vector2(1280f, 760f);
        [Tooltip("작은 창에서 큰 창으로 늘어나는 시간 (초)")]
        [SerializeField] private float _openSeconds = 0.25f;
        [SerializeField] private Image _bigFace;
        [SerializeField] private Text _bigName;
        [SerializeField] private Text _bigInfo;
        [SerializeField] private Text _recordBody;
        [Tooltip("큰 창 아래 조작 안내")]
        [SerializeField] private Text _bigHint;
        [SerializeField] private Button _closeButton;
        [Tooltip("만난 사람을 고르는 칸. 만난 사람 수만큼 앞에서부터 켠다")]
        [SerializeField] private PersonTab[] _tabs = new PersonTab[0];
        [SerializeField] private Color _tabColor = new Color(0.55f, 1f, 0.95f, 0.12f);
        [SerializeField] private Color _tabSelectedColor = new Color(0.55f, 1f, 0.95f, 0.45f);

        [Header("빛 자판")]
        [Tooltip("혼자 남은 시간에 큰 창을 열면 켜지는 자판 그림")]
        [SerializeField] private RawImage _keyboard;
        [Tooltip("누른 키 자리에서 빛나는 그림. 자판의 자식으로 둔다")]
        [SerializeField] private Image _keyGlow;
        [Tooltip("자판 그림 속 키 자리. 여기 없는 키는 눌러도 써지지만 빛나지 않는다")]
        [SerializeField] private KeyArea[] _keyAreas = new KeyArea[0];
        [Tooltip("켜면 마우스 둘러보기로 받침이 내려가 자판이 화면 아래로 잘릴 때, 렌즈에 붙인 채 화면 안에 들어오게 줄인다")]
        [SerializeField] private bool _fitKeyboardToScreen;
        [Tooltip("자판을 줄일 때 화면 아래에 남길 여백 (UI 단위)")]
        [SerializeField] private float _keyboardBottomMargin = 8f;
        [Tooltip("자판을 줄일 때 가장 작은 배율")]
        [SerializeField, Range(0.3f, 1f)] private float _keyboardMinScale = 0.5f;
        [Tooltip("누른 키의 빛이 사라지는 시간 (초)")]
        [SerializeField] private float _glowFadeSeconds = 0.3f;

        [Header("쓰기")]
        [Tooltip("키를 한 번 누를 때 써지는 글자 수 (띄어쓰기와 줄바꿈은 세지 않는다)")]
        [SerializeField, Min(1)] private int _charsPerPress = 2;
        [Tooltip("키를 누르고 있으면 이 시간 (초) 뒤부터 이어 써진다")]
        [SerializeField] private float _holdDelay = 0.4f;
        [Tooltip("키를 누르고 있을 때 1초에 써지는 글자 수")]
        [SerializeField] private float _holdCharsPerSecond = 6f;
        [Tooltip("글자 하나가 빛 점처럼 깜빡이며 다 나타나기까지의 시간 (초)")]
        [SerializeField] private float _dotSeconds = 0.35f;
        [Tooltip("다 쓴 뒤 큰 창이 닫히기까지 기다리는 시간 (초)")]
        [SerializeField] private float _doneHoldSeconds = 1.5f;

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
        private float _openT;
        private float _talkT;
        private float _savedTimeScale = 1f;
        private float _doneTimer = -1f;
        private float _holdTimer;
        private float _holdCarry;
        private float _glowT;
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

        void Awake()
        {
            _guestWasPresent = new bool[_guests.Length];
            _onT = HologramRecords.On ? 1f : 0f;
            _smallButton.onClick.AddListener(TryOpen);
            _closeButton.onClick.AddListener(Close);
            for (int i = 0; i < _tabs.Length; i++)
            {
                int index = i;
                _tabs[i].Button.onClick.AddListener(() => SelectMet(index));
            }
            // 재질 애셋을 바꾸지 않게 사본을 만들어 홀로그램 글에 씌운다.
            _blurMaterial = new Material(_blurTextMaterial);
            foreach (Text text in _blurTexts) text.material = _blurMaterial;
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
            UpdateGlow(dt);
        }

        void LateUpdate()
        {
            // 카메라 뷰포트 좌표를 앵커로 쓰면 도트 화면 여부와 관계없이 받침 위에 맞는다.
            Vector2 anchor = ViewportOf(_windowAnchor);
            SetAnchor(_smallWindow, anchor);
            if (!IsOpen) return;

            // 큰 창은 작은 창 오른쪽 아래에 붙은 채 작은 창 크기에서 다 늘어난 크기로 커진다.
            SetAnchor(_bigPanel, anchor);
            _bigPanel.anchoredPosition = new Vector2(_smallWindow.rect.width * (1f - _smallWindow.pivot.x), 0f);
            _bigPanel.sizeDelta = Vector2.Lerp(_smallWindow.rect.size, _bigSize, Mathf.SmoothStep(0f, 1f, _openT));
            Vector2 lens = ViewportOf(_lensAnchor);
            var keyboardRect = (RectTransform)_keyboard.transform;
            SetAnchor(keyboardRect, lens);
            if (_fitKeyboardToScreen)
            {
                float room = lens.y * ((RectTransform)keyboardRect.parent).rect.height - _keyboardBottomMargin;
                float scale = Mathf.Clamp(room / Mathf.Max(1f, keyboardRect.rect.height), _keyboardMinScale, 1f);
                keyboardRect.localScale = new Vector3(scale, scale, 1f);
            }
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
            if (profile == null || profile.RecordText().Length == 0)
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
        /// _selected, HologramRecords.On, _onT, 흐름 상태, 다른 창의 입력 막기를 사용하며, 열면 IsOpen, _openT, 시간 흐름을 바꾼다.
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
            _openT = 0f;
            ApplyOpenLook();
            ResetAppearTimes();
            // 연 프레임에 프리팹에 저장된 사람 칸과 자판이 그대로 보이지 않게 바로 그린다.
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
            _doneTimer = -1f;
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
            return profile != null && HologramRecords.Written(profile) >= profile.RecordText().Length;
        }

        /// <summary>
        /// 켜고 끄는 입력을 읽는다. O 키, 패드 X, 받침 스위치 클릭으로 켜고 끈다.
        /// shown, 키보드·마우스·패드 입력, _switchArea를 사용하며, HologramRecords.On을 바꾼다.
        /// </summary>
        private void ReadToggle(bool shown)
        {
            if (!shown || OpeningMonologue.IsPlaying || DialogueLog.BlocksInput) return;
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            bool toggle = (kb != null && kb.oKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame);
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
            // 큰 창이 열리면 작은 창이 늘어나 큰 창이 된 것이므로 작은 창은 감춘다.
            _smallGroup.alpha = IsOpen ? 0f : SwitchAlpha(_onT) * TalkAlpha;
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
        /// 열린 큰 창을 한 프레임 진행한다. 창을 늘리고, 닫기와 사람 고르기 입력을 읽고, 다 늘어났고 쓸 수 있으면 쓰기 입력을 읽고, 창의 글과 자판을 갱신한다.
        /// dt, 입력, _openSeconds를 사용하며, _openT, 고른 사람, 쓴 글자 수, 창의 글과 그림을 바꾼다. 다 쓰면 잠시 뒤 창을 닫는다.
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

            _openT = Mathf.MoveTowards(_openT, 1f, dt / Mathf.Max(0.01f, _openSeconds));
            ApplyOpenLook();
            if (_openT >= 1f && Writable && !RecordComplete(_selected)) ReadTyping(dt, kb, pad);
            if (_alone && RecordComplete(_aloneProfile))
            {
                if (_doneTimer < 0f) _doneTimer = _doneHoldSeconds;
                _doneTimer -= dt;
                if (_doneTimer <= 0f)
                {
                    Close();
                    return;
                }
            }
            DrawBigWindow();
        }

        /// <summary>
        /// 쓰기 입력을 읽는다. 새로 누른 키, 버튼이 아닌 곳의 클릭, 패드 A는 한 번에 정한 글자 수를 쓰고, 누르고 있으면 천천히 이어 쓴다.
        /// dt, kb, pad, 마우스, _charsPerPress, _holdDelay, _holdCharsPerSecond를 사용하며, 쓴 글자 수와 누름 시간을 바꾼다.
        /// </summary>
        private void ReadTyping(float dt, Keyboard kb, Gamepad pad)
        {
            Mouse mouse = Mouse.current;
            Key pressed = Key.None;
            bool press = false;
            if (kb != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.wasPressedThisFrame || !TypingKey(key.keyCode)) continue;
                    pressed = key.keyCode;
                    press = true;
                    break;
                }
            }
            // 받침 스위치를 누른 클릭은 켜고 끄기로 쓰므로 쓰기로 치지 않는다.
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOnButton(mouse) && !OverSwitch(mouse))
            {
                press = true;
                _mouseTyping = true;
            }
            if (pad != null && pad.buttonSouth.wasPressedThisFrame) press = true;
            if (press)
            {
                Type(_charsPerPress, pressed);
                _holdTimer = 0f;
                _holdCarry = 0f;
                return;
            }

            Key held = Key.None;
            bool holding = false;
            if (kb != null)
            {
                foreach (KeyControl key in kb.allKeys)
                {
                    if (key == null || !key.isPressed || !TypingKey(key.keyCode)) continue;
                    held = key.keyCode;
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
                Type(1, held);
            }
        }

        /// <summary>
        /// 키가 쓰기로 치는 키인지 확인한다. 열고 닫는 키, 사람 고르는 키, 켜고 끄는 키, 보조 키는 치지 않는다.
        /// key를 사용하며, 쓰기로 치면 true를 반환한다.
        /// </summary>
        private static bool TypingKey(Key key)
        {
            switch (key)
            {
                case Key.O:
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
        /// 마우스가 창 안의 버튼(닫기, 사람 칸) 위에 있는지 확인한다. 버튼을 누른 클릭은 쓰기로 치지 않는다.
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
        /// count와 key(빛낼 키, 없으면 아무 글자 키)를 사용하며, 쓴 글자 수, 글자가 나타난 시각, 누른 키의 빛을 바꾼다.
        /// </summary>
        private void Type(int count, Key key)
        {
            string full = _selected.RecordText();
            int written = HologramRecords.Written(_selected);
            if (written >= full.Length) return;
            EnsureAppearTimes(full.Length);
            int target = written;
            int added = 0;
            while (target < full.Length && added < count)
            {
                char c = full[target++];
                if (c != ' ' && c != '\n') added++;
            }
            while (target < full.Length && (full[target] == ' ' || full[target] == '\n')) target++;
            float now = Time.unscaledTime;
            for (int i = written; i < target; i++) _appearTimes[i] = now;
            HologramRecords.SetWritten(_selected, target);
            Glow(key);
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
        /// 큰 창의 얼굴, 이름, 기본 정보, 기록, 사람 칸, 조작 안내, 빛 자판을 고른 사람에 맞게 그린다.
        /// _selected, 쓴 글자 수, 글자 나타난 시각, 혼자 남은 시간 상태를 사용하며, 큰 창의 그림과 글을 바꾼다.
        /// </summary>
        private void DrawBigWindow()
        {
            _bigFace.sprite = _selected != null ? _selected.Photo : null;
            _bigFace.enabled = _bigFace.sprite != null;
            _bigName.text = _selected != null ? _selected.DisplayName : "";
            _bigInfo.text = _selected != null ? _selected.InfoText() : "";
            _recordBody.text = RecordDisplay();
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

            bool keyboardOn = Writable;
            if (_keyboard.gameObject.activeSelf != keyboardOn) _keyboard.gameObject.SetActive(keyboardOn);
        }

        /// <summary>
        /// 기록 칸에 보일 글을 만든다. 쓴 글자까지만 보이고, 막 쓴 글자는 빛 점이 찍히듯 깜빡이며 나타난다. 쓸 수 있으면 끝에 깜빡이는 자리 표시를 붙인다.
        /// _selected, 쓴 글자 수, _appearTimes, _dotSeconds, _recordBody 색을 사용하며, 기록 칸 글(서식 포함)을 반환한다.
        /// </summary>
        private string RecordDisplay()
        {
            if (_selected == null) return "";
            string full = _selected.RecordText();
            int written = Mathf.Min(HologramRecords.Written(_selected), full.Length);
            bool writable = Writable && written < full.Length;
            if (written == 0 && !writable) return Strings.Get("holo.record_empty");
            EnsureAppearTimes(full.Length);
            float now = Time.unscaledTime;
            Color baseColor = _recordBody.color;
            _sb.Clear();
            for (int i = 0; i < written; i++)
            {
                char c = full[i];
                float age = now - _appearTimes[i];
                if (c == '\n' || age >= _dotSeconds)
                {
                    _sb.Append(c);
                    continue;
                }
                // 막 쓴 글자는 점이 찍히듯 밝기가 들쭉날쭉하게 오르다가 자리를 잡는다.
                float p = Mathf.Clamp01(age / Mathf.Max(0.01f, _dotSeconds));
                float flicker = Mathf.Repeat(i * 0.618f + age * 23f, 1f) > 0.4f ? 1f : 0.35f;
                Color c2 = baseColor;
                c2.a *= p * flicker;
                _sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(c2)).Append('>').Append(c).Append("</color>");
            }
            if (writable && Mathf.Repeat(now, 0.8f) < 0.5f) _sb.Append('_');
            return _sb.ToString();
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
        /// 큰 창이 늘어나는 정도에 맞춰 틀과 내용을 바꾼다. 늘어나는 동안은 빈 틀만, 다 늘어나면 칸이 그려진 틀과 글, 얼굴을 보인다.
        /// _openT, _growFrameSprite, _fullFrameSprite를 사용하며, _bigFrame의 그림과 _bigContent의 투명도, 눌림을 바꾼다.
        /// </summary>
        private void ApplyOpenLook()
        {
            bool full = _openT >= 1f;
            Sprite frame = full ? _fullFrameSprite : _growFrameSprite;
            if (_bigFrame.sprite != frame) _bigFrame.sprite = frame;
            _bigContent.alpha = full ? 1f : 0f;
            _bigContent.blocksRaycasts = full;
        }

        /// <summary>
        /// 빛 자판에서 누른 키 자리를 빛낸다. 숫자 키패드는 같은 글자의 키를, 키가 없는 입력(클릭, 패드)은 아무 글자 키를 빛낸다.
        /// 빛 자판에 없는 키(화살표, Backspace 등)는 빛내지 않는다.
        /// key와 _keyAreas를 사용하며, _keyGlow의 자리와 _glowT를 바꾼다.
        /// </summary>
        private void Glow(Key key)
        {
            if (key == Key.None) key = LETTER_KEYS[UnityEngine.Random.Range(0, LETTER_KEYS.Length)];
            Key shown = MainKey(key);
            int index = Array.FindIndex(_keyAreas, k => k.Key == shown);
            if (index < 0) return;
            Rect area = _keyAreas[index].Area;
            RectTransform rt = _keyGlow.rectTransform;
            rt.anchorMin = area.min;
            rt.anchorMax = area.max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _glowT = 1f;
        }

        /// <summary>
        /// 숫자 키패드 키를 빛 자판에 있는 같은 글자의 키로 바꾼다.
        /// key를 사용하며, 바꾼 키(숫자 키패드가 아니면 그대로)를 반환한다.
        /// </summary>
        private static Key MainKey(Key key)
        {
            switch (key)
            {
                case Key.Numpad0: return Key.Digit0;
                case Key.Numpad1: return Key.Digit1;
                case Key.Numpad2: return Key.Digit2;
                case Key.Numpad3: return Key.Digit3;
                case Key.Numpad4: return Key.Digit4;
                case Key.Numpad5: return Key.Digit5;
                case Key.Numpad6: return Key.Digit6;
                case Key.Numpad7: return Key.Digit7;
                case Key.Numpad8: return Key.Digit8;
                case Key.Numpad9: return Key.Digit9;
                case Key.NumpadEnter: return Key.Enter;
                case Key.NumpadPlus: return Key.Equals;
                case Key.NumpadEquals: return Key.Equals;
                case Key.NumpadMinus: return Key.Minus;
                case Key.NumpadDivide: return Key.Slash;
                case Key.NumpadMultiply: return Key.Digit8;
                case Key.NumpadPeriod: return Key.Period;
                default: return key;
            }
        }

        /// <summary>
        /// 누른 키의 빛을 서서히 끈다.
        /// dt와 _glowFadeSeconds를 사용하며, _glowT와 _keyGlow의 투명도를 바꾼다.
        /// </summary>
        private void UpdateGlow(float dt)
        {
            _glowT = Mathf.Max(0f, _glowT - dt / Mathf.Max(0.01f, _glowFadeSeconds));
            Color c = _keyGlow.color;
            c.a = _glowT;
            _keyGlow.color = c;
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
