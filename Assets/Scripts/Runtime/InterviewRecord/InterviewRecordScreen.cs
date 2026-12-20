using System;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 오른쪽에서 손잡이를 누르면 미끄러져 나오는 면담 기록 창. 번호 칸을 눌러 기록을 한 건씩 넘겨 본다. 대화 속 이름은 눌러서 적을 수 있다.
    /// 면담 기록의 눈들을 받은 뒤에만 쓸 수 있다.
    /// 물러나기 입력을 판독기보다 먼저 읽도록 판독기보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class InterviewRecordScreen : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>면담에서 오간 말 한 줄</summary>
        [Serializable]
        private class Line
        {
            [Tooltip("포로가 한 말인지. 끄면 면담자가 한 말이다")]
            [SerializeField] private bool _fromPrisoner;
            [SerializeField, SceneText] private string _text;

            public bool FromPrisoner => _fromPrisoner;
            public string Text => _text;
        }

        /// <summary>면담 한 건</summary>
        [Serializable]
        private class Record
        {
            [Tooltip("이름 칸에 남은 글자. 번진 글자는 ■로 적는다")]
            [SerializeField, SceneText] private string _name;
            [Tooltip("습격 며칠 전의 면담인지")]
            [SerializeField, Min(0)] private int _daysBefore;
            [Tooltip("오간 순서로 적는다")]
            [SerializeField] private Line[] _lines = new Line[0];
            [Tooltip("면담자가 도중에 기록을 멈췄는지")]
            [SerializeField] private bool _cut;

            public string Name => _name;
            public int DaysBefore => _daysBefore;
            public Line[] Lines => _lines;
            public bool Cut => _cut;
        }

        [Header("연결")]
        [Tooltip("창이 달린 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("이 창을 꺼내고 넣는 판독기 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [Tooltip("대화 속 이름을 눌러 적는 것을 맡는다")]
        [SerializeField] private InterviewRecordNames _names;

        [Header("면담 기록")]
        [Tooltip("번호 칸 순서대로의 기록")]
        [SerializeField] private Record[] _records = new Record[0];

        [Header("글")]
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("기록 수")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("고른 기록의 내용")]
        [SerializeField] private TMP_Text _body;
        [Tooltip("기록마다의 번호 칸 바탕. 기록 수만큼 둔다")]
        [SerializeField] private Image[] _tabCells = new Image[0];
        [Tooltip("번호 칸의 글. 번호 칸과 같은 순서다")]
        [SerializeField] private TMP_Text[] _tabNumbers = new TMP_Text[0];
        [Tooltip("말하는 사람 옆에서 말이 시작하는 자리. 기록 글 너비에 대한 비율(%)")]
        [SerializeField, Range(0f, 100f)] private float _lineIndent = 15f;

        [Header("문구")]
        [SerializeField, SceneText] private string _handleLabel;
        [SerializeField, SceneText] private string _titleLabel;
        [Tooltip("기록 수. {count}를 쓴다")]
        [SerializeField, SceneText] private string _countLabel;
        [SerializeField, SceneText] private string _nameLabel;
        [SerializeField, SceneText] private string _dateLabel;
        [Tooltip("면담한 날. {days}를 쓴다")]
        [SerializeField, SceneText] private string _dateText;
        [SerializeField, SceneText] private string _interviewerLabel;
        [SerializeField, SceneText] private string _prisonerLabel;
        [Tooltip("도중에 멈춘 기록 끝에 붙는 글")]
        [SerializeField, SceneText] private string _cutText;

        [Header("색")]
        [Tooltip("항목 이름과 말하는 사람, 끊긴 표시의 색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [SerializeField] private Color _tabFill = new Color(0.86f, 0.89f, 0.9f, 0.08f);
        [SerializeField] private Color _tabHoverFill = new Color(0.86f, 0.89f, 0.9f, 0.22f);
        [SerializeField] private Color _tabSelectedFill = new Color(0.86f, 0.89f, 0.9f, 1f);
        [SerializeField] private Color _tabInk = new Color(0.86f, 0.89f, 0.9f, 0.5f);
        [SerializeField] private Color _tabHoverInk = new Color(0.86f, 0.89f, 0.9f, 1f);
        [Tooltip("밝은 바탕을 깐 고른 번호의 글자색")]
        [SerializeField] private Color _tabSelectedInk = new Color(0.04f, 0.04f, 0.04f);

        private readonly StringBuilder _builder = new StringBuilder();
        private int _record;
        private int _hovered = NONE;
        private bool _dirty = true;

        void Start() => Loc.LanguageChanged += MarkDirty;

        void OnDestroy() => Loc.LanguageChanged -= MarkDirty;

        void Update()
        {
            bool usable = EyeReaderProgress.ReceivedRecords && _reader.CanBrowse;
            _panel.SetAvailable(usable);
            if (!EyeReaderProgress.ReceivedRecords) return;
            // 동료가 와 있는 동안 창을 넣어, 다시 다가갔을 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _panel.SetOpen(false);
            if (usable && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else
            {
                Hover(NONE);
                _dirty |= _names.ClearHover();
            }
            _reader.SetInterviewView(_panel.IsOpen);
        }

        void LateUpdate()
        {
            if (_dirty) Write();
        }

        /// <summary>
        /// 손잡이와 번호 칸, 대화 속 이름을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 가리킨 칸과 이름, 고른 기록, 적은 이름, 손잡이 색을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            Ray ray = _flow.Cam.ViewportPointToRay(new Vector3(frame.x, frame.y, 0f));
            bool onHandle = _panel.CanPress && EyeReaderScreen.Hits(_panel.Handle, ray);
            _panel.PaintHandle(onHandle);
            // 넣어 둔 창은 기계 뒤에 있으므로 누를 수 없다.
            Hover(_panel.IsOpen ? Array.FindIndex(_tabCells, cell => EyeReaderScreen.Hits(cell.rectTransform, ray)) : NONE);
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            _dirty |= _panel.IsOpen ? _names.ReadMouse(_flow.Cam.ViewportToScreenPoint(frame), _flow.Cam, pressed) : _names.ClearHover();
            if (!pressed) return;
            if (onHandle) _panel.SetOpen(!_panel.IsOpen);
            else if (_hovered != NONE && _hovered != _record)
            {
                _record = _hovered;
                _dirty = true;
                GameSound.Play(SoundCue.CursorMove);
            }
        }

        /// <summary>
        /// 창을 꺼냈을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 창을 넣는다.
        /// 물러나기 입력을 사용하며, 창의 열림과 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if (!_panel.IsOpen || _reader.IsBackUsed || !EyeReader.BackPressed()) return;
            _panel.SetOpen(false);
            _reader.SkipBack();
        }

        /// <summary>
        /// 가리킨 번호 칸이 바뀌면 다시 쓰게 한다.
        /// tab(칸 번호, 없으면 -1)을 사용하며, _hovered와 _dirty를 바꾼다.
        /// </summary>
        private void Hover(int tab)
        {
            if (tab == _hovered) return;
            _hovered = tab;
            _dirty = true;
        }

        /// <summary>
        /// 다음 LateUpdate에 창의 글을 다시 쓰게 한다.
        /// 입력값은 없으며, _dirty를 바꾼다.
        /// </summary>
        private void MarkDirty() => _dirty = true;

        /// <summary>
        /// 손잡이, 제목, 기록 수, 번호 칸, 고른 기록을 지금 언어로 쓴다.
        /// _records, _record, _hovered를 사용하며, 창의 글과 칸 색, _dirty를 바꾼다.
        /// </summary>
        private void Write()
        {
            _dirty = false;
            _handleText.text = Strings.Scene(_handleLabel);
            _title.text = Strings.Scene(_titleLabel);
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", _records.Length.ToString());
            for (int i = 0; i < _tabCells.Length; i++)
            {
                _tabCells[i].color = i == _record ? _tabSelectedFill : i == _hovered ? _tabHoverFill : _tabFill;
                _tabNumbers[i].color = i == _record ? _tabSelectedInk : i == _hovered ? _tabHoverInk : _tabInk;
            }
            _body.text = PageOf(_records[_record]);
        }

        /// <summary>
        /// 기록 한 건의 글을 만든다. 남은 이름과 날짜 아래에 오간 말이 차례로 나오고, 말하는 사람과 말 속의 이름은 누를 수 있게 묶는다.
        /// record와 _lineIndent, 문구를 사용하며, 기록의 글을 반환한다.
        /// </summary>
        private string PageOf(Record record)
        {
            _builder.Clear();
            _names.BeginPage();
            AppendRow(Strings.Scene(_nameLabel), Strings.Scene(record.Name));
            AppendRow(Strings.Scene(_dateLabel), Strings.Fill(Strings.Scene(_dateText), "days", record.DaysBefore.ToString()));
            _builder.Append('\n');
            foreach (Line line in record.Lines)
            {
                // 이름은 글에 나오는 순서대로 묶어야 가리킨 이름을 바르게 찾는다.
                string speaker = _names.Link(Strings.Scene(line.FromPrisoner ? _prisonerLabel : _interviewerLabel));
                AppendRow(speaker, _names.Link(Strings.Scene(line.Text)));
            }
            if (record.Cut) _builder.Append('\n').Append(Hint(Strings.Scene(_cutText)));
            return _builder.ToString();
        }

        /// <summary>
        /// 흐린 머리말 옆에 글이 이어지는 한 줄을 붙인다. 글이 길면 글이 시작한 자리에 맞춰 다음 줄로 넘어간다.
        /// label(머리말 글)과 text, _lineIndent를 사용하며, _builder에 글을 더한다.
        /// </summary>
        private void AppendRow(string label, string text) =>
            _builder.Append(Hint(label)).Append("<indent=").Append(_lineIndent).Append("%>").Append(text).Append("</indent>\n");

        /// <summary>
        /// 글을 흐린 색으로 감싼다.
        /// text와 _hintInk를 사용하며, 색 태그를 붙인 글을 반환한다.
        /// </summary>
        private string Hint(string text) => $"<color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{text}</color>";
    }
}
