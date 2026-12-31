using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>실종자 명단을 걸러 보고 신고 기록을 별도 검안서·소지품 창과 대조한다.</summary>
    public sealed class IdentityWindow : MonoBehaviour, IScrollHandler
    {
        private const int NONE = IdentityCase.NONE;
        private const int MAX_ATTEMPTS = 3;
        // 신고 기록의 항목 수
        private const int DETAIL_LINES = 4;

        /// <summary>선택이 풀린 뒤에도 결과창에서 사용할 제출 당시의 사건과 판정.</summary>
        internal readonly struct Result
        {
            internal CaseDay Day { get; }
            internal string Name { get; }
            internal bool Matched { get; }
            internal bool AllConfirmed { get; }
            internal string Attempts { get; }

            /// <summary>조회 창 window에서 제출한 person의 이름과 판정 후 남은 기회를 보관한다.</summary>
            internal Result(IdentityWindow window, int person)
            {
                Day = window._calendar.Current;
                Name = Day.Identity.NameOf(person);
                Matched = window.Confirmed;
                AllConfirmed = Matched && window.AllConfirmed();
                Attempts = Matched ? string.Empty : window.AttemptsText;
            }
        }

        private sealed class Inquiry
        {
            internal int[] Picks { get; } = new int[IdentityCase.CATEGORY_COUNT];
            /// <summary>고른 특이사항 번호들. 다른 조건과 달리 여러 개를 함께 고를 수 있다</summary>
            internal HashSet<int> Marks { get; } = new();
            /// <summary>조건을 하나라도 골랐는지</summary>
            internal bool AnyPicked => Marks.Count > 0 || Array.Exists(Picks, pick => pick != NONE);
            internal TableEntryReference? SelectedJob { get; set; }
            internal List<int> Found { get; } = new();
            internal HashSet<int> Excluded { get; } = new();
            internal HashSet<int> Rejected { get; } = new();
            internal int FirstRow { get; set; }
            internal int Person { get; set; } = NONE;
            internal LocalizedString Message { get; set; }
            internal bool JobsReady { get; set; }
            /// <summary>지금 고른 조건으로 검색을 눌렀는지</summary>
            internal bool Searched { get; set; }
            internal bool Confirmed { get; set; }
            /// <summary>사망자 기록까지 찾는지</summary>
            internal bool Deceased { get; set; }

            /// <summary>새 피해자의 검색 조건을 모두 미지정 상태로 시작한다.</summary>
            public Inquiry() => Array.Fill(Picks, NONE);
        }

        [Serializable]
        private sealed class Option
        {
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _text;
            [SerializeField] private GameObject _mark;

            internal Button Button => _button;

            /// <summary>text가 없는 줄은 숨기고 선택 여부와 조작 가능 여부를 표시한다.</summary>
            internal void Show(string text, bool selected, bool enabled, Color ink)
            {
                _button.gameObject.SetActive(text != null);
                _text.text = text;
                _text.color = selected ? Color.white : ink;
                _mark.SetActive(selected);
                _button.interactable = enabled;
            }
        }

        [Serializable]
        private sealed class Filter
        {
            [SerializeField] private int _category;
            [SerializeField] private Option[] _items;
            internal int Category => _category;

            /// <summary>각 단추에 해당 조건의 값을 연결한다.</summary>
            internal void Bind(IdentityWindow window)
            {
                for (int i = 0; i < _items.Length; i++)
                {
                    int value = i;
                    _items[i].Button.onClick.AddListener(() => window.ApplyFilter(_category, value));
                }
            }

            /// <summary>selected가 참인 값을 강조하며 직업 조회 전에는 직업 단추를 감춘다.</summary>
            internal void Show(LocalizedString[] choices, Predicate<int> selected, bool usable)
            {
                for (int i = 0; i < _items.Length; i++)
                {
                    string label = choices != null && i < choices.Length ? choices[i].GetLocalizedString() : null;
                    _items[i].Show(label, selected(i), usable, Color.black);
                }
            }
        }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textIdentityTaken;
        [SerializeField] private LocalizedString _textIdentityNone;
        [SerializeField] private LocalizedString _textIdentityWait;
        [SerializeField] private LocalizedString _textIdentityDone;
        [SerializeField] private LocalizedString _textIdentityWrong;
        [SerializeField] private LocalizedString _textIdentityRejected;
        [SerializeField] private LocalizedString _textIdentityMatching;
        [SerializeField] private LocalizedString _textIdentityJobs;
        [SerializeField] private LocalizedString _textIdentityJobWait;
        [SerializeField] private LocalizedString _textIdentityHandover;
        private readonly LocalizedString _textIdentityStart = new("Investigation", "case.identity.start");
        private readonly LocalizedString _textSearch = new("Investigation", "scene.eyereader.search.0");
        private readonly LocalizedString _textIdentityMany = new("Investigation", "case.identity.many");
        private readonly LocalizedString _attempts = new("Desktop", "roster.attempts");
        private readonly LocalizedString _columns = new("Desktop", "roster.columns");
        private readonly LocalizedString _reset = new("Desktop", "roster.reset");
        private readonly LocalizedString _exclude = new("Desktop", "roster.exclude");
        private readonly LocalizedString _restore = new("Desktop", "roster.restore");
        private readonly LocalizedString _report = new("Desktop", "roster.report");
        private readonly LocalizedString _guide = new("Desktop", "roster.guide");

        [Tooltip("사망자 기록까지 찾는 단추")]
        [SerializeField] private LocalizedString _textDeceased;
        [Tooltip("실종자만 찾아 맞는 사람이 없을 때의 안내")]
        [SerializeField] private LocalizedString _textDeceasedHint;
        [Tooltip("틀린 사람을 확정하려 한 뒤 판정 안내에 나오는 짧은 글")]
        [SerializeField] private LocalizedString _textDeceasedShort;
        [Tooltip("사망자 기록의 제목")]
        [SerializeField] private LocalizedString _textDeceasedReport;
        [Tooltip("사망자 기록의 항목 이름. 실종 신고 기록과 같은 네 줄이다")]
        [SerializeField] private LocalizedString _textDeceasedLabels;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private DayTransition _dayTransition;
        [SerializeField] private WantedWindow _wanted;

        [Header("명단과 신고 기록")]
        [SerializeField] private IdentityWindowLayout _layout;
        [SerializeField] private Filter[] _filters;
        [SerializeField] private Button _resetButton;
        [SerializeField] private TMP_Text _resetLabel;
        [SerializeField] private Button _searchButton;
        [SerializeField] private TMP_Text _searchLabel;
        [SerializeField] private Option[] _rows;
        [SerializeField] private TMP_Text _columnLabels;
        [SerializeField] private CrtScrollbar _scrollbar;
        [SerializeField] private TMP_Text _notice;
        [SerializeField] private TMP_Text _recordHeading;
        [SerializeField] private TMP_Text _detailLabels;
        [SerializeField] private TMP_Text _traits;
        [SerializeField] private TMP_Text _workplace;
        [SerializeField] private TMP_Text _reporter;
        [SerializeField] private TMP_Text _note;
        private readonly LocalizedString _labels = new("Desktop", "roster.details");
        [SerializeField] private Color _closedText;

        [Header("사망자 기록")]
        [Tooltip("사망자 기록이 있는 날에만 나오는 단추")]
        [SerializeField] private Button _deceased;
        [SerializeField] private TMP_Text _deceasedLabel;
        [SerializeField] private GameObject _deceasedMark;
        [Tooltip("사망자 기록이 명단에 멈추기 전에 더 돌아가는 시간(초)")]
        [SerializeField, Min(0f)] private float _deceasedDelay = 1.2f;
        [Tooltip("고른 사망자 기록이 한 줄씩 나타나는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _lineSeconds = 0.5f;
        // 지금 고른 사망자 기록에서 나타난 줄 수와 다음 줄까지 남은 시간
        private int _lines;
        private float _untilLine;

        [Header("판정")]
        [SerializeField] private Button _toggleExclusion;
        [SerializeField] private TMP_Text _excludeLabel;
        [SerializeField] private Button _submit;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Color _wrongText;

        [Header("검색 연출 시간 (초)")]
        [Tooltip("검색을 누른 뒤 첫 줄이 멈출 때까지 이름이 돌아가는 시간")]
        [SerializeField, Min(0f)] private float _spinSeconds = 0.8f;
        [Tooltip("위에서부터 한 줄씩 멈추는 간격")]
        [SerializeField, Min(0.01f)] private float _stopSeconds = 0.2f;
        [Tooltip("돌아가는 이름이 바뀌는 간격")]
        [SerializeField, Min(0.01f)] private float _swapSeconds = 0.05f;
        private bool _searching;
        private float _nextSwap;
        private int _stopped;

        [Header("직업 조회")]
        [SerializeField] private TMP_Text _jobNotice;
        [SerializeField] private Button _jobExtract;
        [SerializeField, Min(.01f)] private float _matchSeconds = .8f;
        private readonly CaseStates<Inquiry> _inquiries = new();
        private readonly HashSet<TableEntryReference> _identified = new();
        private bool _autopsyShown;
        private bool _awaitingHandover;
        private bool _tooMany;
        private float _elapsed;
        private bool _matching;
        private bool _stacked;

        private Inquiry Now => _inquiries.Of(_calendar.Current);
        private IdentityCase Case => _calendar.Current.Identity;
        private int LastOffset => Mathf.Max(0, Now.Found.Count - _rows.Length);
        private int AttemptsLeft => MAX_ATTEMPTS - Now.Rejected.Count;
        private string AttemptsText => string.Format(_attempts.GetLocalizedString(), AttemptsLeft, MAX_ATTEMPTS);
        private bool Usable => !_desktop.AwaitingHandover && !Confirmed && !Busy;
        /// <summary>사망자 기록이 있는 날인데 실종자만 찾고 있는지</summary>
        private bool SuggestDeceased => Case.HasDeceased && !Now.Deceased;
        internal bool Confirmed => Now.Confirmed;
        internal bool Busy => _searching || _matching || AttemptsLeft == 0;
        internal string OwnerName => Case.NameOf(Now.Person);

        void Awake()
        {
            foreach (Filter filter in _filters) filter.Bind(this);
            _resetButton.onClick.AddListener(ResetFilters);
            _searchButton.onClick.AddListener(Search);
            _scrollbar.onValueChanged.AddListener(ScrollTo);
            _toggleExclusion.onClick.AddListener(ToggleExclusion);
            _deceased.onClick.AddListener(ToggleDeceased);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            _searching = false;
            if (_matching) EndMatch();
        }

        void Update()
        {
            if (_awaitingHandover != _desktop.AwaitingHandover || _autopsyShown != _messenger.AutopsyReceived)
            {
                if (_messenger.AutopsyReceived && Now.Person != NONE && !Confirmed) Now.Message = null;
                Refresh();
            }
            TickLines();
            if (!Busy || OptionsWindow.BlocksInput) return;
            _elapsed += Time.unscaledDeltaTime;
            if (_searching) TickSearch();
            if (!_matching) return;
            if (_elapsed < _matchSeconds) return;
            EndMatch();
            GameSound.Play(SoundCue.LookupDone);
            Refresh();
        }

        /// <summary>사건 day의 신원 확정 여부를 반환한다.</summary>
        internal bool IsConfirmed(CaseDay day) => _inquiries.Of(day).Confirmed;

        /// <summary>오늘 맡은 모든 피해자의 신원을 확인했는지 반환한다.</summary>
        private bool AllConfirmed()
        {
            for (int i = 0; i < _calendar.CaseCount; i++)
                if (!IsConfirmed(_calendar.CaseAt(i))) return false;
            return true;
        }

        /// <summary>다른 피해자로 확정된 사람인지 확인한다.</summary>
        private bool IsTaken(int person) => !(Confirmed && person == Now.Person) && _identified.Contains(Case.KeyOf(person));

        /// <summary>오답 또는 다른 사건의 확정자로 잠긴 사람인지 확인한다.</summary>
        private bool IsClosed(int person) => IsTaken(person) || Now.Rejected.Contains(person);

        /// <summary>피해자별 조건과 열람 위치를 복원한다.</summary>
        internal void ShowCase()
        {
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>한 조건의 값을 고르거나 같은 단추를 다시 눌러 해제하고 지난 결과를 지운다.</summary>
        private void ApplyFilter(int category, int value)
        {
            if (!Usable) return;
            if (category == IdentityCase.FEATURE)
            {
                if (!Now.Marks.Remove(value)) Now.Marks.Add(value);
                ClearResult();
                return;
            }
            if (Now.Picks[category] == value) value = NONE;
            Now.Picks[category] = value;
            if (category == IdentityCase.JOB)
                Now.SelectedJob = value == NONE ? null : Case.Options(category)[value].TableEntryReference;
            ClearResult();
        }

        /// <summary>직접 제외한 기록은 보존하고 조건과 지난 결과만 초기화한다.</summary>
        private void ResetFilters()
        {
            Array.Fill(Now.Picks, NONE);
            Now.Marks.Clear();
            Now.SelectedJob = null;
            ClearResult();
        }

        /// <summary>사망자 기록까지 찾을지 바꾸고 지난 결과를 지운다.</summary>
        private void ToggleDeceased()
        {
            if (!Usable) return;
            Now.Deceased = !Now.Deceased;
            ClearResult();
        }

        /// <summary>고른 사망자 기록의 항목을 정한 간격마다 한 줄씩 더 보인다.</summary>
        private void TickLines()
        {
            if (Now.Person == NONE || !Case.IsDeceased(Now.Person) || _lines >= DETAIL_LINES || OptionsWindow.BlocksInput) return;
            _untilLine -= Time.unscaledDeltaTime;
            if (_untilLine > 0f) return;
            _lines++;
            _untilLine = _lineSeconds;
            GameSound.Play(SoundCue.SurveyWrite);
            Refresh();
            _layout.RevealReport();
        }

        /// <summary>지난 검색 결과와 선택을 비워 검색을 다시 눌러야 이름이 나오게 한다.</summary>
        private void ClearResult()
        {
            Now.Searched = false;
            Now.Person = NONE;
            Now.FirstRow = 0;
            Now.Message = null;
            Refresh();
        }

        /// <summary>고른 조건으로 검색 연출을 시작한다. 선택을 비우고, 조건을 하나라도 골랐으면 소지품 연락을 예약한다.</summary>
        private void Search()
        {
            if (!Usable) return;
            Now.Searched = true;
            Now.Person = NONE;
            Now.FirstRow = 0;
            Now.Message = null;
            if (Now.AnyPicked) _messenger.NoteSearched(_calendar.Current);
            _searching = true;
            _elapsed = _nextSwap = 0f;
            _stopped = 0;
            GameSound.Play(SoundCue.LookupStart);
            Refresh();
        }

        /// <summary>지난 시간 _elapsed에 맞춰 줄을 위에서부터 멈추고, 찾은 사람이 모두 멈추면 고를 사람이 있는지에 따라 다른 소리를 내며 결과를 표시한다.</summary>
        private void TickSearch()
        {
            int stopped = _elapsed < _spinSeconds ? 0 : 1 + (int)((_elapsed - _spinSeconds) / _stopSeconds);
            // 사망자 기록은 명단 끝에 있으므로 앞줄이 모두 멈춘 뒤 더 기다린다.
            int living = Now.Found.FindIndex(Case.IsDeceased);
            if (living >= 0 && stopped > living && _elapsed < _spinSeconds + living * _stopSeconds + _deceasedDelay) stopped = living;
            if (stopped > 0 && stopped >= Now.Found.Count)
            {
                _searching = false;
                GameSound.Play(Now.Found.Exists(person => !IsClosed(person)) ? SoundCue.LookupDone : SoundCue.LookupFail);
                Refresh();
                return;
            }
            if (stopped == _stopped && _elapsed < _nextSwap) return;
            _stopped = stopped;
            _nextSwap = _elapsed + _swapSeconds;
            Spin();
        }

        /// <summary>멈춘 줄에는 찾은 사람을, 나머지 줄에는 명단에서 무작위로 고른 사람을 표시한다.</summary>
        private void Spin()
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                if (i < _stopped && i < Now.Found.Count) ShowRow(i);
                else
                {
                    int person = UnityEngine.Random.Range(0, Case.PeopleCount);
                    // 돌아가는 이름에 사망자 기록이 섞여 미리 보이지 않게 한다.
                    if (Case.IsDeceased(person)) person = 0;
                    _rows[i].Show(RowText(person, Case.WorkplaceOf(person)), false, false, Color.black);
                }
            }
        }

        /// <summary>휠 방향에 따라 실종자 명단의 첫 줄을 하나씩 이동한다.</summary>
        public void OnScroll(PointerEventData data)
        {
            if (OptionsWindow.BlocksInput || !Usable || LastOffset == 0 || data.scrollDelta.y == 0f) return;
            int next = Mathf.Clamp(Now.FirstRow + (data.scrollDelta.y < 0f ? 1 : -1), 0, LastOffset);
            _scrollbar.value = (float)next / LastOffset;
        }

        /// <summary>손잡이 위치 value를 첫 줄 번호로 바꿔 표시하며 선택한 사람이 화면을 벗어나면 선택을 푼다.</summary>
        private void ScrollTo(float value)
        {
            int start = Mathf.RoundToInt(value * LastOffset);
            if (!Usable || start == Now.FirstRow) return;
            Now.FirstRow = start;
            int selected = Now.Found.IndexOf(Now.Person);
            if (Now.Person != NONE && (selected < start || selected >= start + _rows.Length))
            {
                Now.Person = NONE;
                Now.Message = null;
            }
            Refresh();
        }

        /// <summary>보이는 목록에서 index번째 신고 기록을 표시한다.</summary>
        public void SelectPerson(int index)
        {
            int offset = Now.FirstRow + index;
            if (!Usable || offset < 0 || offset >= Now.Found.Count || IsClosed(Now.Found[offset])) return;
            Now.Person = Now.Found[offset];
            Now.Message = _messenger.AutopsyReceived ? null : _textIdentityWait;
            _messenger.NoteSearched(_calendar.Current);
            _lines = 0;
            _untilLine = _lineSeconds;
            Refresh();
            _layout.RevealReport();
        }

        /// <summary>선택한 사람의 임시 제외 표시만 전환한다.</summary>
        private void ToggleExclusion()
        {
            if (!Usable || Now.Person == NONE || IsClosed(Now.Person)) return;
            if (!Now.Excluded.Remove(Now.Person)) Now.Excluded.Add(Now.Person);
            Refresh();
        }

        /// <summary>직접 제외하지 않은 후보 중 검안 정보가 준비된 사람만 확정할 수 있다. 사망자 기록은 모두 나타난 뒤에 확정한다.</summary>
        private bool CanSubmit => Usable && Now.Person != NONE && !IsClosed(Now.Person) && (_lines >= DETAIL_LINES || !Case.IsDeceased(Now.Person))
            && !Now.Excluded.Contains(Now.Person) && _messenger.AutopsyReceived;

        /// <summary>고른 사람의 신원을 판정하고 정답은 기록에 추가한다. 오답은 한 번만 차감하고 제출한 이름을 결과창에 넘긴다.</summary>
        public void Submit()
        {
            if (!CanSubmit) return;
            int person = Now.Person;
            GameSound.Play(SoundCue.IdentityPress);
            Now.Confirmed = Case.IsOwner(person);
            Now.Message = !Confirmed ? _textIdentityWrong : Case.OwnerNote.IsEmpty ? _textIdentityDone : Case.OwnerNote;
            if (Confirmed)
            {
                _identified.Add(Case.KeyOf(person));
                _desktop.UpdateDocument();
                Refresh();
            }
            else
            {
                Now.Rejected.Add(person);
                Now.Person = NONE;
            }
            _desktop.CompleteIdentity(_dayTransition, new Result(this, person));
        }

        /// <summary>불일치 결과창이 닫히면 명단에 오답을 표시하고 마지막 기회를 썼을 때 수사 제외 장면을 시작한다.</summary>
        internal void FinishRejection()
        {
            Refresh();
            if (AttemptsLeft == 0)
                _messenger.DismissIdentity(_calendar.Current.Number, RetryIdentity);
        }

        /// <summary>해당 피해자의 오답과 선택을 비우고 확보한 자료와 직접 제외한 표시를 유지해 조회를 다시 연다.</summary>
        private void RetryIdentity()
        {
            Now.Rejected.Clear();
            Now.Person = NONE;
            Now.Message = null;
            _desktop.OpenIdentity();
            Refresh();
        }

        /// <summary>오늘의 모든 신원과 필요한 수배 전단 보고나 경찰 자료 검색, 마지막 대화가 끝났고 다음 날이 있으면 자동으로 하루를 넘긴다. 종결 기록을 고치는 날은 마지막 대화만 끝나면 넘긴다.</summary>
        internal void TryFinishDay()
        {
            CaseDay today = _calendar.Today;
            if (today.Closing)
            {
                if (_messenger.ClosingDone) _dayTransition.Begin();
                return;
            }
            if (!_calendar.HasNext || !AllConfirmed()) return;
            if ((today.Apps & DesktopApps.WantedList) != 0 && !(today.WantedList.Archive != null ? _messenger.ClosingDone : _wanted.Solved)) return;
            _dayTransition.Begin();
        }

        /// <summary>오늘 사건의 카드에 이름을 적어 게시판에 남기고, 지난 카드에서 종결 기록과 함께 고친 글을 바꾼다.</summary>
        internal void PinToday()
        {
            _dayTransition.Pin(_calendar.Today);
            _dayTransition.CorrectBoard();
        }

        /// <summary>그날의 직업 목록을 조회하는 동안 검색 입력을 잠근다.</summary>
        public void BeginMatch()
        {
            if (!Usable || Now.JobsReady || !_messenger.AutopsyReceived) return;
            _matching = true;
            _elapsed = 0f;
            Now.Message = _textIdentityMatching;
            GameSound.Play(SoundCue.LookupStart);
            Refresh();
        }

        /// <summary>그날의 모든 피해자에게 직업 필터를 열어 준다.</summary>
        private void EndMatch()
        {
            _matching = false;
            for (int i = 0; i < _calendar.CaseCount; i++)
                _inquiries.Of(_calendar.CaseAt(i)).JobsReady = true;
            Now.Message = _textIdentityJobs;
        }

        /// <summary>현재 언어의 직업 순서에 맞춰 조건을 복원하고 검색을 눌렀으면 해당하는 사람을 찾는다. 명단의 줄 수보다 많으면 비우고 _tooMany를 켠다.</summary>
        private void FilterPeople()
        {
            if (Now.SelectedJob is TableEntryReference job)
                Now.Picks[IdentityCase.JOB] = Array.FindIndex(Case.Options(IdentityCase.JOB), item => item.TableEntryReference.Equals(job));
            Now.Found.Clear();
            if (!_awaitingHandover && Now.Searched)
                for (int i = 0; i < Case.PeopleCount; i++)
                    if ((Now.Deceased || !Case.IsDeceased(i)) && Case.Matches(i, Now.Picks, Now.Marks)) Now.Found.Add(i);
            _tooMany = Now.Found.Count > _rows.Length;
            if (_tooMany) Now.Found.Clear();
            Now.FirstRow = Mathf.Min(Now.FirstRow, LastOffset);
        }

        /// <summary>줄마다 선택, 임시 제외, 오답, 다른 피해자와의 중복 상태를 구분한다.</summary>
        private void ShowRow(int row)
        {
            int offset = Now.FirstRow + row;
            if (offset >= Now.Found.Count)
            {
                _rows[row].Show(null, false, false, Color.black);
                return;
            }
            int person = Now.Found[offset];
            bool closed = IsClosed(person);
            bool excluded = Now.Excluded.Contains(person);
            string work = closed ? (IsTaken(person) ? _textIdentityTaken : _textIdentityRejected).GetLocalizedString() : Case.WorkplaceOf(person);
            string text = RowText(person, work);
            if (excluded && !closed) text = $"<s>{text}</s>";
            _rows[row].Show(text, Now.Person == person, Usable && !closed, excluded || closed ? _closedText : Color.black);
        }

        /// <summary>실종자 번호 person의 이름, 나이, 직업과 근무지 자리의 글 work를 현재 배치에 맞춘 명단 한 줄로 반환한다.</summary>
        private string RowText(int person, string work)
        {
            string name = Case.NameOf(person);
            return _stacked
                ? $"<b>{name}</b>  ·  {Case.AgeOf(person)}\n{Case.JobOf(person)}  /  {work}"
                : $"<b>{name}</b><pos=33%>{Case.AgeOf(person)}<pos=40%>{Case.JobOf(person)}<pos=61%>{work}";
        }

        /// <summary>필터와 페이지, 실제 신고 내용, 현재 확정 가능한 동작을 표시한다.</summary>
        private void Refresh()
        {
            _awaitingHandover = _desktop.AwaitingHandover;
            bool received = _messenger.AutopsyReceived;
            if (received && !_autopsyShown && !Confirmed &&
                (Now.Person != NONE || (Now.Searched && Now.AnyPicked)))
                _messenger.NoteSearched(_calendar.Current);
            _autopsyShown = received;
            if (!Confirmed && Now.Person != NONE && IsTaken(Now.Person))
            {
                Now.Person = NONE;
                Now.Message = _textIdentityTaken;
            }
            FilterPeople();
            foreach (Filter filter in _filters)
            {
                int category = filter.Category;
                bool locked = category == IdentityCase.JOB && !Now.JobsReady;
                filter.Show(locked ? null : Case.Options(category), value => category == IdentityCase.FEATURE ? Now.Marks.Contains(value) : Now.Picks[category] == value, Usable);
            }
            _jobExtract.gameObject.SetActive(!Now.JobsReady && _autopsyShown && !_matching);
            _jobExtract.interactable = Usable;
            _jobNotice.text = Now.JobsReady || _jobExtract.gameObject.activeSelf ? "" :
                (_matching ? _textIdentityMatching : _textIdentityJobWait).GetLocalizedString();
            _resetLabel.text = _reset.GetLocalizedString();
            _resetButton.interactable = Usable;
            _searchLabel.text = _textSearch.GetLocalizedString();
            _searchButton.interactable = Usable;
            _scrollbar.gameObject.SetActive(LastOffset > 0);
            if (LastOffset > 0)
            {
                _scrollbar.interactable = Usable;
                _scrollbar.size = (float)_rows.Length / Now.Found.Count;
                _scrollbar.SetValueWithoutNotify((float)Now.FirstRow / LastOffset);
            }
            _notice.text = _awaitingHandover ? _textIdentityHandover.GetLocalizedString() :
                _searching ? "" :
                !Now.Searched ? _textIdentityStart.GetLocalizedString() :
                _tooMany ? _textIdentityMany.GetLocalizedString() :
                Now.Found.Count == 0 ? (SuggestDeceased ? _textDeceasedHint : _textIdentityNone).GetLocalizedString() : "";
            _deceased.gameObject.SetActive(Case.HasDeceased);
            _deceased.interactable = Usable;
            _deceasedLabel.text = _textDeceased.GetLocalizedString();
            _deceasedMark.SetActive(Now.Deceased);

            bool selected = Now.Person != NONE;
            bool excluded = Now.Excluded.Contains(Now.Person);
            RefreshRecords();
            _toggleExclusion.interactable = Usable && selected;
            _excludeLabel.text = (excluded ? _restore : _exclude).GetLocalizedString();
            _submit.interactable = CanSubmit;
            ShowStatus(excluded);
            _layout.InvalidateLayout();
        }

        /// <summary>창 폭에 따른 stacked가 바뀌면 현재 선택과 명단 위치를 유지하면서 표시 형식을 전환한다.</summary>
        internal void SetStacked(bool stacked)
        {
            if (_stacked == stacked) return;
            _stacked = stacked;
            RefreshRecords();
        }

        /// <summary>선택한 실종자와 현재 창의 배치에 맞춰 명단 머리글, 각 행과 신고 내용을 갱신한다.</summary>
        private void RefreshRecords()
        {
            string columns = _columns.GetLocalizedString();
            _columnLabels.text = _stacked
                ? columns.Replace("<pos=33%>", " · ").Replace("<pos=40%>", " · ").Replace("<pos=61%>", " · ")
                : columns;
            if (_searching) Spin();
            else
                for (int i = 0; i < _rows.Length; i++) ShowRow(i);

            bool selected = Now.Person != NONE;
            bool deceased = selected && Case.IsDeceased(Now.Person);
            int lines = deceased ? _lines : DETAIL_LINES;
            string names = (deceased ? _textDeceasedLabels : _labels).GetLocalizedString();
            string heading = (deceased ? _textDeceasedReport : _report).GetLocalizedString();
            _recordHeading.text = selected ? $"{Case.NameOf(Now.Person)}  ·  {heading}" : heading;
            _detailLabels.text = selected && !_stacked ? string.Join("\n", names.Split('\n').Take(lines)) : "";
            _traits.text = selected ? (lines > 0 ? Case.TraitsOf(Now.Person) : "") : _guide.GetLocalizedString();
            _workplace.text = selected && lines > 1 ? Case.WorkplaceOf(Now.Person) : "";
            _reporter.text = selected && lines > 2 ? Case.ReporterOf(Now.Person) : "";
            _note.text = selected && lines > 3 ? Case.NoteOf(Now.Person) : "";
            if (!selected || !_stacked) return;
            string[] labels = names.Split('\n');
            TMP_Text[] values = { _traits, _workplace, _reporter, _note };
            for (int i = 0; i < lines; i++) values[i].text = $"<b>{labels[i]}</b>  {values[i].text}";
        }

        /// <summary>확정 전까지 남은 신원 확인 기회를 표시하고 오답 또는 마지막 기회는 붉게 강조한다.</summary>
        private void ShowStatus(bool excluded)
        {
            bool wrong = Now.Message == _textIdentityWrong;
            _status.color = wrong || (!Confirmed && AttemptsLeft == 1) ? _wrongText : Color.black;
            string message = excluded || Now.Message == null ? "" :
                string.Format(Now.Message.GetLocalizedString(), Confirmed ? OwnerName : Case.JobCount.ToString());
            if (Confirmed || _awaitingHandover)
            {
                _status.text = message;
                return;
            }

            string left = AttemptsText;
            if (wrong) message = (SuggestDeceased ? _textDeceasedShort : _textIdentityRejected).GetLocalizedString();
            _status.text = message.Length == 0 ? left : message + "\n" + left;
        }
    }
}
