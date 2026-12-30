using System;
using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>사망자의 소속과 사인, 퇴실자에게 연결되는 기록을 한 가지씩 복원하는 조직도.</summary>
    public sealed class FoundationChart : MonoBehaviour
    {
        private const int NO_SELECTION = -1;
        private enum Mode { Review, Report, Identify, Confirm }
        private enum Post { Reader, Controller, Deputy }

        [Serializable]
        private sealed class Branch
        {
            [SerializeField] private CaseDay _day;
            [SerializeField] private LocalizedString _causeText;
            [SerializeField] private LocalizedString _clueText;
            [SerializeField] private Image _header;
            [SerializeField] private RawImage _memory;
            [SerializeField] private TMP_Text _team;
            [SerializeField] private TMP_Text _name;
            [SerializeField] private TMP_Text _status;
            [SerializeField] private TMP_Text _cause;
            [SerializeField] private TMP_Text _clue;

            internal CaseDay Day => _day;

            /// <summary>해당 렌즈의 확인 여부 known에 맞춰 사망자의 명단과 퇴실자 단서를 함께 공개한다.</summary>
            internal void Show(bool known)
            {
                _header.color = known ? new Color32(16, 57, 126, 255) : new Color32(93, 103, 112, 255);
                _memory.gameObject.SetActive(known);
                if (known)
                {
                    CaseDay.Shot[] shots = _day.Frames[0].Photos;
                    _memory.texture = shots[shots.Length - 1].Photo;
                }
                _team.text = known ? _day.Identity.OwnerAssignment : _day.Number;
                _name.text = known ? _day.Identity.OwnerName : Text("unknown");
                _status.text = known ? Text("dead") : "";
                _cause.text = known ? _causeText.GetLocalizedString() : Text("unread");
                _clue.text = known ? _clueText.GetLocalizedString() : "";
            }
        }

        [Serializable]
        private sealed class Staff
        {
            [SerializeField] private LocalizedString _person;
            [SerializeField, Range(1, 2)] private int _room;
            [SerializeField, Range(0, 99)] private int _digits;
            [SerializeField] private Post _post;
            [SerializeField] private Button _row;
            [SerializeField] private TMP_Text _serial;
            [SerializeField] private TMP_Text _name;
            [SerializeField] private TMP_Text _station;
            [SerializeField] private TMP_Text _band;
            [SerializeField] private TMP_Text _role;

            internal Button Row => _row;
            internal string Name => _person.GetLocalizedString();

            /// <summary>배정 방 room과 끝자리 digits, 직인 권한을 차례로 대조하고 처음 어긋난 근거의 키를 반환한다.</summary>
            internal string Mismatch(int room, int digits)
            {
                if (_room != room) return "wrongRoom";
                if (_digits != digits) return "wrongBand";
                return _post == Post.Reader ? "wrongSeal" : null;
            }

            /// <summary>복원된 기록 수 count만큼 명단의 열을 공개하고 선택한 행만 강조한다.</summary>
            internal void Show(int count, bool selected, bool canSelect, bool excluded)
            {
                _row.interactable = canSelect;
                _row.image.color = selected ? new Color32(16, 57, 126, 255) : new Color32(254, 253, 248, 255);
                Color ink = selected ? Color.white : excluded ? new Color32(120, 125, 135, 255) : new Color32(29, 37, 51, 255);
                _serial.color = _name.color = _station.color = _band.color = _role.color = ink;
                _name.text = count > 0 ? Name : "──";
                _station.text = count > 0 ? Text(_room == 1 ? "room1" : "room2") : "──";
                _band.text = count > 1 ? _digits.ToString("00") : "??";
                _role.text = count > 2 ? Text(_post == Post.Reader ? "reader" : _post == Post.Controller ? "controller" : "deputy") : "──";
            }
        }

        [Header("조직도와 인사 기록")]
        [SerializeField] private Button _icon;
        [SerializeField] private TMP_Text _iconLabel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _signal;
        [SerializeField] private TMP_Text _root;
        [SerializeField] private Branch[] _branches;
        [SerializeField] private Staff[] _staff;
        [SerializeField] private TMP_Text _roster;
        [SerializeField] private TMP_Text[] _columns;

        [Header("퇴실자 단서")]
        [SerializeField, Range(1, 2)] private int _room = 2;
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
        internal string ChosenName => _staff[_selected].Name;
        internal string Mismatch => _staff[_selected].Mismatch(_room, _digits);

        /// <summary>조직도의 단말 문구 key를 현재 언어로 반환한다.</summary>
        private static string Text(string key) => new LocalizedString("Game", "foundation.chart." + key).GetLocalizedString();

        /// <summary>단말 desktop과 오늘의 렌즈 today를 연결하고 지난 렌즈까지 복원한 상태에서 시작한다.</summary>
        internal void Bind(CaseDesktop desktop, CaseDay today)
        {
            _desktop = desktop;
            _known = Array.FindIndex(_branches, branch => branch.Day == today);
            _icon.gameObject.SetActive(_known >= 0);
            _icon.onClick.AddListener(() => Open(Mode.Review));
            _close.onClick.AddListener(Back);
            _action.onClick.AddListener(Advance);
            _secondary.onClick.AddListener(Secondary);
            for (int i = 0; i < _staff.Length; i++)
            {
                int slot = i;
                _staff[i].Row.onClick.AddListener(() => Select(slot));
            }
        }

        /// <summary>신원이 확인된 렌즈 day의 단서를 공개하고, 다음 렌즈로 진행하거나 퇴실 이름을 확정할 때까지 기다린다.</summary>
        internal IEnumerator Reveal(CaseDay day)
        {
            _known = Array.FindIndex(_branches, branch => branch.Day == day) + 1;
            Open(_known == _branches.Length ? Mode.Identify : Mode.Report);
            while (IsOpen) yield return null;
        }

        /// <summary>열람 또는 확인 단계 mode로 창을 맨 앞에 열고 직전 입력이 남지 않게 한다.</summary>
        private void Open(Mode mode)
        {
            _desktop.HideMenu();
            _selected = NO_SELECTION;
            _mode = mode;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
        }

        /// <summary>최종 조회에서만 명단의 번호 index를 선택하며, 이름은 아직 확정하지 않는다.</summary>
        private void Select(int index)
        {
            if (_mode != Mode.Identify || index < 0 || index >= _staff.Length) return;
            _selected = index;
            Refresh();
        }

        /// <summary>열람 중에는 인사 조회를 열고, 이름 선택과 다른 위치의 단추로 최종 확정을 받는다.</summary>
        private void Secondary()
        {
            if (_changedFrame == Time.frameCount) return;
            if (_mode == Mode.Confirm) Close();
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

        /// <summary>기록을 닫거나 선택한 이름의 확인 단계를 연다. 마지막 확인을 따로 눌러야 퇴실 판정으로 넘어간다.</summary>
        private void Advance()
        {
            if (_changedFrame == Time.frameCount) return;
            if (_mode == Mode.Confirm)
            {
                Back();
                return;
            }
            if (_mode == Mode.Identify)
            {
                if (_selected == NO_SELECTION) return;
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

        /// <summary>조직도에서만 숫자키와 확인 입력을 처리하고 Esc는 취소로 소비한다.</summary>
        internal void HandleInput()
        {
            if (GameInputManager.EscapePressed)
            {
                OptionsWindow.ConsumeEscape();
                Back();
                return;
            }
            if (_changedFrame == Time.frameCount) return;
            if (_mode == Mode.Identify && GameInputManager.TryReadDigit(out int digit)) Select(digit - 1);
            else if (GameInputManager.TryConsumeConfirm())
            {
                if (_mode == Mode.Confirm) Secondary();
                else Advance();
            }
        }

        /// <summary>현재 공개 단계와 선택을 바탕으로 조직도, 명단과 조작 안내를 현재 언어로 표시한다.</summary>
        internal void Refresh()
        {
            _iconLabel.text = Text("icon");
            if (!IsOpen) return;
            _changedFrame = Time.frameCount;
            EventSystem.current.SetSelectedGameObject(null);
            _title.text = Text("title");
            _signal.text = new LocalizedString("Game", "foundation.exit.clues").GetLocalizedString();
            _root.text = Text("root");
            for (int i = 0; i < _branches.Length; i++) _branches[i].Show(i < _known);
            _roster.text = Text("roster") + $"   {_known} / {_branches.Length}";
            _columns[0].text = Text("name");
            _columns[1].text = Text("room");
            _columns[2].text = Text("band");
            _columns[3].text = Text("role");
            for (int i = 0; i < _staff.Length; i++)
            {
                string reason = _staff[i].Mismatch(_room, _digits);
                bool excluded = (_known > 0 && reason == "wrongRoom") || (_known > 1 && reason == "wrongBand");
                _staff[i].Show(_known, _selected == i, _mode == Mode.Identify, excluded);
            }
            bool review = _mode == Mode.Review;
            bool confirm = _mode == Mode.Confirm;
            _close.gameObject.SetActive(review);
            _secondary.gameObject.SetActive(confirm || review && !_desktop.AwaitingHandover);
            _secondaryText.text = Text(confirm ? "confirm" : "lookup");
            _action.interactable = _mode != Mode.Identify || _selected != NO_SELECTION;
            _actionText.text = Text(review ? "close" : confirm ? "cancel" : _mode == Mode.Report ? "continue" : "pick");
            if (confirm) _prompt.text = string.Format(Text("warn"), ChosenName);
            else if (_mode == Mode.Identify) _prompt.text = new LocalizedString("Game", "foundation.exit.choose").GetLocalizedString();
            else _prompt.text = Text(_known == 0 ? "start" : _known == 1 ? "first" : "second");
        }
    }
}
