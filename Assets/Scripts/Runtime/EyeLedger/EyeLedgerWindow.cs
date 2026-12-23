using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기 오른쪽에서 손잡이를 누르면 미끄러져 나오는 발견한 눈 기록부 창.
    /// 왼쪽 목록에 전임 수사관이 끝낸 사건과 판독기에 들어온 눈이 번호 순서로 있고, 누른 눈의 칸이 오른쪽에 펼쳐진다. 칸은 판독기에 놓이고, 눈 속에서 조각을 얻고, 주인을 맞힐 때마다 채워진다.
    /// 칸의 이름(눈 주인, 담당 수사관)을 누르면 판독기 이름 라벨에 적힌다.
    /// 창을 꺼내면 시선이 오른쪽으로 옮겨 간다. 명단, 음성 기록, 면담 기록과 같은 자리에 나와서, 하나를 꺼내 둔 동안 나머지는 손잡이까지 들어간다.
    /// 창을 열면 마지막으로 연 뒤 새로 채워진 눈의 줄이 잠시 반짝인다.
    /// 물러나기 입력을 판독기보다 먼저 읽도록 판독기보다 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EyeLedgerWindow : MonoBehaviour
    {
        private const int NONE = -1;
        // 칸에서 누를 수 있는 이름 링크의 ID
        private const string OWNER_LINK = "owner";
        private const string INVESTIGATOR_LINK = "investigator";

        [Header("연결")]
        [Tooltip("창이 달린 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("책상 화면의 게임 흐름. 카메라를 쓴다")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("보일 발견한 눈 기록부")]
        [SerializeField] private EyeLedger _ledger;
        [Tooltip("담당 수사관 이름을 누르면 그 이름을 적는 판독기 화면")]
        [SerializeField] private EyeReaderScreen _screen;
        [Tooltip("이 창을 꺼내고 넣는 판독기 창")]
        [SerializeField] private EyeReaderPanel _panel;
        [Tooltip("판독기 오른쪽에 나오는 창들. 이 창을 꺼내면 들어가고, 그중 하나를 꺼내면 이 창이 들어간다")]
        [SerializeField] private EyeReaderPanel[] _sidePanels = new EyeReaderPanel[0];

        [Header("글")]
        [SerializeField] private TMP_Text _handleText;
        [SerializeField] private TMP_Text _title;
        [Tooltip("주인을 맞힌 눈의 수")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("발견한 눈 전부의 번호와 이름. 줄마다 링크로 눈 번호를 단다")]
        [SerializeField] private TMP_Text _list;
        [Tooltip("고른 눈의 기록 칸")]
        [SerializeField] private TMP_Text _detail;
        [Tooltip("가리킨 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("고른 줄 뒤에 까는 바탕. 목록 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _selectedMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);

        [Header("문구")]
        [SerializeField, SceneText] private string _handleLabel;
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

        [Header("반짝임")]
        [Tooltip("창을 열 때 새로 채워진 줄이 반짝이는 시간(초)")]
        [SerializeField, Min(0f)] private float _freshSeconds = 1.6f;
        [Tooltip("1초에 반짝이는 횟수")]
        [SerializeField, Min(0f)] private float _freshRate = 2.5f;

        [Header("색")]
        [Tooltip("주인을 맞힌 눈의 글자색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [Tooltip("판독기에 놓였지만 주인을 모르는 눈의 글자색")]
        [SerializeField] private Color _readingInk = new Color(0.86f, 0.89f, 0.9f, 0.7f);
        [Tooltip("아직 판독기에 놓이지 않은 눈의 글자색")]
        [SerializeField] private Color _waitingInk = new Color(0.86f, 0.89f, 0.9f, 0.3f);
        [Tooltip("새로 채워진 줄이 반짝일 때의 글자색")]
        [SerializeField] private Color _freshInk = new Color(0.3f, 1f, 0.55f);
        [Tooltip("칸의 항목 이름과 상태 글의 색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("밝은 바탕을 깐 고른 줄의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 창을 열 때 반짝이게 할, 새로 채워진 눈의 ID들
        private readonly HashSet<string> _flashing = new HashSet<string>();
        // 오른쪽 창마다 지난 프레임에 나와 있었는지
        private bool[] _sideWasOpen = new bool[0];
        private bool _wasOpen;
        private int _hovered = NONE;
        private int _selected;
        private float _flashTime;
        // 마지막으로 글을 쓴 때의 기록부 기억 판
        private int _writtenVersion = NONE;
        private bool _dirty = true;
        // 칸에서 가리키고 있는 이름 링크의 ID. 가리키지 않으면 빈 글이다
        private string _hoveredName = "";

        void Start()
        {
            Loc.LanguageChanged += MarkDirty;
            _sideWasOpen = new bool[_sidePanels.Length];
        }

        void OnDestroy() => Loc.LanguageChanged -= MarkDirty;

        void Update()
        {
            bool usable = _reader.CanBrowse;
            _panel.SetAvailable(usable);
            // 동료가 와 있는 동안 넣어, 새 눈을 볼 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _panel.SetOpen(false);
            KeepOneSide();

            if (usable && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else Hover(NONE);

            if (_panel.IsOpen && !_wasOpen) BeginOpen();
            _wasOpen = _panel.IsOpen;
            _reader.SetLedgerView(_panel.IsOpen);
        }

        void LateUpdate()
        {
            bool flashing = _flashTime < _freshSeconds;
            _flashTime += Time.deltaTime;
            if (flashing || _dirty || _writtenVersion != EyeLedgerProgress.Version) Write();
        }

        /// <summary>
        /// 이 창과 오른쪽 창이 함께 나와 있지 않게 한다. 오른쪽 창이 새로 나오면 이 창을 넣는다.
        /// 오른쪽 창들의 열림과 지난 프레임의 열림을 사용하며, 이 창의 열림과 _sideWasOpen을 바꾼다.
        /// </summary>
        private void KeepOneSide()
        {
            for (int i = 0; i < _sidePanels.Length; i++)
            {
                bool open = _sidePanels[i].IsOpen;
                if (open && !_sideWasOpen[i]) _panel.SetOpen(false);
                _sideWasOpen[i] = open;
            }
        }

        /// <summary>
        /// 창이 막 나왔을 때 오른쪽 창을 넣고, 보이는 눈의 칸을 펼치고, 새로 채워진 줄을 반짝이게 한다.
        /// 오른쪽 창들, 보이는 눈의 기록부 ID, 새로 채워진 눈 기억을 사용하며, 오른쪽 창의 열림, _selected, _flashing, _flashTime을 바꾸고 새로 채워진 눈 기억을 비운다.
        /// </summary>
        private void BeginOpen()
        {
            for (int i = 0; i < _sidePanels.Length; i++)
            {
                _sidePanels[i].SetOpen(false);
                _sideWasOpen[i] = false;
            }
            int shown = IndexOf(_reader.HasEye ? _reader.SocketAt(_reader.Selected).LedgerId : "");
            if (shown != NONE) _selected = shown;
            _flashing.Clear();
            foreach (EyeLedger.Entry entry in _ledger.Entries)
                if (!string.IsNullOrEmpty(entry.Id) && EyeLedgerProgress.IsFresh(entry.Id)) _flashing.Add(entry.Id);
            EyeLedgerProgress.ClearFresh();
            _flashTime = _flashing.Count > 0 ? 0f : _freshSeconds;
            _dirty = true;
        }

        /// <summary>
        /// 손잡이, 목록의 줄, 칸의 이름(눈 주인과 담당 수사관)을 마우스로 가리키고 누르는 것을 읽는다. 칸의 이름을 누르면 판독기 이름 라벨에 적는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 가리킨 줄, 고른 눈, 손잡이 색, _hoveredName, 판독기 이름 라벨을 바꾼다.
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
            Vector3 point = _flow.Cam.ViewportToScreenPoint(frame);
            Hover(_panel.IsOpen ? EntryOfLink(TMP_TextUtilities.FindIntersectingLink(_list, point, _flow.Cam)) : NONE);
            int nameLink = _panel.IsOpen ? TMP_TextUtilities.FindIntersectingLink(_detail, point, _flow.Cam) : NONE;
            string hoveredName = nameLink != NONE ? _detail.textInfo.linkInfo[nameLink].GetLinkID() : "";
            if (hoveredName != _hoveredName)
            {
                _hoveredName = hoveredName;
                _dirty = true;
            }
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (onHandle) _panel.SetOpen(!_panel.IsOpen);
            else if (_hoveredName.Length > 0) _screen.WriteName(NameOfLink(_hoveredName), _detail.rectTransform);
            else if (_hovered != NONE && _hovered != _selected)
            {
                _selected = _hovered;
                _dirty = true;
                GameSound.Play(SoundCue.Select);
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
        /// 가리킨 줄이 바뀌면 다시 쓰게 한다.
        /// line(눈 번호, 없으면 -1)을 사용하며, _hovered와 _dirty를 바꾼다.
        /// </summary>
        private void Hover(int line)
        {
            if (line == _hovered) return;
            _hovered = line;
            _dirty = true;
        }

        /// <summary>
        /// 다음 LateUpdate에 창의 글을 다시 쓰게 한다.
        /// 입력값은 없으며, _dirty를 바꾼다.
        /// </summary>
        private void MarkDirty() => _dirty = true;

        /// <summary>
        /// 손잡이, 제목, 맞힌 수, 목록, 고른 눈의 칸을 지금 기억과 언어로 쓰고 줄 바탕을 놓는다. 목록과 전체 수에는 판독기에 들어온 적 있는 눈과 전임 수사관이 끝낸 사건만 넣는다.
        /// 기록부와 그 기억, _hovered, _selected, 반짝임을 사용하며, 창의 글과 줄 바탕, _dirty, _writtenVersion을 바꾼다.
        /// </summary>
        private void Write()
        {
            _dirty = false;
            _writtenVersion = EyeLedgerProgress.Version;
            EyeLedger.Entry[] entries = _ledger.Entries;
            _handleText.text = Strings.Scene(_handleLabel);
            _title.text = Strings.Scene(_titleLabel);
            int approved = 0;
            int listed = 0;
            foreach (EyeLedger.Entry entry in entries)
            {
                if (!IsListed(entry)) continue;
                listed++;
                if (IsApproved(entry)) approved++;
            }
            _count.text = Strings.Scene(_countLabel).Replace("{count}", approved.ToString()).Replace("{total}", listed.ToString());

            _builder.Clear();
            for (int i = 0; i < entries.Length; i++)
            {
                if (!IsListed(entries[i])) continue;
                if (_builder.Length > 0) _builder.Append('\n');
                Color ink = i == _selected ? _invertedInk : InkOf(entries[i]);
                _builder.Append("<link=").Append(i).Append("><color=#").Append(ColorUtility.ToHtmlStringRGBA(ink)).Append('>')
                    .Append(Number(i)).Append("  ").Append(IsApproved(entries[i]) ? Strings.Name(entries[i].Owner) : Strings.Scene(_unknownText))
                    .Append("</color></link>");
            }
            _list.text = _builder.ToString();
            PlaceMark(_hoverMark, _hovered == _selected ? NONE : _hovered);
            PlaceMark(_selectedMark, _selected < entries.Length ? _selected : NONE);
            _detail.text = _selected < entries.Length ? DetailOf(_selected) : "";
        }

        /// <summary>
        /// 목록에서 그 눈의 줄 글자색을 구한다. 창을 연 뒤 반짝이는 동안 새로 채워진 줄은 반짝임 색과 오간다.
        /// entry와 그 기억, _flashing, _flashTime을 사용하며, 글자색을 반환한다.
        /// </summary>
        private Color InkOf(EyeLedger.Entry entry)
        {
            Color ink = IsApproved(entry) ? _ink : IsReading(entry) ? _readingInk : _waitingInk;
            if (_flashTime >= _freshSeconds || !_flashing.Contains(entry.Id)) return ink;
            float wave = 0.5f - 0.5f * Mathf.Cos(_flashTime * _freshRate * 2f * Mathf.PI);
            return Color.Lerp(ink, _freshInk, wave * (1f - _flashTime / _freshSeconds));
        }

        /// <summary>
        /// 고른 눈의 칸을 쓴다. 번호와 상태(전임 수사관이 끝낸 사건은 그 표시, 주인을 맞힌 눈은 쓰지 않음), 이름과 기본 정보, 발견 장소, 알아낸 것, 사연 요약 순이다. 모르는 자리는 모르는 글로 쓴다. 알아낸 것은 주인을 맞힌 뒤에는 정리한 글을, 그 전이나 정리한 글이 없는 눈은 얻은 조각의 이름을 쓴다.
        /// index(눈 번호)와 기록부, 실종자 명단, 그 눈의 기억을 사용하며, 칸의 글을 반환한다.
        /// </summary>
        private string DetailOf(int index)
        {
            EyeLedger.Entry entry = _ledger.Entries[index];
            bool approved = IsApproved(entry);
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
            if (approved && !string.IsNullOrEmpty(entry.Place)) AppendRow(Strings.Scene(_placeLabel), Strings.Scene(entry.Place));
            if (entry.Closed && !string.IsNullOrEmpty(_ledger.Investigator)) AppendRow(Strings.Scene(_investigatorLabel), NameLink(INVESTIGATOR_LINK, _ledger.Investigator));

            IReadOnlyList<string> found = string.IsNullOrEmpty(entry.Id) ? System.Array.Empty<string>() : EyeLedgerProgress.FragmentsOf(entry.Id);
            if (found.Count > 0)
            {
                _builder.Append('\n').Append(Hint(Strings.Scene(_foundLabel))).Append('\n');
                // 정리 글에는 이름을 맞힌 순간에 본 죽기 전 기억이 들어 있어, 맞히기 전에는 얻은 조각의 이름만 쓴다.
                if (approved && !string.IsNullOrEmpty(entry.Findings)) _builder.Append(Strings.Scene(entry.Findings)).Append('\n');
                else foreach (string fragment in found) _builder.Append("· ").Append(Flags.TitleOf(fragment) ?? fragment).Append('\n');
            }
            if (approved && !string.IsNullOrEmpty(entry.Story)) _builder.Append('\n').Append(Strings.Scene(entry.Story));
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
        /// label과 value를 사용하며, _builder를 바꾼다.
        /// </summary>
        private void AppendRow(string label, string value) => _builder.Append(Hint(label)).Append("  ").Append(value).Append('\n');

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
        /// 목록 글의 링크 순서를 눈 번호로 바꾼다. 숨긴 눈이 있으면 링크 순서와 눈 번호가 다르다.
        /// link(링크 순서, 없으면 -1)와 목록 글의 링크 ID를 사용하며, 눈 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int EntryOfLink(int link)
        {
            if (link == NONE || link >= _list.textInfo.linkCount) return NONE;
            return int.TryParse(_list.textInfo.linkInfo[link].GetLinkID(), out int entry) ? entry : NONE;
        }

        /// <summary>
        /// 기록부 ID로 눈 번호를 찾는다.
        /// id와 기록부를 사용하며, 눈 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return NONE;
            for (int i = 0; i < _ledger.Entries.Length; i++)
                if (_ledger.Entries[i].Id == id) return i;
            return NONE;
        }

        /// <summary>
        /// 눈 번호를 칸에 보이는 두 자리 번호로 바꾼다.
        /// index(0부터)를 사용하며, 1부터 센 두 자리 글을 반환한다.
        /// </summary>
        private static string Number(int index) => (index + 1).ToString("00");

        /// <summary>
        /// 목록의 한 줄 뒤에 바탕을 깐다. 줄이 없으면 바탕을 숨긴다.
        /// mark(바탕 그림), line(눈 번호, 없으면 -1), 목록 글과 _markPadding을 사용하며, 바탕의 자리, 크기, 보이는지를 바꾼다.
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
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }
    }
}
