using System.Collections.Generic;

using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>퍼즐에서 수신한 기억과 조합 결과를 컴퓨터에 보관하고 수사 기록 창에 표시한다.</summary>
    public sealed class EvidenceReader : MonoBehaviour
    {
        private enum View { Closed, Fragment }

        /// <summary>지도 하나의 출동 진행과 사건 시각. 지도를 함께 쓰는 날에는 모든 눈이 같은 것을 본다.</summary>
        private sealed class Outing
        {
            internal bool Found { get; set; }
            internal int Misses { get; set; }
            internal bool KeptMap { get; set; }
            internal System.DateTime? Clock { get; set; }
            // 첫 출동 보고를 하기 직전의 시각. 수사에서 제외되어 다시 하면 이때로 돌아간다.
            internal System.DateTime? ReportedFrom { get; set; }
        }

        /// <summary>눈 하나의 판독과 보던 자리</summary>
        private sealed class Progress
        {
            internal View View { get; set; }
            internal int Photos { get; set; }
            // 사진 창을 떠날 때 보던 자리. 기록 수가 0이면 되살릴 자리가 없다.
            internal int KeptCount { get; set; }
            internal int KeptFile { get; set; }
            internal int KeptSlot { get; set; }
        }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textPhotos;
        [SerializeField] private LocalizedString _textRecover;
        [SerializeField] private LocalizedString _textArchive;
        [SerializeField] private LocalizedString _textSave;
        [SerializeField] private LocalizedString _textCloseResult;
        [SerializeField] private LocalizedString _textSearchProgress;

        [Header("기억 조각")]
        [SerializeField] private PupilVoice _voice;
        [SerializeField] private FragmentFusion _fusion;
        [SerializeField] private ClueBrowser _browser;
        [SerializeField] private MemoryGlimpse _glimpse;
        [SerializeField] private RedMessage _message;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseSwitch _switch;

        [Header("판독 결과 창")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private PhotoInvestigation _search;
        [SerializeField] private GameObject _empty;
        [SerializeField] private GameObject _details;
        [SerializeField] private TMP_Text _caption;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _status;

        // 플레이한 시간만큼 시계를 흐르게 하는 설정 추가
        [Header("사건 시계")]
        [SerializeField, Min(0f), Tooltip("시계가 멈출 시각을 정할 때, 뒤에 남은 일(사진, 장소 고르기, 신원 확인) 하나마다 플레이할 시간으로 남겨 두는 시간(분)")] private float _reserveMinutes = 10f;
        private float _played;

        private readonly CaseStates<Progress> _cases = new CaseStates<Progress>();
        private readonly CaseStates<Outing> _outings = new CaseStates<Outing>();
        private int _changedFrame;

        private Progress Now => _cases.Of(Day);
        private Outing Trip => _outings.Of(MapCase);
        internal event System.Action PhotoReceived;
        /// <summary>사진에서 까마귀의 단서를 얻으면 그 눈과 단서 그림이 떠날 월드 좌표를 알린다.</summary>
        internal event System.Action<CaseDay, Vector3> ClueFound;
        internal int PhotoCount => Now.Photos;
        internal bool SiteFound => Trip.Found;
        internal CaseDay Day => _calendar.Current;
        /// <summary>오늘의 첫 사건. 인계와 우편처럼 그날의 눈이 함께 쓰는 글을 읽는다</summary>
        internal CaseDay Today => _calendar.Today;
        internal IEnumerable<CaseDay> DaysSoFar => _calendar.DaysSoFar;
        /// <summary>지금 보는 눈의 후보, 범위, 출동 기회를 맡는 사건</summary>
        internal CaseDay MapCase => _calendar.MapCaseOf(Day);
        internal int MapPhotoCount => _search.MapPhotoCount;
        internal bool SharedMap => _calendar.SharedMap;
        internal int CaseCount => _calendar.CaseCount;
        internal string Site => MapCase.Identity.Site;
        internal int AttemptsLeft => MapCase.Identity.Attempts - Trip.Misses;
        internal bool Browsing => _browser.IsOpen;
        /// <summary>기억을 보거나 그 사진이 컴퓨터에 생겨나는 중이라 다른 조작을 미룰지</summary>
        internal bool ShowingGlimpse => _glimpse.IsPlaying || _search.PhotoForming;
        /// <summary>지금 보는 눈의 마지막 판을 맞추면 보일 붉은 글을 현재 언어로 돌려주는 메서드. 이 눈에 글이 없으면 null이다</summary>
        internal System.Func<string> RedMessage
        {
            get
            {
                CaseDay day = Day;
                int misses = _calendar.MissesYesterday;
                return day.HasRedMessage ? () => day.RedMessageFor(misses) : null;
            }
        }
        // 어둠에서 드러나는 때부터 사진 창을 보고 있는지 알려 주는 프로퍼티 추가
        internal bool PhotoInView => !_glimpse.IsPlaying && _desktop.ViewingPhotos;
        internal bool Reading => Now.View != View.Closed;
        internal bool Searching => _search.Searching;
        /// <summary>지금 보는 눈에 옵토그래퍼로 풀 판이 남아 있는지</summary>
        internal bool HasPlates => _switch.LensReady && !SiteFound && !HasAllPhotos(Day);
        internal string DisplayFlag => _browser.SelectedFlag;
        internal int FileCount => _voice.Collected.Count;

        void Awake()
        {
            Flags.LoadDefinitions(Day.Records);
        }

        /// <summary>단말이 켜질 때 사진 창의 진행 단추를 연결해 판독기 전원이 꺼진 동안에도 빈 창을 닫을 수 있게 한다.</summary>
        internal void BindPhotoAction() => _search.Advance.onClick.AddListener(Confirm);

        void Update()
        {
            if (OptionsWindow.BlocksInput) return;
            if (_desktop.AtDesk)
            {
                // 기억이 떠오르기 직전부터 기억과 붉은 글이 끝날 때까지는 사진 창을 따로 열지 않고 끝나며 열리게 둔다.
                if (_glimpse.IsPlaying || _message.Active || _switch.AwaitingMemory) return;
                if (GameInputManager.TogglePhotosPressed || (Reading && GameInputManager.TryConsumeConfirm()))
                    OpenResult();
                return;
            }
            if (!_desktop.ViewingPhotos) return;
            if (GameInputManager.PreviousRecordPressed) _browser.NextFile(-1);
            if (GameInputManager.NextRecordPressed) _browser.NextFile(1);
            if (GameInputManager.TryConsumeConfirm()) Confirm();
        }

        /// <summary>책상이나 판독기에서 현재 수신 자료를 바탕 화면의 사진 창으로 연다.</summary>
        internal void OpenResult() => _desktop.OpenPhotos();

        /// <summary>다른 창의 조사 내용을 유지하고 사진 일람에서 선택한 원본 창을 복원한다.</summary>
        internal void OpenPhotoRecord() => _desktop.OpenPhotoRecord();

        /// <summary>현재 사진과 선택한 단서를 유지하고 수사 지도 창을 다시 표시한다.</summary>
        internal void OpenSearchWindows() => _desktop.OpenSearchWindows();

        internal string MapTitle => _desktop.MapTitle;
        internal bool MapVisible => _desktop.MapVisible;

        /// <summary>현재 대조 범위 hint를 지도 창에 전달한다.</summary>
        internal void ShowMapHint(string hint) => _desktop.ShowMapHint(hint);

        /// <summary>현재 판독 결과에 따라 show가 참이면 지도 안의 후보 목록을 펼치고 아니면 접는다.</summary>
        internal void ShowCandidates(bool show) => _desktop.ShowCandidates(show);

        /// <summary>지도 창과 그 안의 후보 목록이 보이는지에 따라 수사자료의 하단 조작을 갱신한다.</summary>
        internal void RefreshPhotoActions() => _search.ShowActions(_desktop.MapVisible, _desktop.CandidatesVisible);

        internal string ActionText => _action.text;

        /// <summary>수신 상태와 보관한 단서를 읽어 사진 창의 파일 탭, 상태 표시줄과 진행 단추를 복원한다. 떠난 뒤 새 기록이 없으면 보던 자리로 되돌린다. silent가 참이면 창 소리를 내지 않는다.</summary>
        internal void ShowFiles(bool silent = false)
        {
            bool restore = !_browser.IsOpen && Now.KeptCount > 0 && Now.KeptCount == FileCount;
            if (!_browser.IsOpen)
            {
                bool keepMap = Trip.KeptMap && (restore || (SharedMap && PhotoCount > 0));
                if (_search.Mapping != keepMap) _search.SetMap(keepMap);
            }
            _browser.SetOpen(true, silent);
            if (Reading) _browser.SelectFile(0);
            if (restore)
            {
                _browser.SelectFile(Now.KeptFile);
                _search.Restore(Now.KeptSlot);
            }
            _empty.SetActive(FileCount == 0);
            _details.SetActive(FileCount > 0);
            _changedFrame = Time.frameCount;
            RefreshTitle(Day);
            if (FileCount == 0)
            {
                _body.text = "";
                RestoreAction();
                _search.ShowGroup(null);
                return;
            }
            _search.Refresh();
        }

        /// <summary>사진을 제공한 사건 owner의 번호와 판독 여부를 읽어 창 제목과 상태 안내를 현재 언어로 표시한다.</summary>
        internal void RefreshTitle(CaseDay owner)
        {
            _title.text = _textPhotos.GetLocalizedString() + "  -  " + owner.Number;
            _caption.text = (Reading ? _textRecover : _textArchive).GetLocalizedString();
        }

        /// <summary>현재 기록의 확인 단계에 따라 계속, 조합 또는 닫기 단추를 복원한다.</summary>
        internal void RestoreAction()
        {
            ShowAction(Reading && Today.UsesMap ? _textSave : _textCloseResult);
        }

        /// <summary>key에 해당하는 문구를 사진 창의 진행 단추에 표시한다.</summary>
        internal void ShowAction(LocalizedString key) => _action.text = key.GetLocalizedString();

        /// <summary>후보 검색의 진행률 progress를 사진 창의 진행 단추에 백분율로 표시한다.</summary>
        internal void ShowSearch(float progress) => _action.text = string.Format(_textSearchProgress.GetLocalizedString(), Mathf.FloorToInt(progress * 100f));

        /// <summary>사진 창을 닫거나 책상으로 나가면 보던 자리를 기억하고 단서 선택을 해제한다. 다음 판 대기 상태는 보존한다. silent가 참이면 창 소리를 내지 않는다.</summary>
        internal void HideFiles(bool silent = false)
        {
            if (!_browser.IsOpen) return;
            Now.KeptCount = FileCount;
            Now.KeptFile = _browser.Index;
            Now.KeptSlot = _search.Slot;
            if (FileCount > 0) Trip.KeptMap = _search.Mapping;
            _browser.SetOpen(false, silent);
        }

        /// <summary>다른 눈으로 바꾸기 전에 보던 자리를 기억하고 열람을 멈춘다. 사진 창을 보고 있었으면 참을 반환한다.</summary>
        internal bool Leave()
        {
            bool open = _browser.IsOpen;
            HideFiles(true);
            return open;
        }

        /// <summary>바꾼 눈이 모은 기록과 지도를 되살린다. open이 참이면 사진 창을 그 눈의 보던 자리로 이어 연다.</summary>
        internal void Enter(bool open)
        {
            Flags.LoadDefinitions(Day.Records);
            _voice.RestoreCollected(PhotoCount > 0 ? 1 : 0);
            _fusion.RestoreMade(SiteFound ? 1 : 0);
            _search.ShowCase();
            if (open) ShowFiles(true);
        }

        /// <summary>오늘 맡은 순서 index의 사건을 반환한다.</summary>
        internal CaseDay CaseAt(int index) => _calendar.CaseAt(index);

        /// <summary>사건 day의 시신을 찾았으면 참을 반환한다.</summary>
        internal bool IsFound(CaseDay day) => _outings.Of(_calendar.MapCaseOf(day)).Found;

        /// <summary>사건 day의 사진을 모두 받았으면 참을 반환한다.</summary>
        internal bool HasAllPhotos(CaseDay day) => _cases.Of(day).Photos >= day.Plates;

        /// <summary>눈 day의 사진에서 까마귀의 단서를 이미 얻었으면 참을 반환한다.</summary>
        internal bool HasClue(CaseDay day) => _calendar.HasClue(day);

        /// <summary>눈 day의 사진에서 까마귀의 단서를 얻은 것으로 남기고, 단서 그림이 떠날 월드 좌표 from과 함께 알린 뒤 사진 창의 진행 단추를 갱신한다.</summary>
        internal void KeepClue(CaseDay day, Vector3 from)
        {
            _calendar.KeepClue(day);
            ClueFound?.Invoke(day, from);
            RefreshAnalysis();
        }

        /// <summary>이미 단서로 얻은 몽타주의 눈을 반환한다. 아직 얻지 않았으면 null이다.</summary>
        internal CaseDay MadeMontage()
        {
            CaseDay montage = _calendar.MontageDay();
            return montage != null && HasClue(montage) ? montage : null;
        }

        /// <summary>몽타주에 범인의 상처를 더한 것으로 남긴다. 상처가 그려진 몽타주가 월드 좌표 from에서 폴더로 떠나게 알린다.</summary>
        internal void KeepWound(Vector3 from)
        {
            _calendar.KeepWound();
            CaseDay montage = _calendar.MontageDay();
            if (montage != null) KeepClue(montage, from);
        }

        /// <summary>단서를 찾았거나 오세림의 설명이 끝난 것에 맞춰 사진 창의 안내와 진행 단추를 갱신한다.</summary>
        internal void RefreshAnalysis() => _search.Refresh();

        /// <summary>사진 분석을 설명하는 오세림의 말을 다 받았는지</summary>
        internal bool AnalysisTaught => _desktop.AnalysisTaught;

        /// <summary>지도로 넘어가기 전에 오세림의 대화나 사진 분석을 연다.</summary>
        internal void OpenLesson() => _desktop.OpenLesson();

        /// <summary>사건 day에서 받은 사진 수를 반환한다.</summary>
        internal int PhotosOf(CaseDay day) => _cases.Of(day).Photos;

        /// <summary>지난 사건이거나 오늘 받은 순서에 포함되는 사진 entry이면 참을 반환한다.</summary>
        internal bool HasReceived(EyePhotoCatalog.Entry entry) => _calendar.IsPast(entry.Day) || entry.Number <= PhotosOf(entry.Day);

        /// <summary>사진 entry에서 얻을 단서나 상처를 이미 찾았는지 반환한다.</summary>
        internal bool HasFound(EyePhotoCatalog.Entry entry) =>
            entry.Shot.HasWound ? CaseCalendar.WoundFound : entry.Shot == entry.Day.CrowShot && HasClue(entry.Day);

        /// <summary>사건 day에서 마지막으로 적용한 시각 또는 시작 일시를 반환한다. 지도를 함께 쓰는 날에는 모든 눈의 시각이 같다.</summary>
        internal System.DateTime ClockOf(CaseDay day) => _outings.Of(_calendar.MapCaseOf(day)).Clock ?? day.StartTime;

        // 플레이한 시간만큼 시계를 흐르게 하는 메서드 추가
        /// <summary>
        /// 게임이 켜져 있던 시간 delta를 모아 1분이 찰 때마다 사건 시계를 1분 옮긴다.
        /// 지금 하는 일을 아주 오래 끌면 ClockLimit에서 멈춰, 남은 일을 해도 하루의 가장 늦은 끝을 넘지 않게 한다.
        /// </summary>
        internal void FlowClock(float delta)
        {
            _played += delta;
            if (_played < 60f) return;
            _played -= 60f;
            System.DateTime next = ClockOf(Day).AddMinutes(1);
            if (next <= ClockLimit) AdvanceClock(Day, next);
        }

        // 시계가 스스로 흐를 수 있는 끝을 정하는 프로퍼티 추가
        /// <summary>
        /// 시계가 스스로 흐를 수 있는 가장 늦은 시각. 하루의 가장 늦은 끝에서 남은 판독과 출동에 걸릴 시간, 뒤에 남은 일마다 플레이할 시간을 뺀다.
        /// 지도를 쓰지 않는 날에는 출동을 세지 않는다. 시신을 찾았거나 기회를 모두 써서 제외된 뒤에는 더해질 시간이 없어 하루의 가장 늦은 끝까지 흐른다.
        /// </summary>
        private System.DateTime ClockLimit
        {
            get
            {
                if (Trip.Found || AttemptsLeft <= 0) return MapCase.LatestEnd;
                int photos = MapPhotoCount - _search.MapReceived;
                // 마지막 기회까지 헛걸음하면 수사에서 제외되므로 그 앞의 헛걸음만 남은 일로 센다.
                int misses = Today.UsesMap ? System.Math.Max(0, AttemptsLeft - 1) : 0;
                System.TimeSpan work = MapCase.StageTime(CaseStage.Dispatch) - MapCase.PhotoTime(_search.MapReceived, MapPhotoCount) + (Today.UsesMap ? TripTime(false) * misses + TripTime(true) : System.TimeSpan.Zero);
                return MapCase.LatestEnd - work - System.TimeSpan.FromMinutes(_reserveMinutes * (photos + misses + 1));
            }
        }

        // 출동에 걸리는 시간을 계산하는 메서드 추가
        /// <summary>출동해서 결과를 알리기까지 걸리는 시간을 반환한다. 헛걸음이면 수색까지, 시신을 찾았으면 found가 참이고 현장 검안까지 들어간다.</summary>
        private System.TimeSpan TripTime(bool found) =>
            MapCase.StageTime(found ? CaseStage.AutopsyReceived : CaseStage.Discovery) - MapCase.StageTime(CaseStage.Dispatch);

        // 출동에 걸린 시간을 시계에 더하는 메서드 추가
        /// <summary>마지막 출동의 결과에 맞는 시간만큼 사건 시계를 옮긴다.</summary>
        private void PassTrip() => AdvanceClock(Day, ClockOf(Day) + TripTime(Trip.Found));

        /// <summary>출동에 걸린 시간을 시계에 더하고, 시신을 찾았으면 수사 사진 창과 수사 지도 창을 닫는다. 현장 영상이 화면을 다 가린 뒤에 부른다.</summary>
        internal void FinishTrip()
        {
            PassTrip();
            if (SiteFound) _desktop.CloseEvidence();
        }

        /// <summary>사건 day가 대사 지점 point를 지날 때 연결된 시각을 반영하고 기록할 일시를 반환한다.</summary>
        internal System.DateTime ApplyCue(CaseDay day, string point)
        {
            System.DateTime current = ClockOf(day);
            System.DateTime next = day.ClockAt(point, current);
            AdvanceClock(day, next);
            return next;
        }

        /// <summary>사건 day의 시각을 value까지 앞으로만 옮기고 선택한 사건이면 단말 시계를 갱신한다.</summary>
        private void AdvanceClock(CaseDay day, System.DateTime value)
        {
            if (value <= ClockOf(day)) return;
            CaseDay map = _calendar.MapCaseOf(day);
            _outings.Of(map).Clock = value;
            if (map == MapCase) _desktop.RefreshClock();
        }

        /// <summary>푼 판의 순서 plate만큼 사진 수를 늘리고 사건 기록을 컴퓨터에 등록한다. 새로 받은 사진이 있으면 참을 반환한다.</summary>
        internal bool Receive(int plate)
        {
            if (plate <= PhotoCount) return false;
            System.DateTime before = MapCase.PhotoTime(_search.MapReceived, MapPhotoCount);
            Now.Photos = plate;
            // 사진을 풀 때마다 판독에 걸린 시간만큼 시계를 옮긴다. 지도를 함께 쓰는 날에는 모든 눈의 사진을 센다.
            AdvanceClock(Day, ClockOf(Day) + (MapCase.PhotoTime(_search.MapReceived, MapPhotoCount) - before));
            _voice.CollectStage(0);
            PhotoReceived?.Invoke();
            return true;
        }

        /// <summary>방금 받은 사진을 컴퓨터의 사진 창에 표시하고 판독 대기 상태로 바꾼다.</summary>
        internal void Begin()
        {
            Arrive();
            OpenResult();
        }

        /// <summary>방금 받은 사진을 판독 대기 상태로 바꾸고 도착한 소리를 낸다. 사진 창은 컴퓨터 앞에 도착할 때 열린다.</summary>
        internal void Arrive()
        {
            _desktop.ShowCandidates(false);
            Now.View = View.Fragment;
            Now.KeptCount = 0;
            _status.text = _textRecover.GetLocalizedString();
            // 판독 결과가 컴퓨터에 도착하는 순간의 소리를 낸다.
            GameSound.Play(SoundCue.EvidenceArrive);
        }

        // 사진이 다 되살아난 뒤에 받았다는 글을 보이는 메서드 추가
        /// <summary>사진 창 아래의 받았다는 글을 done이 참일 때만 보이게 한다.</summary>
        internal void ShowReceipt(bool done) => _caption.enabled = done;

        /// <summary>판 번호 stage에 해당하는 기록을 표시한다.</summary>
        internal void SelectGroup(int stage) => _browser.SelectFile(stage);

        /// <summary>고른 후보에 시신이 있는지 확인한다. 맞으면 출동 기록을 추가하고 틀리면 남은 기회를 줄이며, 시신을 찾았는지 반환한다.</summary>
        internal bool Search() => ApplySearchResult(_search.Covers(Site));

#if UNITY_EDITOR
        /// <summary>현재 눈의 남은 판을 순서대로 수신해 사진과 사건 시간, 관련 연락을 갱신한다.</summary>
        internal void CollectRemainingPhotos()
        {
            for (int plate = PhotoCount + 1; plate <= Day.Plates; plate++) Receive(plate);
        }

        /// <summary>현재 사건을 정답 구역에서 수색한 것으로 처리하고 출동 시간과 문서 창을 갱신한다.</summary>
        internal void SkipSearch()
        {
            if (SharedMap)
            {
                int original = _calendar.CaseIndex;
                for (int index = 0; index < CaseCount; index++)
                {
                    if (!ChooseCase(index)) continue;
                    CollectRemainingPhotos();
                }
                ChooseCase(original);
            }
            ApplyCue(Day, ClockCue.SEARCH);
            ApplySearchResult(true);
            FinishTrip();
            ApplyCue(Day, ClockCue.FOUND);
            ApplyCue(Day, ClockCue.AUTOPSY);
        }
#endif

        /// <summary>수색 성공 여부 found에 따라 발견 기록 또는 헛걸음 횟수를 갱신하고 성공 여부를 반환한다.</summary>
        private bool ApplySearchResult(bool found)
        {
            if (found)
            {
                Trip.Found = true;
                // 함께 쓰는 지도에서 찾았으면 다른 눈의 사진도 더 대조할 것이 없다.
                if (SharedMap)
                    for (int i = 0; i < CaseCount; i++) _cases.Of(CaseAt(i)).View = View.Closed;
                _fusion.MarkMade(_fusion.StepEndingAt(0));
            }
            else
            {
                Trip.Misses++;
                _calendar.CountMisses(1);
                _search.MarkSearched();
            }
            _search.Reload();
            return found;
        }

        /// <summary>헛걸음한 위치의 선택만 풀고 다른 후보를 고를 때 onPick으로 출동 대화를 마치도록 한다.</summary>
        internal void PrepareRetry(System.Action onPick)
        {
            Now.View = View.Fragment;
            _search.ClearPick(false, onPick);
            _search.Refresh();
        }

        // 첫 출동 보고 직전의 시각을 기억하는 메서드 추가
        /// <summary>지금 지도에서 처음 보고하는 것이면 다시 하기로 돌아올 시각을 기억한다.</summary>
        internal void KeepReportTime() => Trip.ReportedFrom ??= ClockOf(Day);

        /// <summary>메신저 답장이나 게임오버 뒤 사진 창을 연다. 기회를 모두 썼으면 출동 횟수와 수색한 기록, 시각을 첫 보고 직전으로 되돌리고 되돌렸는지 반환한다.</summary>
        internal bool Reopen()
        {
            bool restart = AttemptsLeft <= 0;
            if (restart)
            {
                _calendar.CountMisses(-Trip.Misses);
                Trip.Misses = 0;
                Trip.Clock = Trip.ReportedFrom;
                Trip.ReportedFrom = null;
                _desktop.RefreshClock();
            }
            Now.View = View.Fragment;
            _search.ClearPick(restart);
            OpenResult();
            if (!restart) _search.ToggleMap();
            return restart;
        }

        /// <summary>출동 전에 번복하면 고른 후보를 그대로 두고 지도를 다시 연다.</summary>
        internal void Resume()
        {
            Now.View = View.Fragment;
            OpenResult();
            _search.ToggleMap();
        }

        /// <summary>풀 판이 남은 눈이면 옵토그래퍼로 돌아간다. 사진을 다 받았으면 다른 눈의 판독으로 넘어가거나 고른 후보를 수사팀에 전달하고, 지도를 쓰지 않는 날이거나 더 할 일이 없으면 맨 앞 수사 창을 닫는다.</summary>
        public void Confirm()
        {
            if (!_desktop.ViewingPhotos || ShowingGlimpse || _changedFrame == Time.frameCount) return;
            _changedFrame = Time.frameCount;
            if (FileCount == 0 && !HasPlates)
            {
                _desktop.CloseWindow();
                return;
            }
            if (_search.NeedsOther)
            {
                ReadOther();
                return;
            }
            if (!_search.CanContinue()) return;
            bool dispatch = Reading && !SiteFound && _search.MapReady;
            bool lens = HasPlates || (Reading && Today.UsesMap);
            Now.View = View.Closed;
            if (dispatch)
            {
                // 범행지를 넘기면 판독과 대조 동안 깔리던 음악을 줄여 끈다.
                InvestigationAmbience.EndMusic();
                ShowFiles();
                _desktop.Dispatch(_search.District);
            }
            else if (lens) _desktop.OpenScope();
            else _desktop.CloseWindow();
        }

        /// <summary>번호 index의 눈으로 바꾸고 지금 그 눈을 보고 있는지 반환한다.</summary>
        internal bool ChooseCase(int index)
        {
            _switch.Select(index);
            return _switch.Index == index;
        }

        /// <summary>시범을 마치고 1일차의 사건으로 바꾼다.</summary>
        internal void EndPractice() => _switch.EndPractice();

        /// <summary>오늘 맡은 눈 가운데 사진을 다 받지 않은 첫 눈으로 바꾸고 옵토그래퍼로 돌아간다. 눈을 바꿀 수 없을 때는 아무것도 하지 않는다.</summary>
        private void ReadOther()
        {
            if (_switch.Locked) return;
            int index = 0;
            while (HasAllPhotos(CaseAt(index))) index++;
            _switch.Select(index);
            // 받은 사진을 이미 본 것으로 치고 바로 다음 판을 연다.
            Now.View = View.Closed;
            _desktop.OpenScope();
        }
    }
}
