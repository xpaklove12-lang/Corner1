using System;
using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>야간 조직도와 이름순 명부에서 인사 기록을 열람하고 마지막 퇴실자를 선택한다.</summary>
    public sealed class FoundationChart : MonoBehaviour
    {
        private const int NO_SELECTION = -1;
        private enum Mode { Review, Report, Identify, Confirm }

        [Serializable]
        private sealed class Branch
        {
            [SerializeField] private CaseDay _day;
            [SerializeField] private LocalizedString _causeText;
            [SerializeField] private LocalizedString _clueText;
            [SerializeField] private RawImage _memory;
            [SerializeField] private TMP_Text _clue;

            internal CaseDay Day => _day;
            internal string Cause => _causeText.GetLocalizedString();

            /// <summary>공개 여부 known에 따라 마지막 시야 사진과 퇴실자 단서를 표시한다.</summary>
            internal void Show(bool known)
            {
                _memory.gameObject.SetActive(known);
                if (known) _memory.texture = _day.Frames[0].Photos[^1].Photo;
                _clue.text = known ? _clueText.GetLocalizedString() : _day.Number + "   " + Text("unread");
            }
        }

        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _label;

            internal Button Button => _button;

            /// <summary>표시할 이름 label과 선택 및 신원 확인 상태를 단추의 글과 배경색에 반영한다.</summary>
            internal void Show(string label, bool selected, bool dead = false)
            {
                _button.image.color = selected ? new Color32(16, 57, 126, 255) :
                    dead ? new Color32(249, 224, 218, 255) : new Color32(254, 253, 248, 255);
                _label.color = selected ? Color.white :
                    dead ? new Color32(142, 32, 28, 255) : new Color32(29, 37, 51, 255);
                _label.text = label;
            }
        }

        [Header("조직도와 이름순 직원 명부")]
        [SerializeField] private Button _icon;
        [SerializeField] private TMP_Text _iconLabel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _signal;
        [SerializeField] private Entry _chartTab;
        [SerializeField] private Entry _listTab;
        [SerializeField] private GameObject _tree;
        [SerializeField] private GameObject _list;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private TMP_Text[] _units;
        [SerializeField] private FoundationEmployee[] _staff;
        [Tooltip("조사할 야간 직원의 원본 명부 순번. 첫 직원은 0이며 저장 기록도 같은 순번을 쓴다.")]
        [SerializeField] private int[] _nightStaff = { 5, 10, 11, 16, 17, 18, 20, 21, 23 };
        [SerializeField] private Entry[] _nodes;
        [SerializeField] private Entry[] _rows;
        [SerializeField] private FoundationNetwork _network;
        [SerializeField] private TMP_Text _reportKey;
        [SerializeField] private TMP_Text _handoverKey;
        [SerializeField] private Rect _unidentified;
        [SerializeField] private RawImage[] _faces;
        [SerializeField] private RawImage[] _listFaces;
        private string[] _names;
        private int[] _order;
        private bool _listing;
        private int _hover = NO_SELECTION;
        private Button _lastHit;

        [Header("인사 기록")]
        [SerializeField] private TMP_Text _profile;
        [SerializeField] private RawImage _filePhoto;
        [SerializeField] private TMP_Text _person;
        [SerializeField] private TMP_Text _assignment;
        [SerializeField] private TMP_Text _details;
        [SerializeField] private TMP_Text _note;
        [SerializeField] private TMP_Text _cause;
        [SerializeField] private TMP_Text _roster;
        [SerializeField] private Branch[] _branches;

        [Header("퇴실자 단서")]
        [SerializeField, Range(1, 8)] private int _room = 2;
        [SerializeField, Range(0, 99)] private int _digits = 17;
        [SerializeField] private TMP_Text _prompt;

        [Header("조작")]
        [SerializeField] private Button _close;
        [SerializeField] private Button _action;
        [SerializeField] private TMP_Text _actionText;
        [SerializeField] private Button _secondary;
        [SerializeField] private TMP_Text _secondaryText;
        private CaseDesktop _desktop;
        private Mode _mode;
        private int _known;
        private int _selected = NO_SELECTION;
        private int _changedFrame;

        internal bool IsOpen => gameObject.activeSelf;
        internal bool AllRecovered => _known == _branches.Length;
        internal string ChosenName => _names[_selected];
        internal string Mismatch => _staff[_selected].Mismatch(_room, _digits);
        private bool CanMark => _selected >= 0 && (_selected == CaseCalendar.Hypothesis || DeathOf(_selected) == null);

        /// <summary>조직도의 단말 문구 key를 현재 언어로 반환한다.</summary>
        private static string Text(string key) => new LocalizedString("Game", "foundation.chart." + key).GetLocalizedString();

        /// <summary>단말 desktop과 오늘의 렌즈 today를 연결하고 두 보기의 이름 단추에 선택 동작을 등록한다.</summary>
        internal void Bind(CaseDesktop desktop, CaseDay today)
        {
            _desktop = desktop;
            _known = Array.FindIndex(_branches, branch => branch.Day == today);
            _icon.gameObject.SetActive(_known >= 0);
            _icon.onClick.AddListener(() => Open(Mode.Review));
            _close.onClick.AddListener(Back);
            _action.onClick.AddListener(Advance);
            _secondary.onClick.AddListener(Secondary);
            _chartTab.Button.onClick.AddListener(() => SwitchView(false));
            _listTab.Button.onClick.AddListener(() => SwitchView(true));
            _names = new string[_staff.Length];
            _order = (int[])_nightStaff.Clone();
            for (int i = 0; i < _staff.Length; i++)
            {
                int slot = i;
                bool onDuty = Array.IndexOf(_nightStaff, i) >= 0;
                _nodes[i].Button.interactable = onDuty;
                if (onDuty) _nodes[i].Button.onClick.AddListener(() => Select(slot));
                else
                {
                    _nodes[i].Show("—", false);
                    _faces[i].color = Color.clear;
                }
                _rows[i].Button.gameObject.SetActive(i < _order.Length);
                if (i < _order.Length) _rows[i].Button.onClick.AddListener(() => Select(_order[slot]));
            }
        }

        /// <summary>인사 조회에서 사건 day의 원본 인물 index를 열면 해당 직원도 조사한 것으로 기록한다.</summary>
        internal void Inspect(CaseDay day, int index)
        {
            int slot = Array.FindIndex(_staff, person => person.Matches(day, index));
            if (slot >= 0) CaseCalendar.InspectStaff(slot);
        }

        /// <summary>신원이 확인된 렌즈 day의 단서를 공개하고, 다음 렌즈로 진행하거나 퇴실 이름을 확정할 때까지 기다린다.</summary>
        internal IEnumerator Reveal(CaseDay day)
        {
            _known = Array.FindIndex(_branches, branch => branch.Day == day) + 1;
            Open(AllRecovered ? Mode.Identify : Mode.Report);
            while (IsOpen) yield return null;
        }

        /// <summary>열람 단계 mode에 맞춰 창을 열고 새 사건 보고 때는 해당 시신의 인사 기록을 먼저 보여 준다.</summary>
        private void Open(Mode mode)
        {
            _desktop.HideMenu();
            _mode = mode;
            _selected = mode == Mode.Review ? NO_SELECTION : Array.FindIndex(_staff, person => person.IsVictim(_branches[_known - 1].Day));
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            SwitchView(true);
        }

        /// <summary>listing이 참이면 이름순 직원 명부를, 아니면 계통도를 열고 고정한 직원은 유지한다.</summary>
        private void SwitchView(bool listing)
        {
            if (_mode == Mode.Confirm) return;
            _listing = listing;
            _hover = NO_SELECTION;
            _lastHit = null;
            _tree.SetActive(!listing);
            _list.SetActive(listing);
            Refresh();
        }

        void LateUpdate()
        {
            if (_mode == Mode.Confirm) return;
            Button target = null;
            if (Mouse.current != null && Application.isFocused && !OptionsWindow.BlocksInput &&
                EventSystem.current?.currentInputModule is InputSystemUIInputModule input)
            {
                GameObject hit = input.GetLastRaycastResult(Mouse.current.deviceId).gameObject;
                if (hit != null) target = hit.GetComponentInParent<Button>();
            }
            if (_lastHit == target) return;
            _lastHit = target;
            Entry[] entries = _listing ? _rows : _nodes;
            int slot = Array.FindIndex(entries, entry => entry.Button == target && entry.Button.interactable);
            _hover = slot >= 0 && _listing ? _order[slot] : slot;
            ShowProfile();
        }

        /// <summary>선택한 직원 index의 기록을 고정하고 확인 전까지 다른 직원도 비교할 수 있게 한다.</summary>
        private void Select(int index)
        {
            if (_mode == Mode.Confirm) return;
            CaseCalendar.InspectStaff(index);
            _selected = index;
            _hover = NO_SELECTION;
            ShowEntries();
            ShowProfile();
            ShowActions();
        }

        /// <summary>복원한 사건 중 직원 index가 확인된 시신이면 해당 기록을 반환한다.</summary>
        private Branch DeathOf(int index)
        {
            for (int i = 0; i < _known; i++)
                if (_staff[index].IsVictim(_branches[i].Day)) return _branches[i];
            return null;
        }

        /// <summary>직원 index를 직접 조사했거나 지난 사건에서 신원이 확인됐다면 참을 반환한다.</summary>
        private bool Identified(int index) => CaseCalendar.HasInspectedStaff(index) || DeathOf(index) != null;

        /// <summary>가리킨 직원의 연결선을 강조하고 조사한 항목과 사인을 표시한다. 커서가 비면 고정한 직원으로 돌아간다.</summary>
        private void ShowProfile()
        {
            int index = _hover >= 0 ? _hover : _selected;
            _network.Focus(index < 0 ? null : (RectTransform)_nodes[index].Button.transform);
            _profile.text = Text(index >= 0 && index == _selected ? "pinned" : "profile");
            if (index < 0 || !Identified(index))
            {
                _filePhoto.uvRect = _unidentified;
                _person.text = Text("unknown");
                _assignment.text = index < 0 ? "" : _units[_staff[index].Unit].text;
                _details.text = index < 0 ? "" : Text("inspect");
                _cause.text = "";
                _note.text = Text("root");
                return;
            }
            FoundationEmployee person = _staff[index];
            _filePhoto.uvRect = person.Portrait;
            Branch death = DeathOf(index);
            _person.text = _names[index];
            _assignment.text = _units[person.Unit].text;
            string room = _known > 0 ? Text("room" + person.Room) : "──";
            string digits = _known > 1 ? person.Digits : "──";
            string role = _known > 2 ? person.Role : "──";
            _details.text = $"{Text("room")}    <b>{room}</b>\n{Text("band")}    <b>{digits}</b>\n{Text("role")}    <b>{role}</b>";
            _note.text = _known > 2 ? person.Note : Text("pendingNotes");
            _cause.text = death == null ? "" : Text("dead") + "   " + death.Cause;
        }

        /// <summary>야간 직원의 선택과 사망 표시를 두 보기에 적용하고 명부에는 소속을 함께 표시한다.</summary>
        private void ShowEntries()
        {
            Entry[] entries = _listing ? _rows : _nodes;
            RawImage[] faces = _listing ? _listFaces : _faces;
            int inspected = 0;
            for (int i = 0; i < _order.Length; i++)
            {
                int index = _order[i];
                int slot = _listing ? i : index;
                bool dead = DeathOf(index) != null;
                bool known = dead || CaseCalendar.HasInspectedStaff(index);
                if (known) inspected++;
                faces[slot].uvRect = known ? _staff[index].Portrait : _unidentified;
                faces[slot].color = dead ? new Color32(255, 172, 165, 255) : Color.white;
                string label = known ? _names[index] : $"#{index + 1:00}";
                if (!_listing && known) label = label.Replace(' ', '\n').Replace('・', '\n');
                if (dead) label = "<s>" + label + "</s>";
                if (index == CaseCalendar.Hypothesis) label = "<u>" + label + "</u>";
                if (_listing) label += "     " + _units[_staff[index].Unit].text;
                entries[slot].Show(label, _selected == index, dead);
            }
            _listTab.Show(Text("list") + $"  {inspected}/{_order.Length}", _listing);
        }

        /// <summary>선택한 직원을 가설로 저장하거나 해제하고 두 보기에서 쓰는 표시와 단추를 갱신한다.</summary>
        private void ToggleHypothesis()
        {
            CaseCalendar.ToggleHypothesis(_selected);
            ShowEntries();
            ShowActions();
        }

        /// <summary>열람 중에는 인사 조회를 열고 보고 중에는 가설을 바꾼다. 최종 확인에서만 퇴실 이름을 확정한다.</summary>
        private void Secondary()
        {
            if (_changedFrame == Time.frameCount) return;
            if (_mode == Mode.Confirm) Close();
            else if (_mode == Mode.Report && CanMark) ToggleHypothesis();
            else if (_mode == Mode.Review && !_desktop.AwaitingHandover)
            {
                Close();
                _desktop.OpenIdentity();
            }
        }

        /// <summary>열람은 닫고 확정 단계에서는 명단으로 되돌린다. 필수 기록은 건너뛰지 않는다.</summary>
        private void Back()
        {
            if (_mode == Mode.Review) Close();
            else if (_mode == Mode.Confirm)
            {
                _mode = Mode.Identify;
                Refresh();
            }
        }

        /// <summary>열람 중 선택한 직원의 가설을 바꾸거나 기록을 닫는다. 퇴실 때는 이름 확인 단계를 연다.</summary>
        private void Advance()
        {
            if (_changedFrame == Time.frameCount) return;
            if (_mode == Mode.Review && CanMark)
            {
                ToggleHypothesis();
                return;
            }
            if (_mode == Mode.Confirm)
            {
                Back();
                return;
            }
            if (_mode == Mode.Identify)
            {
                if (!_action.interactable) return;
                _hover = NO_SELECTION;
                _mode = Mode.Confirm;
                Refresh();
                return;
            }
            Close();
        }

        /// <summary>선택 결과를 유지한 채 조직도만 닫고 아래 창에 남은 단추 선택을 해제한다.</summary>
        private void Close()
        {
            gameObject.SetActive(false);
            EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>방향키로 현재 보기 순서에서 직전 또는 다음 직원의 기록을 고정하고 확인 입력을 처리한다.</summary>
        internal void HandleInput()
        {
            if (GameInputManager.EscapePressed)
            {
                OptionsWindow.ConsumeEscape();
                Back();
                return;
            }
            if (_changedFrame == Time.frameCount) return;
            int step = GameInputManager.PreviousRecordPressed ? -1 : GameInputManager.NextRecordPressed ? 1 : 0;
            if (_mode != Mode.Confirm && step != 0)
            {
                int[] order = _listing ? _order : _nightStaff;
                int slot = Array.IndexOf(order, _selected);
                if (slot < 0 && step < 0) slot = 0;
                slot = (slot + step + order.Length) % order.Length;
                Select(order[slot]);
            }
            else if (GameInputManager.TryConsumeConfirm())
            {
                if (_mode == Mode.Confirm) Secondary();
                else Advance();
            }
        }

        /// <summary>현재 언어로 이름을 정렬하고, 부서와 공개된 단서 및 직원 정보를 갱신한다.</summary>
        internal void Refresh()
        {
            _iconLabel.text = Text("icon");
            if (!IsOpen) return;
            _title.text = Text("title");
            _signal.text = new LocalizedString("Game", "foundation.exit.clues").GetLocalizedString();
            _chartTab.Show(Text("icon"), !_listing);
            _reportKey.text = Text("reportKey");
            _handoverKey.text = Text("handoverKey");
            for (int i = 0; i < _units.Length; i++) _units[i].text = Text("unit" + i);
            foreach (int index in _nightStaff) _names[index] = _staff[index].Name;
            Array.Sort(_order, CompareStaff);
            for (int i = 0; i < _branches.Length; i++) _branches[i].Show(i < _known);
            _roster.text = Text("roster") + $"    {_known} / {_branches.Length}";
            ShowEntries();
            ShowProfile();
            ShowActions();
        }

        /// <summary>두 직원 a, b 중 조사한 직원을 먼저 놓고, 확인한 이름 또는 미조사 번호의 정렬 순서를 반환한다.</summary>
        private int CompareStaff(int a, int b)
        {
            bool first = Identified(a);
            bool second = Identified(b);
            if (first != second) return first ? -1 : 1;
            return first ? string.CompareOrdinal(_names[a], _names[b]) : a.CompareTo(b);
        }

        /// <summary>열람과 선택 단계에 맞게 진행 단추를 표시하고 고정한 이름만 퇴실 신청에 사용한다.</summary>
        private void ShowActions()
        {
            _changedFrame = Time.frameCount;
            EventSystem.current.SetSelectedGameObject(null);
            bool review = _mode == Mode.Review;
            bool report = _mode == Mode.Report;
            bool confirm = _mode == Mode.Confirm;
            int hypothesis = CaseCalendar.Hypothesis;
            bool marked = Array.IndexOf(_nightStaff, hypothesis) >= 0;
            _hint.text = marked ? string.Format(Text("hypothesis"), _names[hypothesis]) : Text("hint");
            string markKey = !marked ? "mark" : hypothesis == _selected ? "clearMark" : "changeMark";
            _close.gameObject.SetActive(review);
            _secondary.gameObject.SetActive(confirm || report || review && !_desktop.AwaitingHandover);
            _secondary.interactable = !report || CanMark;
            _secondaryText.text = Text(report ? markKey : confirm ? "confirm" : "lookup");
            _action.interactable = _mode != Mode.Identify || _selected >= 0 && DeathOf(_selected) == null;
            _actionText.text = Text(review ? (CanMark ? markKey : "close") : confirm ? "cancel" : report ? "continue" : "pick");
            if (confirm) _prompt.text = string.Format(Text("warn"), ChosenName);
            else if (_mode == Mode.Identify && _action.interactable) _prompt.text = string.Format(Text("chosen"), ChosenName);
            else if (_mode == Mode.Identify) _prompt.text = new LocalizedString("Game", "foundation.exit.choose").GetLocalizedString();
            else _prompt.text = Text(_known switch
            {
                0 => "start",
                1 => "first",
                2 => "second",
                _ => "third"
            });
        }
    }
}
