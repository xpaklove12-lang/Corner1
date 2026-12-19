using System;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 옆에서 꺼내 보는 메시지 기록 창. 위의 번호 탭에서 기록을 고르면 발신인, 수신인과 두 사람이 주고받은 대화가 나온다.
    /// 기록에 보이는 사람 이름(발신인, 수신인, 말한 사람, 메시지 속 이름)을 누르면 보이는 눈의 주인으로 적히고, 입력 버튼을 누르면 보이는 눈의 이름만 맞는지 판정한다. 맞힌 눈은 승인되어 이름을 바꿀 수 없다.
    /// 이번 프레임에 화면에 보이던 카메라 자리로 마우스를 재도록 게임 흐름보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class LastMessageScreen : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>기록 속 메시지 하나</summary>
        [Serializable]
        private class Message
        {
            [Tooltip("보낸 시각. 화면에 그대로 나온다")]
            [SerializeField] private string _time;
            [Tooltip("수신인이 보낸 답장인지. 끄면 발신인이 보낸 메시지다")]
            [SerializeField] private bool _fromReceiver;
            [SerializeField, SceneText] private string _text;
            [Tooltip("보내는 중에 끊긴 메시지인지")]
            [SerializeField] private bool _cut;

            public string Time => _time;
            public bool FromReceiver => _fromReceiver;
            public string Text => _text;
            public bool Cut => _cut;
        }

        /// <summary>두 사람이 주고받은 대화 한 묶음</summary>
        [Serializable]
        private class Record
        {
            [Tooltip("발신인 이름. 누를 수 있는 이름이 되고, 눈의 주인과 똑같이 적는다")]
            [SerializeField] private string _sender;
            [Tooltip("수신인이 발신인에게 누구인지(언니, 아내 등)")]
            [SerializeField, SceneText] private string _relation;
            [Tooltip("수신인 이름")]
            [SerializeField] private string _receiver;
            [Tooltip("보낸 시각 순서로 적는다")]
            [SerializeField] private Message[] _messages = new Message[0];

            public string Sender => _sender;
            public string Relation => _relation;
            public string Receiver => _receiver;
            public Message[] Messages => _messages;
        }

        [Header("연결")]
        [Tooltip("어떤 눈이 보이는지 알려 주는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("보이는 눈의 조각 목록과 단서 화면")]
        [SerializeField] private VoiceRecordFragments _fragments;

        [Header("메시지 기록")]
        [Tooltip("탭 번호 순서대로의 기록")]
        [SerializeField] private Record[] _records = new Record[0];
        [Tooltip("눈마다의 진짜 주인. 지금 판독기에 든 첫 눈부터 순서대로이고, 기록의 발신인 이름과 똑같이 적는다")]
        [SerializeField] private string[] _owners = new string[0];

        [Header("기계 화면")]
        [Tooltip("보이는 눈의 이름을 적는 글")]
        [SerializeField] private TMP_Text _nameLine;
        [Tooltip("이름 라벨 옆의 입력 버튼")]
        [SerializeField] private EyeReaderSubmit _submit;
        [Tooltip("누른 이름이 이름 라벨로 날아가는 연출")]
        [SerializeField] private EyeReaderNameFlight _nameFlight;

        [Header("메시지 기록 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("기록 번호 칸. 순서가 기록 번호다. 칸 안 어디를 눌러도 그 기록이 나온다")]
        [SerializeField] private Image[] _tabCells = new Image[0];
        [Tooltip("칸마다의 번호 글. 칸과 같은 순서다")]
        [SerializeField] private TMP_Text[] _tabNumbers = new TMP_Text[0];
        [Tooltip("기록 수")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("고른 기록을 쓰는 글")]
        [SerializeField] private TMP_Text _body;
        [Tooltip("가리킨 이름 뒤에 까는 밝은 바탕. 기록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(4f, 2f);

        [Header("칸")]
        [Tooltip("메시지 본문이 시작하는 자리. 기록 글 너비에 대한 백분율이고, 줄이 넘어가도 이 자리에서 이어진다")]
        [SerializeField, Range(0f, 100f)] private float _messageIndent = 14f;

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
        [Tooltip("{count}가 기록 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [SerializeField, SceneText] private string _senderLabel;
        [SerializeField, SceneText] private string _receiverLabel;
        [SerializeField, SceneText] private string _messagesLabel;
        [Tooltip("보내는 중에 끊긴 메시지 뒤에 붙는 글")]
        [SerializeField, SceneText] private string _cutLabel;

        [Header("판정")]
        [Tooltip("맞았을 때 승인 글이 이름 줄에 나와 있는 시간(초). 틀렸을 때의 시간은 판독기를 따른다")]
        [SerializeField, Min(0f)] private float _approvedSeconds = 2f;

        [Header("색")]
        [Tooltip("칸 이름과 덧붙인 글의 색")]
        [SerializeField] private Color _labelInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("고르지 않은 칸의 바탕색")]
        [SerializeField] private Color _tabFill = new Color(0.86f, 0.89f, 0.9f, 0.08f);
        [Tooltip("가리킨 칸의 바탕색")]
        [SerializeField] private Color _tabHoverFill = new Color(0.86f, 0.89f, 0.9f, 0.22f);
        [Tooltip("고른 칸의 바탕색")]
        [SerializeField] private Color _tabSelectedFill = new Color(0.86f, 0.89f, 0.9f, 1f);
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
        // 눈마다 주인으로 적은 이름. 적지 않았으면 null이다.
        private string[] _picks = new string[0];
        private int _record;
        private int _hoveredTab = NONE;
        // 기록 글 속에서 가리킨 이름이 몇 번째 링크인지. 없으면 -1이다.
        private int _hoveredSpot = NONE;
        private float _approvedLeft;
        // 기록에 나오는 사람 이름들. 기록 글의 링크 id가 이 번호다.
        private string[] _names = new string[0];
        private int _spot;

        /// <summary>보이는 눈이 이름을 맞히는 눈들 가운데 몇 번째인지</summary>
        private int Eye => _reader.Selected - _reader.FirstEye;

        /// <summary>이름을 누를 수 있는지. 창이 나와 있고, 다 들여다본 눈이 보이고, 판정을 알리는 중이 아니고, 보이는 눈의 주인을 아직 맞히지 않았을 때다</summary>
        private bool CanPickName => _panel.IsOpen && _reader.HasEye && _reader.SelectedSeen && !_reader.SelectedApproved && !_reader.ShowsVerdict;

        /// <summary>입력 버튼으로 판정할 수 있는지. 보이는 눈에 이름이 적혔고, 그 눈의 주인을 아직 맞히지 않았고, 판정을 알리는 중이 아닐 때다</summary>
        private bool CanSubmit => _reader.HasEye && Eye >= 0 && Eye < _picks.Length && _picks[Eye] != null
            && !_reader.SelectedApproved && !_reader.ShowsVerdict && _approvedLeft <= 0f;

        void Start()
        {
            _picks = new string[_owners.Length];
            _names = CollectNames();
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
                _hoveredSpot = NONE;
                _fragments.ClearHover();
            }
            _approvedLeft = Mathf.Max(0f, _approvedLeft - Time.deltaTime);
            _submit.SetReady(CanSubmit);
            if (_submit.WasPressed && CanSubmit) Judge();
        }

        void LateUpdate()
        {
            // 눈을 넘긴 결과가 같은 프레임에 보이도록 판독기가 움직인 뒤에 쓴다.
            _nameLine.text = _reader.HasEye ? NameLine() : "";
            _handleText.text = Strings.Scene(_handleLabel);
            _title.text = Strings.Scene(_titleLabel);
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", _records.Length.ToString());
            PaintTabs();
            WriteBody();
        }

        /// <summary>
        /// 손잡이와 기록 번호 칸, 기록 글 속 사람 이름, 조각 목록을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 고른 기록, 가리킨 탭과 이름, 적은 이름을 바꾼다.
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
            _hoveredTab = _panel.IsOpen ? FindTab(ray) : NONE;
            _hoveredSpot = CanPickName ? TMP_TextUtilities.FindIntersectingLink(_body, point, _flow.Cam) : NONE;
            _fragments.ReadMouse(_flow.Cam, point, ray, pressed);
            if (!pressed) return;
            if (onHandle) _panel.SetOpen(!_panel.IsOpen);
            else if (_hoveredTab != NONE && _hoveredTab != _record) SelectRecord(_hoveredTab);
            else if (_hoveredSpot != NONE) PickName(_names[int.Parse(_body.textInfo.linkInfo[_hoveredSpot].GetLinkID())]);
        }

        /// <summary>
        /// 마우스가 가리키는 기록 번호 칸을 찾는다.
        /// ray(마우스 광선)와 _tabCells, 기록 수를 사용하며, 칸 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int FindTab(Ray ray)
        {
            for (int i = 0; i < _tabCells.Length && i < _records.Length; i++)
                if (EyeReaderScreen.Hits(_tabCells[i].rectTransform, ray)) return i;
            return NONE;
        }

        /// <summary>
        /// 기록에 나오는 사람 이름을 겹치지 않게 모은다.
        /// _records의 발신인과 수신인 이름을 사용하며, 이름 배열을 반환한다.
        /// </summary>
        private string[] CollectNames()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (Record record in _records)
            {
                if (!names.Contains(record.Sender)) names.Add(record.Sender);
                if (!names.Contains(record.Receiver)) names.Add(record.Receiver);
            }
            return names.ToArray();
        }

        /// <summary>
        /// 다른 기록을 보인다.
        /// record(탭 번호)를 사용하며, _record와 가리킨 이름을 바꾼다.
        /// </summary>
        private void SelectRecord(int record)
        {
            _record = record;
            _hoveredSpot = NONE;
            GameSound.Play(SoundCue.CursorMove);
        }

        /// <summary>
        /// 보이는 눈의 주인으로 누른 이름을 적는다. 다른 눈에 적혀 있던 이름이면 그 눈에서 옮겨 오고, 이미 이 눈에 적은 이름이면 지운다.
        /// name(누른 이름), 보이는 눈, 가리킨 이름 바탕의 자리를 사용하며, 적은 이름을 바꾸고 이름이 가루가 되어 라벨로 날아가거나 흩어지게 한다.
        /// </summary>
        private void PickName(string name)
        {
            bool same = _picks[Eye] == name;
            int other = Array.IndexOf(_picks, name);
            // 주인을 맞힌 눈의 이름은 그 눈에 남긴다.
            if (other >= 0 && EyeReaderProgress.OwnerOf(_reader.FirstEye + other).Length == 0) _picks[other] = null;
            _picks[Eye] = same ? null : name;
            if (same) _nameFlight.Vanish(name);
            else _nameFlight.Fly(name, _hoverMark.rectTransform);
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 보이는 눈에 적은 이름을 판정한다. 맞으면 그 눈을 승인하고, 틀리면 그 눈의 불빛으로 거부를 알린다. 틀려도 적은 이름은 남는다.
        /// 보이는 눈의 적은 이름과 진짜 주인을 사용하며, 판독기에 적힌 주인과 _approvedLeft를 바꾼다.
        /// </summary>
        private void Judge()
        {
            bool approved = _picks[Eye] == _owners[Eye];
            _reader.ShowVerdict(approved, _owners[Eye]);
            if (approved) _approvedLeft = _approvedSeconds;
            GameSound.Play(approved ? SoundCue.RecordSave : SoundCue.OrbWrong);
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
        /// 이름 줄에 쓸 글을 정한다. 판정을 알리는 동안에는 판정 글이고, 보이는 눈의 주인을 맞힌 뒤에는 이름이 승인 색이다.
        /// 보이는 눈과 적은 이름, 판정 상태를 사용하며, 이름 줄의 글을 반환한다.
        /// </summary>
        private string NameLine()
        {
            if (_approvedLeft > 0f) return Colored(Strings.Scene(_approvedText), _approvedInk);
            if (_reader.ShowsVerdict) return Colored(Strings.Scene(_deniedText), _deniedInk);
            string pick = Eye >= 0 && Eye < _picks.Length ? _picks[Eye] : null;
            string line = Strings.Fill(Strings.Scene(_nameLineLabel), "name", pick ?? Strings.Scene(_unknownName));
            return _reader.SelectedApproved ? Colored(line, _approvedInk) : line;
        }

        /// <summary>
        /// 기록 번호 칸들을 칠한다. 고른 칸은 밝은 바탕에 어두운 글자이고, 가리킨 칸은 바탕과 글자가 조금 밝다. 기록이 없는 칸은 숨긴다.
        /// _records, _record, _hoveredTab, 칸 색을 사용하며, 칸의 바탕색과 번호 글자색, 보이는지를 바꾼다.
        /// </summary>
        private void PaintTabs()
        {
            for (int i = 0; i < _tabCells.Length; i++)
            {
                bool used = i < _records.Length;
                _tabCells[i].enabled = used;
                _tabNumbers[i].enabled = used;
                _tabCells[i].color = i == _record ? _tabSelectedFill : i == _hoveredTab ? _tabHoverFill : _tabFill;
                _tabNumbers[i].color = i == _record ? _invertedInk : i == _hoveredTab ? _tabHoverInk : _tabInk;
            }
        }

        /// <summary>
        /// 고른 기록의 발신인, 수신인, 주고받은 메시지들을 쓴다. 글에 보이는 사람 이름은 모두 누를 수 있게 하고, 가리킨 이름 뒤에 바탕을 깐다.
        /// _record의 기록, _names, _messageIndent, 가리킨 이름, 색을 사용하며, 기록 글과 이름 바탕을 바꾼다.
        /// </summary>
        private void WriteBody()
        {
            Record record = _records[_record];
            _builder.Clear();
            _spot = 0;
            _builder.Append(Colored(Strings.Scene(_senderLabel), _labelInk)).Append("<pos=").Append(_messageIndent).Append("%>");
            AppendName(record.Sender);
            _builder.Append('\n');
            _builder.Append(Colored(Strings.Scene(_receiverLabel), _labelInk)).Append("<pos=").Append(_messageIndent).Append("%>")
                .Append(Strings.Scene(record.Relation)).Append(' ');
            AppendName(record.Receiver);
            _builder.Append("\n\n");
            _builder.Append(Colored(Strings.Scene(_messagesLabel), _labelInk)).Append('\n');
            foreach (Message message in record.Messages)
            {
                _builder.Append(message.Time).Append("<indent=").Append(_messageIndent).Append("%>");
                AppendName(message.FromReceiver ? record.Receiver : record.Sender);
                _builder.Append(Colored(":", _labelInk)).Append(' ');
                AppendLinked(Strings.Scene(message.Text));
                if (message.Cut) _builder.Append("  ").Append(Colored(Strings.Scene(_cutLabel), _cutInk));
                _builder.Append("</indent>\n");
            }
            SetText(_body, _builder.ToString());
            _hoverMark.enabled = _hoveredSpot != NONE;
            if (_hoveredSpot != NONE) PlaceMark(_hoverMark, LinkArea(_body, _hoveredSpot, _hoverMark.rectTransform.parent));
        }

        /// <summary>
        /// 누를 수 있는 이름 하나를 기록 글에 붙인다. 가리킨 이름이면 글자색을 뒤집는다.
        /// name, _names, _spot, _hoveredSpot을 사용하며, _builder와 _spot을 바꾼다.
        /// </summary>
        private void AppendName(string name)
        {
            string shown = _spot == _hoveredSpot ? Colored(name, _invertedInk) : name;
            _builder.Append("<link=\"").Append(Array.IndexOf(_names, name)).Append("\">").Append(shown).Append("</link>");
            _spot++;
        }

        /// <summary>
        /// 메시지 글을 붙이면서 그 안에 나오는 사람 이름을 누를 수 있게 한다. 같은 자리에서 맞는 이름이 여럿이면 긴 이름을 쓴다.
        /// text와 _names를 사용하며, _builder와 _spot을 바꾼다.
        /// </summary>
        private void AppendLinked(string text)
        {
            int i = 0;
            int plain = 0;
            while (i < text.Length)
            {
                string found = null;
                foreach (string name in _names)
                    if (string.CompareOrdinal(text, i, name, 0, name.Length) == 0 && (found == null || name.Length > found.Length)) found = name;
                if (found == null)
                {
                    i++;
                    continue;
                }
                _builder.Append(text, plain, i - plain);
                AppendName(found);
                i += found.Length;
                plain = i;
            }
            _builder.Append(text, plain, text.Length - plain);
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
