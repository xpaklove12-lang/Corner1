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
    /// 판독기의 눈 아래에 늘 보이는 단서 화면과, 손잡이를 누르면 기계 뒤에서 미끄러져 나오는 명단 창.
    /// 명단을 꺼내면 시선이 그쪽으로 옮겨 간다. 검색 버튼을 누르면 모은 단서가 하나씩 빛 가루가 되어 명단으로 날아가고, 닿을 때마다 명단이 빠르게 바뀌며 줄다가 추려진 사람만 남는다.
    /// 보고 온 눈은 오른쪽 창에 얻은 조각의 이름이 나오고, 누르면 단서 화면이 그 조각의 조사 글로 바뀐다. 다시 누르면 단서 목록으로 돌아온다.
    /// 추려진 사람을 고르면 주인 칸에 그 이름이 옅게 보이고, 입력 버튼을 누르면 맞는지 판정해 승인이나 거부를 알린다. 맞은 이름만 주인으로 적힌다.
    /// 후보가 없는 눈은 검색이 끝나면 명단이 비고, 해당하는 사람이 없다는 글만 깜빡이며 남은 채 화면이 암전된다.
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
        [Tooltip("눈 오른쪽 창에 얻은 조각의 이름을 보이는 글")]
        [SerializeField] private TMP_Text _fragmentList;
        [Tooltip("가리킨 조각 뒤에 까는 밝은 바탕. 글보다 뒤에 그려야 한다")]
        [SerializeField] private Image _hoverMark;
        [Tooltip("조사 글을 펼친 조각 뒤에 까는 바탕")]
        [SerializeField] private Image _openMark;
        [Tooltip("검색에 들어가기 직전에 빛나는 단서 뒤에 까는 바탕")]
        [SerializeField] private Image _glowMark;
        [Tooltip("밝은 바탕이 글자보다 바깥으로 나오는 여백 (가로, 세로)")]
        [SerializeField] private Vector2 _markPadding = new Vector2(8f, 3f);
        [Tooltip("주인 칸의 글")]
        [SerializeField] private TMP_Text _ownerText;
        [Tooltip("고른 사람을 주인으로 적는 입력 버튼의 바탕")]
        [SerializeField] private Image _enterBack;
        [Tooltip("입력 버튼의 글")]
        [SerializeField] private TMP_Text _enterText;

        [Header("탑승 명단")]
        [Tooltip("남은 사람 수. 전체 인원에서 시작해 검색에 단서가 들어갈 때마다 줄어든다")]
        [SerializeField] private TMP_Text _count;
        [Tooltip("검색하는 동안 방금 들어간 단서를 보이는 글")]
        [SerializeField] private TMP_Text _searchText;
        [Tooltip("검색 버튼의 바탕. 미로를 보고 왔고 아직 검색하지 않은 눈에서만 보인다")]
        [SerializeField] private Image _searchBack;
        [Tooltip("검색 버튼의 글")]
        [SerializeField] private TMP_Text _searchButtonText;
        [Tooltip("단서에서 나와 명단으로 날아가는 빛 가루")]
        [SerializeField] private LightDustGraphic _dust;
        [Tooltip("빛 가루가 닿을 때 번쩍이는 명단 바탕. 가루는 이 그림의 가운데로 모인다")]
        [SerializeField] private Image _flash;
        [Tooltip("명단의 줄. 추려진 사람이 줄보다 많으면 줄 수까지만 보인다")]
        [SerializeField] private EyeReaderRow[] _rows = new EyeReaderRow[0];
        [Tooltip("검색이 끝났는데 남은 사람이 없을 때 빈 명단에 나오는 글")]
        [SerializeField] private TMP_Text _noResult;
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
        [Tooltip("조각 목록 위에 두어, 조각을 누르면 조사 글을 볼 수 있다고 알리는 글")]
        [SerializeField, SceneText] private string _readHint;
        [Tooltip("조각 이름 옆에 붙여, 누르면 단서 목록으로 돌아간다고 알리는 글")]
        [SerializeField, SceneText] private string _returnHint;
        [SerializeField, SceneText] private string _ownerLabel;
        [SerializeField, SceneText] private string _enterLabel;
        [SerializeField, SceneText] private string _rosterLabel;
        [SerializeField, SceneText] private string _rosterHandleLabel;
        [SerializeField, SceneText] private string _nameLabel;
        [SerializeField, SceneText] private string _ageLabel;
        [SerializeField, SceneText] private string _jobLabel;
        [SerializeField, SceneText] private string _cabinLabel;
        [SerializeField, SceneText] private string _noteLabel;
        [Tooltip("남은 사람 수. {count}가 수로 바뀐다")]
        [SerializeField, SceneText] private string _countLabel;
        [Tooltip("검색에 쓴 단서 옆에 붙는, 그 단서로 줄어든 사람 수. {from}과 {to}가 수로 바뀐다")]
        [SerializeField, SceneText] private string _narrowedLabel;
        [Tooltip("검색 버튼의 글")]
        [SerializeField, SceneText] private string _searchLabel;
        [Tooltip("검색하는 동안 들어가는 단서 위에 보이는 글")]
        [SerializeField, SceneText] private string _searchingText;
        [Tooltip("검색이 끝났는데 명단에 남은 사람이 없을 때의 글")]
        [SerializeField, SceneText] private string _noResultText;
        [Tooltip("입력한 이름이 맞았을 때 이름 줄과 주인 칸에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _approvedText;
        [Tooltip("입력한 이름이 틀렸을 때 이름 줄과 주인 칸에 잠깐 나오는 글")]
        [SerializeField, SceneText] private string _deniedText;

        [Header("검색")]
        [Tooltip("단서가 빛나기 시작해 가루로 부서지기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _glowSeconds = 0.2f;
        [Tooltip("가루가 닿았을 때 명단이 번쩍이는 세기")]
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = 0.35f;
        [Tooltip("번쩍임이 가라앉는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flashSeconds = 0.3f;
        [Tooltip("단서 하나가 들어가며 사람 수가 줄어드는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _narrowSeconds = 0.4f;
        [Tooltip("마지막 단서가 들어가고 사람 수가 확정되어 후보가 나오기까지 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _searchSeconds = 1.4f;
        [Tooltip("줄어드는 동안 숫자가 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _countInterval = 0.04f;
        [Tooltip("줄어드는 동안 숫자가 위아래로 튀는 정도. 0이면 튀지 않고 줄어들기만 한다")]
        [SerializeField, Range(0f, 1f)] private float _countJitter = 0.35f;
        [Tooltip("검색하는 동안 명단의 사람들이 바뀌는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _shuffleInterval = 0.05f;
        [Tooltip("마지막 단서가 들어간 뒤 명단이 멈추기 직전의 간격(초). 클수록 끝에서 느려진다")]
        [SerializeField, Min(0.01f)] private float _shuffleEndInterval = 0.3f;

        [Header("해당 없음")]
        [Tooltip("글 뒤의 화면을 모두 가리는 검은 그림. 판독기의 어떤 그림보다 앞, 해당 없음 글보다 뒤에 그려야 한다")]
        [SerializeField] private SpriteRenderer _blackout;
        [Tooltip("글이 켜졌다 꺼지기를 한 번 하는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _blinkSeconds = 1f;
        [Tooltip("깜빡이는 한 번 가운데 글이 켜져 있는 비율")]
        [SerializeField, Range(0f, 1f)] private float _blinkOn = 0.6f;
        [Tooltip("글이 나온 뒤 화면이 어두워지기 시작할 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _blackoutDelay = 3f;
        [Tooltip("화면과 글이 함께 다 어두워지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _blackoutSeconds = 2.5f;

        [Header("색")]
        [SerializeField] private Color _ink = new Color(0.86f, 0.89f, 0.9f);
        [SerializeField] private Color _selectedInk = Color.white;
        [SerializeField] private Color _idleBack = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color _hoverBack = new Color(1f, 1f, 1f, 0.07f);
        [SerializeField] private Color _selectedBack = new Color(1f, 1f, 1f, 0.2f);
        [Tooltip("밝은 바탕을 깔아 흑백을 뒤집은 줄의 글자색")]
        [SerializeField] private Color _invertedInk = new Color(0.04f, 0.04f, 0.04f);
        [Tooltip("검색하는 동안, 가루가 되어 명단으로 들어간 단서의 글자색. 검색이 끝나면 원래 색으로 돌아온다")]
        [SerializeField] private Color _clueUsedInk = new Color(0.86f, 0.89f, 0.9f, 0.25f);
        [Tooltip("누를 수 있을 때의 입력 버튼과 검색 버튼 바탕")]
        [SerializeField] private Color _enterReadyBack = new Color(1f, 1f, 1f, 0.22f);
        [Tooltip("누를 수 있는 입력 버튼과 검색 버튼을 가리켰을 때의 바탕")]
        [SerializeField] private Color _enterHoverBack = new Color(1f, 1f, 1f, 0.42f);
        [Tooltip("미로를 아직 보지 않았거나 고른 사람이 없어 누를 수 없을 때의 입력 버튼 바탕")]
        [SerializeField] private Color _enterIdleBack = new Color(1f, 1f, 1f, 0.05f);
        [Tooltip("누를 수 없을 때 입력 버튼 글의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _enterIdleAlpha = 0.3f;
        [Tooltip("아직 적지 않고 고르기만 한 이름의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _previewAlpha = 0.45f;

        [Tooltip("조각 목록 위와 조각 이름 옆 안내 글, 단서 옆 사람 수의 색")]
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
        // 검색에 들어가는 중인 단서 번호. 검색하는 중이 아니면 -1이다.
        private int _step = NONE;
        // 검색하는 동안 줄마다 보일 사람을 뽑는 명단 번호들
        private int[] _deck = new int[0];
        private float _shuffleTimer;
        // 들어가는 중인 단서가 빛나기 시작한 뒤의 시간, 가루로 부서졌는지, 가루가 명단에 다 닿았는지
        private float _travelTime;
        private bool _burst;
        private bool _landed;
        // 사람 수가 줄어들기 시작한 값과 멈출 값
        private float _countFrom;
        private float _countTo;
        // 줄어들기가 진행된 정도. 1이면 멈춰 있다.
        private float _countTime = 1f;
        private float _countTimer;
        private float _countDuration = 1f;
        private int _person = NONE;
        private int _shownEye = NONE;
        // 마우스로 누를 수 있는 입력 버튼을 가리키고 있는지
        private bool _enterHovered;
        // 마우스로 검색 버튼을 가리키고 있는지
        private bool _searchHovered;
        // 이름 줄에 승인이나 거부 글이 나와 있는지와 그 글
        private bool _verdictShown;
        private string _verdict = "";
        // 해당 없음 글이 나온 뒤의 시간과 화면이 어두워지기 시작했는지
        private float _noResultTime;
        private bool _darkening;

        /// <summary>입력 버튼을 눌러 이름을 판정받을 수 있는지. 보이는 눈의 미로를 끝까지 보고 왔고, 아직 주인을 맞히지 않았고, 명단에서 사람을 골랐을 때다. 판정을 알리는 동안에는 거짓이다</summary>
        private bool CanWrite => _reader.SelectedSeen && _person != NONE && !_reader.SelectedApproved && !_reader.ShowsVerdict;

        /// <summary>검색 버튼을 누를 수 있는지. 미로를 보고 왔고 아직 검색하지 않은 눈일 때다</summary>
        private bool CanSearch => _reader.SelectedSeen && !EyeReaderProgress.IsSearched(_reader.Selected);

        /// <summary>보이는 눈의 검색이 끝나 사람이 추려졌는지</summary>
        private bool IsNarrowed => _reader.SelectedSeen && _step == NONE && EyeReaderProgress.IsSearched(_reader.Selected);

        /// <summary>마지막 단서가 들어가는 중인지</summary>
        private bool IsLastStep => _step == _reader.SelectedClues.Length - 1;

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            _deck = new int[_manifest.Passengers.Length];
            for (int i = 0; i < _deck.Length; i++) _deck[i] = i;
            _dust.enabled = false;
            PaintFlash(0f);
            Refresh();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            bool usable = _reader.CanBrowse;
            bool roster = _rosterPanel.IsOpen;
            _rosterPanel.SetAvailable(usable || _reader.IsLocked);
            // 동료가 와 있는 동안 명단을 넣어, 새 눈을 볼 때 저절로 튀어나오지 않게 한다.
            if (_reader.IsHeld) _rosterPanel.SetOpen(false);
            _reader.SetRosterView(roster);

            _enterHovered = false;
            _searchHovered = false;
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
        }

        void LateUpdate()
        {
            // 눈을 고르거나 보고 돌아온 결과가 같은 프레임에 화면에 나오도록 판독기가 움직인 뒤에 쓴다.
            if (ShownKey() != _shownEye)
            {
                // 다른 눈에서 고른 사람이 이 눈의 주인 칸에 보이지 않게 한다.
                _person = NONE;
                _hoveredFragment = NONE;
                _openFragment = NONE;
                // 검색하던 눈을 넘기면 연출을 끝낸다. 돌아오면 추려진 결과가 바로 보인다.
                EndSteps();
                Refresh();
            }
            // 눈이 바뀌었으면 위에서 검색을 끝낸 뒤라, 다른 눈의 단서로 이어지지 않는다.
            TickSearch(Time.deltaTime);
            if (_reader.IsLocked && IsNarrowed) TickNoResult(Time.deltaTime);
            if (_verdictShown != _reader.ShowsVerdict) WriteNameLine();
            PaintOwner();
            Color searchBack = _searchHovered ? _enterHoverBack : _enterReadyBack;
            if (_searchBack.color != searchBack) _searchBack.color = searchBack;
        }

        /// <summary>
        /// 조각 목록과 조사 글, 명단 손잡이, 명단의 줄, 검색 버튼, 입력 버튼을 마우스로 가리키고 누르는 것을 읽는다.
        /// 마우스 입력과 카메라를 사용하며, 창의 열림, 펼친 조사 글, 검색 시작, 고른 사람과 이름 판정, 줄과 손잡이 색을 바꾼다.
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
            for (int i = 0; rosterShown && i < _rows.Length && i < _found.Count; i++)
                if (Hits(_rows[i].Area, ray)) hovered = _found[i];

            HoverFragment(FragmentAt(frame));
            bool onOpenText = _openFragment != NONE && (Hits(_clues.rectTransform, ray) || Hits(_cluesTitle.rectTransform, ray));

            bool onRosterHandle = Hits(_rosterPanel.Handle, ray);
            _rosterPanel.PaintHandle(onRosterHandle);
            _enterHovered = rosterShown && CanWrite && Hits(_enterBack.rectTransform, ray);
            _searchHovered = rosterShown && CanSearch && Hits(_searchBack.rectTransform, ray);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (onRosterHandle) _rosterPanel.SetOpen(!rosterShown);
                else if (hovered != NONE && hovered != _person) SelectPerson(hovered);
                else if (_enterHovered) SubmitOwner();
                else if (_searchHovered) BeginSearch();
                else if (onOpenText) OpenFragment(NONE);
                else if (_hoveredFragment != NONE) OpenFragment(_hoveredFragment == _openFragment ? NONE : _hoveredFragment);
            }
            PaintRows(hovered);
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
        /// 마우스가 가리킨 조각을 조각 목록에서 찾는다. 검색하는 중이면 찾지 않는다.
        /// frame(화면 안의 마우스 자리, 0~1)과 조각 목록 글, 카메라를 사용하며, 조각 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int FragmentAt(Vector2 frame)
        {
            if (!_reader.ShowsFragments || _step != NONE) return NONE;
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
        /// 보이는 눈의 검색을 시작한다. 도중에 눈을 넘기거나 물러나도 결과가 남도록 검색했다고 먼저 기억한다. 후보가 없는 눈이면 암전될 때까지 입력을 막고 안내 글을 숨긴다.
        /// 보이는 눈을 사용하며, 검색한 눈 기억을 바꾸고 조사 글을 접은 뒤 첫 단서를 넣는다.
        /// </summary>
        private void BeginSearch()
        {
            EyeReaderProgress.MarkSearched(_reader.Selected);
            _shuffleTimer = 0f;
            _openFragment = NONE;
            if (_reader.SelectedCandidates.Length == 0)
            {
                _reader.Lock();
                _flow.GuidesHidden = true;
            }
            Insert(0);
        }

        /// <summary>
        /// 단서 하나를 명단으로 보내기 시작한다. 사람 수는 가루가 닿은 뒤에 줄어든다.
        /// clue(단서 번호)를 사용하며, _step, 가루가 날아가는 상태, 사람 수가 줄어드는 상태, 화면 글을 바꾼다.
        /// </summary>
        private void Insert(int clue)
        {
            _step = clue;
            _travelTime = 0f;
            _burst = false;
            _landed = false;
            _countFrom = RemainingCount(clue);
            _countTo = RemainingCount(clue + 1);
            _countTime = 0f;
            _countTimer = 0f;
            _countDuration = IsLastStep ? _searchSeconds : _narrowSeconds;
            Refresh();
        }

        /// <summary>
        /// 검색 연출을 끝낸 상태로 둔다.
        /// 입력값은 없으며, _step과 _countTime, 빛 가루의 보이는지를 바꾼다.
        /// </summary>
        private void EndSteps()
        {
            _step = NONE;
            _countTime = 1f;
            _dust.enabled = false;
        }

        /// <summary>
        /// 단서를 빛나게 했다가 가루로 부수어 명단으로 날리고, 다 닿으면 명단을 번쩍이며 줄이기 시작한다.
        /// dt와 _glowSeconds, 단서 글의 자리, 명단 바탕의 자리를 사용하며, _travelTime, _burst, _landed, 빛 가루, 번쩍임, 단서와 검색 글을 바꾼다.
        /// </summary>
        private void TickTravel(float dt)
        {
            _travelTime += dt;
            if (_travelTime < _glowSeconds) return;
            if (!_burst)
            {
                _dust.Begin(LineArea(_clues, _step, _dust.rectTransform));
                _burst = true;
                WriteClues();
            }
            float t = _travelTime - _glowSeconds;
            RectTransform list = _flash.rectTransform;
            _dust.Place(t, _dust.rectTransform.InverseTransformPoint(list.TransformPoint(list.rect.center)));
            if (t < _dust.Duration) return;
            _landed = true;
            _dust.enabled = false;
            _shuffleTimer = 0f;
            PaintFlash(_flashAlpha);
            WriteSearchText();
            GameSound.Play(SoundCue.Select);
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
        /// 검색을 한 프레임 진행한다. 단서의 가루가 명단에 닿은 뒤에만 사람 수와 명단을 빠르게 바꾸며 줄이고, 다 줄면 다음 단서를 보내거나 후보를 보인다. 명단을 닫으면 바로 결과로 넘어간다.
        /// dt와 _countDuration, 검색 설정을 사용하며, _countTime, _step, 사람 수와 단서 글, 명단의 줄과 번쩍임을 바꾼다.
        /// </summary>
        private void TickSearch(float dt)
        {
            if (_flash.color.a > 0f) PaintFlash(Mathf.MoveTowards(_flash.color.a, 0f, _flashAlpha * dt / _flashSeconds));
            if (_step == NONE) return;
            if (!_rosterPanel.IsOpen)
            {
                EndSteps();
                Refresh();
                return;
            }
            if (!_landed)
            {
                TickTravel(dt);
                return;
            }
            _countTime = Mathf.MoveTowards(_countTime, 1f, dt / _countDuration);
            if (_countTime >= 1f)
            {
                if (!IsLastStep)
                {
                    Insert(_step + 1);
                    return;
                }
                EndSteps();
                Refresh();
                GameSound.Play(_found.Count > 0 ? SoundCue.RecordReturn : SoundCue.OrbWrong);
                return;
            }
            ShuffleRows(dt);
            _countTimer += dt;
            if (_countTimer < _countInterval) return;
            _countTimer = 0f;
            // 끝에 가까울수록 덜 튀게 해 한 값으로 모이는 것처럼 보이게 한다.
            float jitter = 1f + UnityEngine.Random.Range(-_countJitter, _countJitter) * (1f - _countTime);
            WriteCount(Mathf.Clamp(CountNow() * jitter, _countTo, _countFrom));
        }

        /// <summary>
        /// 해당 없음 글을 깜빡이고, 정한 시간이 지나면 화면과 글을 함께 어둡게 하며 방의 소리를 줄인다.
        /// dt와 깜빡임, 암전 설정을 사용하며, _noResultTime, _darkening, 글이 보이는지, 글과 _blackout의 투명도를 바꾼다.
        /// </summary>
        private void TickNoResult(float dt)
        {
            _noResultTime += dt;
            _noResult.enabled = Mathf.Repeat(_noResultTime, _blinkSeconds) < _blinkSeconds * _blinkOn;
            if (_noResultTime < _blackoutDelay) return;
            if (!_darkening)
            {
                _darkening = true;
                GameSound.StopLoop(SoundLoop.RoomEngine, _blackoutSeconds);
                GameSound.StopLoop(SoundLoop.RoomAir, _blackoutSeconds);
            }
            Color color = _blackout.color;
            color.a = Mathf.SmoothStep(0f, 1f, (_noResultTime - _blackoutDelay) / _blackoutSeconds);
            _blackout.color = color;
            // 글은 검은 그림보다 앞에 그려지므로 따로 옅게 한다.
            _noResult.alpha = 1f - color.a;
        }

        /// <summary>
        /// 명단의 줄을 아무 사람으로나 빠르게 바꾼다. 마지막 단서가 들어가면 점점 느려지며 줄이 후보 수까지 줄어든다.
        /// dt와 _countTime, 줄이 바뀌는 간격, _deck을 사용하며, _shuffleTimer와 _deck의 순서, 줄의 내용을 바꾼다.
        /// </summary>
        private void ShuffleRows(float dt)
        {
            float last = IsLastStep ? _countTime : 0f;
            _shuffleTimer -= dt;
            if (_shuffleTimer > 0f) return;
            _shuffleTimer = Mathf.Lerp(_shuffleInterval, _shuffleEndInterval, last * last);

            int full = Mathf.Min(_rows.Length, _deck.Length);
            int shown = Mathf.RoundToInt(Mathf.Lerp(full, Mathf.Min(full, _reader.SelectedCandidates.Length), last));
            PassengerManifest.Passenger[] passengers = _manifest.Passengers;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (i >= shown)
                {
                    _rows[i].Show(null, "");
                    continue;
                }
                // 아직 뽑지 않은 사람 가운데서 골라 한 화면에 같은 사람이 두 번 나오지 않게 한다.
                int pick = UnityEngine.Random.Range(i, _deck.Length);
                (_deck[i], _deck[pick]) = (_deck[pick], _deck[i]);
                _rows[i].Show(passengers[_deck[i]], "");
            }
        }

        /// <summary>
        /// 지금 순간의 사람 수를 구한다. 큰 수도 작은 수도 고르게 줄어 보이도록 비율로 줄인다.
        /// _countFrom, _countTo, _countTime을 사용하며, 검색하는 중이 아니면 전체 인원이나 후보 수를 반환한다.
        /// </summary>
        private float CountNow() =>
            _step == NONE ? RemainingCount(IsNarrowed ? _reader.SelectedClues.Length : 0) : _countFrom * Mathf.Pow(Mathf.Max(1f, _countTo) / _countFrom, _countTime);

        /// <summary>
        /// 단서를 그만큼 넣었을 때 남는 사람 수를 구한다. 전체 인원에서 시작해 단서를 모두 넣으면 후보 수가 된다. 후보가 없는 눈은 마지막 단서에서 0명이 된다.
        /// inserted(넣은 단서 수)와 명단의 전체 인원, 눈의 후보 수를 사용하며, 사람 수를 반환한다.
        /// </summary>
        private float RemainingCount(int inserted)
        {
            if (inserted == 0) return _manifest.TotalCount;
            if (inserted >= _reader.SelectedClues.Length) return _reader.SelectedCandidates.Length;
            int last = Mathf.Max(1, _reader.SelectedCandidates.Length);
            // 눈마다 중간 수가 똑같이 나오지 않게 조금씩 어긋나게 한다. 같은 눈에서는 늘 같은 수다.
            float offset = Mathf.Repeat((_reader.Selected * 7 + inserted * 3 + 1) * 0.618f, 1f) - 0.5f;
            float progress = (inserted + offset * 0.5f) / _reader.SelectedClues.Length;
            return Mathf.Round(_manifest.TotalCount * Mathf.Pow((float)last / _manifest.TotalCount, progress));
        }

        /// <summary>
        /// 사람 수 글을 쓴다.
        /// count를 사용하며, _count의 글을 바꾼다.
        /// </summary>
        private void WriteCount(float count) =>
            _count.text = Strings.Fill(Strings.Scene(_countLabel), "count", Mathf.RoundToInt(count).ToString());

        /// <summary>
        /// 조사 글을 펼쳤거나 명단을 꺼냈을 때 물러나기 입력을 하면 판독기에서 물러나는 대신 조사 글, 명단 순으로 닫는다.
        /// 물러나기 입력을 사용하며, 펼친 조사 글과 명단의 열림, 판독기의 물러나기 처리 여부를 바꾼다.
        /// </summary>
        private void ReadBack()
        {
            if ((_openFragment == NONE && !_rosterPanel.IsOpen) || !EyeReader.BackPressed()) return;
            if (_openFragment != NONE) OpenFragment(NONE);
            else _rosterPanel.SetOpen(false);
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
        /// 고른 사람을 보이는 눈의 주인으로 입력해 판정받는다. 틀리면 고른 사람을 풀어 다시 고르게 한다.
        /// _person과 _manifest를 사용하며, 적은 주인 이름, _person, 화면 글을 바꾼다.
        /// </summary>
        private void SubmitOwner()
        {
            bool approved = _reader.SubmitOwner(_manifest.Passengers[_person].Name);
            if (!approved) _person = NONE;
            GameSound.Play(approved ? SoundCue.RecordSave : SoundCue.OrbWrong);
            Refresh();
        }

        /// <summary>
        /// 단서 화면 맨 위의 이름 줄을 쓴다. 판정을 알리는 동안에는 이름 대신 승인이나 거부 글을 쓴다.
        /// 보이는 눈과 적은 이름, 판정을 사용하며, _nameLine의 글과 _verdictShown, _verdict를 바꾼다.
        /// </summary>
        private void WriteNameLine()
        {
            _verdictShown = _reader.ShowsVerdict;
            bool approved = _reader.SelectedApproved;
            _verdict = _verdictShown
                ? $"<color=#{ColorUtility.ToHtmlStringRGBA(approved ? _approvedInk : _deniedInk)}>{Strings.Scene(approved ? _approvedText : _deniedText)}</color>"
                : "";
            string shownName = approved ? Strings.Name(EyeReaderProgress.OwnerOf(_reader.Selected)) : Strings.Scene(_unknownName);
            _nameLine.text = _verdictShown ? _verdict
                : _reader.HasEye ? Strings.Fill(Strings.Scene(_nameLineLabel), "name", shownName) : "";
        }

        /// <summary>
        /// 화면의 모든 글을 보이는 눈과 고른 사람에 맞춰 현재 언어로 다시 쓴다.
        /// 판독기의 보이는 눈과 단서, 검색 상태, 명단, 적은 이름을 사용하며, 화면 글과 _shownEye, _found를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            int eye = _reader.Selected;
            _shownEye = ShownKey();
            WriteNameLine();
            WriteClues();
            WriteFragments();
            _ownerTitle.text = $"{NumberOf(eye)}  {Strings.Scene(_ownerLabel)}";
            _enterText.text = Strings.Scene(_enterLabel);
            _rosterHandleText.text = Strings.Scene(_rosterHandleLabel);
            _rosterTitle.text = Strings.Scene(_rosterLabel);
            PassengerManifest.Passenger[] passengers = _manifest.Passengers;
            bool searched = FindPeople();
            WriteSearch(searched);
            // 검색하는 동안의 줄은 ShuffleRows가 바꾼다.
            for (int i = 0; _step == NONE && i < _rows.Length; i++)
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
            _detail.text = $"{Strings.Name(person.Name)}\n<size=80%>{Strings.Scene(_noteLabel)}  {Strings.Scene(person.Note)}</size>";
        }

        /// <summary>
        /// 단서 화면의 내용이 바뀌었는지 견줄 값을 만든다.
        /// 보이는 눈과 그 눈을 보고 왔는지, 눈이 들어와 있는지를 사용하며, 값을 반환한다.
        /// </summary>
        private int ShownKey() => !_reader.HasEye ? NONE - 1 : _reader.Selected * 2 + (_reader.SelectedSeen ? 1 : 0);

        /// <summary>
        /// 보이는 눈의 검색이 끝났으면 명단에서 그 눈의 후보만 추린다.
        /// 검색 상태와 눈의 후보 이름, _manifest를 사용하며, _found를 바꾸고 추렸으면 true를 반환한다.
        /// </summary>
        private bool FindPeople()
        {
            _found.Clear();
            if (!IsNarrowed) return false;
            PassengerManifest.Passenger[] passengers = _manifest.Passengers;
            for (int i = 0; i < passengers.Length; i++)
                if (Array.IndexOf(_reader.SelectedCandidates, passengers[i].Name) >= 0) _found.Add(i);
            return true;
        }

        /// <summary>
        /// 남은 사람 수를 쓰고, 검색 상태에 맞춰 열 제목과 검색 버튼, 들어가는 단서를 보인다. 추렸는데 남은 사람이 없으면 없다고 알린다. 아직 보고 오지 않은 눈이면 목록 자리를 비운다.
        /// searched(추려졌는지)와 _step을 사용하며, 열 제목과 _count, _searchText, _noResult의 글, 검색 버튼의 표시 여부를 바꾼다.
        /// </summary>
        private void WriteSearch(bool searched)
        {
            bool listed = searched || _step != NONE;
            _nameColumn.text = listed ? Strings.Scene(_nameLabel) : "";
            _ageColumn.text = listed ? Strings.Scene(_ageLabel) : "";
            _jobColumn.text = listed ? Strings.Scene(_jobLabel) : "";
            _cabinColumn.text = listed ? Strings.Scene(_cabinLabel) : "";
            WriteCount(CountNow());
            _noResult.text = searched && _found.Count == 0 ? Strings.Scene(_noResultText) : "";
            _searchButtonText.text = Strings.Scene(_searchLabel);
            if (_searchBack.gameObject.activeSelf != CanSearch) _searchBack.gameObject.SetActive(CanSearch);
            WriteSearchText();
        }

        /// <summary>
        /// 검색하는 동안 몇 번째 단서인지와 명단에 닿은 그 단서를 쓴다. 검색하는 중이 아니면 비운다.
        /// _step, _landed와 보이는 눈의 단서를 사용하며, _searchText의 글을 바꾼다.
        /// </summary>
        private void WriteSearchText()
        {
            string[] clues = _reader.SelectedClues;
            _searchText.text = _step == NONE ? ""
                : $"{Strings.Scene(_searchingText)}  {_step + 1}/{clues.Length}\n{(_landed ? Strings.Scene(clues[_step]) : "")}";
        }

        /// <summary>
        /// 단서 화면에 모은 단서를 쓴다. 조각을 펼쳤으면 대신 그 조각의 이름과 조사 글을 쓴다.
        /// 보이는 눈과 _openFragment, Flags의 이름과 글을 사용하며, _cluesTitle과 _clues의 글, 빛나는 단서의 바탕을 바꾼다.
        /// </summary>
        private void WriteClues()
        {
            if (_openFragment != NONE)
            {
                string fragment = _reader.SelectedFragments[_openFragment];
                _cluesTitle.text = $"{Flags.TitleOf(fragment) ?? fragment}  {Hint(_returnHint)}";
                _clues.text = Flags.TextOf(fragment) ?? "";
                PlaceMark(_glowMark, _clues, NONE);
                return;
            }
            _cluesTitle.text = _reader.HasEye ? Strings.Scene(_cluesLabel) : "";
            _clues.text = _reader.HasEye && _reader.SelectedSeen ? ClueList() : "";
            PlaceMark(_glowMark, _clues, _step != NONE && !_burst ? _step : NONE);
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
            $"<size=75%><color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{Strings.Scene(hint)}</color></size>";

        /// <summary>
        /// 보이는 눈의 단서를 한 줄씩 이어 쓴다. 검색하는 동안 빛나는 단서는 흑백을 뒤집고, 가루가 되어 들어간 단서는 옅게 구분하고, 검색에 쓴 단서 옆에는 그 단서로 줄어든 사람 수를 붙인다.
        /// 판독기의 단서 문구와 _step, _burst, 검색 결과를 사용하며, 이어 쓴 글을 반환한다.
        /// </summary>
        private string ClueList()
        {
            _builder.Clear();
            string[] clues = _reader.SelectedClues;
            bool narrowed = IsNarrowed;
            for (int i = 0; i < clues.Length; i++)
            {
                if (i > 0) _builder.Append('\n');
                bool used = i < _step || (i == _step && _burst);
                if (used) _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(_clueUsedInk)).Append('>');
                AppendLine(Strings.Scene(clues[i]), i == _step && !_burst);
                if (used) _builder.Append("</color>");
                if (narrowed || i < _step) _builder.Append("  ").Append(NarrowedBy(i));
            }
            return _builder.ToString();
        }

        /// <summary>
        /// 단서 하나로 줄어든 사람 수를 옅은 글로 만든다.
        /// clue(단서 번호)와 _narrowedLabel, _hintInk를 사용하며, 꾸민 글을 반환한다.
        /// </summary>
        private string NarrowedBy(int clue)
        {
            string text = Strings.Fill(Strings.Scene(_narrowedLabel), "from", RemainingCount(clue).ToString("0"));
            text = Strings.Fill(text, "to", RemainingCount(clue + 1).ToString("0"));
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(_hintInk)}>{text}</color>";
        }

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
        private static string NumberOf(int index) => (index + 1).ToString("00");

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

        /// <summary>
        /// 주인 칸에 적은 이름을 보인다. 판정을 알리는 동안에는 승인이나 거부 글을, 명단에서 사람을 골라 두었으면 그 이름을 옅게 보이고, 누를 수 있는지에 맞춰 입력 버튼을 칠한다.
        /// 보이는 눈, 고른 사람, _verdict, _enterHovered를 사용하며, 주인 칸의 글과 진하기, 입력 버튼의 바탕색과 글의 진하기를 바꾼다.
        /// </summary>
        private void PaintOwner()
        {
            bool preview = CanWrite;
            Color back = !preview ? _enterIdleBack : _enterHovered ? _enterHoverBack : _enterReadyBack;
            if (_enterBack.color != back) _enterBack.color = back;
            float ink = preview ? 1f : _enterIdleAlpha;
            if (_enterText.alpha != ink) _enterText.alpha = ink;
            string text = _verdictShown ? _verdict
                : Strings.Name(preview ? _manifest.Passengers[_person].Name : EyeReaderProgress.OwnerOf(_reader.Selected));
            if (_ownerText.text != text) _ownerText.text = text;
            float alpha = preview ? _previewAlpha : 1f;
            if (_ownerText.alpha != alpha) _ownerText.alpha = alpha;
        }
    }
}
