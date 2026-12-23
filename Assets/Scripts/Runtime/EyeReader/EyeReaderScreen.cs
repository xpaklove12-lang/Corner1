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
    /// 명단을 꺼내면 시선이 그쪽으로 옮겨 간다. 맨 위의 카테고리 칸에서 알아낸 값을 골라 검색 버튼을 누르면 고른 값이 한꺼번에 빛 가루가 되어 명단으로 날아가고, 명단이 슬롯처럼 쉴 새 없이 바뀌다가 맞는 사람만 한 줄씩 멈춘다. 고른 값이 적으면 사람이 너무 많아 명단이 나오지 않는다.
    /// 보고 온 눈은 오른쪽 창에 얻은 조각의 이름이 나오고, 누르면 단서 화면이 그 조각의 조사 글로 바뀌고 눈 안에 그 조각의 목소리가 떠오른다. 다시 누르면 단서 목록으로 돌아온다.
    /// 추려진 사람을 누르면 판독기 맨 위 이름 라벨에 그 이름이 적히고, 다시 누르면 지워진다. 라벨 옆 입력 버튼을 누르면 맞는지 판정해 승인이나 거부를 알린다. 맞은 이름만 주인으로 적힌다.
    /// 주인이 명단에 없는 눈은 알아낼 값을 모두 맞게 골라 처음 검색하면 해당하는 사람이 없다는 글이 잠시 깜빡이고, 그 뒤 동료가 찾아온다.
    /// 음성추출 모듈이 끼워진 뒤에는 이름 라벨과 입력 버튼을 음성 기록 창이 쓴다.
    /// 연습용 눈을 보고 왔으면 검색 칸 없이 시험용 명단의 사람을 모두 보이고, 명단을 저절로 꺼낸다. 이름을 고르고 입력하는 방법은 같다.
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
        [Tooltip("조회할 실종자 명단")]
        [SerializeField] private PassengerManifest _manifest;

        [Header("연습")]
        [Tooltip("연습용 눈의 이름을 고르는 명단. 명단의 줄 수보다 많이 적으면 남는 사람은 나오지 않는다. 연습용 눈이 없는 씬은 비워 둔다")]
        [SerializeField] private PassengerManifest _practiceManifest;
        [Tooltip("연습용 눈의 이름을 고르는 동안 숨기는 것들. 카테고리 칸과 검색 버튼을 넣는다")]
        [SerializeField] private GameObject[] _searchParts = new GameObject[0];
        [Tooltip("연습할 때의 명단 제목")]
        [SerializeField, SceneText] private string _practiceRosterLabel;
        [Tooltip("연습할 때 단서 화면의 제목")]
        [SerializeField, SceneText] private string _practiceCluesLabel;

        [Header("창")]
        [Tooltip("실종자 명단과 주인 칸을 보이는 창")]
        [SerializeField] private EyeReaderPanel _rosterPanel;

        [Header("보이는 눈")]
        [Tooltip("눈 창 모서리의 번호판에 나오는 글. 명단과 음성 기록의 눈 번호와 같고, 눈들이 다 들어와 있을 때만 켜진다")]
        [SerializeField] private TMP_Text _numberText;
        [Tooltip("번호판의 글이 서서히 켜지거나 꺼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _numberSeconds = 0.5f;
        [Tooltip("기계 아래 화면 맨 위에 고정된 이름 라벨의 글")]
        [SerializeField] private TMP_Text _nameLine;
        [Tooltip("이름 라벨 옆의 입력 버튼")]
        [SerializeField] private EyeReaderSubmit _submit;
        [Tooltip("명단 창의 이름 라벨과 입력 버튼 묶음. 음성추출 모듈이 생기면 음성 기록 창의 것을 쓰므로 숨긴다")]
        [SerializeField] private GameObject _nameInput;
        [Tooltip("누른 이름이 이름 라벨로 날아가는 연출")]
        [SerializeField] private EyeReaderNameFlight _nameFlight;
        [Tooltip("모은 단서 목록")]
        [SerializeField] private TMP_Text _clues;
        [Tooltip("눈 오른쪽 창에 얻은 조각의 이름을 보이는 글")]
        [SerializeField] private TMP_Text _fragmentList;
        [Tooltip("펼친 조각의 마음의 목소리를 눈 안에 띄우는 것")]
        [SerializeField] private EyeReaderVoice _voice;
        [Tooltip("펼친 조각의 작은 기억 그림")]
        [SerializeField] private EyeReaderPicture _picture;
        [Tooltip("가리킨 조각 뒤에 까는 밝은 바탕. 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("조사 글을 펼친 조각 뒤에 까는 바탕")]
        [SerializeField] private Image _openMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);

        [Header("실종자 명단")]
        [Tooltip("명단 맨 위의 카테고리 칸들")]
        [SerializeField] private EyeReaderPicker _picker;
        [Tooltip("남은 사람 수. 검색하는 동안 빠르게 바뀌다가 결과로 멈춘다")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("검색하는 동안 찾는 중이라고 알리는 글")]
        [SerializeField] private TMP_Text _searchText;
        [Tooltip("검색 버튼의 바탕. 기계에 눈이 없거나 지금 고른 값으로 이미 검색했으면 흐리다")]
        [SerializeField] private Image _searchBack;
        [Tooltip("검색 버튼의 글")]
        [SerializeField] private TMP_Text _searchButtonText;
        [Tooltip("카테고리 칸에서 나와 명단으로 날아가는 빛 가루")]
        [SerializeField] private LightDustGraphic _dust;
        [Tooltip("빛 가루가 닿을 때 번쩍이는 명단 바탕. 가루는 이 그림의 가운데로 모인다")]
        [SerializeField] private Image _flash;
        [Tooltip("명단의 줄. 맞는 사람이 줄보다 많으면 보이지 않고 값을 더 고르게 한다")]
        [SerializeField] private EyeReaderRow[] _rows = new EyeReaderRow[0];
        [Tooltip("검색이 끝났는데 남은 사람이 없거나 너무 많을 때 빈 명단에 나오는 글")]
        [SerializeField] private TMP_Text _noResult;
        [Tooltip("고른 사람의 자세한 정보. 고른 사람이 없으면 비운다")]
        [SerializeField] private TMP_Text _detail;

        [Header("제목 글")]
        [SerializeField] private TMP_Text _cluesTitle;
        [SerializeField] private TMP_Text _rosterTitle;
        [SerializeField] private TMP_Text _nameColumn;
        [SerializeField] private TMP_Text _ageColumn;
        [SerializeField] private TMP_Text _jobColumn;
        [Tooltip("명단 창 손잡이의 글")]
        [SerializeField] private TMP_Text _rosterHandleText;

        [Header("문구")]
        [Tooltip("단서 화면의 이름 줄. {name}이 적은 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLineLabel;
        [Tooltip("주인 이름을 아직 적지 않은 눈의 이름 자리에 쓰는 글")]
        [SerializeField, SceneText] private string _unknownName;
        [Tooltip("조각 목록 위에 두어, 조각을 누르면 조사 글을 볼 수 있다고 알리는 글")]
        [SerializeField, SceneText] private string _readHint;
        [SerializeField, SceneText] private string _rosterLabel;
        [SerializeField, SceneText] private string _rosterHandleLabel;
        [SerializeField, SceneText] private string _nameLabel;
        [SerializeField, SceneText] private string _ageLabel;
        [SerializeField, SceneText] private string _jobLabel;
        [SerializeField, SceneText] private string _noteLabel;
        [Tooltip("남은 사람 수. {count}가 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [Tooltip("검색 버튼의 글")]
        [SerializeField, SceneText] private string _searchLabel;
        [Tooltip("검색하는 동안 명단 아래에 보이는 글")]
        [SerializeField, SceneText] private string _searchingText;
        [Tooltip("검색이 끝났는데 명단에 남은 사람이 없을 때의 글")]
        [SerializeField, SceneText] private string _noResultText;
        [Tooltip("검색이 끝났는데 남은 사람이 너무 많을 때 명단 자리에 나오는 글")]
        [SerializeField, SceneText] private string _tooManyText;
        [Tooltip("입력한 이름이 틀렸을 때 이름 라벨에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _deniedText;

        [Header("검색")]
        [Tooltip("이만큼은 골라야 명단이 나온다. 더 적게 고르면 맞는 사람이 너무 많은 것으로 본다")]
        [SerializeField, Min(1)] private int _minPicks = 4;
        [Tooltip("고른 값이 빛나기 시작해 가루로 부서지기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _glowSeconds = 0.2f;
        [Tooltip("가루가 닿았을 때 명단이 번쩍이는 세기")]
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = 0.35f;
        [Tooltip("번쩍임이 가라앉는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flashSeconds = 0.3f;
        [Tooltip("검색하는 동안 사람 수가 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _countInterval = 0.04f;
        [Tooltip("줄이 쉴 새 없이 바뀌다가 한 줄씩 결과로 멈추는 연출")]
        [SerializeField] private EyeReaderSlots _slots = new EyeReaderSlots();

        [Header("해당 없음")]
        [Tooltip("글이 켜졌다 꺼지기를 한 번 하는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _blinkSeconds = 1f;
        [Tooltip("깜빡이는 한 번 가운데 글이 켜져 있는 비율")]
        [SerializeField, Range(0f, 1f)] private float _blinkOn = 0.6f;
        [Tooltip("글이 깜빡이기 시작하고 동료가 찾아오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _noResultSeconds = 3f;

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [SerializeField] private Color _selectedInk = Color.white;
        [SerializeField] private Color _idleBack = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color _hoverBack = new Color(1f, 1f, 1f, 0.07f);
        [SerializeField] private Color _selectedBack = new Color(1f, 1f, 1f, 0.2f);
        [Tooltip("밝은 바탕을 깔아 흑백을 뒤집은 줄의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);
        [Tooltip("누를 수 있을 때의 검색 버튼 바탕")]
        [SerializeField] private Color _enterReadyBack = new Color(1f, 1f, 1f, 0.22f);
        [Tooltip("누를 수 있는 검색 버튼을 가리켰을 때의 바탕")]
        [SerializeField] private Color _enterHoverBack = new Color(1f, 1f, 1f, 0.42f);
        [Tooltip("누를 수 없을 때의 검색 버튼 바탕")]
        [SerializeField] private Color _enterIdleBack = new Color(1f, 1f, 1f, 0.05f);
        [Tooltip("누를 수 없을 때 검색 버튼 글의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _enterIdleAlpha = 0.3f;

        [Tooltip("조각 목록 위와 조각 이름 옆 안내 글의 색")]
        [SerializeField] private Color _hintInk = new Color(0.86f, 0.89f, 0.9f, 0.45f);
        [Tooltip("승인 글의 색")]
        [SerializeField] private Color _approvedInk = new Color(0.3f, 1f, 0.55f);
        [Tooltip("거부 글의 색")]
        [SerializeField] private Color _deniedInk = new Color(1f, 0.3f, 0.25f);

        private readonly StringBuilder _builder = new StringBuilder();
        // 검색이 끝나 추려진 사람들의 명단 번호. 끝나기 전에는 비어 있다.
        private readonly List<int> _found = new List<int>();
        // 마우스로 가리킨 조각 번호와, 조사 글을 펼친 조각 번호. 없으면 -1이다.
        private int _hoveredFragment = NONE;
        private int _openFragment = NONE;
        // 보이는 눈에서 카테고리마다 고른 값 번호와, 값을 고른 카테고리 번호들
        private int[] _picks = new int[0];
        private readonly List<int> _used = new List<int>();
        // 고른 값에 맞는 명단의 사람 수
        private int _matches;
        // 카테고리 칸을 가리킬 수 있을 때의 마우스 광선
        private Ray? _pickRay;
        // 검색 연출이 나오는 중인지
        private bool _searching;
        // 고른 값들이 빛나기 시작한 뒤의 시간, 가루로 부서졌는지, 가루가 명단에 다 닿았는지
        private float _travelTime;
        private bool _burst;
        private bool _landed;
        private float _countTimer;
        private int _person = NONE;
        // 명단 밖(기록부 등)에서 적은 이름. 없으면 null이다.
        private string _writtenName;
        private int _shownEye = NONE;
        // 마우스로 검색 버튼을 가리키고 있는지
        private bool _searchHovered;
        // 이름 줄에 승인이나 거부 글이 나와 있는지와 그 글
        private bool _verdictShown;
        // 해당 없음 글이 나온 뒤의 시간
        private float _noResultTime;
        // 연습용 눈의 명단을 저절로 꺼냈는지
        private bool _practiceOpened;

        /// <summary>이름을 적을 눈이 있는지. 기계에 든 눈이거나 보고 온 연습용 눈이다</summary>
        private bool HasEye => _reader.HasEye || _reader.IsNaming;

        /// <summary>지금 이름을 고르는 명단. 연습용 눈이면 시험용 명단이다</summary>
        private PassengerManifest Manifest => _reader.IsNaming ? _practiceManifest : _manifest;

        /// <summary>이름 라벨에 적은 이름. 명단에서 고른 사람이거나 명단 밖에서 적은 이름이고, 없으면 null이다</summary>
        private string ChosenName => _person != NONE ? Manifest.Passengers[_person].Name : _writtenName;

        /// <summary>입력 버튼을 눌러 이름을 판정받을 수 있는지. 기계에 든 눈이고, 아직 주인을 맞히지 않았고, 이름을 적었을 때다. 판정을 알리는 동안에는 거짓이다</summary>
        private bool CanWrite => HasEye && ChosenName != null && !_reader.SelectedApproved && !_reader.ShowsVerdict;

        /// <summary>명단의 사람을 이름 라벨에 적을 수 있는지. 기계에 든 눈이고, 아직 주인을 맞히지 않았고, 판정을 알리는 중이 아닐 때다</summary>
        private bool CanChoose => HasEye && !_reader.SelectedApproved && !_reader.ShowsVerdict;

        /// <summary>카테고리 값을 고를 수 있는지. 기계에 들었고 아직 주인을 맞히지 않은 눈에서, 검색하거나 판정을 알리는 중이 아닐 때다</summary>
        private bool CanPick => _reader.HasEye && !_searching && !_reader.SelectedApproved && !_reader.ShowsVerdict && !_reader.IsLocked;

        /// <summary>검색 버튼을 누를 수 있는지. 지금 고른 값으로 아직 검색하지 않았을 때다. 값을 하나도 고르지 않아도 누를 수 있다. 미로를 보기 전에 검색한 눈은 보고 온 뒤 같은 값으로 다시 검색할 수 있어야 동료가 찾아온다</summary>
        private bool CanSearch => CanPick && (!EyeReaderProgress.IsSearched(_reader.Selected) || FindsUnlisted());

        /// <summary>고른 값이 적거나 맞는 사람이 줄보다 많아 명단에서 고를 수 없는지. 연습용 눈의 명단은 늘 다 보인다</summary>
        private bool IsTooMany => !_reader.IsNaming && (_used.Count < _minPicks || _matches > _rows.Length);

        /// <summary>보이는 눈의 검색이 끝나 사람이 추려졌는지. 연습용 눈은 검색 없이 추려진 것으로 본다</summary>
        private bool IsNarrowed => _reader.IsNaming || (_reader.HasEye && !_searching && EyeReaderProgress.IsSearched(_reader.Selected));

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            _dust.enabled = false;
            _numberText.alpha = 0f;
            PaintFlash(0f);
            Refresh();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            bool usable = _reader.CanUseScreen;
            OfferPracticeRoster(usable);
            bool roster = _rosterPanel.IsOpen;
            _rosterPanel.SetAvailable(usable || _reader.IsLocked);
            // 동료가 와 있는 동안 명단을 넣어, 새 눈을 볼 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _rosterPanel.SetOpen(false);
            _reader.SetRosterView(roster);

            _searchHovered = false;
            _pickRay = null;
            if (usable && !ModalInput.Blocks(Modal.Encounter | Modal.Call))
            {
                ReadMouse();
                ReadBack();
            }
            else
            {
                HoverFragment(NONE);
                PaintRows(NONE);
            }
            _reader.SetChoosing(_rosterPanel.IsOpen && CanWrite);
            // 이름을 음성 기록에서 고르는 동안에는 음성 기록 창의 이름 라벨과 입력 버튼을 쓴다.
            _nameInput.SetActive(!EyeReaderProgress.NamesByVoice);
            if (EyeReaderProgress.NamesByVoice) return;
            _submit.SetReady(CanWrite);
            if (_submit.WasPressed && CanWrite) SubmitOwner();
        }

        void LateUpdate()
        {
            // 눈을 고르거나 보고 돌아온 결과가 같은 프레임에 화면에 나오도록 판독기가 움직인 뒤에 쓴다.
            if (ShownKey() != _shownEye)
            {
                // 다른 눈에서 고른 사람이 이 눈의 주인 칸에 보이지 않게 한다.
                _person = NONE;
                _writtenName = null;
                _hoveredFragment = NONE;
                _openFragment = NONE;
                _picker.Close();
                // 검색하던 눈을 넘기면 연출을 끝낸다. 돌아오면 추려진 결과가 바로 보인다.
                EndSearch();
                Refresh();
            }
            _numberText.alpha = Mathf.MoveTowards(_numberText.alpha, _reader.IsFilled ? 1f : 0f, Time.deltaTime / _numberSeconds);
            // 눈이 바뀌었으면 위에서 검색을 끝낸 뒤라, 다른 눈의 값으로 이어지지 않는다.
            TickSearch(Time.deltaTime);
            if (_reader.IsLocked && IsNarrowed) TickNoResult(Time.deltaTime);
            // 펼친 목록과 글이 겹쳐 보이지 않게 잠시 숨긴다.
            else _noResult.enabled = !_picker.IsOpen;
            if (!_reader.IsNaming) _picker.Paint(_picks, !_reader.HasEye, _pickRay, _searching && !_burst);
            if (_verdictShown != _reader.ShowsVerdict) WriteNameLine();
            _voice.Show(_openFragment != NONE ? _reader.SelectedFragments[_openFragment] : "");
            Color searchBack = !CanSearch ? _enterIdleBack : _searchHovered ? _enterHoverBack : _enterReadyBack;
            if (_searchBack.color != searchBack) _searchBack.color = searchBack;
            _searchButtonText.alpha = CanSearch ? 1f : _enterIdleAlpha;
        }

        /// <summary>
        /// 연습용 눈을 보고 판독기 앞에 돌아오면 명단을 한 번 꺼내고, 이름 적기가 끝나면 도로 넣어 다음 눈을 볼 때 저절로 나오지 않게 한다.
        /// usable(화면을 쓸 수 있는지)과 이름을 적는 중인지를 사용하며, 명단의 열림과 _practiceOpened를 바꾼다.
        /// </summary>
        private void OfferPracticeRoster(bool usable)
        {
            if (_reader.IsNaming ? _practiceOpened || !usable : !_practiceOpened) return;
            _practiceOpened = _reader.IsNaming;
            _rosterPanel.SetOpen(_practiceOpened);
        }

        /// <summary>
        /// 조각 목록과 조사 글, 명단 손잡이, 카테고리 칸, 명단의 줄, 검색 버튼을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 펼친 조사 글, 고른 카테고리 값, 검색 시작, 고른 사람, 줄과 손잡이 색을 바꾼다.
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
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            if (rosterShown && CanPick) _pickRay = ray;
            // 값 목록이 펼쳐져 있으면 뒤에 가려진 것을 누르지 않게 목록만 읽는다.
            bool listOpen = _picker.IsOpen;
            if (pressed && _pickRay.HasValue && _picker.Press(ray, out int category, out int option)) PickValue(category, option);
            if (listOpen)
            {
                HoverFragment(NONE);
                PaintRows(NONE);
                return;
            }
            for (int i = 0; rosterShown && i < _rows.Length && i < _found.Count; i++)
                if (Hits(_rows[i].Area, ray)) hovered = _found[i];

            HoverFragment(FragmentAt(frame));
            bool onOpenText = _openFragment != NONE && (Hits(_clues.rectTransform, ray) || Hits(_cluesTitle.rectTransform, ray));

            bool onRosterHandle = _rosterPanel.CanPress && Hits(_rosterPanel.Handle, ray);
            _rosterPanel.PaintHandle(onRosterHandle);
            _searchHovered = rosterShown && CanSearch && Hits(_searchBack.rectTransform, ray);

            if (pressed)
            {
                if (onRosterHandle) _rosterPanel.SetOpen(!rosterShown);
                else if (hovered != NONE && CanChoose) SelectPerson(hovered == _person ? NONE : hovered);
                else if (_searchHovered) BeginSearch();
                else if (onOpenText) OpenFragment(NONE);
                else if (_hoveredFragment != NONE) OpenFragment(_hoveredFragment == _openFragment ? NONE : _hoveredFragment);
            }
            PaintRows(hovered);
        }

        /// <summary>
        /// 보이는 눈의 카테고리 값을 바꾼다. 앞의 검색 결과는 지우고 다시 검색하게 한다.
        /// category(카테고리 번호)와 option(값 번호, 비우면 -1)을 사용하며, 기억한 값과 검색 여부, _person, 화면 글을 바꾼다.
        /// </summary>
        private void PickValue(int category, int option)
        {
            GameSound.Play(SoundCue.Select);
            if (_picks[category] == option) return;
            _picks[category] = option;
            EyeReaderProgress.ClearSearched(_reader.Selected);
            _person = NONE;
            Refresh();
        }

        /// <summary>
        /// 명단에서 고른 사람을 이름 라벨에 적거나 지운다. 고른 사람의 이름은 그 줄에서 가루가 되어 라벨로 날아가고, 지운 이름은 라벨에서 가루로 흩어진다.
        /// person(명단 번호, 지우려면 -1)과 그 사람이 보이는 줄을 사용하며, _person과 화면 글을 바꾼다.
        /// </summary>
        private void SelectPerson(int person)
        {
            if (person != NONE) _nameFlight.Fly(Strings.Name(Manifest.Passengers[person].Name), _rows[_found.IndexOf(person)].NameArea);
            else if (_person != NONE) _nameFlight.Vanish(Strings.Name(Manifest.Passengers[_person].Name));
            _person = person;
            if (person != NONE) _writtenName = null;
            GameSound.Play(SoundCue.Select);
            Refresh();
        }

        /// <summary>
        /// 명단 밖에서 누른 이름을 이름 라벨에 적는다. 이미 적은 이름을 다시 누르면 지운다. 이름을 적을 수 없을 때는 무시한다.
        /// name(눈 자리에 적은 주인 이름과 같은 원래 이름)과 source(이름이 날아오기 시작할 자리)를 사용하며, _writtenName, _person, 화면 글을 바꾸고 적거나 지웠으면 true를 반환한다.
        /// </summary>
        public bool WriteName(string name, RectTransform source)
        {
            if (!CanChoose || string.IsNullOrEmpty(name)) return false;
            if (name == _writtenName)
            {
                _nameFlight.Vanish(Strings.Name(name));
                _writtenName = null;
            }
            else
            {
                _nameFlight.Fly(Strings.Name(name), source);
                _person = NONE;
                _writtenName = name;
            }
            GameSound.Play(SoundCue.Select);
            Refresh();
            return true;
        }

        /// <summary>
        /// 마우스가 가리킨 조각을 조각 목록에서 찾는다. 검색하는 중이면 찾지 않는다.
        /// frame(화면 안의 마우스 자리, 0~1)과 조각 목록 글, 카메라를 사용하며, 조각 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int FragmentAt(Vector2 frame)
        {
            if (!_reader.ShowsFragments || _searching) return NONE;
            return TMP_TextUtilities.FindIntersectingLink(_fragmentList, _flow.Cam.ViewportToScreenPoint(frame), _flow.Cam);
        }

        /// <summary>
        /// 가리킨 조각이 바뀌면 조각 목록을 다시 쓴다.
        /// fragment(조각 번호, 없으면 -1)를 사용하며, _hoveredFragment와 조각 목록의 글을 바꾼다.
        /// </summary>
        private void HoverFragment(int fragment)
        {
            if (fragment == _hoveredFragment) return;
            _hoveredFragment = fragment;
            WriteFragments();
        }

        /// <summary>
        /// 조각의 조사 글을 단서 화면에 펼치거나 단서 목록으로 돌아간다.
        /// fragment(펼칠 조각 번호, 돌아가려면 -1)를 사용하며, _openFragment와 단서 화면, 조각 목록의 글을 바꾼다.
        /// </summary>
        private void OpenFragment(int fragment)
        {
            _openFragment = fragment;
            WriteClues();
            WriteFragments();
            GameSound.Play(SoundCue.Select);
        }

        /// <summary>
        /// 고른 값으로 검색을 시작한다. 도중에 눈을 넘기거나 물러나도 결과가 남도록 검색했다고 먼저 기억한다. 주인이 명단에 없는 눈에서 해당 없음이 처음 나올 검색이면 동료가 찾아올 때까지 입력을 막고 안내 글을 숨긴다.
        /// 보이는 눈과 고른 값을 사용하며, 검색한 눈 기억을 바꾸고 조사 글을 접은 뒤 연출을 시작한다. 고른 값이 없으면 바로 결과를 보인다.
        /// </summary>
        private void BeginSearch()
        {
            EyeReaderProgress.MarkSearched(_reader.Selected);
            _openFragment = NONE;
            if (FindsUnlisted())
            {
                _reader.Lock();
                _flow.GuidesHidden = true;
            }
            if (_used.Count == 0)
            {
                // 명단으로 보낼 값이 없으니 연출 없이 값을 더 고르라고 알린다.
                Refresh();
                GameSound.Play(SoundCue.OrbWrong);
                return;
            }
            _searching = true;
            _travelTime = 0f;
            _burst = false;
            _landed = false;
            _countTimer = 0f;
            Refresh();
            _slots.Begin(_manifest, _rows, MatchingPeople());
        }

        /// <summary>
        /// 이번 검색으로 눈의 주인이 명단에 없다는 것이 처음 드러나는지 본다.
        /// 보이는 눈이 명단에 없는 눈인지와 미로를 보고 왔는지, 고른 값의 수, _matches를 사용하며, 보고 온 눈에서 추릴 만큼 골랐는데 맞는 사람이 없으면 true를 반환한다. 고른 값이 눈의 주인과 맞는지는 보지 않는다.
        /// </summary>
        private bool FindsUnlisted() =>
            !EyeReaderProgress.FoundUnlisted && _reader.SelectedSeen && IsOwnerUnlisted() && !IsTooMany && _matches == 0;

        /// <summary>
        /// 보이는 눈의 진짜 주인이 명단에 없는지 본다. 주인을 비운 눈과, 명단 밖의 이름을 주인으로 적은 눈이 해당한다.
        /// 보이는 눈의 주인 이름과 _manifest의 사람들을 사용하며, 명단에 없으면 true를 반환한다.
        /// </summary>
        private bool IsOwnerUnlisted()
        {
            string owner = _reader.SelectedTrueOwner;
            if (string.IsNullOrEmpty(owner)) return true;
            foreach (PassengerManifest.Passenger person in _manifest.Passengers)
                if (person.Name == owner) return false;
            return true;
        }

        /// <summary>
        /// 검색 연출을 끝낸 상태로 둔다.
        /// 입력값은 없으며, _searching과 빛 가루의 보이는지를 바꾼다.
        /// </summary>
        private void EndSearch()
        {
            _searching = false;
            _dust.enabled = false;
        }

        /// <summary>
        /// 고른 값의 칸들을 한꺼번에 빛나게 했다가 빛 가루를 내어 명단으로 날린다. 다 닿으면 명단을 번쩍인다.
        /// dt와 _glowSeconds, 값을 고른 칸들의 자리, 명단 바탕의 자리를 사용하며, _travelTime, _burst, _landed, 빛 가루, 번쩍임을 바꾼다.
        /// </summary>
        private void TickTravel(float dt)
        {
            _travelTime += dt;
            if (_travelTime < _glowSeconds) return;
            if (!_burst)
            {
                List<Rect> areas = new List<Rect>();
                foreach (int category in _used) areas.Add(_picker.AreaOf(category, _dust.rectTransform));
                _dust.Begin(areas);
                _burst = true;
            }
            float t = _travelTime - _glowSeconds;
            RectTransform list = _flash.rectTransform;
            _dust.Place(t, _dust.rectTransform.InverseTransformPoint(list.TransformPoint(list.rect.center)));
            if (t < _dust.Duration) return;
            _landed = true;
            _dust.enabled = false;
            PaintFlash(_flashAlpha);
        }

        /// <summary>
        /// 글 한 줄이 놓인 자리를 다른 오브젝트의 좌표로 구한다.
        /// text와 line(줄 번호), space(좌표의 기준)를 사용하며, 네모를 반환한다.
        /// </summary>
        private static Rect LineArea(TMP_Text text, int line, Transform space)
        {
            text.ForceMeshUpdate();
            Extents extents = text.textInfo.lineInfo[line].lineExtents;
            Vector2 min = space.InverseTransformPoint(text.transform.TransformPoint(extents.min));
            Vector2 max = space.InverseTransformPoint(text.transform.TransformPoint(extents.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 글 한 줄 뒤에 바탕을 깐다. 줄이 없으면 바탕을 숨긴다.
        /// mark(바탕 그림)와 text, line(줄 번호, 없으면 -1), _markPadding을 사용하며, 바탕의 자리, 크기, 보이는지를 바꾼다.
        /// </summary>
        private void PlaceMark(Image mark, TMP_Text text, int line)
        {
            mark.enabled = line != NONE;
            if (line == NONE) return;
            RectTransform rect = mark.rectTransform;
            Rect area = LineArea(text, line, rect.parent);
            rect.localPosition = area.center;
            rect.sizeDelta = area.size + _markPadding * 2f;
        }

        /// <summary>
        /// 조각 목록에서 그 조각이 놓인 줄을 찾는다. 위의 안내 글이 여러 줄로 나뉘어도 맞는 줄을 찾는다.
        /// fragment(조각 번호, 없으면 -1)와 조각 목록의 링크를 사용하며, 줄 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int FragmentLine(int fragment)
        {
            if (fragment == NONE || !_reader.ShowsFragments) return NONE;
            _fragmentList.ForceMeshUpdate();
            TMP_TextInfo info = _fragmentList.textInfo;
            return info.characterInfo[info.linkInfo[fragment].linkTextfirstCharacterIndex].lineNumber;
        }

        /// <summary>
        /// 명단 바탕의 번쩍임을 그 세기로 칠한다.
        /// alpha를 사용하며, _flash의 투명도를 바꾼다.
        /// </summary>
        private void PaintFlash(float alpha)
        {
            Color color = _flash.color;
            color.a = alpha;
            _flash.color = color;
        }

        /// <summary>
        /// 검색을 한 프레임 진행한다. 고른 값의 가루가 날아가는 동안 명단의 줄과 사람 수를 쉴 새 없이 바꾸고, 줄이 다 멈추면 결과를 보인다. 명단을 닫으면 바로 결과로 넘어간다.
        /// dt와 _slots, 검색 설정을 사용하며, _searching, 사람 수, 명단의 줄과 번쩍임을 바꾼다.
        /// </summary>
        private void TickSearch(float dt)
        {
            if (_flash.color.a > 0f) PaintFlash(Mathf.MoveTowards(_flash.color.a, 0f, _flashAlpha * dt / _flashSeconds));
            if (!_searching) return;
            if (!_rosterPanel.IsOpen)
            {
                EndSearch();
                Refresh();
                return;
            }
            if (!_landed) TickTravel(dt);
            if (_slots.Tick(dt))
            {
                EndSearch();
                Refresh();
                PaintRows(NONE);
                GameSound.Play(_found.Count > 0 ? SoundCue.RecordReturn : SoundCue.OrbWrong);
                return;
            }
            if (_slots.IsStopped)
            {
                WriteCount(ResultCount());
                return;
            }
            _countTimer += dt;
            if (_countTimer < _countInterval) return;
            _countTimer = 0f;
            WriteCount(Random.Range(1, _manifest.TotalCount + 1));
        }

        /// <summary>
        /// 해당 없음 글을 깜빡이고, 정한 시간이 지나면 다 봤다고 기억해 동료가 찾아오게 한다.
        /// dt와 깜빡임 설정, _noResultSeconds를 사용하며, _noResultTime, 글이 보이는지, 해당 없음을 봤다는 기억, 안내 글을 숨길지를 바꾼다.
        /// </summary>
        private void TickNoResult(float dt)
        {
            _noResultTime += dt;
            _noResult.enabled = Mathf.Repeat(_noResultTime, _blinkSeconds) < _blinkSeconds * _blinkOn;
            if (_noResultTime < _noResultSeconds || EyeReaderProgress.FoundUnlisted) return;
            EyeReaderProgress.FoundUnlisted = true;
            _flow.GuidesHidden = false;
        }

        /// <summary>
        /// 고른 값으로 검색한 결과의 사람 수를 구한다. 남은 사람이 줄에 다 들어가면 줄과 같은 수를, 아니면 명단에 적지 않은 사람까지 값마다 고르게 퍼져 있다고 보고 줄인 수를 쓴다.
        /// 고른 값과 명단의 전체 인원, 카테고리의 값 수, _matches를 사용하며, 사람 수를 반환한다.
        /// </summary>
        private float ResultCount()
        {
            if (!IsTooMany) return _matches;
            float count = _manifest.TotalCount;
            foreach (int category in _used) count /= _manifest.Categories[category].Options.Length;
            // 너무 많다고 알릴 때는 줄에 다 담기는 수로 보이지 않게 한다.
            return Mathf.Max(Mathf.Max(_rows.Length + 1, _matches), Mathf.Round(count));
        }

        /// <summary>
        /// 사람 수 글을 쓴다.
        /// count를 사용하며, _count의 글을 바꾼다.
        /// </summary>
        private void WriteCount(float count) =>
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", Mathf.RoundToInt(count).ToString());

        /// <summary>
        /// 조사 글을 펼쳤거나 명단을 꺼냈을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 펼친 값 목록, 조사 글, 명단 순으로 닫는다.
        /// 물러나기 입력을 사용하며, 펼친 값 목록과 조사 글, 명단의 열림, 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if ((_openFragment == NONE && !_rosterPanel.IsOpen) || _reader.IsBackUsed || !EyeReader.BackPressed()) return;
            if (_picker.IsOpen) _picker.Close();
            else if (_openFragment != NONE) OpenFragment(NONE);
            else _rosterPanel.SetOpen(false);
            _reader.SkipBack();
        }

        /// <summary>
        /// 마우스 광선이 화면의 한 영역을 지나는지 본다.
        /// area와 ray를 사용하며, 지나면 true를 반환한다.
        /// </summary>
        public static bool Hits(RectTransform area, Ray ray)
        {
            Plane plane = new Plane(area.forward, area.position);
            return plane.Raycast(ray, out float distance) && area.rect.Contains(area.InverseTransformPoint(ray.GetPoint(distance)));
        }

        /// <summary>
        /// 적은 이름을 보이는 눈의 주인으로 입력해 판정받는다. 틀리면 적은 이름을 풀어 다시 고르게 한다.
        /// _person, _writtenName과 지금 명단을 사용하며, 적은 주인 이름, _person, _writtenName, 화면 글을 바꾼다.
        /// </summary>
        private void SubmitOwner()
        {
            bool approved = _reader.SubmitOwner(ChosenName);
            if (!approved)
            {
                _person = NONE;
                _writtenName = null;
            }
            // 이름을 찾은 순간의 장면이 나오면 맞은 소리는 그 장면이 낸다.
            if (!_reader.IsRevealing) GameSound.Play(approved ? SoundCue.RecordSave : SoundCue.OrbWrong);
            Refresh();
        }

        /// <summary>
        /// 기계 아래 화면의 이름 라벨 글을 쓴다. 맞힌 눈은 주인 이름을, 아니면 명단에서 고른 사람이나 명단 밖에서 적은 이름을 쓴다. 판정을 알리는 동안 맞았으면 이름이 승인 색이고, 틀렸으면 거부 글을 쓴다.
        /// 보이는 눈과 적은 이름, 고른 사람, 판정을 사용하며, _nameLine의 글과 _verdictShown을 바꾼다.
        /// </summary>
        private void WriteNameLine()
        {
            _verdictShown = _reader.ShowsVerdict;
            bool approved = _reader.SelectedApproved;
            // 이름을 음성 기록에서 고르는 동안에는 음성 기록 창이 이름 줄을 쓴다.
            if (EyeReaderProgress.NamesByVoice) return;
            string shownName = approved ? Strings.Name(_reader.SelectedOwner)
                : ChosenName != null ? Strings.Name(ChosenName) : Strings.Scene(_unknownName);
            string line = _verdictShown && !approved ? Strings.Scene(_deniedText)
                : HasEye ? Strings.Fill(Strings.Scene(_nameLineLabel), "name", shownName) : "";
            _nameLine.text = _verdictShown ? $"<color=#{ColorUtility.ToHtmlStringRGBA(approved ? _approvedInk : _deniedInk)}>{line}</color>" : line;
        }

        /// <summary>
        /// 화면의 모든 글을 보이는 눈과 고른 사람에 맞춰 현재 언어로 다시 쓴다.
        /// 판독기의 보이는 눈과 단서, 검색 상태, 명단, 적은 이름을 사용하며, 화면 글과 _shownEye, _found를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            // 눈이 나간 뒤에도 앞의 번호를 남겨, 꺼지는 동안 글이 바뀌지 않게 한다.
            if (_reader.HasEye) _numberText.text = NumberOf(_reader.Selected);
            _shownEye = ShownKey();
            ReadPicks();
            foreach (GameObject part in _searchParts) part.SetActive(!_reader.IsNaming);
            if (!_reader.IsNaming) _picker.Show(_picks);
            WriteNameLine();
            WriteClues();
            WriteFragments();
            _rosterHandleText.text = Strings.Scene(_rosterHandleLabel);
            _rosterTitle.text = Strings.Scene(_reader.IsNaming ? _practiceRosterLabel : _rosterLabel);
            PassengerManifest.Passenger[] passengers = Manifest.Passengers;
            bool searched = FindPeople();
            WriteSearch(searched);
            // 검색하는 동안의 줄은 _slots가 바꾼다.
            for (int i = 0; !_searching && i < _rows.Length; i++)
            {
                PassengerManifest.Passenger passenger = i < _found.Count ? passengers[_found[i]] : null;
                _rows[i].Show(passenger, passenger != null ? EyesOf(passenger.Name) : "");
            }
            if (_person == NONE)
            {
                _detail.text = "";
                return;
            }
            PassengerManifest.Passenger person = passengers[_person];
            _detail.text = $"{Strings.Name(person.Name)}\n<size=67%>{Strings.Scene(_noteLabel)}  {Strings.Scene(person.Note)}</size>";
        }

        /// <summary>
        /// 보이는 눈에서 고른 값과 그 값에 맞는 사람 수를 읽는다. 연습용 눈은 고른 값이 없고 명단의 모두가 맞는다.
        /// 보이는 눈과 지금 명단을 사용하며, _picks, _used, _matches를 바꾼다.
        /// </summary>
        private void ReadPicks()
        {
            _picks = _reader.IsNaming ? new int[0] : EyeReaderProgress.PicksOf(_reader.Selected, _manifest.Categories.Length);
            _used.Clear();
            for (int i = 0; i < _picks.Length; i++)
                if (_picks[i] != NONE) _used.Add(i);
            _matches = 0;
            foreach (PassengerManifest.Passenger passenger in Manifest.Passengers)
                if (Manifest.Matches(passenger, _picks)) _matches++;
        }

        /// <summary>
        /// 단서 화면의 내용이 바뀌었는지 견줄 값을 만든다.
        /// 보이는 눈과 그 눈을 보고 왔는지, 눈이 들어와 있는지를 사용하며, 값을 반환한다.
        /// </summary>
        private int ShownKey() => _reader.IsNaming ? NONE - 2 : !_reader.HasEye ? NONE - 1 : _reader.Selected * 2 + (_reader.SelectedSeen ? 1 : 0);

        /// <summary>
        /// 보이는 눈의 검색이 끝났으면 명단에서 고른 값에 맞는 사람만 추린다.
        /// 검색 상태와 고른 값을 사용하며, _found를 바꾸고 추렸으면 true를 반환한다.
        /// </summary>
        private bool FindPeople()
        {
            _found.Clear();
            if (!IsNarrowed) return false;
            _found.AddRange(MatchingPeople());
            return true;
        }

        /// <summary>
        /// 고른 값에 맞는 사람을 이름순으로 찾는다. 연습용 눈은 시험용 명단에 적은 순서 그대로다.
        /// _picks와 지금 명단을 사용하며, 명단 번호의 목록을 반환한다. 맞는 사람이 너무 많으면 빈 목록이다.
        /// </summary>
        private List<int> MatchingPeople()
        {
            List<int> people = new List<int>();
            if (IsTooMany) return people;
            PassengerManifest.Passenger[] passengers = Manifest.Passengers;
            for (int i = 0; i < passengers.Length; i++)
                if (Manifest.Matches(passengers[i], _picks)) people.Add(i);
            if (!_reader.IsNaming) people.Sort((a, b) => string.Compare(Strings.Name(passengers[a].Name), Strings.Name(passengers[b].Name), System.StringComparison.CurrentCulture));
            return people;
        }

        /// <summary>
        /// 남은 사람 수를 쓰고, 검색 상태에 맞춰 열 제목과 찾는 중 글을 보인다. 보일 사람이 없으면 명단 자리에 알린다.
        /// searched(추려졌는지)와 _searching을 사용하며, 열 제목과 _count, _searchText, _noResult, 검색 버튼의 글을 바꾼다.
        /// </summary>
        private void WriteSearch(bool searched)
        {
            bool listed = _found.Count > 0 || _searching;
            _nameColumn.text = listed ? Strings.Scene(_nameLabel) : "";
            _ageColumn.text = listed && !_reader.IsNaming ? Strings.Scene(_ageLabel) : "";
            _jobColumn.text = listed ? Strings.Scene(_jobLabel) : "";
            WriteCount(searched ? ResultCount() : Manifest.TotalCount);
            _noResult.text = !searched || listed ? ""
                : IsTooMany ? $"<size=67%>{Strings.Scene(_tooManyText)}</size>" : Strings.Scene(_noResultText);
            _searchButtonText.text = Strings.Scene(_searchLabel);
            _searchText.text = _searching ? Strings.Scene(_searchingText) : "";
        }

        /// <summary>
        /// 조각을 펼쳤으면 단서 화면에 그 조각의 이름과 조사 글을 쓰고, 아니면 비운다. 기억 그림이 있는 조각은 작은 그림도 함께 보인다. 연습용 눈은 조각을 펼치지 않은 동안 단서를 쓴다.
        /// 보이는 눈과 _openFragment, Flags의 이름과 글을 사용하며, _cluesTitle과 _clues의 글, 작은 그림을 바꾼다.
        /// </summary>
        private void WriteClues()
        {
            _picture.Show(_openFragment != NONE ? _reader.SelectedFragments[_openFragment] : "");
            if (_openFragment != NONE)
            {
                string fragment = _reader.SelectedFragments[_openFragment];
                _cluesTitle.text = Flags.TitleOf(fragment) ?? fragment;
                _clues.text = Flags.TextOf(fragment) ?? "";
                return;
            }
            _builder.Clear();
            if (_reader.IsNaming)
                foreach (string clue in _reader.SelectedClues) AppendLine(Strings.Scene(clue) + "\n", false);
            _cluesTitle.text = _reader.IsNaming ? Strings.Scene(_practiceCluesLabel) : "";
            _clues.text = _builder.ToString();
        }

        /// <summary>
        /// 눈 오른쪽 창에 안내와 얻은 조각의 이름을 한 줄씩 쓴다. 마우스로 찾을 수 있게 조각마다 링크로 묶고, 가리키거나 펼친 조각은 밝은 바탕에 검은 글자로 흑백을 뒤집는다.
        /// 보이는 눈의 조각과 _hoveredFragment, _openFragment를 사용하며, _fragmentList의 글과 조각 뒤의 바탕을 바꾼다.
        /// </summary>
        private void WriteFragments()
        {
            _builder.Clear();
            if (_reader.ShowsFragments)
            {
                string[] fragments = _reader.SelectedFragments;
                _builder.Append(Hint(_readHint));
                for (int i = 0; i < fragments.Length; i++)
                {
                    _builder.Append("\n<link=\"").Append(i).Append("\">");
                    AppendLine(Flags.TitleOf(fragments[i]) ?? fragments[i], i == _hoveredFragment || i == _openFragment);
                    _builder.Append("</link>");
                }
            }
            _fragmentList.text = _builder.ToString();
            PlaceMark(_hoverMark, _fragmentList, FragmentLine(_hoveredFragment));
            // 펼친 조각을 가리키면 가리킨 바탕만 보인다.
            PlaceMark(_openMark, _fragmentList, _openFragment == _hoveredFragment ? NONE : FragmentLine(_openFragment));
        }

        /// <summary>
        /// 옅고 작은 안내 글을 만든다.
        /// hint(안내 문구 key)와 _hintInk를 사용하며, 꾸민 글을 반환한다.
        /// </summary>
        private string Hint(string hint) =>
            $"<color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{Strings.Scene(hint)}</color>";

        /// <summary>
        /// 목록의 한 줄을 이어 쓴다.
        /// text와 inverted(밝은 바탕 위에 놓일 줄인지), _invertedInk를 사용하며, _builder에 글을 더한다.
        /// </summary>
        private void AppendLine(string text, bool inverted)
        {
            if (inverted) _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(_invertedInk)).Append('>');
            _builder.Append("· ").Append(text);
            if (inverted) _builder.Append("</color>");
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
        public static string NumberOf(int index) => (index + 1).ToString("00");

        /// <summary>
        /// 명단의 줄 색을 가리킨 줄과 고른 줄에 맞춰 칠한다.
        /// hovered(가리킨 사람의 명단 번호, 없으면 -1)와 _person, _found를 사용하며, 줄 색을 바꾼다.
        /// </summary>
        private void PaintRows(int hovered)
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                int person = i < _found.Count ? _found[i] : NONE;
                bool selected = person != NONE && person == _person;
                _rows[i].Paint(selected ? _selectedBack : person != NONE && person == hovered ? _hoverBack : _idleBack, selected ? _selectedInk : _ink);
            }
        }
    }
}
