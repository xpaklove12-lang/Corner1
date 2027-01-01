using System.Collections.Generic;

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

        private readonly List<int> _received = new();
        private int _selectedPhoto = -1;
        private bool _choosing;
        private string _shown;
        private CaseDay _comparedDay;
        private bool _readingEarlier;
        private readonly LocalizedString _backToPhotos = new("Desktop", "scene.screen.Photos");
        private readonly LocalizedString _oldPlan = new("Investigation", "foundation.campus.oldPlan");
        private readonly LocalizedString _currentPlan = new("Investigation", "foundation.campus.currentPlan");
        private int _index;
        private System.Action _onRetryPick;

        [Header("관제실의 마지막 사진")]
        private readonly LocalizedString _revisitedFeed = new("Game", "foundation.photo.revisit");
        private bool _showingFeed;
        private bool _sawFeed;
        private bool _feedChanged;
        private System.DateTime _feedTime;

        private int PerGroup => _reader.Day.PhotosPerGroup;
        private int PhotoCount => _reader.Day.PhotoTotal;
        // 사진을 다 받고 판독을 끝냈으면 수사팀이 출동한 뒤라 고른 후보를 바꾸지 못한다.
        private bool Locked => _reader.SiteFound || (AllReceived && !_reader.Reading);
        internal Button Advance => _advance;
        internal bool AllReceived => _reader.PhotoCount >= PhotoCount;
        /// <summary>지도에 필요한 사진을 모두 받았는지. 지도를 함께 쓰는 날에는 모든 눈의 사진이 있어야 한다</summary>
        internal bool MapReady => MapReceived >= MapPhotoCount;
        /// <summary>한 지도에 겹치는 사진 수</summary>
        internal int MapPhotoCount => SumMap(day => day.PhotoTotal);
        // 받은 사진 수를 사건 시계에서도 읽게 공개
        internal int MapReceived => SumMap(day => Mathf.Min(_reader.PhotosOf(day), day.PhotoTotal));
        private bool CanShowCandidates => !_reader.SiteFound && (_reader.MapCase.Identity.IsFacility
            ? !_candidates.Overview : _candidates.HasResult && !Searching && MapReady);
        private bool CanSearch => !_reader.MapCase.Identity.IsFacility && MapReady && !_candidates.HasResult &&
            !Searching && !_reader.SiteFound && (Mapping || _reader.Reading);
        /// <summary>이 눈의 사진은 모두 대조했지만 함께 쓰는 지도에 다른 눈의 사진이 더 필요한지</summary>
        internal bool NeedsOther => _reader.Reading && AllReceived && !MapReady && !_candidates.Searching;
        internal int Received => Mathf.Min(_reader.PhotoCount, PhotoCount);
        internal string District => _candidates.Block;
        private bool CanComparePlans => _index >= 0 && AllReceived && !Locked && _reader.MapCase.Identity.HasOldPlan;
        private string Facility => (_reader.SiteFound ? _reader.MapCase.Identity.SiteName : FacilityIn(District).Key).GetLocalizedString();
        internal bool Searching => _candidates.Searching;
        internal bool Mapping => _workspace.activeSelf;
        internal int Slot => _route.CurrentSlot;

        void Awake()
        {
            _previous.onClick.AddListener(() => Turn(-1));
            _next.onClick.AddListener(() => Turn(1));
            _mapLink.onClick.AddListener(OpenReference);
            _zoom.onClick.AddListener(Enlarge);
            _zoomClose.onClick.AddListener(() => _enlarged.gameObject.SetActive(false));
            _candidates.Changed += CandidateChanged;
            _candidates.ViewChanged += Refresh;
            Loc.LanguageChanged += Refresh;
        }

        /// <summary>현재 원본의 판독 재질과 표시 영역을 확대 사진에 적용하고 확대 화면을 연다.</summary>
        private void Enlarge()
        {
            RawImage photo = _route.PhotoArea.GetComponent<RawImage>();
            _enlarged.material = photo.material;
            _enlarged.texture = photo.texture;
            _enlarged.color = photo.color;
            _enlarged.gameObject.SetActive(true);
        }

        /// <summary>direction 방향으로 현재 묶음에서 받은 사진을 순환하고 설명을 갱신한다.</summary>
        internal void Turn(int direction)
        {
            if (_index < 0 || _comparedDay != null) return;
            if (_readingEarlier)
            {
                OpenReference();
                return;
            }
            int count = ReceivedIn(_index);
            if (count < 2) return;
            _route.SelectPhoto((_route.CurrentSlot + direction + count) % count);
            GameSound.Play(SoundCue.PhotoTurn);
        }

        void Update()
        {
            TrackFeed();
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

        void OnDisable()
        {
            if (_sawFeed) _feedChanged = true;
        }

        /// <summary>관제실의 마지막 사진을 실제로 본 뒤 다른 사진으로 넘기거나 창을 닫으면 재열람 시각을 단말에 맞춘다.</summary>
        private void TrackFeed()
        {
            if (!_showingFeed || !_survey.isActiveAndEnabled)
            {
                if (_sawFeed) _feedChanged = true;
                return;
            }
            if (!_reader.PhotoInView || _reader.ShowingGlimpse) return;
            _sawFeed = true;
            if (_feedChanged && _feedTime != _reader.ClockOf(_reader.Day)) ShowChangedFeed(_reader.Day);
        }

        /// <summary>관제실 사건 day의 현재 단말 시각과 사고 당시의 증거를 사진 조사 글에 함께 표시한다.</summary>
        private void ShowChangedFeed(CaseDay day)
        {
            _feedTime = _reader.ClockOf(day);
            _survey.text = day.Text(_revisitedFeed, _feedTime);
        }

        void OnDestroy()
        {
            _candidates.Changed -= CandidateChanged;
            _candidates.ViewChanged -= Refresh;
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
            _readingEarlier = false;
            _shown = flag;
            _index = _route.PhotoIndex(_shown);
            SetMap(_shown != null && (_index < 0 || Mapping || _candidates.HasResult || _reader.MapCase.Identity.IsFacility));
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

        /// <summary>지도를 다시 열거나 사건의 참고 자료에 따라 도면을 바꾸거나 사고 전 기억을 전환한다.</summary>
        private void OpenReference()
        {
            if (!_readingEarlier && !_reader.MapVisible)
            {
                ToggleMap();
                return;
            }
            if (CanComparePlans)
            {
                _candidates.TogglePlan();
                GameSound.Play(SoundCue.PhotoTurn);
                return;
            }
            if (_reader.Day.EarlierPhoto?.Photo == null) return;
            _readingEarlier = !_readingEarlier;
            _enlarged.gameObject.SetActive(false);
            Refresh();
            GameSound.Play(SoundCue.PhotoTurn);
        }

        /// <summary>사진의 지도 링크나 미리보기를 누르면 선택을 보존한 채 지도와 후보 목록을 연다.</summary>
        public void ToggleMap()
        {
            if (CanSearch)
            {
                CollectReceived();
                _candidates.Search(_received);
                if (_candidates.Photo >= 0) GameSound.Play(SoundCue.PhotoTurn);
            }
            _reader.OpenSearchWindows();
            SetMap(true);
        }

        /// <summary>open에 따라 지도 창에 후보 대조 지도 또는 미리보기 지도를 표시한다.</summary>
        internal void SetMap(bool open)
        {
            _workspace.SetActive(open && _reader.FileCount > 0);
            _preview.SetActive(!open && _reader.FileCount > 0);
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
            _showingFeed = !_readingEarlier && owner.Number == "F-03" && photo == owner.PhotoTotal - 1;
            _reader.RefreshTitle(owner);
            _title.text = _reader.SharedMap && _index >= 0 ? owner.Victim : Flags.TitleOf(_shown);
            if (_readingEarlier) _route.ShowReference(owner.EarlierPhoto);
            else if (_comparedDay != null) _route.Follow(owner, photo);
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
                CaseDay.Shot shot = _readingEarlier ? owner.EarlierPhoto : ShotAt(owner, photo);
                if (_readingEarlier) _page.text = "—";
                _recordTitle.text = shot.ReportTitle.IsEmpty ? _title.text : shot.ReportTitle.GetLocalizedString();
                if (_showingFeed && _feedChanged) ShowChangedFeed(owner);
                else _survey.text = (shot.ReportBody.IsEmpty ? shot.Survey : shot.ReportBody).GetLocalizedString();
            }
        }

        /// <summary>검색 중이면 지금 칠하는 범위의 근거를, 아니면 검색 단계와 지도 보기에 맞는 안내를 반환한다.</summary>
        private string MapHint()
        {
            if (_reader.MapCase.Identity.IsFacility) return _candidates.PhotoHint ?? _reader.MapTitle;
            if (_candidates.Searching)
                return _candidates.Photo >= 0 ? ShotAt(MapDayOf(_candidates.Photo, out int photo), photo).Range.GetLocalizedString() : _textMatchRunning.GetLocalizedString();
            if (CanSearch) return string.Format(_textMatchReady.GetLocalizedString(), MapPhotoCount);
            if (AllReceived && !MapReady) return _textNeedOther.GetLocalizedString();
            if (_candidates.HasResult && MapReady && !_reader.SiteFound) return _textCandidates.GetLocalizedString();
            if (!Mapping) return _textExpandHint.GetLocalizedString();
            return (_reader.SiteFound ? _textMapTitle : _textMatching).GetLocalizedString();
        }

        /// <summary>사건 day에서 받은 순서 index의 사진을 반환한다.</summary>
        private static CaseDay.Shot ShotAt(CaseDay day, int index) => day.Frames[index / day.PhotosPerGroup].Photos[index % day.PhotosPerGroup];

        /// <summary>받은 순서 index에 해당하는 기억의 조사 글과 시선 연출이 담긴 사진을 반환한다.</summary>
        internal CaseDay.Shot MemoryOf(int index) => ShotAt(_reader.Day, index);

        /// <summary>받은 순서 index의 사진을 다른 창의 사진 칸 target에 넣는다.</summary>
        internal void Project(RawImage target, int index) => _route.Project(target, index);

        /// <summary>번호 index에 해당하는 사진을 원래 묶음에서 연다.</summary>
        public void SelectSite(int index)
        {
            _reader.OpenPhotoRecord();
            SetMap(false);
            _route.OpenPhoto(index / PerGroup, index % PerGroup);
        }

        /// <summary>대조하지 않은 사진이 있으면 큰 지도에서 후보 검색을 시작한다. 사진을 다 받기 전에는 다음 판으로 진행하고, 지도에 필요한 사진을 모두 대조한 뒤 후보를 골라야 파견을 허용한다.</summary>
        internal bool CanContinue()
        {
            if (_candidates.Searching) return false;
            if (_reader.SiteFound) return true;
            if (_index < 0) return !_reader.Reading;
            if (CanSearch)
            {
                ToggleMap();
                return false;
            }
            if (!_reader.Reading || !AllReceived) return true;
            if (!Mapping)
            {
                ToggleMap();
                return false;
            }
            return _candidates.Picked;
        }

        /// <summary>선택한 방 block에 해당하는 현재 도면의 시설 자료를 반환한다.</summary>
        internal IdentityCase.Facility FacilityIn(string block) => _candidates.FacilityIn(block);

        /// <summary>헛걸음한 시설 room을 다시 고르지 못하게 한다.</summary>
        internal void MarkSearched(IdentityCase.Facility room) => _candidates.MarkSearched(room);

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
            _reader.ShowMapHint(_candidates.IsFloorPlan ? _candidates.AtlasTitle : Searching ? _mapHint.text : null);
            _confirm.targetGraphic.enabled = !_choosing;
            _reader.RefreshPhotoActions();
        }

        /// <summary>지도와 후보 목록 표시 여부에 따라 지도 복원, 도면 대조, 사고 전 기억 열람과 파견 단추를 표시한다.</summary>
        internal void ShowActions(bool mapVisible, bool candidatesVisible)
        {
            CaseDay.Shot earlier = _reader.Day.EarlierPhoto;
            bool hasReference = _index >= 0 && AllReceived && earlier?.Photo != null;
            _mapLink.gameObject.SetActive(CanComparePlans || hasReference || !mapVisible && !CanSearch);
            if (_mapLink.gameObject.activeSelf)
                ((TMP_Text)_mapLink.targetGraphic).text = _readingEarlier ? _backToPhotos.GetLocalizedString()
                    : mapVisible && CanComparePlans ? (_candidates.OldPlan ? _currentPlan : _oldPlan).GetLocalizedString()
                    : mapVisible && hasReference ? earlier.Range.GetLocalizedString() : _reader.MapTitle;

            _advance.gameObject.SetActive(!_choosing && !(candidatesVisible && _candidates.Picked && _reader.Reading && AllReceived));
            if (!_advance.gameObject.activeSelf) return;
            _advance.interactable = _confirm.interactable;
            _advanceLabel.text = _reader.ActionText;
        }

        /// <summary>현재 기록과 검색 진행에 맞춰 지도와 후보 목록, 진행 문구를 갱신한다.</summary>
        private void RefreshSearch()
        {
            if (!Searching) CollectReceived();
            bool hasPhoto = !string.IsNullOrEmpty(_shown) && _index >= 0;
            if (hasPhoto && Mapping && !_reader.SiteFound && _reader.MapCase.Identity.IsFacility)
                _candidates.FocusPhoto(_readingEarlier ? -1 : _selectedPhoto, AllReceived);
            bool listed = hasPhoto && CanShowCandidates;
            _reader.ShowCandidates(listed);
            _candidates.Show(listed, !Locked, _reader.SiteFound ? _reader.Site : null, _received, _readingEarlier ? -1 : _selectedPhoto);
            _siteLegend.SetActive(_reader.SiteFound);
            _choosing = false;
            _confirm.interactable = true;
            if (string.IsNullOrEmpty(_shown))
            {
                _showingFeed = false;
                _comparedDay = null;
                _summary.text = _notes.text = _area.text = _mapHint.text = "";
                _enlarged.gameObject.SetActive(false);
                _reader.RefreshTitle(_reader.Day);
                if (_reader.HasPlates) _reader.ShowAction(_textStart);
                else _reader.RestoreAction();
                return;
            }
            ShowSurvey();
            string remaining = _candidates.IsFloorPlan ? "" : _candidates.HasResult
                ? string.Format(_textRemaining.GetLocalizedString(), _candidates.Count) : _textNotSearched.GetLocalizedString();
            LocalizedString status = _reader.SiteFound ? _textTeamCounts : _textCounts;
            _summary.text = string.Format(status.GetLocalizedString(), MapReceived, MapPhotoCount,
                remaining, _candidates.Picked ? Facility : "", _reader.AttemptsLeft);
            _notes.text = listed || Searching ? "" : Flags.TextOf(_shown);
            _area.text = remaining;
            if (_reader.SiteFound)
            {
                _notes.text = string.Format(_textDispatched.GetLocalizedString(), Facility);
                _reader.RestoreAction();
            }
            else if (_candidates.Searching)
            {
                _confirm.interactable = false;
                _reader.ShowSearch(_candidates.Progress);
            }
            else if (CanSearch) _reader.ShowAction(_reader.MapVisible && !_reader.MapCase.Identity.IsFacility ? _textSearch : _textMapCompare);
            else if (_reader.HasPlates || (_reader.Reading && !AllReceived)) _reader.ShowAction(_textNextGroup);
            else if (!_reader.Reading) _reader.RestoreAction();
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
