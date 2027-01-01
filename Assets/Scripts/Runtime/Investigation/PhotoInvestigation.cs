using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사관이 사진과 조사 글을 읽고 컴퓨터가 겹쳐 낸 후보 가운데 수사팀이 수색할 곳을 정한다.</summary>
    public sealed class PhotoInvestigation : MonoBehaviour
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textMapTitle;
        [SerializeField] private LocalizedString _textOpenPhoto;
        [SerializeField] private LocalizedString _textMatchRunning;
        [SerializeField] private LocalizedString _textMatchReady;
        [SerializeField] private LocalizedString _textExpandHint;
        [SerializeField] private LocalizedString _textCandidates;
        [SerializeField] private LocalizedString _textMatching;
        [SerializeField] private LocalizedString _textRemaining;
        [SerializeField] private LocalizedString _textNotSearched;
        [SerializeField] private LocalizedString _textTeamCounts;
        [SerializeField] private LocalizedString _textCounts;
        [SerializeField] private LocalizedString _textUndecided;
        [SerializeField] private LocalizedString _textDispatched;
        [Tooltip("받은 사진이 없는 눈에서 옵토그래퍼로 가는 단추")]
        [SerializeField] private LocalizedString _textStart;
        [SerializeField] private LocalizedString _textNextGroup;
        [SerializeField] private LocalizedString _textSearch;
        [SerializeField] private LocalizedString _textMapCompare;
        [SerializeField] private LocalizedString _textSendTeam;
        [SerializeField] private LocalizedString _textChooseCandidate;
        [Tooltip("이 눈의 사진은 다 받았지만 함께 쓰는 지도에 다른 눈의 사진이 더 필요할 때의 안내")]
        [SerializeField] private LocalizedString _textNeedOther;
        [Tooltip("위와 같은 때에 다른 눈의 옵토그래퍼로 가는 단추")]
        [SerializeField] private LocalizedString _textNeedOtherAction;
        [Tooltip("지도로 넘어가기 전에 키를 잴 사진이 남았을 때의 안내")]
        [SerializeField] private LocalizedString _textNeedHeight;
        [Tooltip("위와 같은 때에 그 사진을 크게 여는 단추")]
        [SerializeField] private LocalizedString _textMeasure;
        [Tooltip("까마귀가 찍힌 사진에서 단서를 아직 찾지 않았을 때의 안내")]
        [SerializeField] private LocalizedString _textNeedClue;
        [Tooltip("위와 같은 때에 그 사진을 크게 여는 단추")]
        [SerializeField] private LocalizedString _textFindClue;

        [Header("지도 대조")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private EvidenceRoute _route;
        [SerializeField] private GameObject _workspace;
        [SerializeField] private MapCandidates _candidates;
        [SerializeField] private GameObject _preview;
        [SerializeField] private TMP_Text _mapHint;
        [Tooltip("시신을 찾은 구역의 범례")]
        [SerializeField] private GameObject _siteLegend;
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private Button _confirm;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _notes;
        [SerializeField] private TMP_Text _area;

        [Header("조사 글")]
        [SerializeField] private TMP_Text _survey;
        [SerializeField] private TMP_Text _recordTitle;
        [SerializeField] private TMP_Text _page;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private Button _mapLink;
        [SerializeField] private Button _advance;
        [SerializeField] private TMP_Text _advanceLabel;
        [SerializeField] private Button _zoom;
        [SerializeField] private Button _zoomClose;
        [SerializeField] private RawImage _enlarged;
        [Tooltip("확대 사진 위에서 사람의 키를 재는 화면")]
        [SerializeField] private HeightRuler _ruler;
        [Tooltip("확대 사진 위에서 까마귀의 단서를 찾는 화면")]
        [SerializeField] private ClueFinder _finder;

        private readonly List<int> _received = new();
        private int _selectedPhoto = -1;
        private bool _choosing;
        private bool _openingClue;
        private string _shown;
        private CaseDay _comparedDay;
        private int _index;
        private System.Action _onRetryPick;

        private int PerGroup => _reader.Day.PhotosPerGroup;
        private int PhotoCount => _reader.Day.PhotoTotal;
        // 사진을 다 받고 판독을 끝냈으면 수사팀이 출동한 뒤라 고른 후보를 바꾸지 못한다.
        private bool Locked => _reader.SiteFound || (AllReceived && !_reader.Reading);
        private bool UsesMap => _reader.Today.UsesMap;
        internal Button Advance => _advance;
        internal bool AllReceived => _reader.PhotoCount >= PhotoCount;
        /// <summary>지도에 필요한 사진을 모두 받았는지. 지도를 함께 쓰는 날에는 모든 눈의 사진이 있어야 하고, 지도를 쓰지 않는 날에는 늘 거짓이다</summary>
        internal bool MapReady => UsesMap && MapReceived >= MapPhotoCount;
        /// <summary>한 지도에 겹치는 사진 수</summary>
        internal int MapPhotoCount => SumMap(day => day.PhotoTotal);
        // 받은 사진 수를 사건 시계에서도 읽게 공개
        internal int MapReceived => SumMap(day => Mathf.Min(_reader.PhotosOf(day), day.PhotoTotal));
        private bool CanShowCandidates => _candidates.HasResult && !Searching && MapReady && !_reader.SiteFound;
        private bool CanSearch => MapReady && !_candidates.HasResult && !Searching && !_reader.SiteFound && (Mapping || _reader.Reading);
        /// <summary>지금 보는 눈에서 키를 잴 사람이 찍힌 사진의 번호. 없으면 음수다</summary>
        private int FigurePhoto => System.Array.FindIndex(_reader.Day.Frames.SelectMany(frame => frame.Photos).ToArray(), shot => shot.Figure.Exists);
        /// <summary>지도에 대조하기 전에 키를 재야 하는지</summary>
        private bool NeedsHeight => CanSearch && FigurePhoto >= 0 && !_reader.HasMeasured(_reader.Day);
        /// <summary>받은 사진에서 까마귀의 단서를 먼저 찾아야 하는 눈. 지도에 대조하기 직전에는 함께 쓰는 다른 눈도 살피고, 없으면 null이다</summary>
        private CaseDay ClueDay => ClueWaits(_reader.Day) ? _reader.Day
            : CanSearch ? Enumerable.Range(0, _reader.CaseCount).Select(_reader.CaseAt).FirstOrDefault(ClueWaits) : null;
        /// <summary>확대 사진에서 까마귀의 단서를 찾는 중인지</summary>
        internal bool FindingClue => _finder.isActiveAndEnabled;
        /// <summary>이 눈의 사진은 모두 대조했지만 함께 쓰는 지도에 다른 눈의 사진이 더 필요한지</summary>
        internal bool NeedsOther => UsesMap && _reader.Reading && AllReceived && !MapReady && !_candidates.Searching && !ClueDay;
        internal int Received => Mathf.Min(_reader.PhotoCount, PhotoCount);
        internal string District => _candidates.Block;
        private string Facility => _reader.MapCase.Identity.FacilityAt(_reader.SiteFound ? _reader.Site : District).GetLocalizedString();
        internal bool Searching => _candidates.Searching;
        internal bool Mapping => _workspace.activeSelf;
        internal int Slot => _route.CurrentSlot;

        void Awake()
        {
            _previous.onClick.AddListener(() => Turn(-1));
            _next.onClick.AddListener(() => Turn(1));
            _mapLink.onClick.AddListener(ToggleMap);
            _zoom.onClick.AddListener(Enlarge);
            _zoomClose.onClick.AddListener(() => _enlarged.gameObject.SetActive(false));
            _candidates.Changed += CandidateChanged;
            Loc.LanguageChanged += Refresh;
        }

        /// <summary>현재 원본의 판독 재질과 표시 영역을 확대 사진에 적용하고 확대 화면을 연다. 키를 잴 사람이 찍힌 사진이면 재는 선을, 까마귀의 단서를 찾지 않은 사진이면 찾는 화면을 함께 보인다.</summary>
        private void Enlarge()
        {
            RawImage photo = _route.PhotoArea.GetComponent<RawImage>();
            _enlarged.material = photo.material;
            _enlarged.texture = photo.texture;
            _enlarged.color = photo.color;
            CaseDay owner = _comparedDay ?? _reader.Day;
            CaseDay.Shot shot = ShotAt(owner, _index * owner.PhotosPerGroup + _route.CurrentSlot);
            _finder.Show(shot, shot == owner.CrowShot && ClueWaits(owner), () => FinishClue(owner));
            _enlarged.gameObject.SetActive(true);
            _ruler.Show(shot.Figure, _reader.HasMeasured(owner), FinishHeight);
            _reader.RefreshPhotoActions();
        }

        /// <summary>눈 day의 사진에서 눌러 찾을 단서가 있고, 그 사진을 받았지만 아직 찾지 않았으면 참을 반환한다.</summary>
        private bool ClueWaits(CaseDay day) =>
            day.CrowShot?.Clue.Source == CaseDay.ClueSource.Photo && !_reader.HasClue(day) && CrowPhoto(day) < _reader.PhotosOf(day);

        /// <summary>눈 day에서 까마귀가 찍힌 사진을 받는 순서를 반환한다.</summary>
        private static int CrowPhoto(CaseDay day) => System.Array.IndexOf(day.Frames.SelectMany(frame => frame.Photos).ToArray(), day.CrowShot);

        /// <summary>눈 day로 바꾸고 까마귀가 찍힌 사진을 크게 열어 단서를 찾게 예약한다. 눈을 바꿀 수 없으면 그대로 둔다.</summary>
        private void OpenClue(CaseDay day)
        {
            // 이미 찾는 중이면 처음부터 다시 찾게 하지 않는다.
            if (FindingClue) return;
            int index = Enumerable.Range(0, _reader.CaseCount).First(i => _reader.CaseAt(i) == day);
            // 눈을 바꾸면 사진이 다음 프레임에 나오므로 그때 연다.
            _openingClue = _reader.ChooseCase(index);
        }

        /// <summary>눈 day의 단서를 얻은 것으로 남기고 확대한 사진을 닫은 뒤 진행 단추를 갱신한다.</summary>
        private void FinishClue(CaseDay day)
        {
            _reader.KeepClue(day, _finder.Place);
            Refresh();
        }

        /// <summary>키를 잴 사진을 찾아 크게 연다.</summary>
        private void OpenHeight()
        {
            // 이미 재는 중이면 맞춰 둔 선을 되돌리지 않는다.
            if (_ruler.isActiveAndEnabled) return;
            SelectSite(FigurePhoto);
            Enlarge();
        }

        /// <summary>키를 잰 것과 까마귀의 단서를 남기고, 확대한 사진은 열어 둔 채 조사 글과 진행 단추를 갱신한다.</summary>
        private void FinishHeight()
        {
            _reader.MarkMeasured();
            _reader.KeepClue(_reader.Day, _enlarged.transform.position);
            Refresh();
            _enlarged.gameObject.SetActive(true);
        }

        /// <summary>direction 방향으로 현재 묶음에서 받은 사진을 순환하고 설명을 갱신한다.</summary>
        private void Turn(int direction)
        {
            if (_index < 0 || _comparedDay != null) return;
            int count = ReceivedIn(_index);
            if (count < 2) return;
            _route.SelectPhoto((_route.CurrentSlot + direction + count) % count);
            GameSound.Play(SoundCue.PhotoTurn);
        }

        void Update()
        {
            if (_openingClue && _index >= 0)
            {
                _openingClue = false;
                SelectSite(CrowPhoto(_reader.Day));
                Enlarge();
            }
            if (!_candidates.Searching)
            {
                if (_reader.MapVisible && _reader.PhotoInView) _candidates.AdvancePreview(Time.unscaledDeltaTime);
                return;
            }
            int photo = _candidates.Photo;
            // 장소 대조가 끝나 결과가 뜨는 소리를 낸다.
            if (_candidates.Advance(Time.unscaledDeltaTime)) GameSound.Play(SoundCue.LookupDone);
            // 대조하는 사진이 다음 장으로 넘어가는 소리를 낸다.
            if (_candidates.Photo >= 0 && _candidates.Photo != photo) GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        void OnDestroy()
        {
            _candidates.Changed -= CandidateChanged;
            Loc.LanguageChanged -= Refresh;
        }

        /// <summary>지금 지도를 함께 쓰는 사건마다 measure로 센 값을 더해 반환한다.</summary>
        private int SumMap(System.Func<CaseDay, int> measure)
        {
            if (!_reader.SharedMap) return measure(_reader.Day);
            int sum = 0;
            for (int i = 0; i < _reader.CaseCount; i++) sum += measure(_reader.CaseAt(i));
            return sum;
        }

        /// <summary>지도에 겹치는 순서 index의 사진이 속한 사건을 반환하고, 그 사건 안에서의 사진 번호를 local에 담는다.</summary>
        private CaseDay MapDayOf(int index, out int local)
        {
            local = index;
            if (!_reader.SharedMap) return _reader.Day;
            int turn = 0;
            while (local >= _reader.CaseAt(turn).PhotoTotal) local -= _reader.CaseAt(turn++).PhotoTotal;
            return _reader.CaseAt(turn);
        }

        /// <summary>공유 지도 순서로 수신한 사진 번호를 모으고 현재 원본에 대응하는 번호를 기억한다.</summary>
        private void CollectReceived()
        {
            _received.Clear();
            _selectedPhoto = -1;
            int total = MapPhotoCount;
            int current = _index * PerGroup + _route.CurrentSlot;
            for (int i = 0; i < total; i++)
            {
                CaseDay day = MapDayOf(i, out int local);
                if (local >= _reader.PhotosOf(day)) continue;
                _received.Add(i);
                if (day == _reader.Day && local == current) _selectedPhoto = i;
            }
        }

        /// <summary>기록 flag와 처음 표시한 사진을 기준으로 조사 글과 지도 보기 상태를 맞춘다.</summary>
        internal void ShowGroup(string flag)
        {
            _shown = flag;
            _index = _route.PhotoIndex(_shown);
            SetMap(_shown != null && (_index < 0 || Mapping || _candidates.HasResult));
        }

        /// <summary>현재 눈에서 선택했던 사진 번호 slot을 사진 창에 복원한다.</summary>
        internal void Restore(int slot) => _route.Restore(slot);

        /// <summary>바꾼 눈의 사진과 지도로 화면을 비워 다시 준비한다.</summary>
        internal void ShowCase()
        {
            _summary.text = "";
            _route.ShowCase();
        }

        /// <summary>수색 결과가 나왔을 때 열려 있는 사진 창의 지도와 사진 도구를 결과에 맞춘다.</summary>
        internal void Reload() => SetMap(Mapping);

        /// <summary>사진 묶음 group에서 지금까지 받은 사진 수를 반환한다.</summary>
        internal int ReceivedIn(int group) => Mathf.Clamp(_reader.PhotoCount - group * PerGroup, 0, PerGroup);

        /// <summary>사진의 지도 링크나 미리보기를 누르면 선택을 보존한 채 지도와 후보 목록을 연다. 단서를 찾거나 키를 잴 사진이 남았으면 그 사진을 먼저 연다.</summary>
        public void ToggleMap()
        {
            if (ClueDay is CaseDay clue)
            {
                OpenClue(clue);
                return;
            }
            if (NeedsHeight)
            {
                OpenHeight();
                return;
            }
            if (CanSearch)
            {
                CollectReceived();
                _candidates.Search(_received);
                if (_candidates.Photo >= 0) GameSound.Play(SoundCue.PhotoTurn);
            }
            _reader.OpenSearchWindows();
            SetMap(true);
        }

        /// <summary>open에 따라 지도 창에 후보 대조 지도 또는 미리보기 지도를 표시한다. 지도를 쓰지 않는 날에는 둘 다 숨긴다.</summary>
        internal void SetMap(bool open)
        {
            _workspace.SetActive(UsesMap && open && _reader.FileCount > 0);
            _preview.SetActive(UsesMap && !open && _reader.FileCount > 0);
            Refresh();
        }

        /// <summary>번호 index의 피해자가 현재 창에서 보거나 지도에 대조하는 사진의 주인이면 참을 반환한다.</summary>
        internal bool ShowsCase(int index) => _reader.CaseAt(index) == (_comparedDay ?? _reader.Day);

        /// <summary>현재 보거나 대조하는 사진에 맞춰 사건 번호, 원본, 페이지와 조사 글을 갱신한다.</summary>
        private void ShowSurvey()
        {
            int photo = _index * PerGroup + _route.CurrentSlot;
            _comparedDay = Mapping && _index >= 0 && _candidates.Photo >= 0 ? MapDayOf(_candidates.Photo, out photo) : null;
            CaseDay owner = _comparedDay ?? _reader.Day;
            _reader.RefreshTitle(owner);
            _title.text = _reader.SharedMap && _index >= 0 ? owner.Victim : Flags.TitleOf(_shown);
            if (_comparedDay != null) _route.Follow(owner, photo);
            else _route.Unfollow();
            _enlarged.gameObject.SetActive(false);
            int count = _comparedDay == null ? ReceivedIn(_index) : owner.PhotosPerGroup;
            bool canTurn = _index >= 0 && count > 1 && _comparedDay == null;
            _previous.interactable = _next.interactable = canTurn;
            _page.text = _index < 0 ? "" : $"{photo % owner.PhotosPerGroup + 1} / {count}";
            _mapHint.text = MapHint();
            if (_index < 0)
            {
                _recordTitle.text = _title.text;
                _survey.text = _textOpenPhoto.GetLocalizedString();
            }
            else
            {
                CaseDay.Shot shot = ShotAt(owner, photo);
                _recordTitle.text = shot.ReportTitle.IsEmpty ? _title.text : shot.ReportTitle.GetLocalizedString();
                _survey.text = (shot.ReportBody.IsEmpty ? shot.Survey : shot.ReportBody).GetLocalizedString();
                if (shot.Figure.Exists && _reader.HasMeasured(owner)) _survey.text += "\n\n" + shot.Figure.Result.GetLocalizedString();
            }
        }

        /// <summary>검색 중이면 지금 칠하는 범위의 근거를, 아니면 검색 단계와 지도 보기에 맞는 안내를 반환한다.</summary>
        private string MapHint()
        {
            if (!UsesMap) return "";
            if (_candidates.Searching)
                return _candidates.Photo >= 0 ? ShotAt(MapDayOf(_candidates.Photo, out int photo), photo).Range.GetLocalizedString() : _textMatchRunning.GetLocalizedString();
            if (ClueDay) return _textNeedClue.GetLocalizedString();
            if (NeedsHeight) return _textNeedHeight.GetLocalizedString();
            if (CanSearch) return string.Format(_textMatchReady.GetLocalizedString(), MapPhotoCount);
            if (AllReceived && !MapReady) return _textNeedOther.GetLocalizedString();
            if (_candidates.HasResult && MapReady && !_reader.SiteFound) return _textCandidates.GetLocalizedString();
            if (!Mapping) return _textExpandHint.GetLocalizedString();
            return (_reader.SiteFound ? _textMapTitle : _textMatching).GetLocalizedString();
        }

        /// <summary>사건 day에서 받은 순서 index의 사진을 반환한다.</summary>
        private static CaseDay.Shot ShotAt(CaseDay day, int index) => day.Frames[index / day.PhotosPerGroup].Photos[index % day.PhotosPerGroup];

        /// <summary>받은 순서 index의 사진에 붙은 조사 글을 반환한다.</summary>
        internal string SurveyOf(int index) => ShotAt(_reader.Day, index).Survey.GetLocalizedString();

        /// <summary>새로 받은 사진이 사진 창에서 숫자로부터 생겨나는 중인지</summary>
        internal bool PhotoForming => _route.Forming;

        /// <summary>받은 순서 index의 사진을 떠올릴 때 차례로 볼 곳을 반환한다.</summary>
        internal CaseDay.Look[] LooksOf(int index) => ShotAt(_reader.Day, index).Looks;

        /// <summary>받은 순서 index의 사진을 다른 창의 사진 칸 target에 넣는다.</summary>
        internal void Project(RawImage target, int index) => _route.Project(target, index);

        /// <summary>번호 index에 해당하는 사진을 원래 묶음에서 연다.</summary>
        public void SelectSite(int index)
        {
            _reader.OpenPhotoRecord();
            SetMap(false);
            _route.OpenPhoto(index / PerGroup, index % PerGroup);
        }

        /// <summary>단서를 찾거나 키를 잴 사진이 남았으면 그 사진을 열고, 대조하지 않은 사진이 있으면 큰 지도에서 후보 검색을 시작한다. 사진을 다 받기 전에는 다음 판으로 진행하고, 지도에 필요한 사진을 모두 대조한 뒤 후보를 골라야 파견을 허용한다. 지도를 쓰지 않는 날에는 사진을 다 받으면 창을 닫게 한다.</summary>
        internal bool CanContinue()
        {
            if (_candidates.Searching) return false;
            if (_reader.SiteFound) return true;
            if (_index < 0 && !ClueDay) return !_reader.Reading;
            if (ClueDay || CanSearch)
            {
                ToggleMap();
                return false;
            }
            if (!UsesMap || !_reader.Reading || !AllReceived) return true;
            if (!Mapping)
            {
                ToggleMap();
                return false;
            }
            return _candidates.Picked;
        }

        /// <summary>고른 후보의 구역이 block이면 참을 반환한다.</summary>
        internal bool Covers(string block) => District == block;

        /// <summary>헛걸음한 후보를 다시 고르지 못하게 한다.</summary>
        internal void MarkSearched() => _candidates.MarkSearched();

        /// <summary>선택을 풀고 다음 후보를 고르면 실행할 onPick을 설정한다. restart가 참이면 수색한 기록도 지운다.</summary>
        internal void ClearPick(bool restart, System.Action onPick = null)
        {
            _candidates.Clear(restart);
            _onRetryPick = onPick;
        }

        /// <summary>시설 기록이나 핀에서 선택이 바뀌면 대기 중인 재수색 답장을 한 번만 보내고 화면을 갱신한다.</summary>
        private void CandidateChanged()
        {
            System.Action onPick = _onRetryPick;
            _onRetryPick = null;
            onPick?.Invoke();
            Refresh();
        }

        /// <summary>받은 사진과 고른 후보로 화면의 칸과 안내, 진행 단추를 갱신한다.</summary>
        internal void Refresh()
        {
            RefreshSearch();
            _reader.ShowMapHint(Searching ? _mapHint.text : null);
            _confirm.targetGraphic.enabled = !_choosing;
            _reader.RefreshPhotoActions();
        }

        /// <summary>지도 창이 숨겨지면 사진 아래에 복원 링크를 보이고, 후보 목록에서 파견하거나 단서를 찾는 동안에는 진행 단추를 숨긴다.</summary>
        internal void ShowActions(bool mapVisible, bool candidatesVisible)
        {
            _mapLink.gameObject.SetActive(UsesMap && !mapVisible && !CanSearch);
            if (_mapLink.gameObject.activeSelf) ((TMP_Text)_mapLink.targetGraphic).text = _reader.MapTitle;

            _advance.gameObject.SetActive(!_choosing && !FindingClue && !(candidatesVisible && _candidates.Picked && _reader.Reading));
            if (!_advance.gameObject.activeSelf) return;
            _advance.interactable = _confirm.interactable;
            _advanceLabel.text = _reader.ActionText;
        }

        /// <summary>현재 기록과 검색 진행에 맞춰 지도와 후보 목록, 진행 문구를 갱신한다.</summary>
        private void RefreshSearch()
        {
            bool listed = !string.IsNullOrEmpty(_shown) && _index >= 0 && CanShowCandidates;
            if (!Searching) CollectReceived();
            _reader.ShowCandidates(listed);
            if (UsesMap) _candidates.Show(listed, !Locked, _reader.SiteFound ? _reader.Site : null, _received, _selectedPhoto);
            _siteLegend.SetActive(_reader.SiteFound && !_reader.MapCase.KnownSite);
            _choosing = false;
            _confirm.interactable = true;
            if (string.IsNullOrEmpty(_shown))
            {
                _comparedDay = null;
                _summary.text = _notes.text = _area.text = _mapHint.text = "";
                _enlarged.gameObject.SetActive(false);
                _reader.RefreshTitle(_reader.Day);
                if (_reader.HasPlates) _reader.ShowAction(_textStart);
                else _reader.RestoreAction();
                return;
            }
            ShowSurvey();
            string remaining = _candidates.HasResult ? string.Format(_textRemaining.GetLocalizedString(), _candidates.Count) : _textNotSearched.GetLocalizedString();
            LocalizedString status = _reader.SiteFound ? _textTeamCounts : _textCounts;
            _summary.text = !UsesMap ? "" : string.Format(status.GetLocalizedString(), MapReceived, MapPhotoCount,
                remaining, _candidates.Picked ? Facility : "", _reader.AttemptsLeft);
            _notes.text = listed || Searching ? "" : Flags.TextOf(_shown);
            _area.text = UsesMap ? remaining : "";
            if (_reader.SiteFound)
            {
                _notes.text = string.Format((_reader.MapCase.KnownSite ? _reader.MapCase.KnownSiteNote : _textDispatched).GetLocalizedString(), Facility);
                _reader.RestoreAction();
            }
            else if (_candidates.Searching)
            {
                _confirm.interactable = false;
                _reader.ShowSearch(_candidates.Progress);
            }
            else if (ClueDay) _reader.ShowAction(_textFindClue);
            else if (NeedsHeight) _reader.ShowAction(_textMeasure);
            else if (CanSearch) _reader.ShowAction(_reader.MapVisible ? _textSearch : _textMapCompare);
            else if (_reader.HasPlates || (_reader.Reading && !AllReceived)) _reader.ShowAction(_textNextGroup);
            else if (!UsesMap || !_reader.Reading) _reader.RestoreAction();
            else if (NeedsOther) _reader.ShowAction(_textNeedOtherAction);
            else if (!Mapping) _reader.ShowAction(_textMapCompare);
            else
            {
                _choosing = !_candidates.Picked;
                _confirm.interactable = !_choosing;
                _reader.ShowAction(_candidates.Picked ? _textSendTeam : _textChooseCandidate);
            }
        }
    }
}
