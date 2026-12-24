using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>퍼즐에서 수신한 기억과 조합 결과를 컴퓨터에 보관하고 수사 기록 창에 표시한다.</summary>
    public sealed class EvidenceReader : MonoBehaviour
    {
        private enum View { Closed, Fragment }

        /// <summary>눈 하나의 판독과 출동 진행</summary>
        private sealed class Progress
        {
            internal View View { get; set; }
            internal System.DateTime? Clock { get; set; }
            internal int Photos { get; set; }
            internal bool Found { get; set; }
            internal int Misses { get; set; }
            // 사진 창을 떠날 때 보던 자리. 기록 수가 0이면 되살릴 자리가 없다.
            internal int KeptCount { get; set; }
            internal int KeptFile { get; set; }
            internal int KeptSlot { get; set; }
            internal bool KeptMap { get; set; }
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

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;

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
        private readonly CaseStates<Progress> _cases = new CaseStates<Progress>();
        private int _changedFrame;

        private Progress Now => _cases.Of(Day);
        internal event System.Action PhotoReceived;
        internal int PhotoCount => Now.Photos;
        internal bool SiteFound => Now.Found;
        internal CaseDay Day => _calendar.Current;
        /// <summary>오늘의 첫 사건. 인계와 우편처럼 그날의 눈이 함께 쓰는 글을 읽는다</summary>
        internal CaseDay Today => _calendar.Today;
        internal int CaseCount => _calendar.CaseCount;
        internal string Site => Day.Identity.Site;
        internal int AttemptsLeft => Day.Identity.Attempts - Now.Misses;
        internal int LastGroup => _voice.Collected.Count - 1;
        internal bool Browsing => _browser.IsOpen;
        internal bool ShowingGlimpse => _glimpse.IsPlaying;
        internal bool Reading => Now.View != View.Closed;
        internal bool Searching => _search.Searching;
        internal string DisplayFlag => _browser.SelectedFlag;
        internal int FileCount => _voice.Collected.Count + _fusion.Made.Count;

        void Awake()
        {
            Flags.LoadDefinitions(Day.Records);
        }

        void Update()
        {
            if (OptionsWindow.BlocksInput) return;
            if (_desktop.AtDesk)
            {
                // 광경을 보는 동안에는 사진 창을 따로 열지 않고 광경이 끝나며 열리게 둔다.
                if (_glimpse.IsPlaying) return;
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

        /// <summary>수신 상태와 보관한 단서를 읽어 사진 창의 파일 탭, 상태 표시줄과 진행 단추를 복원한다. 떠난 뒤 새 기록이 없으면 보던 자리로 되돌린다. silent가 참이면 창 소리를 내지 않는다.</summary>
        internal void ShowFiles(bool silent = false)
        {
            bool restore = !_browser.IsOpen && Now.KeptCount > 0 && Now.KeptCount == FileCount;
            _browser.SetOpen(true, silent);
            if (Reading) _browser.SelectFile(0);
            if (restore)
            {
                _browser.SelectFile(Now.KeptFile);
                _search.Restore(Now.KeptSlot, Now.KeptMap);
            }
            _empty.SetActive(FileCount == 0);
            _details.SetActive(FileCount > 0);
            _changedFrame = Time.frameCount;
            _title.text = _textPhotos.GetLocalizedString() + "  -  " + Day.Number;
            _caption.text = (Reading ? _textRecover : _textArchive).GetLocalizedString();
            if (FileCount == 0)
            {
                _body.text = "";
                RestoreAction();
            }
            _search.Refresh();
        }

        /// <summary>현재 기록의 확인 단계에 따라 계속, 조합 또는 닫기 단추를 복원한다.</summary>
        internal void RestoreAction()
        {
            ShowAction(Reading ? _textSave : _textCloseResult);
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
            Now.KeptMap = _search.Mapping;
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
        internal bool IsFound(CaseDay day) => _cases.Of(day).Found;

        /// <summary>사건 day의 사진을 모두 받았으면 참을 반환한다.</summary>
        internal bool HasAllPhotos(CaseDay day) => _cases.Of(day).Photos >= day.Plates;

        /// <summary>수집 순서 index로 조각이나 결론 파일의 식별자를 반환한다.</summary>
        internal string FileAt(int index) => index < _voice.Collected.Count
            ? _voice.Collected[index] : _fusion.Made[index - _voice.Collected.Count];

        /// <summary>사건 day에서 마지막으로 적용한 시각 또는 시작 일시를 반환한다.</summary>
        internal System.DateTime ClockOf(CaseDay day) => _cases.Of(day).Clock ?? day.StartTime;

        /// <summary>사건 day가 새 단계 stage에 도달하면 진행을 기록하고 현재 보고 있는 사건의 시계만 갱신한다.</summary>
        internal void AdvanceClock(CaseDay day, CaseStage stage) => AdvanceClock(day, day.StageTime(stage));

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
            _cases.Of(day).Clock = value;
            if (day == Day) _desktop.RefreshClock();
        }

        /// <summary>푼 판의 순서 plate만큼 사진 수를 늘리고 사건 기록을 컴퓨터에 등록한다. 새로 받은 사진이 있으면 참을 반환한다.</summary>
        internal bool Receive(int plate)
        {
            if (plate <= PhotoCount) return false;
            Now.Photos = plate;
            AdvanceClock(Day, CaseStage.FirstReading);
            _voice.CollectStage(0);
            PhotoReceived?.Invoke();
            return true;
        }

        /// <summary>방금 받은 사진을 컴퓨터의 사진 창에 표시하고 판독 대기 상태로 바꾼다.</summary>
        internal void Begin()
        {
            Now.View = View.Fragment;
            Now.KeptCount = 0;
            _status.text = _textRecover.GetLocalizedString();
            // 판독 결과가 컴퓨터에 도착하는 순간의 소리를 낸다.
            GameSound.Play(SoundCue.EvidenceArrive);
            OpenResult();
        }

        /// <summary>판 번호 stage에 해당하는 기록을 표시한다.</summary>
        internal void SelectGroup(int stage) => _browser.SelectFile(stage);

        /// <summary>고른 후보에 시신이 있는지 확인한다. 맞으면 출동 기록을 추가하고 틀리면 남은 기회를 줄이며, 시신을 찾았는지 반환한다.</summary>
        internal bool Search()
        {
            bool found = _search.Covers(Site);
            if (found)
            {
                Now.Found = true;
                AdvanceClock(Day, CaseStage.Discovery);
                _fusion.MarkMade(_fusion.StepEndingAt(0));
            }
            else
            {
                Now.Misses++;
                _search.MarkSearched();
            }
            _browser.Reload();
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

        /// <summary>메신저 답장이나 게임오버 뒤 사진 창을 연다. 기회를 모두 썼으면 출동 횟수와 수색한 기록을 처음으로 되돌린다.</summary>
        internal void Reopen()
        {
            bool restart = AttemptsLeft <= 0;
            if (restart) Now.Misses = 0;
            Now.View = View.Fragment;
            _search.ClearPick(restart);
            OpenResult();
        }

        /// <summary>출동 전에 번복하면 고른 후보를 그대로 두고 지도를 다시 연다.</summary>
        internal void Resume()
        {
            Now.View = View.Fragment;
            OpenResult();
            // 사진 창은 사진 보기로 열리므로 지도로 바꾼다.
            if (!_search.Mapping) _search.ToggleMap();
        }

        /// <summary>사진을 확인하면 다음 판을 연다. 마지막 사진 뒤에는 고른 후보를 수사팀에 전달하고, 판독 중이 아니면 사진 창만 닫는다.</summary>
        public void Confirm()
        {
            if (!_desktop.ViewingPhotos || _changedFrame == Time.frameCount) return;
            _changedFrame = Time.frameCount;
            if (!_search.CanContinue()) return;
            bool dispatch = Reading && !SiteFound && _search.AllReceived;
            bool reading = Reading;
            Now.View = View.Closed;
            if (dispatch)
            {
                // 범행지를 넘기면 판독과 대조 동안 깔리던 음악을 줄여 끈다.
                InvestigationAmbience.EndMusic();
                ShowFiles();
                _desktop.Dispatch(_search.District);
            }
            else if (reading) _desktop.OpenScope();
            else _desktop.CloseWindow();
        }
    }
}
