using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>수사관이 사진과 조사 글을 읽고 컴퓨터가 겹쳐 낸 후보 가운데 수사팀이 수색할 곳을 정한다.</summary>
    public sealed class PhotoInvestigation : MonoBehaviour
    {
        private const int PHOTOS_PER_STAGE = 3;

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
        [SerializeField] private LocalizedString _textNextGroup;
        [SerializeField] private LocalizedString _textSearch;
        [SerializeField] private LocalizedString _textMapCompare;
        [SerializeField] private LocalizedString _textSendTeam;
        [SerializeField] private LocalizedString _textChooseCandidate;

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
        [SerializeField] private TMP_Text[] _numbers;

        private string _shown;
        private int _index;
        private System.Action _onRetryPick;

        private int PhotoCount => _reader.Day.Groups * PHOTOS_PER_STAGE;
        // 사진을 다 받고 판독을 끝냈으면 수사팀이 출동한 뒤라 고른 후보를 바꾸지 못한다.
        private bool Locked => _reader.SiteFound || (AllReceived && !_reader.Reading);
        internal bool AllReceived => _reader.PhotoCount >= PhotoCount;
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
            if (_candidates.Photo != photo && _candidates.Photo < PhotoCount) FollowSearch();
            Refresh();
        }

        void OnDestroy()
        {
            _candidates.Changed -= CandidateChanged;
            Loc.LanguageChanged -= Refresh;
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

        /// <summary>바꾼 눈의 사진과 지도로 화면을 비워 다시 준비한다.</summary>
        internal void ShowCase()
        {
            _summary.text = "";
            _route.ShowCase();
        }

        /// <summary>수색 결과가 나왔을 때 열려 있는 사진 창의 지도와 사진 도구를 결과에 맞춘다.</summary>
        internal void Reload() => SetMap(Mapping);

        /// <summary>사진 묶음 group에서 지금까지 받은 사진 수를 반환한다.</summary>
        internal int ReceivedIn(int group) => Mathf.Clamp(_reader.PhotoCount - group * PHOTOS_PER_STAGE, 0, PHOTOS_PER_STAGE);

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
                _numbers[i].text = (Mathf.Max(0, _index) * PHOTOS_PER_STAGE + i + 1).ToString("00");
            // 한 줄에 다 들어가지 않으면 생각과 생각 사이에서만 줄을 바꾼다.
            _voice.text = _index < 0 ? "" : "<nobr>" + VoiceOf(_index * PHOTOS_PER_STAGE + _route.CurrentSlot).Replace("\n", "</nobr>   <nobr>") + "</nobr>";
            _mapHint.text = MapHint();
            if (_index < 0)
            {
                _heading.text = _textMapTitle.GetLocalizedString();
                _survey.text = _textOpenPhoto.GetLocalizedString();
            }
            else
            {
                int slot = _route.CurrentSlot;
                _heading.text = string.Format(_textSurvey.GetLocalizedString(), _index * PHOTOS_PER_STAGE + slot + 1);
                _survey.text = SurveyOf(_index * PHOTOS_PER_STAGE + slot);
            }
        }

        /// <summary>검색 중이면 지금 칠하는 범위의 근거를, 아니면 검색 단계와 지도 보기에 맞는 안내를 반환한다.</summary>
        private string MapHint()
        {
            if (_candidates.Searching)
                return _candidates.Photo < PhotoCount ? ShotAt(_candidates.Photo).Range.GetLocalizedString() : _textMatchRunning.GetLocalizedString();
            if (!_candidates.Final && AllReceived) return _textMatchReady.GetLocalizedString();
            if (!Mapping) return _textExpandHint.GetLocalizedString();
            return (_reader.SiteFound ? _textMapTitle : _candidates.Final ? _textCandidates : _textMatching).GetLocalizedString();
        }

        /// <summary>검색이 다음 사진으로 넘어가면 소리를 내고, 지도를 보는 중이면 그 사진의 축소판과 조사 글로 바꾼다.</summary>
        private void FollowSearch()
        {
            GameSound.Play(SoundCue.Select);
            if (Mapping && _index >= 0) _route.ShowPhoto(_candidates.Photo % PHOTOS_PER_STAGE);
        }

        /// <summary>수신 순서 index로 오늘의 기록에서 해당 사진을 찾아 반환한다.</summary>
        private CaseDay.Shot ShotAt(int index)
        {
            string flag = _reader.FileAt(index / PHOTOS_PER_STAGE);
            return System.Array.Find(_reader.Day.Frames, frame => frame.Flag == flag).Photos[index % PHOTOS_PER_STAGE];
        }

        /// <summary>받은 순서 index의 사진을 본 순간의 마음의 소리를 한 줄에 하나씩 반환한다.</summary>
        internal string VoiceOf(int index) => ShotAt(index).Voice.GetLocalizedString();

        /// <summary>받은 순서 index의 사진에 붙은 조사 글을 반환한다.</summary>
        internal string SurveyOf(int index) => ShotAt(index).Survey.GetLocalizedString();

        /// <summary>받은 순서 index의 사진을 다른 창의 사진 칸 target에 넣는다.</summary>
        internal void Project(RawImage target, int index) => _route.Project(target, index);

        /// <summary>번호 index에 해당하는 사진을 원래 묶음에서 연다.</summary>
        public void SelectSite(int index)
        {
            SetMap(false);
            _route.OpenPhoto(index / PHOTOS_PER_STAGE, index % PHOTOS_PER_STAGE);
        }

        /// <summary>사진을 다 받기 전에는 다음 판으로 진행한다. 다 받으면 큰 지도를 열어 후보 검색을 시작하고, 검색을 마친 뒤 후보를 골라야 파견을 허용한다.</summary>
        internal bool CanContinue()
        {
            if (_index < 0 || _reader.SiteFound || !_reader.Reading || !AllReceived) return true;
            if (_candidates.Searching) return false;
            if (!_candidates.Final)
            {
                _candidates.Search();
                SetMap(true);
                FollowSearch();
                Refresh();
                return false;
            }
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
            bool listed = Mapping && _index >= 0 && _candidates.Final && !_reader.SiteFound;
            _candidates.Show(listed, !Locked, _reader.SiteFound ? _reader.Site : null);
            _siteLegend.SetActive(_reader.SiteFound);
            _confirm.interactable = true;
            if (string.IsNullOrEmpty(_shown)) return;
            ShowSurvey();
            string remaining = _candidates.Final ? string.Format(_textRemaining.GetLocalizedString(), _candidates.Count) : _textNotSearched.GetLocalizedString();
            LocalizedString status = _reader.SiteFound ? _textTeamCounts : _textCounts;
            _summary.text = string.Format(status.GetLocalizedString(), Mathf.Min(_reader.PhotoCount, PhotoCount), PhotoCount,
                remaining, District ?? _textUndecided.GetLocalizedString(), _reader.AttemptsLeft);
            _title.text = Flags.TitleOf(_shown);
            _notes.text = Mapping ? "" : Flags.TextOf(_shown);
            _area.text = remaining;
            if (_reader.SiteFound)
            {
                _notes.text = string.Format(_textDispatched.GetLocalizedString(), _reader.Site);
                _reader.RestoreAction();
            }
            else if (!_reader.Reading) _reader.RestoreAction();
            else if (_candidates.Searching)
            {
                _confirm.interactable = false;
                _reader.ShowSearch(_candidates.Progress);
            }
            else if (!AllReceived) _reader.ShowAction(_textNextGroup);
            else if (!_candidates.Final) _reader.ShowAction(_textSearch);
            else if (!Mapping) _reader.ShowAction(_textMapCompare);
            else
            {
                _confirm.interactable = _candidates.Picked;
                _reader.ShowAction(_candidates.Picked ? _textSendTeam : _textChooseCandidate);
            }
        }
    }
}
