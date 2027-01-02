using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>폴더에서 그림을 칸에 끌어 넣어 경찰 자료를 검색하는 컴퓨터 창. 까마귀를 찾을 때는 까마귀 폴더의 단서 그림을 모두 넣고, 찾은 신문 면의 사진들에서 단서와 같은 곳을 모두 누르면 범인이 드러난다. 오늘의 눈으로 찾을 때는 검색 창에 나온 사진을 한 장 고른다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class ArchiveWindow : MonoBehaviour, IDropHandler
    {
        private const int NONE = -1;
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        [Header("현지화 문구")]
        [Tooltip("신문을 넘기는 동안의 안내")]
        [SerializeField] private LocalizedString _textSearching;
        [Tooltip("까마귀를 찾을 때 단서 그림을 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textCluesGuide;
        [Tooltip("단서로 검색해 신문을 넘기는 동안의 안내")]
        [SerializeField] private LocalizedString _textCluesSearching;
        [SerializeField] private LocalizedString _textDone;
        [SerializeField] private LocalizedString _textEyes;
        [Tooltip("까마귀를 찾는 날에 단서 그림을 크게 보는 단추의 글")]
        [SerializeField] private LocalizedString _textClues;
        [Tooltip("까마귀를 찾는 날에 단서 그림을 늘어놓은 칸의 제목")]
        [SerializeField] private LocalizedString _textCluesTitle;
        [SerializeField] private LocalizedString _textArticle;
        [Tooltip("이름이 드러나기 전의 사진 설명")]
        [SerializeField] private LocalizedString _textCaption;
        [Tooltip("이름이 드러난 뒤의 사진 설명")]
        [SerializeField] private LocalizedString _textCaptionFound;

        [Header("오늘의 눈으로 찾는 날의 문구")]
        [Tooltip("사진을 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textOneGuide;
        [Tooltip("찾을 수 없는 사진으로 검색을 마치면 종이에 나오는 글. 눈 주인을 찾는 날에도 쓴다")]
        [SerializeField] private LocalizedString _textOneNone;
        [Tooltip("기사를 찾은 뒤의 안내. {0}에 보는 기사의 순서가, {1}에 기사의 수가 들어간다")]
        [SerializeField] private LocalizedString _textOneFound;

        [Header("눈 주인의 기사를 찾는 날의 문구")]
        [Tooltip("사진을 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textOwnerGuide;
        [Tooltip("신문을 넘기는 동안의 안내. {0}에 찾는 것이 들어간다")]
        [SerializeField] private LocalizedString _textOwnerSearching;
        [Tooltip("넣은 사진을 보이는 칸의 제목")]
        [SerializeField] private LocalizedString _textPhotoTitle;
        [Tooltip("찾는 얼굴을 보이는 칸의 제목")]
        [SerializeField] private LocalizedString _textFaceTitle;

        [Tooltip("현장 보고를 받기 전이라 아직 검색할 수 없을 때의 안내")]
        [SerializeField] private LocalizedString _textOwnerWaiting;

        [Header("검색을 처음 쓰는 날의 문구")]
        [Tooltip("눈 사진 한 장을 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textSiteGuide;
        [Tooltip("몽타주를 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textMontageGuide;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private IdentityWindow _identity;
        // 지금 찾는 자료. 넘겨받기 전에는 오늘 가장 먼저 쓰는 자료를 쓴다.
        private ArchiveCase _case;

        [Header("찾는 얼굴")]
        [SerializeField] private TMP_Text _faceTitle;
        [Tooltip("넣은 사진을 보이는 칸. 오늘의 눈으로 찾는 날에만 보인다")]
        [SerializeField] private GameObject _facePanel;
        [Tooltip("오늘의 눈으로 찾는 날에 몽타주 대신 넣은 사진을 보이는 칸")]
        [SerializeField] private RawImage _face;
        [Tooltip("눈 주인을 찾는 날에 사진에서 찾는 것을 두르는 테두리")]
        [SerializeField] private GameObject _faceFrame;
        [SerializeField] private TMP_Text _status;

        [Header("사진 넣기")]
        [Tooltip("기사를 찾기 전에만 보인다")]
        [SerializeField] private GameObject _picker;
        [Tooltip("그림을 넣는 칸. 까마귀를 찾을 때는 단서마다 하나씩 모두 쓰고, 오늘의 눈으로 찾을 때는 받은 사진을 순서대로 놓는다")]
        [SerializeField] private RectTransform[] _slots = new RectTransform[0];
        [Tooltip("칸에 넣은 그림. 칸의 순서대로 하나씩 쓰고, 칸 밖으로 끌면 빠진다")]
        [SerializeField] private RecordPhoto[] _photos = new RecordPhoto[0];
        [SerializeField] private Button _search;
        [Tooltip("칸에 넣을 수 없는 그림을 놓으면 칸 위에 나오는 X")]
        [SerializeField] private WrongMark _wrong;
        // 칸마다 넣은 그림의 폴더 번호
        private int[] _inserted;
        private bool _started;
        // 검색을 시작할 때 넣은 그림으로 찾을 수 있는 자료가 있었는지
        private bool _findable;
        // 맞는 사람이 없을 때 오는 오세림의 말을 예약했는지
        private bool _noneCalled;

        [Header("까마귀의 단서")]
        [Tooltip("칸에 넣을 단서 그림을 꺼내는 까마귀 폴더")]
        [SerializeField] private EyePhotoWindow _crowFolder;
        [Tooltip("넣은 단서 그림을 늘어놓은 칸. 까마귀를 찾을 때만 보인다")]
        [SerializeField] private CrowSearch _crowSearch;

        [Header("사진을 넣는 창")]
        [Tooltip("같은 날 다음 검색을 시작할 때 되돌릴 창의 자리와 크기. 바탕 화면의 가운데에서 잰 왼쪽 아래 좌표를 쓴다")]
        [SerializeField] private Rect _pickFrame = new Rect(-266f, -276.5f, 628f, 585f);
        [Tooltip("사진을 넣는 창의 자리와 크기를 저장할 이름")]
        [SerializeField] private string _pickName = "경찰 자료 검색 창";

        [Header("검색을 시작한 뒤의 창")]
        [Tooltip("신문과 기사를 놓는 종이. 기사를 찾기 전에는 숨긴다")]
        [SerializeField] private GameObject[] _paper;
        [Tooltip("신문이 넘어가기 시작할 때 바꿀 창의 자리와 크기. 바탕 화면의 가운데에서 잰 왼쪽 아래 좌표를 쓴다")]
        [SerializeField] private Rect _resultFrame = new Rect(-476f, -276.5f, 1048f, 585f);
        [Tooltip("넓어진 창의 자리와 크기를 저장할 이름. 사진을 넣는 창과 따로 저장한다")]
        [SerializeField] private string _resultName = "경찰 자료 검색 결과";

        [Header("넘어가는 신문")]
        [SerializeField] private RawImage _page;
        [Tooltip("차례로 되풀이해 넘기는 신문")]
        [SerializeField] private Texture2D[] _pages = new Texture2D[0];
        [Tooltip("기사에서 멈추기까지 넘기는 신문의 수")]
        [SerializeField, Min(1)] private int _turns = 14;
        [Tooltip("처음과 마지막 신문이 머무는 시간(초). 점점 느려진다")]
        [SerializeField] private Vector2 _turnSeconds = new Vector2(0.07f, 0.34f);

        [Header("찾은 기사")]
        [Tooltip("오늘의 눈으로 찾는 날에 나오는, 눈 주인의 기사가 구석에 작게 실린 신문 면들. 오래된 것부터 넣는다")]
        [SerializeField] private NewsClipping[] _plainArticles = new NewsClipping[0];
        [Tooltip("오늘의 눈으로 찾은 첫 기사의 사진에서 눈 주인의 얼굴을 거울 속 얼굴과 대조하는 부품")]
        [SerializeField] private FaceMatch _faceMatch;
        [Tooltip("눈 주인을 찾는 날에 나오는, 사진 속 문신을 눈 사진과 대조하는 기사")]
        [SerializeField] private TattooMatch _ownerArticle;
        [Tooltip("눈 주인을 찾는 날에 나오는, 눈 주인의 기사와 다른 기사들이 함께 실린 신문 한 면")]
        [SerializeField] private NewsPage _newsPage;
        [Tooltip("눈 주인을 찾는 날에 상관없는 것으로 검색하면 나오는, 눈 주인의 기사가 없는 신문 한 면")]
        [SerializeField] private NewsPage _otherPage;
        [Tooltip("검색을 처음 쓰는 날에 나오는, 시신이 있던 곳의 기사가 실린 신문 한 면")]
        [SerializeField] private NewsPage _sitePage;
        [Tooltip("그 기사의 사진에서 눈에 찍힌 물건을 누르게 하는 부품")]
        [SerializeField] private ArticleMatch _siteMatch;
        [Tooltip("찾을 수 없는 사진으로 검색을 마치면 빈 종이에 나오는 글")]
        [SerializeField] private TMP_Text _none;
        [SerializeField] private Button _previousArticle;
        [SerializeField] private Button _nextArticle;
        [Tooltip("까마귀를 찾는 날에 나오는, 단서가 여러 기사의 사진에 나뉘어 실린 신문 한 면")]
        [SerializeField] private NewsPage _crowPage;
        [Tooltip("그 면의 사진에서 단서와 같은 곳을 누르게 하는 부품")]
        [SerializeField] private ClueMatch _clueMatch;
        [SerializeField] private TMP_Text _caption;
        [Tooltip("이름이 적힌 자리를 가리는 띠")]
        [SerializeField] private GameObject _cover;
        [Tooltip("사진에서 단서를 모두 누르면 나오는 확대한 얼굴")]
        [SerializeField] private GameObject _closeup;

        [Header("눈 사진")]
        [SerializeField] private GameObject _eyePanel;
        [SerializeField] private RawImage _eyePhoto;
        [SerializeField] private TMP_Text _eyeCaption;

        [Header("단추")]
        [SerializeField] private Button _eyes;
        [SerializeField] private TMP_Text _eyesLabel;
        [Tooltip("눈 주인의 기사가 없는 면이나 일치하는 자료가 없다는 글에서 사진을 넣는 창으로 돌아가는 단추")]
        [SerializeField] private Button _retry;

        private int _shot;
        // 넘긴 신문의 수
        private int _turned;
        private float _untilTurn;
        // 보고 있는 기사의 순서
        private int _reading;
        // 오늘의 눈으로 찾은 기사를 마지막까지 넘겨 봤는지
        private bool _readAll;
        private bool _solved;

        private EyePhotoCatalog.Entry[] _eyeShots;
        private int[] _todayPhotos;

        private ArchiveCase Case => _case ? _case : _calendar.Today.NamedByArticle ? _calendar.Today.OwnerSearch : _calendar.Today.Archive;
        private bool ForOwner => Case == _calendar.Today.OwnerSearch;
        /// <summary>시신이 있던 곳의 기사를 찾는지</summary>
        private bool ForSite => Case == _calendar.Today.SiteSearch;
        /// <summary>눈 사진 속 물건과 같은 것을 신문 한 면에서 찾는지</summary>
        private bool ByObject => ForOwner || ForSite;
        /// <summary>그림을 한 칸에만 넣는지</summary>
        private bool Single => Case.OnePhoto || Case.MontageOnly;
        /// <summary>눈 주인을 찾는 날에 아직 현장 보고를 받지 않아 검색할 수 없는지</summary>
        private bool Waiting => ForOwner && !_case;
        /// <summary>한 장만 넣은 사진에서 찾는 것. 정해 둔 것이 없으면 null이다</summary>
        private ArchiveCase.Subject Subject => Case.SubjectOf(_eyeShots[_inserted[0]].Number);
        /// <summary>까마귀가 찍힌 눈 사진과 그 눈이 몇 번째인지를 받은 순서대로 담은 목록</summary>
        internal IReadOnlyList<(int eye, CaseDay.Shot shot)> Evidence =>
            _crowFolder.All.Select(entry => (entry.Eye, entry.Shot)).ToArray();
        /// <summary>현재 검색에 쓰는 눈 사진 또는 주요 단서 목록.</summary>
        private IReadOnlyList<EyePhotoCatalog.Entry> Source => Case.OnePhoto ? _eyeShots : _crowFolder.All;
        /// <summary>까마귀 폴더의 단서 그림으로 찾는지</summary>
        internal bool UsesClues => !Case.OnePhoto;
        /// <summary>그림을 넣고 검색해 신문을 넘기기 시작했는지</summary>
        internal bool Started => _started;
        /// <summary>신문을 모두 넘겼지만 넣은 사진과 일치하는 자료가 없는지</summary>
        private bool Empty => Stopped && !_findable;
        private bool Stopped => _turned >= _turns;
        /// <summary>눈 주인과 상관없는 것으로 검색해 그 기사가 없는 면을 찾았는지</summary>
        private bool Astray => Stopped && ForOwner && _findable && Subject.Unrelated;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();

        void Awake()
        {
            Clear();
            _eyeShots = EyePhotoCatalog.Collect(_calendar.DaysSoFar, false);
            _todayPhotos = Enumerable.Range(0, _eyeShots.Length).Where(i => _eyeShots[i].Day == _calendar.Today).ToArray();
            foreach (RecordPhoto photo in _photos)
            {
                photo.Clicked += Pick;
                photo.Dropped += Move;
            }
            _crowSearch.Picked += ViewClue;
            _clueMatch.Changed += Refresh;
            _clueMatch.Revealed += Reveal;
            _clueMatch.Finished += Finish;
            _search.onClick.AddListener(Search);
            _previousArticle.onClick.AddListener(() => TurnArticle(-1));
            _nextArticle.onClick.AddListener(() => TurnArticle(1));
            _faceMatch.Changed += Refresh;
            foreach (NewsClipping article in _plainArticles) article.Changed += ReadClipping;
            _ownerArticle.Changed += Refresh;
            _newsPage.Changed += Refresh;
            _crowPage.Changed += Refresh;
            _otherPage.Changed += Refresh;
            _retry.onClick.AddListener(Retry);
            _ownerArticle.Finished += _identity.ConfirmByArticle;
            _sitePage.Changed += Refresh;
            _siteMatch.Changed += EndSiteSearch;
            _siteMatch.Finished += _messenger.FinishSiteSearch;
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
        }

        void Update()
        {
            if (!_started || Stopped) return;
            _untilTurn -= Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            if (_untilTurn > 0f) return;
            _turned++;
            _untilTurn = Mathf.Lerp(_turnSeconds.x, _turnSeconds.y, (float)_turned / _turns);
            GameSound.Play(!Stopped ? SoundCue.PhotoTurn : Empty ? SoundCue.LookupFail : SoundCue.LookupDone);
            Refresh();
            if (!Empty || !UsesClues || _noneCalled) return;
            if (Case.MontageOnly) _messenger.FinishFaceSearch(Case);
            else if (Case.NoneLine.IsEmpty) return;
            else _messenger.HintArchive(Case);
            _noneCalled = true;
        }

        /// <summary>기사에서 눈에 찍힌 물건을 찾으면 더 눌러도 틀린 표시가 나오지 않게 하고 창을 갱신한다.</summary>
        private void EndSiteSearch()
        {
            _sitePage.Solved = true;
            Refresh();
        }

        /// <summary>이번에 찾을 자료 archive를 _case에 받는다. 앞의 검색과 다른 자료이면 검색을 처음부터 다시 하게 한다.</summary>
        internal void Prepare(ArchiveCase archive)
        {
            bool same = archive == Case;
            _case = archive;
            if (!same) Restart();
            else if (isActiveAndEnabled) Refresh();
        }

        /// <summary>눈 주인의 기사가 없는 면이나 일치하는 자료가 없다는 글을 닫고 다른 사진을 넣게 한다. 까마귀의 단서는 넣은 그대로 남긴다.</summary>
        private void Retry()
        {
            _otherPage.Close();
            GameSound.Play(SoundCue.PhotoTurn);
            int[] clues = _inserted;
            Restart();
            if (!UsesClues) return;
            _inserted = clues;
            Refresh();
        }

        /// <summary>넣은 그림과 찾은 기사를 비우고 창을 그림 넣는 크기로 되돌린다.</summary>
        private void Restart()
        {
            _started = false;
            Clear();
            _wrong.Hide();
            _shot = 0;
            _turned = 0;
            _untilTurn = 0f;
            _eyePanel.SetActive(false);
            Window.Reshape(_pickFrame, _pickName);
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>모든 칸 _inserted를 비운다.</summary>
        private void Clear() => _inserted = Enumerable.Repeat(NONE, _slots.Length).ToArray();

        /// <summary>번호 clue인 단서 그림을 크게 보인다. 이미 크게 보던 그림이면 기사로 돌아간다. 기사를 찾기 전에는 아무 일도 하지 않는다.</summary>
        private void ViewClue(int clue)
        {
            if (!Stopped) return;
            _eyePanel.SetActive(!_eyePanel.activeSelf || _shot != clue);
            _shot = clue;
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>찾은 기사와 이제까지 받은 눈 사진을 번갈아 보인다.</summary>
        public void ToggleEyes()
        {
            _eyePanel.SetActive(!_eyePanel.activeSelf);
            Refresh();
        }

        /// <summary>다음 눈 사진으로 넘긴다.</summary>
        public void NextEye() => TurnEye(1);

        /// <summary>이전 눈 사진으로 넘긴다.</summary>
        public void PreviousEye() => TurnEye(-1);

        /// <summary>사진에서 단서를 모두 누르면 얼굴과 이름을 드러낸다.</summary>
        private void Reveal()
        {
            // 단서 그림을 크게 보던 중이면 기사로 돌아가 얼굴을 보인다.
            _eyePanel.SetActive(false);
            GameSound.Play(SoundCue.LookupDone);
            Refresh();
        }

        /// <summary>남은 단서까지 그 사람의 기록으로 맞으면 찾은 것으로 남기고 이어지는 대화를 시작한다.</summary>
        private void Finish()
        {
            _solved = true;
            Refresh();
            _messenger.FinishArchive(Case);
        }

        /// <summary>폴더에서 끌어 온 그림을 포인터 data가 놓인 칸에 넣는다. 이번 검색에 쓸 수 없는 그림이면 칸 위에 X만 보이고, 칸이 아닌 곳에 놓으면 아무 일도 하지 않는다.</summary>
        public void OnDrop(PointerEventData data)
        {
            if (_started || data.pointerDrag == null || !data.pointerDrag.TryGetComponent(out EyePhotoFile file)) return;
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            int slot = System.Array.FindIndex(_slots, rect => rect.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint(rect, pixel, data.pressEventCamera));
            if (slot == NONE) return;
            if (Fits(file)) Insert(slot, file.Photo);
            else ShowWrong(slot);
        }

        /// <summary>주요 단서 폴더의 그림 file을 이번 검색에 쓸 수 있는지 반환한다. 몽타주로 찾을 때는 몽타주만, 오늘의 눈 사진으로 찾을 때는 아무 그림도 쓸 수 없다.</summary>
        private bool Fits(EyePhotoFile file) =>
            UsesClues && (!Case.MontageOnly || _crowFolder.All[file.Photo].Shot.Clue.Source == CaseDay.ClueSource.Montage);

        /// <summary>사진 photo를 누르면 오늘의 검색 대상으로 선택하고, 단서 그림이면 주요 단서 폴더에서 크게 보인다.</summary>
        private void Pick(RecordPhoto photo)
        {
            int index = System.Array.IndexOf(_photos, photo);
            if (UsesClues) _crowFolder.Enlarge(_inserted[index]);
            else Insert(0, _todayPhotos[index]);
        }

        /// <summary>칸에서 끌어낸 그림 photo를 놓은 자리의 칸으로 옮기고, 칸 밖이면 뺀다.</summary>
        private void Move(RecordPhoto photo)
        {
            if (!UsesClues)
            {
                Pick(photo);
                return;
            }
            int from = System.Array.IndexOf(_photos, photo);
            int slot = System.Array.FindIndex(_slots, rect => rect.gameObject.activeSelf && photo.IsOver(rect));
            if (slot != NONE)
            {
                Insert(slot, _inserted[from]);
                return;
            }
            _inserted[from] = NONE;
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>폴더의 번호 photo인 그림을 번호 slot인 칸에 넣는다. 이미 다른 칸에 있던 그림이면 두 칸의 그림을 맞바꾼다.</summary>
        private void Insert(int slot, int photo)
        {
            int from = System.Array.IndexOf(_inserted, photo);
            if (from != NONE) _inserted[from] = _inserted[slot];
            _inserted[slot] = photo;
            _wrong.Hide();
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>번호 slot인 칸 위에 X를 잠깐 보인다.</summary>
        private void ShowWrong(int slot)
        {
            // 끌었던 그림은 맨 앞으로 나오므로 X를 다시 그 위에 놓는다.
            _wrong.transform.SetAsLastSibling();
            _wrong.ShowAt(_slots[slot].position);
        }

        /// <summary>넣은 그림 _inserted로 신문을 넘기기 시작한다. 찾을 수 없는 사진이어도 끝까지 넘긴 뒤에야 일치하는 자료가 없다고 알린다.</summary>
        private void Search()
        {
            _started = true;
            // 상처가 그려진 몽타주까지 모아야 까마귀를 찾는다. 몽타주 한 장으로는 찾지 못한다.
            _findable = Case.MontageOnly ? false : UsesClues ? CaseCalendar.WoundFound : Case.Accepts(_eyeShots[_inserted[0]].Number);
            // 신문이 다 보이게 창을 넓히고, 크게 보기는 처음 넣은 그림부터 시작한다.
            Window.Reshape(_resultFrame, _resultName);
            _shot = _inserted[0];
            Refresh();
            GameSound.Play(SoundCue.LookupStart);
        }

        /// <summary>검색 방식에 맞춰 오늘 사진이나 단서 칸을 보이고 사진을 고르거나 단서를 다 채우면 검색을 켠다.</summary>
        private void ShowPicker()
        {
            int used = !UsesClues ? _todayPhotos.Length : Single ? 1 : _slots.Length;
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].gameObject.SetActive(i < used);
                if (!UsesClues)
                {
                    // 현장 보고를 받기 전에는 아직 받지 않은 사진이 있을 수 있어 빈 칸만 보인다.
                    bool shown = i < used && !Waiting;
                    _photos[i].gameObject.SetActive(shown);
                    if (!shown) continue;
                    _photos[i].Show(_eyeShots[_todayPhotos[i]].Shot);
                    _photos[i].Place(_slots[i]);
                    _photos[i].GetComponent<Button>().image.color = _todayPhotos[i] == _inserted[0]
                        ? new Color32(16, 57, 126, 255) : Color.white;
                    continue;
                }
                bool filled = _inserted[i] != NONE;
                _photos[i].gameObject.SetActive(filled);
                if (!filled) continue;
                CaseDay.Shot shot = Source[_inserted[i]].Shot;
                _photos[i].GetComponent<Button>().image.color = Color.white;
                _photos[i].ShowClue(shot);
                _photos[i].Place(_slots[i]);
            }
            _search.interactable = !Waiting && (UsesClues ? _inserted.Take(used).All(photo => photo != NONE) : _inserted[0] != NONE);
        }

        /// <summary>눈 사진을 step만큼 넘기고, 끝을 넘으면 반대쪽 끝으로 잇는다.</summary>
        private void TurnEye(int step)
        {
            _shot = (_shot + step + Source.Count) % Source.Count;
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>찾은 기사가 실린 신문을 step만큼 넘긴다.</summary>
        private void TurnArticle(int step)
        {
            _reading += step;
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>쪽지를 펴거나 닫은 것에 맞춰 창을 갱신한다. 마지막 신문의 쪽지를 처음 펴면 _readAll을 켜고 오세림의 연락을 예약한다.</summary>
        private void ReadClipping()
        {
            bool finished = !_readAll && _reading == _plainArticles.Length - 1 && _plainArticles[_reading].Open;
            _readAll |= finished;
            Refresh();
            if (finished) _messenger.FinishArticle();
        }

        /// <summary>검색과 단서를 맞춘 상태에 맞춰 창의 모든 칸과 안내를 현재 언어로 갱신한다.</summary>
        internal void Refresh()
        {
            bool viewing = _eyePanel.activeSelf;
            ShowFace();
            _picker.SetActive(!_started);
            foreach (GameObject part in _paper) part.SetActive(_started);
            _eyes.gameObject.SetActive(_started);
            _search.gameObject.SetActive(!_started);
            if (!_started) ShowPicker();
            _page.gameObject.SetActive(_started && !Stopped);
            if (!Stopped) _page.texture = _pages[_turned % _pages.Length];
            _crowSearch.Mark(viewing ? _shot : NONE);
            _crowPage.gameObject.SetActive(Stopped && UsesClues && _findable);
            _crowPage.AllowBack(!viewing && !_clueMatch.Busy);
            bool faces = Stopped && Case.OnePhoto && !ByObject && !Empty;
            _none.gameObject.SetActive(Empty);
            _none.text = _textOneNone.GetLocalizedString();
            ShowPlainArticle(faces);
            _newsPage.gameObject.SetActive(Stopped && ForOwner && _findable && !Astray);
            _sitePage.gameObject.SetActive(Stopped && ForSite && _findable);
            _sitePage.AllowBack(!viewing && !_siteMatch.Matched);
            _otherPage.gameObject.SetActive(Astray);
            _otherPage.AllowBack(!viewing);
            _retry.gameObject.SetActive(Astray || (Empty && !Case.MontageOnly));
            _newsPage.AllowBack(!viewing && !_ownerArticle.Started);

            _closeup.SetActive(_clueMatch.Named);
            _cover.SetActive(!_clueMatch.Named);
            _caption.text = (_clueMatch.Named ? _textCaptionFound : _textCaption).GetLocalizedString();

            _faceTitle.text = (!Case.OnePhoto ? _textCluesTitle : ByObject ? _textPhotoTitle : _textFaceTitle).GetLocalizedString();
            _status.text = !_started ? Guide().GetLocalizedString()
                // 결과가 없다는 글은 종이에 크게 나오므로 안내는 비운다.
                : Empty ? ""
                : Single && !_findable ? _textSearching.GetLocalizedString()
                : ForOwner && _ownerArticle.Started ? _ownerArticle.StatusFor(_calendar.Today.Identity)
                : ForSite && _siteMatch.Matched ? _siteMatch.Status()
                : ByObject ? Stopped ? (Astray ? _otherPage : ForSite ? _sitePage : _newsPage).StatusFor(Subject.Name.GetLocalizedString()) : string.Format(_textOwnerSearching.GetLocalizedString(), Subject.Name.GetLocalizedString())
                : faces && (!_faceMatch.Done || !_plainArticles[_reading].Open) ? _faceMatch.Status()
                : faces ? string.Format(_textOneFound.GetLocalizedString(), _reading + 1, _plainArticles.Length)
                : !Stopped ? (Case.OnePhoto ? _textSearching : _textCluesSearching).GetLocalizedString()
                : _solved ? _textDone.GetLocalizedString() : _clueMatch.Status();
            _eyes.interactable = Stopped && !_ownerArticle.Busy && !_faceMatch.Busy;
            _eyesLabel.text = (viewing ? _textArticle : Case.OnePhoto ? _textEyes : _textClues).GetLocalizedString();
            if (viewing) ShowEye();
        }

        /// <summary>그림을 넣기 전에 지금 찾는 자료에 맞는 안내를 반환한다.</summary>
        private LocalizedString Guide() =>
            Case.MontageOnly ? _textMontageGuide : UsesClues ? _textCluesGuide
            : Waiting ? _textOwnerWaiting : ForOwner ? _textOwnerGuide : ForSite ? _textSiteGuide : _textOneGuide;

        /// <summary>까마귀를 찾을 때는 넣은 단서 그림을 늘어놓는다. 몽타주 한 장으로 찾을 때는 그 그림을 보인다. 오늘의 눈으로 찾는 날에는 칸에 넣은 사진을 보이고, 찾을 수 있는 사진으로 검색하면 얼굴이나 찾는 것을 확대한다.</summary>
        private void ShowFace()
        {
            _crowSearch.gameObject.SetActive(!Single);
            _facePanel.SetActive(Single);
            if (!Single) _crowSearch.Show(_inserted, Stopped);
            int photo = Single ? _inserted[0] : NONE;
            _face.gameObject.SetActive(photo != NONE);
            bool found = _started && _findable;
            _faceFrame.SetActive(found && ByObject);
            if (photo == NONE) return;
            CaseDay.Shot shot = Source[photo].Shot;
            if (Case.MontageOnly)
            {
                shot.PrintClue(_face);
                return;
            }
            _face.texture = PicturePrinter.Of(shot.Photo);
            _face.color = found ? Subject?.View ?? Case.FaceView : new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
        }

        /// <summary>shown이 참이면 _reading 순서의 신문 하나만 보이고, 첫 기사에서 얼굴을 대조한 뒤부터 더 넘길 기사가 있는 쪽의 단추만 누를 수 있게 한다.</summary>
        private void ShowPlainArticle(bool shown)
        {
            for (int i = 0; i < _plainArticles.Length; i++)
            {
                _plainArticles[i].Show(shown && i == _reading);
                _plainArticles[i].AllowClose(!_faceMatch.Busy);
            }
            _previousArticle.gameObject.SetActive(shown && _faceMatch.Done);
            _nextArticle.gameObject.SetActive(shown && _faceMatch.Done);
            _previousArticle.interactable = _reading > 0;
            _nextArticle.interactable = _reading < _plainArticles.Length - 1;
        }

        /// <summary>_shot 순서의 눈 사진을 판독 사진과 같은 자리와 배율로 보이고, 사건 번호와 그 눈의 사진 순서를 적는다. 까마귀를 찾을 때는 단서 그림과 그 이름, 뜻을 보인다.</summary>
        private void ShowEye()
        {
            EyePhotoCatalog.Entry entry = Source[_shot];
            if (!Case.OnePhoto)
            {
                entry.Shot.PrintClue(_eyePhoto);
                _eyeCaption.text = entry.Shot.Clue.Describe();
                return;
            }
            entry.Shot.Print(_eyePhoto);
            _eyeCaption.text = $"{entry.Day.Number}   {entry.Number} / {entry.Day.PhotoTotal}";
        }
    }
}
