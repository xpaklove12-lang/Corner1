using System;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 옆에서 꺼내 보는 실종 신고 창. 위의 탭에서 실종자를 고르면 그 신고서에 신고한 가족과 실종자가 보낸 마지막 메시지들이 나온다.
    /// 신고서의 실종자 이름을 누르면 보이는 눈의 주인으로 적히고, 모든 눈에 이름이 적히면 한꺼번에 맞는지 판정한다. 틀리면 어느 눈이 틀렸는지는 알리지 않는다.
    /// 이번 프레임에 화면에 보이던 카메라 자리로 마우스를 재도록 게임 흐름보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class LastMessageScreen : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>실종자가 가족에게 보낸 메시지 하나</summary>
        [Serializable]
        private class Message
        {
            [Tooltip("받은 시각. 화면에 그대로 나온다")]
            [SerializeField] private string _time;
            [SerializeField, SceneText] private string _text;
            [Tooltip("보내는 중에 끊긴 메시지인지")]
            [SerializeField] private bool _cut;

            public string Time => _time;
            public string Text => _text;
            public bool Cut => _cut;
        }

        /// <summary>실종 신고서 한 장</summary>
        [Serializable]
        private class Report
        {
            [Tooltip("실종자 이름. 탭과 신고서에 나오고, 누를 수 있는 이름이 된다")]
            [SerializeField] private string _missing;
            [Tooltip("신고한 가족의 관계와 이름")]
            [SerializeField, SceneText] private string _reporter;
            [Tooltip("받은 시각 순서로 적는다")]
            [SerializeField] private Message[] _messages = new Message[0];

            public string Missing => _missing;
            public string Reporter => _reporter;
            public Message[] Messages => _messages;
        }

        [Header("연결")]
        [Tooltip("어떤 눈이 보이는지 알려 주는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("보이는 눈의 조각 목록과 단서 화면")]
        [SerializeField] private VoiceRecordFragments _fragments;

        [Header("신고서")]
        [Tooltip("탭 순서대로의 신고서")]
        [SerializeField] private Report[] _reports = new Report[0];
        [Tooltip("눈마다의 진짜 주인. 지금 판독기에 든 첫 눈부터 순서대로이고, 신고서의 실종자 이름과 똑같이 적는다")]
        [SerializeField] private string[] _owners = new string[0];

        [Header("기계 화면")]
        [Tooltip("보이는 눈의 이름을 적는 글")]
        [SerializeField] private TMP_Text _nameLine;

        [Header("실종 신고 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("실종자 탭들을 한 줄로 쓰는 글")]
        [SerializeField] private TMP_Text _tabs;
        [Tooltip("고른 탭 뒤에 까는 바탕. 탭 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _tabMark;
        [Tooltip("신고서 수")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("고른 신고서를 쓰는 글")]
        [SerializeField] private TMP_Text _body;
        [Tooltip("가리킨 이름 뒤에 까는 밝은 바탕. 신고서 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(4f, 2f);

        [Header("칸")]
        [Tooltip("메시지 본문이 시작하는 자리. 신고서 글 너비에 대한 백분율이고, 줄이 넘어가도 이 자리에서 이어진다")]
        [SerializeField, Range(0f, 100f)] private float _messageIndent = 14f;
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
        [Tooltip("{count}가 신고서 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [SerializeField, SceneText] private string _missingLabel;
        [SerializeField, SceneText] private string _reporterLabel;
        [SerializeField, SceneText] private string _messagesLabel;
        [Tooltip("보내는 중에 끊긴 메시지 뒤에 붙는 글")]
        [SerializeField, SceneText] private string _cutLabel;

        [Header("판정")]
        [Tooltip("모든 눈에 이름이 적힌 뒤 판정이 나오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _judgeSeconds = 0.8f;
        [Tooltip("맞았을 때 승인 글이 이름 줄에 나와 있는 시간(초). 틀렸을 때의 시간은 판독기를 따른다")]
        [SerializeField, Min(0f)] private float _approvedSeconds = 2f;

        [Header("색")]
        [Tooltip("칸 이름과 덧붙인 글의 색")]
        [SerializeField] private Color _labelInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("고르지 않은 탭의 글자색")]
        [SerializeField] private Color _tabInk = new Color(0.86f, 0.89f, 0.9f, 0.5f);
        [Tooltip("가리킨 탭의 글자색")]
        [SerializeField] private Color _tabHoverInk = new Color(0.86f, 0.89f, 0.9f, 1f);
        [Tooltip("끊긴 메시지 표시의 색")]
        [SerializeField] private Color _cutInk = new Color(1f, 0.45f, 0.4f, 1f);
        [Tooltip("밝은 바탕을 깐 탭과 이름의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);
        [Tooltip("승인 글과 맞힌 이름의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _approvedInk = new Color(0.02f, 0.36f, 0.14f);
        [Tooltip("거부 글의 색. 밝은 라벨 위에 쓰므로 짙게 둔다")]
        [SerializeField] private Color _deniedInk = new Color(0.6f, 0.05f, 0.03f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 눈마다 주인으로 적은 신고서 번호. 적지 않았으면 -1이다.
        private int[] _picks = new int[0];
        private bool _approved;
        private int _report;
        private int _hoveredTab = NONE;
        private bool _nameHovered;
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
                _nameHovered = false;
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
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", _reports.Length.ToString());
            WriteTabs();
            WriteBody();
        }

        /// <summary>
        /// 손잡이와 실종자 탭, 신고서의 실종자 이름, 조각 목록을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 고른 신고서, 가리킨 탭과 이름, 적은 이름을 바꾼다.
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
            _nameHovered = CanPickName && FindLink(_body, point) != NONE;
            _fragments.ReadMouse(_flow.Cam, point, ray, pressed);
            if (!pressed) return;
            if (onHandle) _panel.SetOpen(!_panel.IsOpen);
            else if (_hoveredTab != NONE && _hoveredTab != _report) SelectReport(_hoveredTab);
            else if (_nameHovered) PickName(_report);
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
        /// 다른 신고서를 보인다.
        /// report(탭 번호)를 사용하며, _report와 가리킨 이름을 바꾼다.
        /// </summary>
        private void SelectReport(int report)
        {
            _report = report;
            _nameHovered = false;
            GameSound.Play(SoundCue.CursorMove);
        }

        /// <summary>
        /// 보이는 눈의 주인으로 실종자를 적는다. 다른 눈에 적혀 있던 실종자면 그 눈에서 옮겨 오고, 이미 이 눈에 적은 실종자면 지운다.
        /// report(신고서 번호)와 보이는 눈을 사용하며, 적은 이름과 판정까지 남은 시간을 바꾼다.
        /// </summary>
        private void PickName(int report)
        {
            bool same = _picks[Eye] == report;
            int other = Array.IndexOf(_picks, report);
            if (other >= 0) _picks[other] = NONE;
            _picks[Eye] = same ? NONE : report;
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
            for (int i = 0; i < _owners.Length; i++) _approved &= _reports[_picks[i]].Missing == _owners[i];
            if (_approved)
            {
                for (int i = 0; i < _owners.Length; i++) EyeReaderProgress.SetOwner(_reader.FirstEye + i, _owners[i]);
                _approvedLeft = _approvedSeconds;
            }
            // 이 눈들에는 주인을 적어 두지 않아, 판독기는 어떤 이름이든 거부로 알린다.
            else _reader.SubmitOwner(_reports[_picks[Eye]].Missing);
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
            string line = Strings.Fill(Strings.Scene(_nameLineLabel), "name", pick == NONE ? Strings.Scene(_unknownName) : _reports[pick].Missing);
            return _approved ? Colored(line, _approvedInk) : line;
        }

        /// <summary>
        /// 실종자 탭들을 한 줄로 쓰고, 고른 탭 뒤에 바탕을 깐다.
        /// _reports, _report, _hoveredTab, 탭 색을 사용하며, 탭 글과 바탕을 바꾼다.
        /// </summary>
        private void WriteTabs()
        {
            _builder.Clear();
            for (int i = 0; i < _reports.Length; i++)
            {
                if (i > 0) _builder.Append(' ', _tabGap);
                Color ink = i == _report ? _invertedInk : i == _hoveredTab ? _tabHoverInk : _tabInk;
                _builder.Append("<link=\"").Append(i).Append("\">").Append(Colored(_reports[i].Missing, ink)).Append("</link>");
            }
            SetText(_tabs, _builder.ToString());
            PlaceMark(_tabMark, LinkArea(_tabs, _report, _tabMark.rectTransform.parent));
        }

        /// <summary>
        /// 고른 신고서의 실종자, 신고한 가족, 마지막 메시지들을 쓰고, 실종자 이름을 가리키면 그 뒤에 바탕을 깐다.
        /// _report의 신고서, _messageIndent, 가리킨 이름, 색을 사용하며, 신고서 글과 이름 바탕을 바꾼다.
        /// </summary>
        private void WriteBody()
        {
            Report report = _reports[_report];
            string name = _nameHovered ? Colored(report.Missing, _invertedInk) : report.Missing;
            _builder.Clear();
            _builder.Append(Colored(Strings.Scene(_missingLabel), _labelInk)).Append("<pos=").Append(_messageIndent).Append("%>")
                .Append("<link=\"").Append(_report).Append("\">").Append(name).Append("</link>\n");
            _builder.Append(Colored(Strings.Scene(_reporterLabel), _labelInk)).Append("<pos=").Append(_messageIndent).Append("%>")
                .Append(Strings.Scene(report.Reporter)).Append("\n\n");
            _builder.Append(Colored(Strings.Scene(_messagesLabel), _labelInk)).Append('\n');
            foreach (Message message in report.Messages)
            {
                _builder.Append(message.Time).Append("<indent=").Append(_messageIndent).Append("%>").Append(Strings.Scene(message.Text));
                if (message.Cut) _builder.Append("  ").Append(Colored(Strings.Scene(_cutLabel), _cutInk));
                _builder.Append("</indent>\n");
            }
            SetText(_body, _builder.ToString());
            _hoverMark.enabled = _nameHovered;
            if (_nameHovered) PlaceMark(_hoverMark, LinkArea(_body, 0, _hoverMark.rectTransform.parent));
        }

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
        /// 글 속 링크 하나가 놓인 자리를 다른 오브젝트의 좌표로 구한다.
        /// text, spot(글 속 몇 번째 링크인지), space(좌표의 기준)를 사용하며, 네모를 반환한다. 링크가 없으면 빈 네모다.
        /// </summary>
        private static Rect LinkArea(TMP_Text text, int spot, Transform space)
        {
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
