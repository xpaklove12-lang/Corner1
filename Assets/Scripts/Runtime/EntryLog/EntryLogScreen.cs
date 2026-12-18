using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 옆에서 꺼내 보는 출입기록 창. 위의 구역 탭을 누르면 그 구역 문의 기록이 시각 순서로 나온다.
    /// 기록 속 이름을 누르면 보이는 눈의 주인으로 적히고, 모든 눈에 이름이 적히면 한꺼번에 맞는지 판정한다. 틀리면 어느 눈이 틀렸는지는 알리지 않는다.
    /// 이번 프레임에 화면에 보이던 카메라 자리로 마우스를 재도록 게임 흐름보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EntryLogScreen : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>문을 지난 방향</summary>
        private enum Direction { In, Out }

        /// <summary>문 하나를 한 번 지난 기록</summary>
        [Serializable]
        private class Entry
        {
            [Tooltip("시각. 화면에 그대로 나온다")]
            [SerializeField] private string _time;
            [Tooltip("문을 연 사람의 이름. 누를 수 있는 이름이 된다")]
            [SerializeField] private string _name;
            [SerializeField, SceneText] private string _door;
            [SerializeField] private Direction _direction;
            [Tooltip("문이 열렸는지. 끄면 거부된 기록이다")]
            [SerializeField] private bool _granted = true;

            public string Time => _time;
            public string Name => _name;
            public string Door => _door;
            public bool IsIn => _direction == Direction.In;
            public bool Granted => _granted;
        }

        /// <summary>구역 하나와 그 구역 문들의 기록</summary>
        [Serializable]
        private class Zone
        {
            [SerializeField, SceneText] private string _name;
            [Tooltip("위에서부터 이 순서로 나온다. 시각 순서로 적는다")]
            [SerializeField] private Entry[] _entries = new Entry[0];

            public string Name => _name;
            public Entry[] Entries => _entries;
        }

        [Header("연결")]
        [Tooltip("어떤 눈이 보이는지 알려 주는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("보이는 눈의 조각 목록과 단서 화면")]
        [SerializeField] private VoiceRecordFragments _fragments;

        [Header("기록")]
        [Tooltip("탭 순서대로의 구역")]
        [SerializeField] private Zone[] _zones = new Zone[0];
        [Tooltip("눈마다의 진짜 주인. 지금 판독기에 든 첫 눈부터 순서대로이고, 기록에 적은 이름과 똑같이 적는다")]
        [SerializeField] private string[] _owners = new string[0];

        [Header("기계 화면")]
        [Tooltip("보이는 눈의 이름을 적는 글")]
        [SerializeField] private TMP_Text _nameLine;

        [Header("출입기록 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("구역 탭들을 한 줄로 쓰는 글")]
        [SerializeField] private TMP_Text _tabs;
        [Tooltip("고른 탭 뒤에 까는 바탕. 탭 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _tabMark;
        [Tooltip("고른 구역의 기록 수")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("칸 이름을 쓰는 맨 위 줄")]
        [SerializeField] private EntryLogRow _header;
        [Tooltip("기록을 쓰는 줄들. 한 구역의 기록 수보다 많아야 한다")]
        [SerializeField] private EntryLogRow[] _rows = new EntryLogRow[0];
        [Tooltip("가리킨 이름 뒤에 까는 밝은 바탕. 줄보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(4f, 2f);

        [Header("칸")]
        [Tooltip("문 칸이 시작하는 자리. 이름 글 너비에 대한 백분율이다")]
        [SerializeField, Range(0f, 100f)] private float _doorColumn = 24f;
        [Tooltip("방향 칸이 시작하는 자리. 이름 글 너비에 대한 백분율이다")]
        [SerializeField, Range(0f, 100f)] private float _directionColumn = 60f;
        [Tooltip("결과 칸이 시작하는 자리. 이름 글 너비에 대한 백분율이다")]
        [SerializeField, Range(0f, 100f)] private float _resultColumn = 82f;
        [Tooltip("탭 사이의 빈칸 수")]
        [SerializeField, Min(0)] private int _tabGap = 3;

        [Header("문구")]
        [Tooltip("{name}이 적은 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLineLabel;
        [Tooltip("이름을 아직 적지 않은 눈의 이름 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownName;
        [Tooltip("모든 눈의 이름이 맞았을 때 이름 줄에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _approvedText;
        [Tooltip("하나라도 틀렸을 때 이름 줄에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _deniedText;
        [SerializeField, SceneText] private string _handleLabel;
        [SerializeField, SceneText] private string _titleLabel;
        [Tooltip("{count}가 고른 구역의 기록 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [SerializeField, SceneText] private string _timeHeader;
        [SerializeField, SceneText] private string _nameHeader;
        [SerializeField, SceneText] private string _doorHeader;
        [SerializeField, SceneText] private string _directionHeader;
        [SerializeField, SceneText] private string _resultHeader;
        [SerializeField, SceneText] private string _inLabel;
        [SerializeField, SceneText] private string _outLabel;
        [SerializeField, SceneText] private string _grantedLabel;
        [SerializeField, SceneText] private string _refusedLabel;

        [Header("판정")]
        [Tooltip("모든 눈에 이름이 적힌 뒤 판정이 나오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _judgeSeconds = 0.8f;
        [Tooltip("맞았을 때 승인 글이 이름 줄에 나와 있는 시간(초). 틀렸을 때의 시간은 판독기를 따른다")]
        [SerializeField, Min(0f)] private float _approvedSeconds = 2f;

        [Header("색")]
        [SerializeField] private Color _rowBack = new Color(1f, 1f, 1f, 0.012f);
        [Tooltip("기록이 없는 줄의 바탕")]
        [SerializeField] private Color _emptyBack = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color _headerInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("고르지 않은 탭의 글자색")]
        [SerializeField] private Color _tabInk = new Color(0.86f, 0.89f, 0.9f, 0.5f);
        [Tooltip("가리킨 탭의 글자색")]
        [SerializeField] private Color _tabHoverInk = new Color(0.86f, 0.89f, 0.9f, 1f);
        [Tooltip("거부된 기록의 결과 글자색")]
        [SerializeField] private Color _refusedInk = new Color(1f, 0.45f, 0.4f, 1f);
        [Tooltip("밝은 바탕을 깐 탭과 이름의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);
        [Tooltip("승인 글과 맞힌 이름의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _approvedInk = new Color(0.02f, 0.36f, 0.14f);
        [Tooltip("거부 글의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _deniedInk = new Color(0.6f, 0.05f, 0.03f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 기록에 나오는 이름들. 링크 id가 이 목록의 번호다.
        private readonly List<string> _names = new List<string>();
        // 눈마다 주인으로 적은 이름 번호. 적지 않았으면 -1이다.
        private int[] _picks = new int[0];
        private bool _approved;
        private int _zone;
        private int _hoveredTab = NONE;
        // 가리킨 이름이 있는 줄 번호와 그 이름 번호. 없으면 -1이다.
        private int _hoveredRow = NONE;
        private int _hoveredName = NONE;
        // 판정까지 남은 시간과, 지금 적은 이름들을 이미 판정했는지
        private float _judgeLeft;
        private bool _judged = true;
        private float _approvedLeft;

        /// <summary>보이는 눈이 이름을 맞히는 눈들 가운데 몇 번째인지</summary>
        private int Eye => _reader.Selected - _reader.FirstEye;

        /// <summary>이름을 누를 수 있는지. 창이 나와 있고, 다 들여다본 눈이 보이고, 판정을 알리는 중이 아니고, 아직 모두 맞히지 않았을 때다</summary>
        private bool CanPickName => _panel.IsOpen && _reader.HasEye && _reader.SelectedSeen && !_approved && !_reader.ShowsVerdict;

        /// <summary>판정할 때가 됐는지. 모든 눈에 이름이 적혔고 그 이름들을 아직 판정하지 않았을 때다</summary>
        private bool NeedsVerdict => !_judged && Array.IndexOf(_picks, NONE) < 0;

        void Start()
        {
            _picks = new int[_owners.Length];
            Array.Fill(_picks, NONE);
            foreach (Zone zone in _zones)
                foreach (Entry entry in zone.Entries)
                    if (!_names.Contains(entry.Name)) _names.Add(entry.Name);
            _hoverMark.enabled = false;
        }

        void Update()
        {
            _panel.SetAvailable(_reader.CanBrowse);
            // 동료가 와 있는 동안 창을 넣어, 다시 다가갔을 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _panel.SetOpen(false);
            _reader.SetVoiceView(_panel.IsOpen);
            if (_reader.CanBrowse && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else
            {
                _hoveredTab = NONE;
                _hoveredRow = _hoveredName = NONE;
                _fragments.ClearHover();
            }
            TickVerdict(Time.deltaTime);
        }

        void LateUpdate()
        {
            // 눈을 넘긴 결과가 같은 프레임에 보이도록 판독기가 움직인 뒤에 쓴다.
            _nameLine.text = _reader.HasEye ? NameLine() : "";
            _handleText.text = Strings.Scene(_handleLabel);
            _title.text = Strings.Scene(_titleLabel);
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", _zones[_zone].Entries.Length.ToString());
            WriteTabs();
            WriteRows();
        }

        /// <summary>
        /// 손잡이와 구역 탭, 기록 속 이름, 조각 목록을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 고른 구역, 가리킨 탭과 이름, 적은 이름을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f));
            Vector3 point = _flow.Cam.ViewportToScreenPoint(frame);
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            bool onHandle = _panel.CanPress && EyeReaderScreen.Hits(_panel.Handle, ray);
            _panel.PaintHandle(onHandle);
            _hoveredTab = _panel.IsOpen ? FindLink(_tabs, point) : NONE;
            FindName(point);
            _fragments.ReadMouse(_flow.Cam, point, ray, pressed);
            if (!pressed) return;
            if (onHandle) _panel.SetOpen(!_panel.IsOpen);
            else if (_hoveredTab != NONE && _hoveredTab != _zone) SelectZone(_hoveredTab);
            else if (_hoveredName != NONE) PickName(_hoveredName);
        }

        /// <summary>
        /// 글 속에서 화면의 한 점에 있는 링크를 찾는다.
        /// text와 point(화면 자리)를 사용하며, 링크 id(없으면 -1)를 반환한다.
        /// </summary>
        private int FindLink(TMP_Text text, Vector3 point)
        {
            int link = TMP_TextUtilities.FindIntersectingLink(text, point, _flow.Cam);
            return link == NONE ? NONE : int.Parse(text.textInfo.linkInfo[link].GetLinkID());
        }

        /// <summary>
        /// 마우스가 가리킨 이름을 기록 줄에서 찾는다.
        /// point(화면 자리)와 줄들을 사용하며, _hoveredRow와 _hoveredName을 바꾼다.
        /// </summary>
        private void FindName(Vector3 point)
        {
            _hoveredRow = _hoveredName = NONE;
            for (int i = 0; CanPickName && i < _zones[_zone].Entries.Length; i++)
            {
                int name = _rows[i].FindLink(point, _flow.Cam);
                if (name == NONE) continue;
                _hoveredRow = i;
                _hoveredName = name;
                return;
            }
        }

        /// <summary>
        /// 다른 구역의 기록을 보인다.
        /// zone(탭 번호)을 사용하며, _zone과 가리킨 이름을 바꾼다.
        /// </summary>
        private void SelectZone(int zone)
        {
            _zone = zone;
            _hoveredRow = _hoveredName = NONE;
            GameSound.Play(SoundCue.CursorMove);
        }

        /// <summary>
        /// 보이는 눈의 주인으로 이름을 적는다. 다른 눈에 적혀 있던 이름이면 그 눈에서 옮겨 오고, 이미 이 눈에 적은 이름이면 지운다.
        /// name(이름 번호)과 보이는 눈을 사용하며, 적은 이름과 판정까지 남은 시간을 바꾼다.
        /// </summary>
        private void PickName(int name)
        {
            bool same = _picks[Eye] == name;
            int other = Array.IndexOf(_picks, name);
            if (other >= 0) _picks[other] = NONE;
            _picks[Eye] = same ? NONE : name;
            _judged = false;
            _judgeLeft = _judgeSeconds;
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 모든 눈에 이름이 적히면 잠시 뒤 한꺼번에 판정한다. 모두 맞으면 모든 눈을 승인하고, 아니면 보이는 눈의 불빛으로 거부를 알린다.
        /// dt와 적은 이름, 눈마다의 진짜 주인을 사용하며, _judged, _approved와 판독기에 적힌 주인을 바꾼다.
        /// </summary>
        private void TickVerdict(float dt)
        {
            _approvedLeft = Mathf.Max(0f, _approvedLeft - dt);
            if (!NeedsVerdict) return;
            _judgeLeft -= dt;
            if (_judgeLeft > 0f) return;
            _judged = true;
            _approved = true;
            for (int i = 0; i < _owners.Length; i++) _approved &= _names[_picks[i]] == _owners[i];
            if (_approved)
            {
                for (int i = 0; i < _owners.Length; i++) EyeReaderProgress.SetOwner(_reader.FirstEye + i, _owners[i]);
                _approvedLeft = _approvedSeconds;
            }
            // 이 눈들에는 주인을 적어 두지 않아, 판독기는 어떤 이름이든 거부로 알린다.
            else _reader.SubmitOwner(_names[_picks[Eye]]);
            GameSound.Play(_approved ? SoundCue.RecordSave : SoundCue.OrbWrong);
        }

        /// <summary>
        /// 조사 글을 펼쳤거나 창을 꺼내 두었을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 조사 글, 창 순으로 닫는다.
        /// 물러나기 입력을 사용하며, 조사 글과 창의 열림, 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if ((!_fragments.IsOpen && !_panel.IsOpen) || _reader.IsBackUsed || !EyeReader.BackPressed()) return;
            if (_fragments.IsOpen) _fragments.Close();
            else _panel.SetOpen(false);
            _reader.SkipBack();
        }

        /// <summary>
        /// 이름 줄에 쓸 글을 정한다. 판정을 알리는 동안에는 판정 글이고, 모두 맞힌 뒤에는 이름이 승인 색이다.
        /// 보이는 눈과 적은 이름, 판정 상태를 사용하며, 이름 줄의 글을 반환한다.
        /// </summary>
        private string NameLine()
        {
            if (_approvedLeft > 0f) return Colored(Strings.Scene(_approvedText), _approvedInk);
            if (_reader.ShowsVerdict) return Colored(Strings.Scene(_deniedText), _deniedInk);
            int pick = Eye >= 0 && Eye < _picks.Length ? _picks[Eye] : NONE;
            string line = Strings.Fill(Strings.Scene(_nameLineLabel), "name", pick == NONE ? Strings.Scene(_unknownName) : _names[pick]);
            return _approved ? Colored(line, _approvedInk) : line;
        }

        /// <summary>
        /// 구역 탭들을 한 줄로 쓰고, 고른 탭 뒤에 바탕을 깐다.
        /// _zones, _zone, _hoveredTab, 탭 색을 사용하며, 탭 글과 바탕을 바꾼다.
        /// </summary>
        private void WriteTabs()
        {
            _builder.Clear();
            for (int i = 0; i < _zones.Length; i++)
            {
                if (i > 0) _builder.Append(' ', _tabGap);
                Color ink = i == _zone ? _invertedInk : i == _hoveredTab ? _tabHoverInk : _tabInk;
                _builder.Append("<link=\"").Append(i).Append("\">").Append(Colored(Strings.Scene(_zones[i].Name), ink)).Append("</link>");
            }
            SetText(_tabs, _builder.ToString());
            PlaceMark(_tabMark, LinkArea(_tabs, _zone, _tabMark.rectTransform.parent));
        }

        /// <summary>
        /// 칸 이름 줄과 고른 구역의 기록을 쓰고, 가리킨 이름 뒤에 바탕을 깐다. 기록이 없는 줄은 비운다.
        /// _zone의 기록, 칸 자리, 가리킨 이름, 색을 사용하며, 줄들의 글과 바탕, 이름 바탕을 바꾼다.
        /// </summary>
        private void WriteRows()
        {
            _header.Write(Colored(Strings.Scene(_timeHeader), _headerInk), Colored(Columns(
                Strings.Scene(_nameHeader), Strings.Scene(_doorHeader), Strings.Scene(_directionHeader), Strings.Scene(_resultHeader)), _headerInk));
            Entry[] entries = _zones[_zone].Entries;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (i >= entries.Length)
                {
                    _rows[i].Write("", "");
                    _rows[i].PaintBack(_emptyBack);
                    continue;
                }
                Entry entry = entries[i];
                int name = _names.IndexOf(entry.Name);
                string shown = i == _hoveredRow ? Colored(entry.Name, _invertedInk) : entry.Name;
                string result = entry.Granted ? Strings.Scene(_grantedLabel) : Colored(Strings.Scene(_refusedLabel), _refusedInk);
                _rows[i].Write(entry.Time, Columns($"<link=\"{name}\">{shown}</link>", Strings.Scene(entry.Door),
                    Strings.Scene(entry.IsIn ? _inLabel : _outLabel), result));
                _rows[i].PaintBack(_rowBack);
            }
            _hoverMark.enabled = _hoveredRow != NONE;
            if (_hoveredRow != NONE) PlaceMark(_hoverMark, _rows[_hoveredRow].LinkArea(_hoverMark.rectTransform.parent));
        }

        /// <summary>
        /// 네 칸의 글을 칸 자리에 맞춰 한 줄로 잇는다.
        /// name, door, direction, result와 칸 자리를 사용하며, 칸 태그를 넣은 글을 반환한다.
        /// </summary>
        private string Columns(string name, string door, string direction, string result) =>
            $"{name}<pos={_doorColumn}%>{door}<pos={_directionColumn}%>{direction}<pos={_resultColumn}%>{result}";

        /// <summary>
        /// 바탕 그림을 네모 자리에 놓는다.
        /// mark(바탕 그림)와 area(바탕 부모 좌표의 네모), _markPadding을 사용하며, 바탕의 자리와 크기를 바꾼다.
        /// </summary>
        private void PlaceMark(Image mark, Rect area)
        {
            RectTransform rect = mark.rectTransform;
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }

        /// <summary>
        /// 글이 바뀌었을 때만 쓰고 글자 자리를 바로 다시 잰다.
        /// text와 value를 사용하며, 글을 바꾼다.
        /// </summary>
        private static void SetText(TMP_Text text, string value)
        {
            if (text.text == value) return;
            text.text = value;
            text.ForceMeshUpdate();
        }

        /// <summary>
        /// 문구에 색을 입힌다.
        /// text와 ink를 사용하며, 색 태그를 붙인 글을 반환한다.
        /// </summary>
        private static string Colored(string text, Color ink) => $"<color=#{ColorUtility.ToHtmlStringRGBA(ink)}>{text}</color>";

        /// <summary>
        /// 글 속 링크 하나가 놓인 자리를 다른 오브젝트의 좌표로 구한다. 글자 자리가 아직 없으면 먼저 잰다.
        /// text, spot(글 속 몇 번째 링크인지), space(좌표의 기준)를 사용하며, 네모를 반환한다. 링크가 없으면 빈 네모다.
        /// </summary>
        public static Rect LinkArea(TMP_Text text, int spot, Transform space)
        {
            text.ForceMeshUpdate();
            TMP_TextInfo info = text.textInfo;
            if (spot >= info.linkCount) return Rect.zero;
            TMP_LinkInfo link = info.linkInfo[spot];
            TMP_CharacterInfo first = info.characterInfo[link.linkTextfirstCharacterIndex];
            TMP_CharacterInfo last = info.characterInfo[link.linkTextfirstCharacterIndex + link.linkTextLength - 1];
            Vector2 min = space.InverseTransformPoint(text.transform.TransformPoint(new Vector3(first.origin, first.descender)));
            Vector2 max = space.InverseTransformPoint(text.transform.TransformPoint(new Vector3(last.xAdvance, first.ascender)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
