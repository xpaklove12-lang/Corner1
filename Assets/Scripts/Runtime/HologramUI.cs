using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
        private static readonly int BLUR_ID = Shader.PropertyToID("_Blur");

        [Header("연결")]
        [Tooltip("책상 화면 흐름. 창을 보일 때와 열 수 있는 때, 화면 어두움을 읽는다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("받침 자리를 화면 자리로 바꿀 카메라")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("홀로그램 캔버스 전체의 투명도. 화면이 어두워지면 함께 어두워진다")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("이 씬의 책상 손님과 그 사람의 홀로그램 정보. 손님이 방에 들어오면 만난 사람이 된다")]
        [SerializeField] private HologramGuest[] _guests = new HologramGuest[0];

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
        [SerializeField] private HologramOpenPanel[] _openPanels = new HologramOpenPanel[0];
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
        [SerializeField] private HologramPersonTab[] _tabs = new HologramPersonTab[0];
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

        // 기록 판과 쓰기 입력
        private HologramRecordBoard _board;
        private HologramBigWindowView _bigView;
        private readonly HologramTyping _typing = new HologramTyping();
        private HologramVisitors _visitors;
        private HologramProfile _selected;
        private Material _blurMaterial;
        private float _onT = 1f;
        private float _openTime;
        private Vector2 _smallRestPosition;
        private float _talkT;
        private float _savedTimeScale = 1f;
        private float _idleTimer;

        /// <summary>큰 창이 열려 있는지</summary>
        public static bool IsOpen => ModalInput.IsOpen(Modal.Hologram);

        /// <summary>대화 칸이 떠 있어 작은 창과 받침 불빛을 반투명하게 할 때 곱할 투명도</summary>
        private float TalkAlpha => Mathf.Lerp(1f, _talkAlpha, _talkT);

        /// <summary>혼자 남은 시간에 지금 고른 사람의 기록을 쓸 수 있는지</summary>
        private bool Writable => _visitors.Alone && _selected != null && _selected == _visitors.AloneProfile;

        /// <summary>여는 움직임의 지금 장 (1부터)</summary>
        private int OpenFrame => Mathf.FloorToInt(_openTime / _openFrameSeconds) + 1;

        /// <summary>판이 다 펼쳐져 얼굴과 글이 보이는지</summary>
        private bool OpenDone => OpenFrame > _openFrameCount;

        /// <summary>기록 판의 배치 값. Inspector 값으로 매번 만들어 Play 중 바꾼 값도 바로 반영한다.</summary>
        private HologramRecordBoard.Layout RecordLayout => new HologramRecordBoard.Layout
        {
            SlotLinePitch = _slotLinePitch,
            SlotLineBox = _slotLineBox,
            SlotGap = _slotGap,
            RecordPad = _recordPad,
            EdgeFade = _edgeFade,
            KeyScrollStep = _keyScrollStep,
            CursorMark = _cursorMark,
            DotSeconds = _dotSeconds,
        };

        void Awake()
        {
            _visitors = new HologramVisitors(_guests);
            _board = new HologramRecordBoard(_recordScroll, _recordMask, _recordSlots);
            _bigView = new HologramBigWindowView(_bigFace, _bigName, _infoLabels, _infoValues, _bigHint, _tabs, _openPanels, _contentGroups);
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
            _bigView.SavePanelSizes();
            _smallRestPosition = _smallWindow.anchoredPosition;
            _bigWindow.SetActive(false);
            _needHint.enabled = false;
        }

        void OnDestroy()
        {
            // 큰 창이 열린 채로 씬이 바뀌면 멈춘 시간을 되돌린다.
            if (IsOpen)
            {
                ModalInput.Clear(Modal.Hologram);
                Time.timeScale = _savedTimeScale;
            }
            Destroy(_blurMaterial);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _visitors.Track();
            bool shown = _flow.HologramShown;
            if (!shown && IsOpen) Close();
            if (!IsOpen) _selected = _visitors.DefaultSelection();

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
        /// 상대가 나가 혼자 남은 시간을 시작한다. 그 사람의 기록을 써야 할 사람으로 두고, 다 쓰면 done을 부른다.
        /// leftGuest와 done을 사용하며, 혼자 남은 시간 상태와 기다린 시간을 바꾼다. 홀로그램 정보가 없거나 이미 다 쓴 사람이면 바로 done을 부른다.
        /// </summary>
        public void BeginAloneTime(Client leftGuest, Action done)
        {
            if (_visitors.Begin(leftGuest, done, this)) _idleTimer = 0f;
        }

        /// <summary>
        /// 큰 창을 열 수 있으면 연다. 보일 사람이 있고, 켜져 있고, 책상 화면에서 열 수 있는 때이고, 다른 창이 열려 있지 않아야 한다.
        /// _selected, HologramRecords.On, _onT, 흐름 상태, 다른 창의 입력 막기를 사용하며, 열면 창 열림 상태(ModalInput), _openTime, 시간 흐름을 바꾼다.
        /// </summary>
        private void TryOpen()
        {
            if (IsOpen || _selected == null || !HologramRecords.On || _onT < 1f || !_flow.HologramCanOpen) return;
            if (ModalInput.Blocks(Modal.DialogueLog | Modal.Recap | Modal.Situation)) return;
            ModalInput.Open(Modal.Hologram);
            _bigWindow.SetActive(true);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _typing.Reset();
            _openTime = 0f;
            ApplyOpenLook();
            _board.ResetAppearTimes();
            _board.ScrollToTop();
            // 연 프레임에 프리팹에 저장된 사람 칸이 그대로 보이지 않게 바로 그린다.
            DrawBigWindow();
            // 패드의 확인 버튼이 창 안의 버튼을 누르지 않게 고른 버튼을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// 큰 창을 닫고 멈춘 시간을 되돌린다. 혼자 남은 시간의 기록을 다 썼으면 기록이 끝났다고 알린다.
        /// _savedTimeScale을 사용하며, 창 열림 상태(ModalInput), 시간 흐름을 바꾼다.
        /// </summary>
        private void Close()
        {
            if (!IsOpen) return;
            ModalInput.Close(Modal.Hologram);
            _bigWindow.SetActive(false);
            Time.timeScale = _savedTimeScale;
            _visitors.FinishIfDone();
        }

        /// <summary>
        /// 켜고 끄는 입력을 읽는다. 패드 X, 받침 스위치 클릭으로 켜고 끈다. 키보드는 기록을 쓰다 글자 키에 꺼지지 않게 켜고 끄는 키를 두지 않는다.
        /// shown, 마우스·패드 입력, _switchArea를 사용하며, HologramRecords.On을 바꾼다.
        /// </summary>
        private void ReadToggle(bool shown)
        {
            if (!shown || OpeningMonologue.IsPlaying || ModalInput.Blocks(Modal.DialogueLog)) return;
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
            bool newRecord = _visitors.RecordPending;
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
            bool waiting = _visitors.Alone && !HologramRecords.On;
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
            bool waiting = _visitors.Alone && !HologramRecords.On;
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
            bool writing = Writable && !HologramRecordBoard.RecordComplete(_selected);
            if (OpenDone && writing) ReadTyping(dt, kb, pad);
            DrawBigWindow();
            _board.UpdateScroll(kb, OpenDone && !writing, RecordLayout);
        }

        /// <summary>
        /// 쓰기 입력을 읽는다. 새로 누른 키, 버튼이 아닌 곳의 클릭, 패드 A는 한 번에 정한 글자 수를 쓰고, 누르고 있으면 천천히 이어 쓴다.
        /// dt, kb, pad, 마우스, _charsPerPress, _holdDelay, _holdCharsPerSecond를 사용하며, 쓴 글자 수와 누름 시간을 바꾼다.
        /// </summary>
        private void ReadTyping(float dt, Keyboard kb, Gamepad pad)
        {
            Mouse mouse = Mouse.current;
            // 받침 스위치를 누른 클릭은 켜고 끄기로, 넘치는 기록 판 위의 클릭은 끌어 내리기로 쓰므로 쓰기로 치지 않는다.
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && !HologramTyping.PointerOnButton(mouse) && !OverSwitch(mouse) && !_board.OverScrolling(mouse);
            int now = _typing.Read(dt, kb, pad, mouse, click, _charsPerPress, _holdDelay, _holdCharsPerSecond);
            if (now > 0)
            {
                Type(now);
                return;
            }
            while (!HologramRecordBoard.RecordComplete(_selected) && _typing.TakeHeldChar()) Type(1);
        }

        /// <summary>
        /// 고른 사람의 기록을 정한 글자 수만큼 더 쓴다. 띄어쓰기와 줄바꿈은 세지 않고 함께 넘긴다.
        /// count를 사용하며, 쓴 글자 수와 글자가 나타난 시각을 바꾼다.
        /// </summary>
        private void Type(int count)
        {
            string full = HologramRecordBoard.FullRecord(_selected);
            int written = HologramRecords.Written(_selected);
            if (written >= full.Length) return;
            int target = written;
            int added = 0;
            while (target < full.Length && added < count)
            {
                char c = full[target++];
                if (!HologramRecordBoard.IsFreeChar(c)) added++;
            }
            while (target < full.Length && HologramRecordBoard.IsFreeChar(full[target])) target++;
            _board.MarkAppeared(full.Length, written, target);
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
            _board.ResetAppearTimes();
        }

        /// <summary>
        /// 사람 칸을 눌러 그 사람을 고른다.
        /// index(칸 순서)와 HologramRecords.Met을 사용하며, _selected와 글자 나타난 시각을 바꾼다.
        /// </summary>
        private void SelectMet(int index)
        {
            if (!IsOpen || index >= HologramRecords.Met.Count) return;
            _selected = HologramRecords.Met[index];
            _board.ResetAppearTimes();
        }

        /// <summary>
        /// 큰 창의 얼굴, 이름, 기본 정보, 기록, 사람 칸, 조작 안내를 고른 사람에 맞게 그린다.
        /// _selected, 쓴 글자 수, 글자 나타난 시각, 혼자 남은 시간 상태를 사용하며, 큰 창의 그림과 글을 바꾼다.
        /// </summary>
        private void DrawBigWindow()
        {
            _bigView.Draw(_selected, Writable, _tabColor, _tabSelectedColor);
            _board.Draw(_selected, Writable, RecordLayout);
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
        private void ApplyOpenLook() => _bigView.ApplyOpenLook(OpenDone ? int.MaxValue : OpenFrame, OpenDone);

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
