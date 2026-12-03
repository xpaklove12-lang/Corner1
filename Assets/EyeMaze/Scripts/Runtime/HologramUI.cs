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
    /// 책상의 상담 기록 화면.
    /// 누르면 열리는 큰 창에 고른 사람의 얼굴, 기본 정보, 상담 기록을 보인다.
    /// 상대가 나가 혼자 남은 시간에는 아무 키나 눌러 상담 기록을 써 넣게 하고, 다 쓰면 알려 준다.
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

        // 여러 상담 칸의 글을 한 줄로 이을 때 칸 사이에 넣는 글자. 화면에는 나오지 않는다.
        private const char SLOT_BREAK = '\f';

        private static int _closedFrame = -1;

        [Header("연결")]
        [Tooltip("책상 화면 흐름. 화면을 보일 때와 열 수 있는 때, 화면 어두움을 읽는다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("기록 화면 캔버스 전체의 투명도. 화면이 어두워지면 함께 어두워진다")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("이 씬의 책상 손님과 그 사람의 기록 정보. 손님이 방에 들어오면 만난 사람이 된다")]
        [SerializeField] private GuestProfile[] _guests = new GuestProfile[0];

        [Header("열기")]
        [Tooltip("누르면 큰 창이 열린다")]
        [SerializeField] private Button _smallButton;

        [Header("큰 창")]
        [Tooltip("열면 켜지는 큰 창 전체")]
        [SerializeField] private GameObject _bigWindow;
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
        [SerializeField] private Color _tabColor = new Color(1f, 1f, 1f, 0.12f);
        [SerializeField] private Color _tabSelectedColor = new Color(1f, 1f, 1f, 0.45f);

        [Header("기록")]
        [Tooltip("상담 칸 글. 상담 한 번에 한 칸이고, 쓴 칸과 지금 쓰는 칸만 보인다")]
        [SerializeField] private Text[] _recordSlots = new Text[0];
        [Tooltip("쓰는 자리를 알리는 글자")]
        [SerializeField] private string _cursorMark = "·";

        [Header("쓰기")]
        [Tooltip("키를 한 번 누를 때 써지는 글자 수 (띄어쓰기와 줄바꿈은 세지 않는다)")]
        [SerializeField, Min(1)] private int _charsPerPress = 2;
        [Tooltip("키를 누르고 있으면 이 시간 (초) 뒤부터 이어 써진다")]
        [SerializeField] private float _holdDelay = 0.4f;
        [Tooltip("키를 누르고 있을 때 1초에 써지는 글자 수")]
        [SerializeField] private float _holdCharsPerSecond = 6f;

        [Header("기록 안내")]
        [Tooltip("혼자 남았는데 큰 창을 열지 않고 오래 있으면 화면 아래에 뜨는 한 줄")]
        [SerializeField] private Text _needHint;
        [Tooltip("아무것도 하지 않고 이만큼 (초) 지나면 안내가 뜬다")]
        [SerializeField] private float _needHintDelay = 5f;

        [Header("상태")]
        private readonly StringBuilder _sb = new StringBuilder();
        private bool[] _guestWasPresent;
        private ClientCase[] _guestCases;
        private HologramProfile _selected;
        private HologramProfile _aloneProfile;
        private Action _onRecordDone;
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

        /// <summary>혼자 남은 시간에 지금 고른 사람의 기록을 쓸 수 있는지</summary>
        private bool Writable => _alone && _selected != null && _selected == _aloneProfile;

        void Awake()
        {
            _guestWasPresent = new bool[_guests.Length];
            _guestCases = new ClientCase[_guests.Length];
            for (int i = 0; i < _guests.Length; i++) _guestCases[i] = GameFlow.FindCase(_guests[i].Guest);
            _smallButton.onClick.AddListener(TryOpen);
            for (int i = 0; i < _tabs.Length; i++)
            {
                int index = i;
                _tabs[i].Button.onClick.AddListener(() => SelectMet(index));
            }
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
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TrackGuests();
            bool shown = _flow.HologramShown;
            if (!shown && IsOpen) Close();
            if (!IsOpen) _selected = DefaultSelection();
            _group.alpha = shown ? 1f - _flow.Fade : 0f;

            UpdateNeedHint(dt);
            if (IsOpen) UpdateBigWindow(dt);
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
            _aloneProfile = profile;
            _onRecordDone = done;
            _idleTimer = 0f;
        }

        /// <summary>
        /// 큰 창을 열 수 있으면 연다. 보일 사람이 있고, 책상 화면에서 열 수 있는 때이고, 대화 칸과 다른 창이 떠 있지 않아야 한다.
        /// _selected, 흐름 상태, 다른 창의 입력 막기를 사용하며, 열면 IsOpen, 큰 창의 켜짐, 시간 흐름을 바꾼다.
        /// </summary>
        private void TryOpen()
        {
            if (IsOpen || _selected == null || !_flow.HologramCanOpen || _flow.DialogueBoxShown) return;
            if (DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput) return;
            IsOpen = true;
            _bigWindow.SetActive(true);
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _holdTimer = 0f;
            _holdCarry = 0f;
            _mouseTyping = false;
            // 연 프레임에 프리팹에 저장된 글이 그대로 보이지 않게 바로 그린다.
            DrawBigWindow();
            // 쓰기로 치는 Enter나 Space가 창 안의 버튼을 누르지 않게 고른 버튼을 비운다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// 큰 창을 닫는다. 멈춘 시간을 되돌리고, 혼자 남은 시간의 기록을 다 썼으면 기록이 끝났다고 알린다.
        /// _savedTimeScale을 사용하며, 큰 창의 켜짐, IsOpen, _closedFrame, 시간 흐름을 바꾼다.
        /// </summary>
        private void Close()
        {
            if (!IsOpen) return;
            _bigWindow.SetActive(false);
            IsOpen = false;
            _closedFrame = Time.frameCount;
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
        /// 혼자 남았는데 큰 창을 열지 않고 아무것도 하지 않은 채 기다리면 기록 안내 한 줄을 띄운다. 큰 창을 열면 안내를 거둔다.
        /// dt, 입력, _needHintDelay를 사용하며, _idleTimer와 _needHint를 바꾼다.
        /// </summary>
        private void UpdateNeedHint(float dt)
        {
            bool waiting = _alone && !IsOpen;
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
        /// 열린 큰 창을 한 프레임 진행한다. 닫기와 사람 고르기 입력을 읽고, 쓸 수 있으면 쓰기 입력을 읽고, 창의 글을 갱신한다.
        /// dt와 입력을 사용하며, 고른 사람, 쓴 글자 수, 창의 글과 그림을 바꾼다. 다 써도 플레이어가 닫을 때까지 창을 그대로 둔다.
        /// </summary>
        private void UpdateBigWindow(float dt)
        {
            Keyboard kb = Keyboard.current;
            // 닫기는 Esc로만 한다.
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            int step = 0;
            if (kb != null && kb.leftArrowKey.wasPressedThisFrame) step = -1;
            if (kb != null && kb.rightArrowKey.wasPressedThisFrame) step = 1;
            if (step != 0) StepSelection(step);

            if (Writable && !RecordComplete(_selected)) ReadTyping(dt, kb);
            DrawBigWindow();
        }

        /// <summary>
        /// 쓰기 입력을 읽는다. 새로 누른 키와 버튼이 아닌 곳의 클릭은 한 번에 정한 글자 수를 쓰고, 누르고 있으면 천천히 이어 쓴다.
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
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOnButton(mouse))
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
        /// count를 사용하며, 쓴 글자 수와 기다린 시간을 바꾼다.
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
            _idleTimer = 0f;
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
        /// 큰 창의 얼굴, 이름, 기본 정보, 기록, 사람 칸, 조작 안내를 고른 사람에 맞게 그린다.
        /// _selected, 쓴 글자 수, 혼자 남은 시간 상태를 사용하며, 큰 창의 그림과 글을 바꾼다.
        /// </summary>
        private void DrawBigWindow()
        {
            _bigFace.sprite = _selected != null ? _selected.Photo : null;
            _bigFace.enabled = _bigFace.sprite != null;
            _bigName.text = _selected != null ? NameOf(_selected) : "";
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
                _tabs[i].Label.text = NameOf(met[i]);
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
        /// 기록 칸을 그린다. 쓴 글자가 있는 칸과 지금 쓰는 칸만 보이고, 쓰는 칸은 끝에 쓰는 자리 글자를 깜빡인다. 쓴 기록이 없으면 첫 칸에 빈 기록 안내를 보인다.
        /// _selected, 쓴 글자 수, 혼자 남은 시간 상태를 사용하며, 칸 글과 켜짐을 바꾼다.
        /// </summary>
        private void DrawRecord()
        {
            string full = _selected != null ? FullRecord(_selected) : "";
            int written = _selected != null ? Mathf.Min(HologramRecords.Written(_selected), full.Length) : 0;
            bool writable = Writable && written < full.Length;
            if (written == 0 && !writable)
            {
                string empty = Strings.Get("holo.record_empty");
                for (int i = 0; i < _recordSlots.Length; i++) SetSlot(i, i == 0, empty);
                return;
            }
            string[] parts = full.Split(SLOT_BREAK);
            int start = 0;
            for (int i = 0; i < _recordSlots.Length; i++)
            {
                bool exists = i < parts.Length;
                int length = exists ? parts[i].Length : 0;
                int local = exists ? Mathf.Clamp(written - start, 0, length) : 0;
                bool writingHere = writable && exists && written >= start && written <= start + length;
                bool on = exists && (local > 0 || writingHere);
                SetSlot(i, on, on ? SlotDisplay(full, start, local, writingHere) : "");
                if (exists) start += length + 1;
            }
        }

        /// <summary>
        /// 칸 하나를 켜거나 끄고, 켜면 글을 맞춘다.
        /// index, on, text를 사용하며, 칸 글의 켜짐과 글을 바꾼다.
        /// </summary>
        private void SetSlot(int index, bool on, string text)
        {
            Text slot = _recordSlots[index];
            if (slot.gameObject.activeSelf != on) slot.gameObject.SetActive(on);
            if (on) slot.text = text;
        }

        /// <summary>
        /// 칸 하나에 보일 글을 만든다. 쓴 글자까지만 보이고, 쓰는 칸이면 끝에 쓰는 자리 글자를 0.8초마다 0.5초 동안 붙인다.
        /// full, start, written(칸 안에서 쓴 글자 수), cursor, _cursorMark, Time.unscaledTime을 사용하며, 보일 글을 반환한다.
        /// </summary>
        private string SlotDisplay(string full, int start, int written, bool cursor)
        {
            _sb.Clear();
            _sb.Append(full, start, written);
            if (cursor && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f) _sb.Append(_cursorMark);
            return _sb.ToString();
        }
    }
}
