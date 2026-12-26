using System.Collections.Generic;

using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사관이 사진과 조사 글을 읽고 컴퓨터가 겹쳐 낸 후보 가운데 수사팀이 수색할 곳을 정한다.</summary>
    public sealed class PhotoInvestigation : MonoBehaviour
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textMapTitle;
        [SerializeField] private LocalizedString _textOpenPhoto;
        [SerializeField] private LocalizedString _textSurvey;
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
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _survey;
        [Tooltip("그 사진을 볼 때의 마음의 소리")]
        [SerializeField] private TMP_Text _voice;
        // 떠오르는 기억과 사진 창에 마음의 소리를 보일지 정하는 설정
        [Tooltip("켜면 떠오르는 기억과 사진 창에 마음의 소리를 보여 준다")]
        [SerializeField] private bool _showVoices;
        [SerializeField] private TMP_Text[] _numbers;

        private string _shown;
        private int _index;
        private System.Action _onRetryPick;

        private int PerGroup => _reader.Day.PhotosPerGroup;
        private int PhotoCount => _reader.Day.PhotoTotal;
        // 사진을 다 받고 판독을 끝냈으면 수사팀이 출동한 뒤라 고른 후보를 바꾸지 못한다.
        private bool Locked => _reader.SiteFound || (AllReceived && !_reader.Reading);
        internal RectTransform ConfirmArea => (RectTransform)_confirm.transform;
        internal bool AllReceived => _reader.PhotoCount >= PhotoCount;
        /// <summary>지도에 필요한 사진을 모두 받았는지. 지도를 함께 쓰는 날에는 모든 눈의 사진이 있어야 한다</summary>
        internal bool MapReady => MapReceived >= MapPhotoCount;
        /// <summary>한 지도에 겹치는 사진 수</summary>
        internal int MapPhotoCount => SumMap(day => day.PhotoTotal);
        private int MapReceived => SumMap(day => Mathf.Min(_reader.PhotosOf(day), day.PhotoTotal));
        // 사진을 다 받은 눈의 사진만 지도에 대조할 수 있다.
        private int MapSearchable => SumMap(day => _reader.PhotosOf(day) >= day.PhotoTotal ? day.PhotoTotal : 0);
        // 대조할 수 있지만 아직 대조하지 않은 사진이 있는지.
        private bool HasNew => MapSearchable > _candidates.Compared;
        // 진행 단추가 후보 검색인지. 보는 눈의 사진을 다 받기 전이면 큰 지도에서만 다른 눈의 사진을 검색한다.
        private bool CanSearch => HasNew && !_reader.SiteFound && (Mapping || (_reader.Reading && AllReceived));
        /// <summary>이 눈의 사진은 모두 대조했지만 함께 쓰는 지도에 다른 눈의 사진이 더 필요한지</summary>
        internal bool NeedsOther => _reader.Reading && AllReceived && !MapReady && !HasNew && !_candidates.Searching;
        internal int Received => Mathf.Min(_reader.PhotoCount, PhotoCount);
        internal string District => _candidates.Block;
        internal bool Searching => _candidates.Searching;
        internal bool Mapping => _workspace.activeSelf;
        internal int Slot => _route.CurrentSlot;

        void Awake()
        {
            _candidates.Changed += CandidateChanged;
            Loc.LanguageChanged += Refresh;
        }

        void Update()
        {
            if (!_candidates.Searching) return;
            int photo = _candidates.Photo;
            // 장소 대조가 끝나 결과가 뜨는 소리를 낸다.
            if (_candidates.Advance(Time.unscaledDeltaTime)) GameSound.Play(SoundCue.LookupDone);
            if (_candidates.Photo != photo) FollowSearch();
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

        /// <summary>지금 지도에 쓰는 사진 가운데 다 받은 눈의 사진 번호를 반환한다. 번호는 사건 순서대로 이어서 센다.</summary>
        private IEnumerable<int> SearchablePhotos()
        {
            for (int i = 0; i < MapPhotoCount; i++)
            {
                CaseDay day = MapDayOf(i, out _);
                if (_reader.PhotosOf(day) >= day.PhotoTotal) yield return i;
            }
        }

        /// <summary>기록 flag와 처음 표시한 사진을 기준으로 조사 글과 지도 보기 상태를 맞춘다.</summary>
        internal void ShowGroup(string flag)
        {
            _shown = flag;
            _index = _route.PhotoIndex(_shown);
            SetMap(_shown != null && (_index < 0 || Mapping));
        }

        /// <summary>사진 창을 다시 열 때 보던 사진 번호 slot과 지도를 보고 있었는지 mapping을 되살린다.</summary>
        internal void Restore(int slot, bool mapping)
        {
            _route.Restore(slot);
            if (mapping != Mapping) SetMap(mapping);
        }

        /// <summary>보던 자리를 되살리지 않고 사진 창을 다시 열 때 남아 있던 큰 지도를 사진으로 되돌린다.</summary>
        internal void ShowPhotos()
        {
            if (Mapping) SetMap(false);
        }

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

        /// <summary>사진과 지도 대조 화면을 전환한다. 고른 후보는 유지된다.</summary>
        public void ToggleMap()
        {
            if (Mapping && _index < 0) SelectSite(0);
            else SetMap(!Mapping);
        }

        /// <summary>open이 참이면 큰 지도와 후보의 시설 기록을, 거짓이면 사진을 연다.</summary>
        private void SetMap(bool open)
        {
            _workspace.SetActive(open);
            _preview.SetActive(!open);
            _route.SetPhotoTools();
            Refresh();
        }

        /// <summary>지금 보는 사진의 번호와 조사 글, 마음의 소리를 사진 아래에 표시한다. 사진이 없는 기록에서는 안내를 표시한다.</summary>
        private void ShowSurvey()
        {
            for (int i = 0; i < _numbers.Length; i++)
                _numbers[i].text = (Mathf.Max(0, _index) * PerGroup + i + 1).ToString("00");
            int photo = _index * PerGroup + _route.CurrentSlot;
            CaseDay owner = _reader.Day;
            // 검색하는 동안에는 지금 범위를 칠하는 사진의 글을 보여 준다.
            if (Mapping && _candidates.Photo >= 0) owner = MapDayOf(_candidates.Photo, out photo);
            // 한 줄에 다 들어가지 않으면 생각과 생각 사이에서만 줄을 바꾼다.
            _voice.text = _index < 0 || !_showVoices ? "" : "<nobr>" + ShotAt(owner, photo).Voice.GetLocalizedString().Replace("\n", "</nobr>   <nobr>") + "</nobr>";
            _mapHint.text = MapHint();
            if (_index < 0)
            {
                _heading.text = _textMapTitle.GetLocalizedString();
                _survey.text = _textOpenPhoto.GetLocalizedString();
            }
            else
            {
                _heading.text = string.Format(_textSurvey.GetLocalizedString(), photo + 1);
                _survey.text = ShotAt(owner, photo).Survey.GetLocalizedString();
            }
        }

        /// <summary>검색 중이면 지금 칠하는 범위의 근거를, 아니면 검색 단계와 지도 보기에 맞는 안내를 반환한다.</summary>
        private string MapHint()
        {
            if (_candidates.Searching)
                return _candidates.Photo >= 0 ? ShotAt(MapDayOf(_candidates.Photo, out int photo), photo).Range.GetLocalizedString() : _textMatchRunning.GetLocalizedString();
            if (CanSearch) return string.Format(_textMatchReady.GetLocalizedString(), MapSearchable);
            if (AllReceived && !MapReady) return _textNeedOther.GetLocalizedString();
            if (!Mapping) return _textExpandHint.GetLocalizedString();
            return (_reader.SiteFound ? _textMapTitle : MapReady ? _textCandidates : _textMatching).GetLocalizedString();
        }

        /// <summary>검색이 다음 사진으로 넘어가면 소리를 내고, 지도를 보는 중이면 그 사진의 축소판을 강조한다. 모든 사진을 칠했으면 보던 눈의 축소판으로 되돌린다.</summary>
        private void FollowSearch()
        {
            if (_candidates.Photo < 0)
            {
                if (_reader.SharedMap) _route.Unfollow();
                return;
            }
            GameSound.Play(SoundCue.Select);
            if (!Mapping || _index < 0) return;
            CaseDay day = MapDayOf(_candidates.Photo, out int photo);
            if (_reader.SharedMap) _route.Follow(day, photo);
            else _route.ShowPhoto(photo % PerGroup);
        }

        /// <summary>사건 day에서 받은 순서 index의 사진을 반환한다.</summary>
        private static CaseDay.Shot ShotAt(CaseDay day, int index) => day.Frames[index / day.PhotosPerGroup].Photos[index % day.PhotosPerGroup];

        /// <summary>받은 순서 index의 사진을 본 순간의 마음의 소리를 한 줄에 하나씩 반환한다. 보이지 않게 한 설정이면 빈 글을 반환한다.</summary>
        internal string VoiceOf(int index) => !_showVoices ? "" : ShotAt(_reader.Day, index).Voice.GetLocalizedString();

        /// <summary>받은 순서 index의 사진에 붙은 조사 글을 반환한다.</summary>
        internal string SurveyOf(int index) => ShotAt(_reader.Day, index).Survey.GetLocalizedString();

        /// <summary>받은 순서 index의 사진을 떠올릴 때 차례로 볼 곳을 반환한다.</summary>
        internal CaseDay.Look[] LooksOf(int index) => ShotAt(_reader.Day, index).Looks;

        /// <summary>받은 순서 index의 사진을 다른 창의 사진 칸 target에 넣는다.</summary>
        internal void Project(RawImage target, int index) => _route.Project(target, index);

        /// <summary>번호 index에 해당하는 사진을 원래 묶음에서 연다.</summary>
        public void SelectSite(int index)
        {
            SetMap(false);
            _route.OpenPhoto(index / PerGroup, index % PerGroup);
        }

        /// <summary>대조하지 않은 사진이 있으면 큰 지도에서 후보 검색을 시작한다. 사진을 다 받기 전에는 다음 판으로 진행하고, 지도에 필요한 사진을 모두 대조한 뒤 후보를 골라야 파견을 허용한다.</summary>
        internal bool CanContinue()
        {
            if (_index < 0 || _reader.SiteFound) return true;
            if (_candidates.Searching) return false;
            if (CanSearch)
            {
                _candidates.Search(SearchablePhotos());
                SetMap(true);
                FollowSearch();
                Refresh();
                return false;
            }
            if (!_reader.Reading || !AllReceived) return true;
            if (!Mapping)
            {
                SetMap(true);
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
            bool listed = Mapping && _index >= 0 && _candidates.HasResult && !_candidates.Searching && !_reader.SiteFound;
            _candidates.Show(listed, !Locked, _reader.SiteFound ? _reader.Site : null);
            _siteLegend.SetActive(_reader.SiteFound);
            _confirm.interactable = true;
            _reader.RefreshTitle();
            if (string.IsNullOrEmpty(_shown))
            {
                if (_reader.HasPlates) _reader.ShowAction(_textStart);
                else _reader.RestoreAction();
                return;
            }
            ShowSurvey();
            string remaining = _candidates.HasResult ? string.Format(_textRemaining.GetLocalizedString(), _candidates.Count) : _textNotSearched.GetLocalizedString();
            LocalizedString status = _reader.SiteFound ? _textTeamCounts : _textCounts;
            _summary.text = string.Format(status.GetLocalizedString(), MapReceived, MapPhotoCount,
                remaining, District ?? _textUndecided.GetLocalizedString(), _reader.AttemptsLeft);
            _title.text = Flags.TitleOf(_shown);
            _notes.text = Mapping ? "" : Flags.TextOf(_shown);
            _area.text = remaining;
            if (_reader.SiteFound)
            {
                _notes.text = string.Format(_textDispatched.GetLocalizedString(), _reader.Site);
                _reader.RestoreAction();
            }
            else if (_candidates.Searching)
            {
                _confirm.interactable = false;
                _reader.ShowSearch(_candidates.Progress);
            }
            else if (CanSearch) _reader.ShowAction(_textSearch);
            else if (_reader.HasPlates) _reader.ShowAction(_textNextGroup);
            else if (!_reader.Reading) _reader.RestoreAction();
            else if (NeedsOther) _reader.ShowAction(_textNeedOtherAction);
            else if (!Mapping) _reader.ShowAction(_textMapCompare);
            else
            {
                _confirm.interactable = _candidates.Picked;
                _reader.ShowAction(_candidates.Picked ? _textSendTeam : _textChooseCandidate);
            }
        }
    }
}
