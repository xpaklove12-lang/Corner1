using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기의 눈 아래에 늘 보이는 단서 화면과, 손잡이를 누르면 기계 뒤에서 미끄러져 나오는 명단 창.
    /// 명단을 꺼내면 시선이 그쪽으로 옮겨 가고, 검색한 말에 맞는 사람만 목록에 남는다.
    /// 명단에서 사람을 고르고 주인 칸을 누른 뒤 키를 두드리면 그 사람의 이름이 한 글자씩 찍힌다.
    /// 이번 프레임에 화면에 보이던 카메라 자리로 마우스를 재도록 게임 흐름보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EyeReaderScreen : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("창이 달린 판독기. 어떤 눈을 골랐는지 여기서 읽는다")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("조회할 탑승 명단")]
        [SerializeField] private PassengerManifest _manifest;

        [Header("창")]
        [Tooltip("탑승 명단과 주인 칸을 보이는 창")]
        [SerializeField] private EyeReaderPanel _rosterPanel;

        [Header("보이는 눈")]
        [Tooltip("단서 화면 맨 위의 이름 줄")]
        [SerializeField] private TMP_Text _nameLine;
        [Tooltip("모은 단서 목록")]
        [SerializeField] private TMP_Text _clues;
        [Tooltip("주인 이름을 적는 칸")]
        [SerializeField] private RectTransform _ownerBox;
        [Tooltip("주인 칸의 바탕")]
        [SerializeField] private Image _ownerBack;
        [Tooltip("주인 칸의 글")]
        [SerializeField] private TMP_Text _ownerText;

        [Header("탑승 명단")]
        [Tooltip("명단에서 찾을 말을 치는 칸")]
        [SerializeField] private ManifestSearchBox _search;
        [Tooltip("찾은 사람 수")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("찾은 사람이 없을 때 목록 자리에 보이는 글")]
        [SerializeField] private TMP_Text _empty;
        [Tooltip("목록이 줄보다 길 때 지금 보는 곳을 알리는 막대. 부모의 높이 안에서 움직인다")]
        [SerializeField] private RectTransform _scrollThumb;
        [Tooltip("명단의 줄. 찾은 사람이 줄보다 많으면 마우스 휠로 넘긴다")]
        [SerializeField] private EyeReaderRow[] _rows = new EyeReaderRow[0];
        [Tooltip("고른 사람의 자세한 정보. 고른 사람이 없으면 비운다")]
        [SerializeField] private TMP_Text _detail;

        [Header("제목 글")]
        [SerializeField] private TMP_Text _cluesTitle;
        [SerializeField] private TMP_Text _ownerTitle;
        [SerializeField] private TMP_Text _rosterTitle;
        [SerializeField] private TMP_Text _nameColumn;
        [SerializeField] private TMP_Text _ageColumn;
        [SerializeField] private TMP_Text _jobColumn;
        [SerializeField] private TMP_Text _cabinColumn;
        [Tooltip("명단 창 손잡이의 글")]
        [SerializeField] private TMP_Text _rosterHandleText;

        [Header("문구")]
        [Tooltip("단서 화면의 이름 줄. {name}이 적은 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLineLabel;
        [Tooltip("주인 이름을 아직 적지 않은 눈의 이름 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownName;
        [SerializeField, SceneText] private string _cluesLabel;
        [SerializeField, SceneText] private string _ownerLabel;
        [SerializeField, SceneText] private string _rosterLabel;
        [SerializeField, SceneText] private string _rosterHandleLabel;
        [SerializeField, SceneText] private string _nameLabel;
        [SerializeField, SceneText] private string _ageLabel;
        [SerializeField, SceneText] private string _jobLabel;
        [SerializeField, SceneText] private string _cabinLabel;
        [SerializeField, SceneText] private string _noteLabel;
        [Tooltip("찾은 사람 수. {count}가 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [SerializeField, SceneText] private string _emptyLabel;
        [Tooltip("아직 들여다보지 않은 눈의 단서 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unseenText;

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [SerializeField] private Color _selectedInk = Color.white;
        [SerializeField] private Color _idleBack = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color _hoverBack = new Color(1f, 1f, 1f, 0.07f);
        [SerializeField] private Color _selectedBack = new Color(1f, 1f, 1f, 0.2f);
        [Tooltip("이름을 적을 수 있거나 적는 중일 때의 주인 칸 바탕")]
        [SerializeField] private Color _boxReadyBack = new Color(1f, 1f, 1f, 0.16f);
        [Tooltip("아직 적을 수 없을 때의 주인 칸 바탕")]
        [SerializeField] private Color _boxIdleBack = new Color(1f, 1f, 1f, 0.05f);

        [Header("이름 적기")]
        [Tooltip("글자 사이의 최소 간격(초). 여러 키를 한꺼번에 두드려도 이보다 빨리 찍히지 않는다")]
        [SerializeField, Min(0f)] private float _minPressSeconds = 0.05f;
        [Tooltip("커서가 깜빡이는 빠르기 (초당 횟수)")]
        [SerializeField, Min(0.1f)] private float _cursorRate = 1.6f;

        private readonly StringBuilder _builder = new StringBuilder();
        // 검색한 말에 맞는 사람의 명단 번호
        private readonly List<int> _found = new List<int>();
        private string _foundKeys;
        // 목록 맨 위 줄에 나오는 사람이 찾은 사람 가운데 몇 번째인지
        private int _scroll;
        private int _person = NONE;
        private int _shownEye = NONE;
        // 적는 중인 이름과 지금까지 찍힌 글자 수. 적는 중이 아니면 null이다.
        private string _typing;
        private int _typed;
        private float _lastPress;

        /// <summary>주인 칸을 눌러 이름을 적을 수 있는지. 명단에서 사람을 골랐을 때다</summary>
        private bool CanWrite => _person != NONE;

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            Loc.LanguageChanged -= Refresh;
            if (_typing != null) ModalInput.Clear(Modal.Hologram);
        }

        void Update()
        {
            bool usable = _reader.CanOperate;
            bool roster = _rosterPanel.IsOpen;
            _rosterPanel.SetAvailable(usable);
            _reader.SetRosterView(roster);

            if (_typing != null) ReadTyping();
            else if (_search.IsFocused)
            {
                ReadSearchKeys();
                ReadMouse();
                ReadBack();
            }
            else if (usable && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else PaintRows(NONE);
        }

        void LateUpdate()
        {
            // 눈을 고르거나 보고 돌아온 결과가 같은 프레임에 화면에 나오도록 판독기가 움직인 뒤에 쓴다.
            int eye = ShownKey();
            if (_search.Keys != _foundKeys)
            {
                _foundKeys = _search.Keys;
                _manifest.Find(_foundKeys, _found);
                _scroll = 0;
                Refresh();
            }
            else if (eye != _shownEye) Refresh();
            PaintOwner();
        }

        /// <summary>
        /// 명단 손잡이와 명단의 줄, 주인 칸을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 고른 사람과 이름 적기 상태, 줄과 손잡이 색을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f));
            int hovered = NONE;
            // 넣어 둔 명단은 기계 뒤에 있으므로 누를 수 없다.
            bool rosterShown = _rosterPanel.IsOpen;
            if (rosterShown) Scroll(mouse.scroll.ReadValue().y);
            for (int i = 0; rosterShown && i < _rows.Length && _scroll + i < _found.Count; i++)
                if (Hits(_rows[i].Area, ray)) hovered = _found[_scroll + i];

            bool onRosterHandle = Hits(_rosterPanel.Handle, ray);
            _rosterPanel.PaintHandle(onRosterHandle);

            if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) _search.Unfocus(true);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (rosterShown && Hits(_search.Area, ray)) _search.Focus();
                else if (onRosterHandle)
                {
                    _rosterPanel.SetOpen(!rosterShown);
                    // 꺼내자마자 찾을 말을 칠 수 있게 한다.
                    if (!rosterShown) _search.Focus();
                }
                else if (hovered != NONE && hovered != _person) SelectPerson(hovered);
                else if (rosterShown && CanWrite && Hits(_ownerBox, ray)) BeginTyping();
            }
            PaintRows(hovered);
        }

        /// <summary>
        /// 검색하는 동안 Esc로 검색 칸에서 나오고, Enter로 찾은 사람 가운데 맨 위를 고른다.
        /// 키보드 입력과 _found를 사용하며, 검색 칸의 입력 상태와 고른 사람을 바꾼다.
        /// </summary>
        private void ReadSearchKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            if (!enter && !keyboard.escapeKey.wasPressedThisFrame) return;
            _search.Unfocus(false);
            if (enter && _found.Count > 0) SelectPerson(_found[0]);
        }

        /// <summary>
        /// 명단에서 사람을 고른다.
        /// person(명단 번호)을 사용하며, _person과 화면 글을 바꾼다.
        /// </summary>
        private void SelectPerson(int person)
        {
            _person = person;
            GameSound.Play(SoundCue.Select);
            Refresh();
        }

        /// <summary>
        /// 마우스 휠로 목록을 한 줄씩 넘긴다.
        /// wheel(위로 굴리면 양수)과 찾은 사람 수를 사용하며, _scroll과 화면 글을 바꾼다.
        /// </summary>
        private void Scroll(float wheel)
        {
            if (wheel == 0f) return;
            int next = Mathf.Clamp(_scroll - (int)Mathf.Sign(wheel), 0, Mathf.Max(0, _found.Count - _rows.Length));
            if (next == _scroll) return;
            _scroll = next;
            Refresh();
        }

        /// <summary>
        /// 명단을 꺼냈을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 명단부터 넣는다.
        /// 물러나기 입력을 사용하며, 명단의 열림과 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if (!_rosterPanel.IsOpen || !EyeReader.BackPressed()) return;
            _rosterPanel.SetOpen(false);
            _reader.SkipBack();
        }

        /// <summary>
        /// 마우스 광선이 화면의 한 영역을 지나는지 본다.
        /// area와 ray를 사용하며, 지나면 true를 반환한다.
        /// </summary>
        private static bool Hits(RectTransform area, Ray ray)
        {
            Plane plane = new Plane(area.forward, area.position);
            return plane.Raycast(ray, out float distance) && area.rect.Contains(area.InverseTransformPoint(ray.GetPoint(distance)));
        }

        /// <summary>
        /// 고른 사람의 이름을 빈 칸부터 적기 시작한다. 적는 동안 다른 키 입력을 막는다.
        /// _person과 _manifest를 사용하며, 이름 적기 상태와 열린 창 목록을 바꾼다.
        /// </summary>
        private void BeginTyping()
        {
            _typing = Strings.Name(_manifest.Passengers[_person].Name);
            _typed = 0;
            _lastPress = Time.unscaledTime;
            ModalInput.Open(Modal.Hologram);
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 이름을 적는 동안 키를 읽는다. 아무 키나 누르면 한 글자씩 찍히고, Esc나 마우스를 누르면 적던 것을 버린다.
        /// 키보드와 마우스 입력, _minPressSeconds를 사용하며, 찍힌 글자 수를 바꾸고 다 찍히면 주인 이름을 적는다.
        /// </summary>
        private void ReadTyping()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool cancel = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                          || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame));
            if (cancel)
            {
                EndTyping();
                return;
            }
            if (keyboard == null || !AnyKeyPressed(keyboard) || Time.unscaledTime - _lastPress < _minPressSeconds) return;
            _lastPress = Time.unscaledTime;
            _typed++;
            GameSound.Play(SoundCue.RecordType);
            if (_typed < _typing.Length) return;
            _reader.WriteOwner(_manifest.Passengers[_person].Name);
            GameSound.Play(SoundCue.RecordSave);
            EndTyping();
        }

        /// <summary>
        /// 이번 프레임에 새로 눌린 키가 있는지 본다. 다른 키를 누르고 있어도 새로 눌린 키를 놓치지 않는다.
        /// keyboard를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool AnyKeyPressed(Keyboard keyboard)
        {
            foreach (var key in keyboard.allKeys)
                if (key != null && key.wasPressedThisFrame) return true;
            return false;
        }

        /// <summary>
        /// 이름 적기를 끝내고 막았던 입력을 푼다.
        /// 입력값은 없으며, 이름 적기 상태와 열린 창 목록, 화면 글을 바꾼다.
        /// </summary>
        private void EndTyping()
        {
            _typing = null;
            ModalInput.Close(Modal.Hologram);
            Refresh();
        }

        /// <summary>
        /// 화면의 모든 글을 보이는 눈과 고른 사람에 맞춰 현재 언어로 다시 쓴다.
        /// 판독기의 보이는 눈과 단서, 명단, 적은 이름을 사용하며, 화면 글과 _shownEye를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            int eye = _reader.Selected;
            _shownEye = ShownKey();
            string owner = EyeReaderProgress.OwnerOf(eye);
            string shownName = owner.Length > 0 ? Strings.Name(owner) : Strings.Scene(_unknownName);
            _nameLine.text = _reader.HasEye ? Strings.Fill(Strings.Scene(_nameLineLabel), "name", shownName) : "";
            _cluesTitle.text = _reader.HasEye ? Strings.Scene(_cluesLabel) : "";
            _ownerTitle.text = $"{NumberOf(eye)}  {Strings.Scene(_ownerLabel)}";
            _rosterHandleText.text = Strings.Scene(_rosterHandleLabel);
            _rosterTitle.text = Strings.Scene(_rosterLabel);
            _clues.text = !_reader.HasEye ? "" : _reader.SelectedSeen ? ClueList() : Strings.Scene(_unseenText);
            _nameColumn.text = Strings.Scene(_nameLabel);
            _ageColumn.text = Strings.Scene(_ageLabel);
            _jobColumn.text = Strings.Scene(_jobLabel);
            _cabinColumn.text = Strings.Scene(_cabinLabel);
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", _found.Count.ToString());
            _empty.text = _found.Count == 0 ? Strings.Scene(_emptyLabel) : "";
            PlaceThumb();

            PassengerManifest.Passenger[] passengers = _manifest.Passengers;
            for (int i = 0; i < _rows.Length; i++)
            {
                PassengerManifest.Passenger passenger = _scroll + i < _found.Count ? passengers[_found[_scroll + i]] : null;
                _rows[i].Show(passenger, passenger != null ? EyesOf(passenger.Name) : "");
            }
            if (_person == NONE)
            {
                _detail.text = "";
                return;
            }
            PassengerManifest.Passenger person = passengers[_person];
            _detail.text = $"{Strings.Name(person.Name)}\n<size=80%>{Strings.Scene(_noteLabel)}  {Strings.Scene(person.Note)}</size>";
        }

        /// <summary>
        /// 단서 화면의 내용이 바뀌었는지 견줄 값을 만든다.
        /// 보이는 눈과 그 눈을 보고 왔는지, 눈이 들어와 있는지를 사용하며, 값을 반환한다.
        /// </summary>
        private int ShownKey() => !_reader.HasEye ? NONE - 1 : _reader.Selected * 2 + (_reader.SelectedSeen ? 1 : 0);

        /// <summary>
        /// 목록에서 지금 보는 곳에 맞춰 막대를 놓고, 목록이 줄 안에 다 들어가면 숨긴다.
        /// _scroll, 찾은 사람 수, 줄 수를 사용하며, 막대의 표시 여부와 위아래 범위를 바꾼다.
        /// </summary>
        private void PlaceThumb()
        {
            bool needed = _found.Count > _rows.Length;
            if (_scrollThumb.gameObject.activeSelf != needed) _scrollThumb.gameObject.SetActive(needed);
            if (!needed) return;
            float count = _found.Count;
            _scrollThumb.anchorMin = new Vector2(0f, 1f - (_scroll + _rows.Length) / count);
            _scrollThumb.anchorMax = new Vector2(1f, 1f - _scroll / count);
        }

        /// <summary>
        /// 보이는 눈의 단서를 한 줄씩 이어 쓴다.
        /// 판독기의 단서 문구를 사용하며, 이어 쓴 글을 반환한다.
        /// </summary>
        private string ClueList()
        {
            _builder.Clear();
            foreach (string clue in _reader.SelectedClues)
            {
                if (_builder.Length > 0) _builder.Append('\n');
                _builder.Append("· ").Append(Strings.Scene(clue));
            }
            return _builder.ToString();
        }

        /// <summary>
        /// 그 사람의 눈이라고 적은 기계눈 번호를 모두 이어 쓴다.
        /// owner와 적은 이름을 사용하며, 번호 글(없으면 빈 글)을 반환한다.
        /// </summary>
        private string EyesOf(string owner)
        {
            _builder.Clear();
            for (int i = 0; i < _reader.SocketCount; i++)
            {
                if (EyeReaderProgress.OwnerOf(i) != owner) continue;
                if (_builder.Length > 0) _builder.Append(' ');
                _builder.Append(NumberOf(i));
            }
            return _builder.ToString();
        }

        /// <summary>
        /// 눈 번호를 두 자리 글로 바꾼다.
        /// index(0부터)를 사용하며, 번호 글을 반환한다.
        /// </summary>
        private static string NumberOf(int index) => (index + 1).ToString("00");

        /// <summary>
        /// 명단의 줄 색을 가리킨 줄과 고른 줄에 맞춰 칠한다.
        /// hovered(가리킨 사람의 명단 번호, 없으면 -1)와 _person, 찾은 사람을 사용하며, 줄 색을 바꾼다.
        /// </summary>
        private void PaintRows(int hovered)
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                int person = _scroll + i < _found.Count ? _found[_scroll + i] : NONE;
                bool selected = person != NONE && person == _person;
                _rows[i].Paint(selected ? _selectedBack : person != NONE && person == hovered ? _hoverBack : _idleBack, selected ? _selectedInk : _ink);
            }
        }

        /// <summary>
        /// 주인 칸에 적은 이름이나 적는 중인 글자와 깜빡이는 커서를 보이고, 적을 수 있는지에 맞춰 바탕을 칠한다.
        /// 보이는 눈, 이름 적기 상태, _cursorRate를 사용하며, 주인 칸의 글과 바탕색을 바꾼다.
        /// </summary>
        private void PaintOwner()
        {
            bool ready = CanWrite || _typing != null;
            Color back = ready ? _boxReadyBack : _boxIdleBack;
            if (_ownerBack.color != back) _ownerBack.color = back;
            string text = "";
            if (_typing != null)
            {
                bool cursor = Mathf.Repeat((Time.unscaledTime - _lastPress) * _cursorRate, 1f) < 0.5f;
                text = _typing.Substring(0, _typed) + (cursor ? "|" : "");
            }
            else text = Strings.Name(EyeReaderProgress.OwnerOf(_reader.Selected));
            if (_ownerText.text != text) _ownerText.text = text;
        }
    }
}
