using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 터미널의 기록 쪽. 왼쪽에는 찾은 기계눈의 번호와 이름이, 오른쪽에는 고른 눈의 기록이 나온다.
    /// 전임 수사관이 끝낸 사건은 처음부터 채워져 있고, 판독기에 들어온 눈은 조각을 얻고 시신을 조사하고 이름을 맞힐수록 채워진다.
    /// 판독기에서 끝까지 본 까마귀의 메시지는 눈 번호 아래의 줄에 남아 다시 읽을 수 있다.
    /// 기록의 이름(눈 주인과 담당 수사관)을 누르면 아래 이름 칸에 적혀 판독기로 보낼 수 있다.
    /// </summary>
    public class LedgerPage : TerminalPage
    {
        private const int NONE = -1;
        // 칸에서 누를 수 있는 이름 링크의 ID
        private const string OWNER_LINK = "owner";
        private const string INVESTIGATOR_LINK = "investigator";

        [Header("연결")]
        [Tooltip("눈이 든 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("보일 기계눈 기록부")]
        [SerializeField] private EyeLedger _ledger;
        [Tooltip("누른 이름을 적는 칸")]
        [SerializeField] private TerminalNameBar _nameBar;
        [Tooltip("까마귀의 메시지를 남길 사건. 판독기에서 메시지를 끝까지 보면 목록 아래에 줄이 생긴다")]
        [SerializeField] private CrowCase _crowCase;

        [Header("글")]
        [SerializeField] private TMP_Text _title;
        [Tooltip("주인을 맞힌 눈의 수")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("찾은 눈 전부의 번호와 이름. 줄마다 링크로 눈 번호를 단다. 맨 아래에 까마귀의 메시지 줄이 붙는다")]
        [SerializeField] private TMP_Text _list;
        [Tooltip("고른 눈의 기록 칸")]
        [SerializeField] private TMP_Text _detail;
        [Tooltip("가리킨 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("고른 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _selectedMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(18f, 9f);
        [Tooltip("줄 바탕의 너비. 0이면 글 너비에 맞춘다")]
        [SerializeField, Min(0f)] private float _markWidth = 444f;
        [Tooltip("칸에서 항목의 값이 시작하는 가로 자리")]
        [SerializeField, Min(0f)] private float _valueColumn = 240f;

        [Header("문구")]
        [SerializeField, SceneText] private string _titleLabel;
        [Tooltip("맞힌 눈의 수. {count}가 맞힌 수, {total}이 전체 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [Tooltip("칸 맨 위의 눈 번호. {number}가 두 자리 번호로 바뀐다")]
        [SerializeField, SceneText] private string _eyeLabel;
        [Tooltip("아직 모르는 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownText;
        [Tooltip("신고서에 신체 특징이 적히지 않은 사람의 신체 특징 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _blankText;
        [Tooltip("주인을 맞혔지만 실종자 명단에 없어 알 수 없는 기본 정보 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _noRecordText;
        [Tooltip("아직 판독기에 놓이지 않은 눈의 상태")]
        [SerializeField, SceneText] private string _waitingText;
        [Tooltip("판독기에 놓였지만 주인을 맞히지 않은 눈의 상태")]
        [SerializeField, SceneText] private string _readingText;
        [Tooltip("칸 상태. 전임 수사관이 끝낸 사건")]
        [SerializeField, SceneText] private string _closedText;
        [Tooltip("시신이 발견된 곳 항목의 이름")]
        [SerializeField, SceneText] private string _placeLabel;
        [Tooltip("전임 수사관이 끝낸 사건의 담당 수사관 항목 이름")]
        [SerializeField, SceneText] private string _investigatorLabel;
        [SerializeField, SceneText] private string _nameLabel;
        [SerializeField, SceneText] private string _ageLabel;
        [Tooltip("눈에 다녀온 뒤 알아낸 것을 정리한 글의 제목")]
        [SerializeField, SceneText] private string _foundLabel;
        [Tooltip("시신에서 알아낸 것의 제목")]
        [SerializeField, SceneText] private string _bodyLabel;
        [Tooltip("까마귀의 메시지 줄과 칸의 제목")]
        [SerializeField, SceneText] private string _crowLabel;
        [Tooltip("까마귀의 메시지가 나온 눈. {number}가 두 자리 번호로 바뀐다")]
        [SerializeField, SceneText] private string _crowFromText;

        [Header("반짝임")]
        [Tooltip("창을 열 때 새로 채워진 줄이 반짝이는 시간(초)")]
        [SerializeField, Min(0f)] private float _freshSeconds = 1.6f;
        [Tooltip("1초에 반짝이는 횟수")]
        [SerializeField, Min(0f)] private float _freshRate = 2.5f;

        [Header("색")]
        [Tooltip("주인을 맞힌 눈의 글자색")]
        [SerializeField] private Color _ink = Color.white;
        [Tooltip("판독기에 놓였지만 주인을 모르는 눈의 글자색")]
        [SerializeField] private Color _readingInk = Color.white;
        [Tooltip("아직 판독기에 놓이지 않은 눈의 글자색")]
        [SerializeField] private Color _waitingInk = new Color(0.4f, 0.4f, 0.4f);
        [Tooltip("새로 채워진 줄이 반짝일 때와 판독 중 표시, 가리킨 이름의 글자색")]
        [SerializeField] private Color _freshInk = new Color(0.72f, 0.855f, 0.925f);
        [Tooltip("칸의 항목 이름과 상태 글의 색")]
        [SerializeField] private Color _hintInk = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("밝은 바탕을 깐 고른 줄의 글자색")]
        [SerializeField] private Color _invertedInk = Color.black;

        private readonly StringBuilder _builder = new StringBuilder();
        // 쪽을 펼 때 반짝이게 할, 새로 채워진 눈의 ID들
        private readonly HashSet<string> _flashing = new HashSet<string>();
        // 쪽을 펼 때 까마귀의 메시지 줄을 반짝이게 할지
        private bool _crowFlashing;
        private bool _shown;
        private int _hovered = NONE;
        private int _selected;
        private float _flashTime;
        // 마지막으로 글을 쓴 때의 기록부 기억 판
        private int _writtenVersion = NONE;
        private bool _dirty = true;
        // 칸에서 가리키고 있는 이름 링크의 ID. 가리키지 않으면 빈 글이다
        private string _hoveredName = "";

        /// <summary>까마귀의 메시지 줄 번호. 눈 번호 다음이다</summary>
        private int CrowLine => _ledger.Entries.Length;

        /// <summary>판독기에서 본 까마귀의 메시지가 남아 있는지</summary>
        private bool HasCrow => CrowCaseProgress.IsMessageSeen(_crowCase);

        /// <summary>남은 까마귀의 메시지를 아직 이 쪽에서 보지 않았는지</summary>
        private bool HasNewCrow => HasCrow && !CrowCaseProgress.IsMessageRead(_crowCase);

        /// <summary>새로 채워진 눈이나 새로 남은 까마귀의 메시지를 아직 이 쪽에서 보지 않았는지</summary>
        public override bool HasNews
        {
            get
            {
                if (HasNewCrow) return true;
                foreach (EyeLedger.Entry entry in _ledger.Entries)
                    if (!string.IsNullOrEmpty(entry.Id) && EyeLedgerProgress.IsFresh(entry.Id)) return true;
                return false;
            }
        }

        void Start() => Loc.LanguageChanged += MarkDirty;

        void OnDestroy() => Loc.LanguageChanged -= MarkDirty;

        void Update()
        {
            if (AcceptsInput && !ModalInput.Blocks(Modal.Encounter))
            {
                ReadMouse();
                ReadKeys();
            }
            else Hover(NONE, "");
        }

        void LateUpdate()
        {
            if (!_shown) return;
            bool flashing = _flashTime < _freshSeconds;
            _flashTime += Time.deltaTime;
            if (flashing || _dirty || _writtenVersion != EyeLedgerProgress.Version) Write();
        }

        /// <summary>
        /// 기록 쪽을 보이거나 숨긴다. 보이면 판독기에 든 눈의 칸을 펼치고, 새로 채워진 줄을 반짝이게 한다. 까마귀의 메시지가 새로 남았으면 그 줄을 펼친다.
        /// on과 판독기의 눈, 새로 채워진 눈과 메시지를 본 기억을 사용하며, _shown, _selected, _flashing, _crowFlashing, _flashTime을 바꾸고 새로 채워진 눈과 메시지를 본 것으로 둔다.
        /// </summary>
        public override void SetShown(bool on)
        {
            base.SetShown(on);
            _shown = on;
            if (!on) return;
            int reading = _reader.HasEye ? _ledger.IndexOf(_reader.SocketAt(_reader.Selected).LedgerId) : NONE;
            if (reading != NONE) _selected = reading;
            _crowFlashing = HasNewCrow;
            if (_crowFlashing)
            {
                _selected = CrowLine;
                CrowCaseProgress.MarkMessageRead(_crowCase);
            }
            _flashing.Clear();
            foreach (EyeLedger.Entry entry in _ledger.Entries)
                if (!string.IsNullOrEmpty(entry.Id) && EyeLedgerProgress.IsFresh(entry.Id)) _flashing.Add(entry.Id);
            EyeLedgerProgress.ClearFresh();
            _flashTime = _crowFlashing || _flashing.Count > 0 ? 0f : _freshSeconds;
            _dirty = true;
        }

        /// <summary>
        /// 목록의 줄과 칸의 이름을 마우스로 가리키고 누르는 것을 읽는다. 칸의 이름을 누르면 이름 칸에 적는다.
        /// 마우스 입력과 터미널을 그리는 카메라를 사용하며, 가리킨 줄과 이름, 고른 눈, 이름 칸을 바꾼다.
        /// </summary>
        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pointer = mouse.position.ReadValue();
            Camera cam = _list.canvas.worldCamera;
            int link = TMP_TextUtilities.FindIntersectingLink(_detail, pointer, cam);
            Hover(EntryOfLink(TMP_TextUtilities.FindIntersectingLink(_list, pointer, cam)), link != NONE ? _detail.textInfo.linkInfo[link].GetLinkID() : "");
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (_hoveredName.Length > 0) _nameBar.Write(NameOfLink(_hoveredName));
            else if (_hovered != NONE) Select(_hovered);
        }

        /// <summary>
        /// 위아래 키로 앞뒤 줄을 고른다. 목록에 없는 줄은 건너뛴다.
        /// 키보드 입력과 목록에 보이는 줄을 사용하며, 고른 줄을 바꾼다.
        /// </summary>
        private void ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            int step = (keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0) - (keyboard.upArrowKey.wasPressedThisFrame ? 1 : 0);
            if (step == 0) return;
            int next = _selected + step;
            while (next >= 0 && next < CrowLine && !IsListed(_ledger.Entries[next])) next += step;
            if (next >= 0 && (next < CrowLine || (next == CrowLine && HasCrow))) Select(next);
        }

        /// <summary>
        /// 줄을 골라 그 기록을 펼친다. 이미 고른 줄이면 그대로 둔다.
        /// line(눈 번호나 까마귀의 메시지 줄 번호)을 사용하며, _selected와 _dirty를 바꾼다.
        /// </summary>
        private void Select(int line)
        {
            if (line == _selected) return;
            _selected = line;
            _dirty = true;
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 가리킨 줄이나 이름이 바뀌면 다시 쓰게 한다.
        /// line(눈 번호, 없으면 -1)과 link(칸의 이름 링크 ID, 없으면 빈 글)를 사용하며, _hovered, _hoveredName, _dirty를 바꾼다.
        /// </summary>
        private void Hover(int line, string link)
        {
            if (line == _hovered && link == _hoveredName) return;
            _hovered = line;
            _hoveredName = link;
            _dirty = true;
        }

        /// <summary>
        /// 다음 LateUpdate에 글을 다시 쓰게 한다.
        /// 입력값은 없으며, _dirty를 바꾼다.
        /// </summary>
        private void MarkDirty() => _dirty = true;

        /// <summary>
        /// 제목, 맞힌 수, 목록, 고른 눈의 칸을 지금 기억과 언어로 쓰고 줄 바탕을 놓는다. 목록과 전체 수에는 판독기에 들어온 적 있는 눈과 전임 수사관이 끝낸 사건만 넣고, 까마귀의 메시지는 세지 않는다.
        /// 기록부와 그 기억, 메시지를 본 기억, _hovered, _selected, 반짝임을 사용하며, 글과 줄 바탕, _dirty, _writtenVersion을 바꾼다.
        /// </summary>
        private void Write()
        {
            _dirty = false;
            _writtenVersion = EyeLedgerProgress.Version;
            EyeLedger.Entry[] entries = _ledger.Entries;
            _title.text = Strings.Scene(_titleLabel);
            int approved = 0;
            int listed = 0;
            _builder.Clear();
            for (int i = 0; i < entries.Length; i++)
            {
                EyeLedger.Entry entry = entries[i];
                if (!IsListed(entry)) continue;
                if (listed > 0) _builder.Append('\n');
                listed++;
                bool known = IsApproved(entry);
                if (known) approved++;
                Color ink = i == _selected ? _invertedInk : InkOf(entry);
                _builder.Append("<link=").Append(i).Append("><color=#").Append(ColorUtility.ToHtmlStringRGBA(ink)).Append('>')
                    .Append(Number(i)).Append("  ").Append(known ? Strings.Name(entry.Owner) : Strings.Scene(_unknownText)).Append("</color>");
                if (!known)
                    _builder.Append("   <color=#").Append(ColorUtility.ToHtmlStringRGBA(i == _selected ? _invertedInk : _freshInk)).Append('>')
                        .Append(Strings.Scene(_readingText)).Append("</color>");
                _builder.Append("</link>");
            }
            if (HasCrow)
            {
                Color crowInk = _selected == CrowLine ? _invertedInk : _ink;
                if (_crowFlashing) crowInk = Flash(crowInk);
                _builder.Append("\n<line-height=40%>\n</line-height><link=").Append(CrowLine).Append("><color=#").Append(ColorUtility.ToHtmlStringRGBA(crowInk)).Append('>')
                    .Append(Strings.Scene(_crowLabel)).Append("</color></link>");
            }
            _list.text = _builder.ToString();
            _count.text = Strings.Scene(_countLabel).Replace("{count}", approved.ToString()).Replace("{total}", listed.ToString());
            PlaceMark(_hoverMark, _hovered == _selected ? NONE : _hovered);
            PlaceMark(_selectedMark, _selected);
            _detail.text = _selected == CrowLine ? CrowDetail() : DetailOf(_selected);
        }

        /// <summary>
        /// 목록에서 그 눈의 줄 글자색을 구한다. 쪽을 편 뒤 반짝이는 동안 새로 채워진 줄은 반짝임 색과 오간다.
        /// entry와 그 기억, _flashing, _flashTime을 사용하며, 글자색을 반환한다.
        /// </summary>
        private Color InkOf(EyeLedger.Entry entry)
        {
            Color ink = IsApproved(entry) ? _ink : IsReading(entry) ? _readingInk : _waitingInk;
            return _flashing.Contains(entry.Id) ? Flash(ink) : ink;
        }

        /// <summary>
        /// 쪽을 편 뒤 반짝이는 동안 글자색을 반짝임 색과 오가게 한다.
        /// ink(원래 글자색)와 _flashTime, _freshSeconds, _freshRate를 사용하며, 지금 글자색을 반환한다.
        /// </summary>
        private Color Flash(Color ink)
        {
            if (_flashTime >= _freshSeconds) return ink;
            float wave = 0.5f - 0.5f * Mathf.Cos(_flashTime * _freshRate * 2f * Mathf.PI);
            return Color.Lerp(ink, _freshInk, wave * (1f - _flashTime / _freshSeconds));
        }

        /// <summary>
        /// 고른 눈의 칸을 쓴다. 번호와 상태(전임 수사관이 끝낸 사건은 그 표시, 주인을 맞힌 눈은 쓰지 않음), 이름과 기본 정보, 발견 장소, 알아낸 것, 시신에서 알아낸 것, 사연 요약 순이다. 모르는 자리는 모르는 글로 쓴다. 발견 장소와 시신에서 알아낸 것은 시신을 조사하면 이름을 맞히기 전에도 보인다. 알아낸 것은 주인을 맞힌 뒤에는 정리한 글을, 그 전이나 정리한 글이 없는 눈은 얻은 조각의 이름을 쓴다.
        /// index(눈 번호)와 기록부, 실종자 명단, 그 눈의 기억을 사용하며, 칸의 글을 반환한다.
        /// </summary>
        private string DetailOf(int index)
        {
            EyeLedger.Entry entry = _ledger.Entries[index];
            bool approved = IsApproved(entry);
            bool body = !string.IsNullOrEmpty(entry.Id) && EyeLedgerProgress.HasBody(entry.Id);
            _builder.Clear();
            _builder.Append("<size=150%>").Append(Strings.Scene(_eyeLabel).Replace("{number}", Number(index))).Append("</size>");
            if (entry.Closed) _builder.Append("  ").Append(Hint(Strings.Scene(_closedText)));
            else if (!approved) _builder.Append("  ").Append(Hint(Strings.Scene(IsReading(entry) ? _readingText : _waitingText)));
            _builder.Append("\n\n");
            AppendRow(Strings.Scene(_nameLabel), approved ? NameLink(OWNER_LINK, entry.Owner) : Strings.Scene(_unknownText));
            PassengerManifest.Passenger passenger = _ledger.PassengerOf(entry);
            for (int f = 0; f <= (int)EyeLedger.Field.Reporter; f++)
            {
                EyeLedger.Field field = (EyeLedger.Field)f;
                string value = !IsRevealed(entry, field) ? Strings.Scene(_unknownText)
                    : passenger != null ? ValueOf(passenger, field) : KnownValueOf(entry, field);
                AppendRow(LabelOf(field), value);
            }
            if ((approved || body) && !string.IsNullOrEmpty(entry.Place)) AppendRow(Strings.Scene(_placeLabel), Strings.Scene(entry.Place));
            if (entry.Closed && !string.IsNullOrEmpty(_ledger.Investigator)) AppendRow(Strings.Scene(_investigatorLabel), NameLink(INVESTIGATOR_LINK, _ledger.Investigator));

            IReadOnlyList<string> found = string.IsNullOrEmpty(entry.Id) ? System.Array.Empty<string>() : EyeLedgerProgress.FragmentsOf(entry.Id);
            if (found.Count > 0)
            {
                _builder.Append('\n').Append(Hint(Strings.Scene(_foundLabel))).Append('\n');
                // 정리 글에는 이름을 맞힌 순간에 본 죽기 전 기억이 들어 있어, 맞히기 전에는 얻은 조각의 이름만 쓴다.
                if (approved && !string.IsNullOrEmpty(entry.Findings)) _builder.Append(Strings.Scene(entry.Findings)).Append('\n');
                else if (body)
                {
                    foreach (string fragment in found) _builder.Append("· ").Append(Flags.TitleOf(fragment) ?? fragment).Append("  ");
                    _builder.Append('\n');
                }
                else foreach (string fragment in found) _builder.Append("· ").Append(Flags.TitleOf(fragment) ?? fragment).Append('\n');
            }
            if (body && entry.BodyFindings.Length > 0)
            {
                _builder.Append('\n').Append(Hint(Strings.Scene(_bodyLabel))).Append('\n');
                foreach (string finding in entry.BodyFindings) _builder.Append("· ").Append(Strings.Scene(finding)).Append('\n');
            }
            if (approved && !string.IsNullOrEmpty(entry.Story)) _builder.Append('\n').Append(Strings.Scene(entry.Story));
            // 시신에서 알아낸 것까지 적으면 칸을 넘으므로 빈 줄을 좁힌다.
            if (body) _builder.Replace("\n\n", "\n<line-height=40%>\n</line-height>");
            return _builder.ToString();
        }

        /// <summary>
        /// 까마귀의 메시지 칸을 쓴다. 제목과 메시지가 나온 눈, 판독기에서 본 메시지 전부 순이다.
        /// _crowCase와 판독기의 눈 자리, 기록부를 사용하며, 칸의 글을 반환한다.
        /// </summary>
        private string CrowDetail()
        {
            string number = Number(_ledger.IndexOf(_reader.SocketAt(_crowCase.Eye).LedgerId));
            _builder.Clear();
            _builder.Append("<size=150%>").Append(Strings.Scene(_crowLabel)).Append("</size>  ")
                .Append(Hint(Strings.Scene(_crowFromText).Replace("{number}", number))).Append('\n');
            // 판독기에서는 글을 가운데로 맞춰 줄 앞의 빈칸이 안 보이지만, 여기서는 보이므로 뗀다.
            foreach (string line in _crowCase.Message)
                _builder.Append("<line-height=25%>\n</line-height>").Append(Strings.Scene(line).Replace("\n ", "\n")).Append('\n');
            return _builder.ToString();
        }

        /// <summary>
        /// 칸의 이름을 누를 수 있게 링크로 묶는다. 밑줄을 긋고, 가리키면 반짝임 색으로 쓴다.
        /// id(링크 ID), owner(이름), _hoveredName, _freshInk를 사용하며, 꾸민 이름을 반환한다.
        /// </summary>
        private string NameLink(string id, string owner)
        {
            string name = $"<u>{Strings.Name(owner)}</u>";
            if (_hoveredName == id) name = $"<color=#{ColorUtility.ToHtmlStringRGBA(_freshInk)}>{name}</color>";
            return $"<link=\"{id}\">{name}</link>";
        }

        /// <summary>
        /// 칸의 이름 링크가 가리키는 이름을 구한다.
        /// id(링크 ID), 고른 눈의 주인, 기록부의 담당 수사관 이름을 사용하며, 이름을 반환한다.
        /// </summary>
        private string NameOfLink(string id) => id == INVESTIGATOR_LINK ? _ledger.Investigator : _ledger.Entries[_selected].Owner;

        /// <summary>
        /// 칸에 항목 한 줄을 덧붙인다.
        /// label과 value, _valueColumn을 사용하며, _builder를 바꾼다.
        /// </summary>
        private void AppendRow(string label, string value) => _builder.Append(Hint(label)).Append("<pos=").Append(_valueColumn).Append('>').Append(value).Append('\n');

        /// <summary>
        /// 글을 항목 이름 색으로 감싼다.
        /// text와 _hintInk를 사용하며, 색 태그를 붙인 글을 반환한다.
        /// </summary>
        private string Hint(string text) => $"<color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{text}</color>";

        /// <summary>
        /// 기본 정보 항목의 이름을 구한다. 나이는 이 창의 문구를, 나머지는 실종자 명단의 카테고리 이름을 쓴다.
        /// field와 실종자 명단을 사용하며, 항목 이름을 반환한다.
        /// </summary>
        private string LabelOf(EyeLedger.Field field)
        {
            switch (field)
            {
                case EyeLedger.Field.Age: return Strings.Scene(_ageLabel);
                default: return Strings.Scene(_ledger.Manifest.Categories[(int)CategoryOf(field)].Label);
            }
        }

        /// <summary>
        /// 사람의 기본 정보 한 항목을 글로 구한다.
        /// passenger, field와 실종자 명단의 카테고리 값을 사용하며, 항목 값(신체 특징이 적히지 않았으면 빈 자리 글)을 반환한다.
        /// </summary>
        private string ValueOf(PassengerManifest.Passenger passenger, EyeLedger.Field field)
        {
            switch (field)
            {
                case EyeLedger.Field.Age: return passenger.Age.ToString();
                case EyeLedger.Field.Job: return Strings.Scene(passenger.Job);
                case EyeLedger.Field.Body: return passenger.Body == PassengerManifest.BodyKind.None ? Strings.Scene(_blankText) : Option(field, (int)passenger.Body);
                default: return Option(field, (int)passenger.Reporter);
            }
        }

        /// <summary>
        /// 실종자 명단에 없는 주인의 기본 정보 한 항목을 글로 구한다. 전임 수사관이 끝낸 사건에서 적지 않은 항목은 빈 자리 글로 쓴다.
        /// entry에 적힌 나이와 알아낸 값, field를 사용하며, 항목 값(알아내지 못했으면 기록이 없다는 글)을 반환한다.
        /// </summary>
        private string KnownValueOf(EyeLedger.Entry entry, EyeLedger.Field field)
        {
            if (field == EyeLedger.Field.Age && entry.Age > 0) return entry.Age.ToString();
            foreach (PassengerManifest.Pick pick in entry.Known)
                if (field != EyeLedger.Field.Age && pick.Category == (int)CategoryOf(field)) return Option(field, pick.Option);
            return Strings.Scene(entry.Closed ? _blankText : _noRecordText);
        }

        /// <summary>
        /// 실종자 명단 카테고리의 값 이름을 구한다.
        /// field와 option(값 번호)을 사용하며, 값 이름을 반환한다.
        /// </summary>
        private string Option(EyeLedger.Field field, int option) =>
            Strings.Scene(_ledger.Manifest.Categories[(int)CategoryOf(field)].Options[option]);

        /// <summary>
        /// 기본 정보 항목에 맞는 실종자 명단의 카테고리를 구한다. 나이에는 쓰지 않는다.
        /// field를 사용하며, 카테고리를 반환한다.
        /// </summary>
        private static PassengerManifest.CategoryKind CategoryOf(EyeLedger.Field field)
        {
            switch (field)
            {
                case EyeLedger.Field.Job: return PassengerManifest.CategoryKind.Job;
                case EyeLedger.Field.Body: return PassengerManifest.CategoryKind.Body;
                default: return PassengerManifest.CategoryKind.Reporter;
            }
        }

        /// <summary>
        /// 그 눈의 기본 정보 항목이 드러났는지 본다. 주인을 맞혔거나, 그 항목을 드러내는 조각을 얻었으면 드러난다.
        /// entry, field와 얻은 조각 기억을 사용하며, 드러났으면 true를 반환한다.
        /// </summary>
        private static bool IsRevealed(EyeLedger.Entry entry, EyeLedger.Field field)
        {
            if (IsApproved(entry)) return true;
            foreach (EyeLedger.Reveal reveal in entry.Reveals)
                if (reveal.Field == field && EyeLedgerProgress.HasFragment(reveal.Fragment)) return true;
            return false;
        }

        /// <summary>
        /// 그 눈의 주인을 맞혔는지 본다. 전임 수사관이 끝낸 사건은 처음부터 맞힌 것으로 본다. 기록부 ID가 없는 눈은 아직 판독기에 오지 않는다.
        /// entry를 사용하며, 맞혔으면 true를 반환한다.
        /// </summary>
        private static bool IsApproved(EyeLedger.Entry entry) => entry.Closed || (!string.IsNullOrEmpty(entry.Id) && EyeLedgerProgress.IsApproved(entry.Id));

        /// <summary>
        /// 그 눈이 판독기에 놓인 적이 있는지 본다.
        /// entry를 사용하며, 놓인 적이 있으면 true를 반환한다.
        /// </summary>
        private static bool IsReading(EyeLedger.Entry entry) => !string.IsNullOrEmpty(entry.Id) && EyeLedgerProgress.IsReading(entry.Id);

        /// <summary>
        /// 그 눈을 목록에 보일지 본다. 전임 수사관이 끝낸 사건과, 판독기에 들어온 적 있거나 주인을 맞힌 눈만 보인다. 아직 받지 않은 눈은 숨긴다.
        /// entry와 그 기억을 사용하며, 보이면 true를 반환한다.
        /// </summary>
        private static bool IsListed(EyeLedger.Entry entry) => entry.Closed || IsReading(entry) || IsApproved(entry);

        /// <summary>
        /// 목록 글의 링크 순서를 줄 번호로 바꾼다. 눈의 줄은 눈 번호이고 까마귀의 메시지 줄은 그다음 번호다. 숨긴 눈이 있으면 링크 순서와 눈 번호가 다르다.
        /// link(링크 순서, 없으면 -1)와 목록 글의 링크 ID를 사용하며, 줄 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int EntryOfLink(int link)
        {
            if (link == NONE || link >= _list.textInfo.linkCount) return NONE;
            return int.TryParse(_list.textInfo.linkInfo[link].GetLinkID(), out int entry) ? entry : NONE;
        }

        /// <summary>
        /// 눈 번호를 칸에 보이는 두 자리 번호로 바꾼다.
        /// index(0부터)를 사용하며, 1부터 센 두 자리 글을 반환한다.
        /// </summary>
        private static string Number(int index) => (index + 1).ToString("00");

        /// <summary>
        /// 목록의 한 줄 뒤에 바탕을 깐다. 줄이 없으면 바탕을 숨긴다.
        /// mark(바탕 그림), line(눈 번호, 없으면 -1), 목록 글과 _markPadding, _markWidth를 사용하며, 바탕의 자리, 크기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceMark(Image mark, int line)
        {
            mark.enabled = line != NONE;
            if (line == NONE) return;
            _list.ForceMeshUpdate();
            TMP_TextInfo info = _list.textInfo;
            int link = NONE;
            for (int i = 0; i < info.linkCount; i++)
                if (EntryOfLink(i) == line) link = i;
            mark.enabled = link != NONE;
            if (link == NONE) return;
            Extents extents = info.lineInfo[info.characterInfo[info.linkInfo[link].linkTextfirstCharacterIndex].lineNumber].lineExtents;
            RectTransform rect = mark.rectTransform;
            Vector2 min = rect.parent.InverseTransformPoint(_list.transform.TransformPoint(extents.min));
            Vector2 max = rect.parent.InverseTransformPoint(_list.transform.TransformPoint(extents.max));
            Rect area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            if (_markWidth > 0f) area.width = _markWidth;
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }
    }
}
