using System.Collections.Generic;
using System;

using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈과 시신에서 알아낸 값으로 실종자 명단을 검색해 눈 주인의 신원을 확인하는 컴퓨터 창.</summary>
    public sealed class IdentityWindow : MonoBehaviour
    {
        private const int NONE = IdentityCase.NONE;

        /// <summary>눈 하나의 검색 값과 결과, 확정 여부</summary>
        private sealed class Inquiry
        {
            internal int[] Picks { get; } = new int[IdentityCase.CATEGORY_COUNT];
            internal TableEntryReference? SelectedJob { get; set; }
            internal List<int> Found { get; } = new List<int>();
            // 신원을 확정하려다 틀린 사람들. 다시 검색해도 고르지 못하게 한다.
            internal HashSet<int> Rejected { get; } = new HashSet<int>();
            internal int Person { get; set; } = NONE;
            internal int Photo { get; set; }
            internal LocalizedString ListMessage { get; set; }
            internal LocalizedString Message { get; set; }
            internal bool JobsReady { get; set; }
            internal int JobsShown { get; set; }
            internal bool Confirmed { get; set; }

            /// <summary>검색 값을 모두 비운 상태로 만든다.</summary>
            public Inquiry()
            {
                Array.Fill(Picks, NONE);
            }
        }

        /// <summary>누르면 골라지는 칸 하나의 글과 선택 표시</summary>
        [Serializable]
        private sealed class Option
        {
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _text;
            [SerializeField] private GameObject _mark;

            /// <summary>글 text와 선택 여부 chosen, 조작 가능 여부 usable을 칸에 표시한다. 고르지 않은 칸의 글은 ink 색이고 글이 없으면 칸을 숨긴다.</summary>
            internal void Show(string text, bool chosen, bool usable, Color ink)
            {
                _button.gameObject.SetActive(text != null);
                _text.text = text;
                _text.color = chosen ? Color.white : ink;
                _mark.SetActive(chosen);
                _button.interactable = usable;
            }
        }

        /// <summary>받은 사진 한 장의 축소판과 선택 테두리</summary>
        [Serializable]
        private sealed class Thumbnail
        {
            [SerializeField] private GameObject _slot;
            [SerializeField] private RawImage _photo;
            [SerializeField] private Image _border;

            internal RawImage Photo => _photo;

            /// <summary>받은 사진인지 received에 따라 칸을 보이거나 숨기고 테두리를 color로 칠한다.</summary>
            internal void Show(bool received, Color color)
            {
                _slot.SetActive(received);
                _border.color = color;
            }
        }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textIdentityStart;
        [SerializeField] private LocalizedString _textIdentityTaken;
        [SerializeField] private LocalizedString _textIdentityGuide;
        [SerializeField] private LocalizedString _textIdentityNone;
        [SerializeField] private LocalizedString _textIdentityMany;
        [Tooltip("고른 조건이 모자랄 때의 안내. {0}은 골라야 하는 최소 가짓수")]
        [SerializeField] private LocalizedString _textIdentityFew;
        [SerializeField] private LocalizedString _textIdentityPick;
        [SerializeField] private LocalizedString _textIdentityWait;
        [SerializeField] private LocalizedString _textIdentityDone;
        [SerializeField] private LocalizedString _textIdentityWrong;
        [SerializeField] private LocalizedString _textIdentityRejected;
        [Tooltip("명단에 고를 수 있는 사람이 남지 않았을 때의 안내")]
        [SerializeField] private LocalizedString _textIdentityNobody;
        [SerializeField] private LocalizedString _textIdentityMatching;
        [SerializeField] private LocalizedString _textIdentityJobs;
        [SerializeField] private LocalizedString _textIdentityJobWait;
        [SerializeField] private LocalizedString _textIdentityHandover;
        [SerializeField] private LocalizedString _textIdentityNoPhoto;
        [SerializeField] private LocalizedString _textIdentityNoAutopsy;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private PhotoInvestigation _photos;
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private DayTransition _dayTransition;
        [Tooltip("수배 전단을 쓰는 날에는 보고를 마쳐야 하루가 끝난다")]
        [SerializeField] private WantedWindow _wanted;

        [Header("검색")]
        [Tooltip("검색 값 칸. 직업, 나이대, 주 사용 손, 신체 특징, 성별의 값 순서대로 이어서 둔다. 직업은 늘 앞의 여섯 칸을 쓴다")]
        [SerializeField] private Option[] _values;
        [SerializeField] private Button _search;
        [Tooltip("결과 줄. 맞는 사람이 이 수보다 많으면 너무 많다고 알린다")]
        [SerializeField] private Option[] _rows;
        [Tooltip("명단 자리에 나오는 안내")]
        [SerializeField] private TMP_Text _notice;
        [SerializeField] private TMP_Text _note;
        [Tooltip("고를 수 없는 사람의 줄에서 이유를 적는 자리. 줄 너비에 대한 백분율")]
        [SerializeField, Range(0, 100)] private int _markPosition = 78;
        [Tooltip("고를 수 없는 사람의 글 색")]
        [SerializeField] private Color _closedText = new Color32(110, 110, 110, 255);

        [Header("알아낸 것과 제출")]
        [Tooltip("받은 순서대로 놓은 사진 축소판")]
        [SerializeField] private Thumbnail[] _thumbnails;
        [SerializeField] private Color _pickedBorder = new Color32(0, 44, 149, 255);
        [SerializeField] private Color _plainBorder = new Color32(165, 170, 177, 255);
        [Tooltip("고른 사진의 조사 글")]
        [SerializeField] private TMP_Text _eyeFacts;
        [SerializeField] private TMP_Text _bodyFacts;
        [SerializeField] private Button _submit;
        [Tooltip("신원을 확정하면 신원 확정 단추 대신 나오는, 하루를 마치는 단추. 마지막 날에는 나오지 않는다")]
        [SerializeField] private GameObject _finishDay;
        [SerializeField] private TMP_Text _status;
        [Tooltip("신원이 틀렸다는 안내의 글 색")]
        [SerializeField] private Color _wrongText = new Color32(168, 24, 24, 255);

        [Header("검색 연출 시간")]
        [SerializeField, Min(0f)] private float _spinSeconds = 0.8f;
        [SerializeField, Min(0.01f)] private float _stopSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float _swapSeconds = 0.05f;

        [Header("직업 버튼 연출")]
        [Tooltip("직업 버튼이 나오기 전에 직업 줄에 보이는 안내")]
        [SerializeField] private TMP_Text _jobNotice;
        [Tooltip("검안 정보를 받으면 직업 줄에 나오는 단추. 누르면 직업 버튼이 나온다")]
        [SerializeField] private Button _jobExtract;
        [Tooltip("명단 대조를 시작하고 첫 직업 버튼이 나올 때까지의 시간")]
        [SerializeField, Min(0f)] private float _matchSeconds = 0.8f;
        [Tooltip("직업 버튼이 하나씩 나오는 간격")]
        [SerializeField, Min(0.01f)] private float _jobSeconds = 0.2f;

        private readonly CaseStates<Inquiry> _inquiries = new CaseStates<Inquiry>();
        // 오늘 신원을 확정한 사람들의 이름 key. 다른 눈의 주인으로 다시 고르지 못하게 한다.
        private readonly HashSet<TableEntryReference> _identified = new HashSet<TableEntryReference>();
        private bool _autopsyShown;
        private bool _awaitingHandover;
        private bool _searching;
        private float _elapsed;
        private float _nextSwap;
        private int _stopped;
        private bool _matching;

        private Inquiry Now => _inquiries.Of(_calendar.Current);
        private IdentityCase Case => _calendar.Current.Identity;
        internal bool Confirmed => Now.Confirmed;
        /// <summary>검색하거나 직업을 산출하는 중이라 눈을 바꿀 수 없는지</summary>
        internal bool Busy => _searching || _matching;
        /// <summary>오늘 할 일을 모두 마쳐 다음 날로 넘어갈 수 있는지</summary>
        internal bool DayOver => AllConfirmed() && _calendar.HasNext &&
            ((_calendar.Today.Apps & DesktopApps.WantedList) == 0 || _wanted.Solved);
        internal string OwnerName => Case.NameOf(Now.Person);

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
            if (_awaitingHandover && !_desktop.AwaitingHandover) Refresh();
            if (_matching)
            {
                TickMatch();
                return;
            }
            if (!_searching)
            {
                if (_autopsyShown != _messenger.AutopsyReceived) ShowAutopsy();
                return;
            }
            _elapsed += Time.unscaledDeltaTime;
            int stopped = _elapsed < _spinSeconds ? 0 : 1 + (int)((_elapsed - _spinSeconds) / _stopSeconds);
            if (stopped > 0 && stopped >= Now.Found.Count)
            {
                _searching = false;
                // 조회가 끝난 소리를 고를 사람이 있을 때와 없을 때로 나눠 낸다.
                GameSound.Play(Now.Found.Exists(person => !IsClosed(person)) ? SoundCue.LookupDone : SoundCue.LookupFail);
                Refresh();
                return;
            }
            if (stopped == _stopped && _elapsed < _nextSwap) return;
            _stopped = stopped;
            _nextSwap = _elapsed + _swapSeconds;
            Spin();
        }

        /// <summary>사건 day의 신원을 확정했으면 참을 반환한다.</summary>
        internal bool IsConfirmed(CaseDay day) => _inquiries.Of(day).Confirmed;

        /// <summary>오늘 맡은 모든 눈의 신원을 확정했으면 참을 반환한다.</summary>
        private bool AllConfirmed()
        {
            for (int i = 0; i < _calendar.CaseCount; i++)
                if (!IsConfirmed(_calendar.CaseAt(i))) return false;
            return true;
        }

        /// <summary>실종자 번호 person이 다른 눈의 주인으로 이미 확정됐으면 참을 반환한다.</summary>
        private bool IsTaken(int person) => !(Confirmed && person == Now.Person) && _identified.Contains(Case.KeyOf(person));

        /// <summary>실종자 번호 person이 다른 눈의 주인이거나 이 눈에서 이미 틀려 고를 수 없으면 참을 반환한다.</summary>
        private bool IsClosed(int person) => IsTaken(person) || Now.Rejected.Contains(person);

        /// <summary>창이 열려 있으면 바꾼 눈의 검색 값과 결과로 다시 그린다. 그사이 그 눈의 검안 정보가 왔으면 안내도 맞춘다.</summary>
        internal void ShowCase()
        {
            if (!isActiveAndEnabled) return;
            if (_messenger.AutopsyReceived) ShowAutopsy();
            else Refresh();
        }

        /// <summary>검색 값 칸 번호 index를 고르거나 다시 눌러 비운다. 값이 바뀌면 지난 결과를 지운다.</summary>
        public void SelectValue(int index)
        {
            int category = 0;
            while (index >= Case.SlotCount(category)) index -= Case.SlotCount(category++);
            Now.Picks[category] = Now.Picks[category] == index ? NONE : index;
            if (category == IdentityCase.JOB)
                Now.SelectedJob = Now.Picks[category] == NONE ? null : Case.Options(category)[index].TableEntryReference;
            ClearResult(_textIdentityStart);
            Now.Message = _textIdentityGuide;
            Refresh();
        }

        /// <summary>고른 값에 맞는 사람을 명단에서 모으고 검색 연출을 시작한다. 결과나 안내 문구를 바꾸고, 조건을 갖췄으면 메신저에 알린다.</summary>
        public void Search()
        {
            ClearResult(_textIdentityNone);
            Now.Message = _textIdentityGuide;
            int picked = 0;
            foreach (int pick in Now.Picks) if (pick != NONE) picked++;
            for (int i = 0; i < Case.PeopleCount; i++) if (Case.Matches(i, Now.Picks)) Now.Found.Add(i);
            if (picked < Case.MinimumPicks) ClearResult(_textIdentityFew);
            else if (Now.Found.Count > _rows.Length) ClearResult(_textIdentityMany);
            // 조건을 갖춘 검색이면 뒤늦게 나온 물건의 연락이 이어지게 한다.
            if (picked >= Case.MinimumPicks) _messenger.NoteSearched(_calendar.Current);
            _searching = true;
            _elapsed = _nextSwap = 0f;
            _stopped = 0;
            // 조회를 시작하는 소리를 낸다.
            GameSound.Play(SoundCue.LookupStart);
            Refresh();
            Spin();
        }

        /// <summary>결과에서 누른 줄 번호 index의 사람을 고르고 비고와 다음에 할 일을 보여 준다.</summary>
        public void SelectPerson(int index)
        {
            Now.Person = Now.Found[index];
            Now.Message = _messenger.AutopsyReceived ? _textIdentityPick : _textIdentityWait;
            Refresh();
        }

        /// <summary>받은 순서 index의 사진을 선택해 해당 사진의 조사 글과 테두리를 갱신한다.</summary>
        public void SelectPhoto(int index)
        {
            if (Now.Photo == index) return;
            Now.Photo = index;
            Refresh();
        }

        /// <summary>고른 사람이 눈 주인이면 신원을 확정하고, 아니면 그 사람만 못 고르게 하고 명단을 남겨 바로 다시 고르게 한다.</summary>
        public void Submit()
        {
            Now.Confirmed = Case.IsOwner(Now.Person);
            if (Confirmed) _identified.Add(Case.KeyOf(Now.Person));
            Now.Message = Confirmed ? _textIdentityDone : _textIdentityWrong;
            if (!Confirmed)
            {
                // 틀렸을 때만 소리를 내고 맞게 확정하면 내지 않는다.
                GameSound.Play(SoundCue.LookupFail);
                // 틀린 사람을 기억하고 선택만 비운다.
                Now.Rejected.Add(Now.Person);
                Now.Person = NONE;
            }
            else _desktop.UpdateDocument();
            Refresh();
            // 신원을 모두 확정하면 수배 전단을 쓰는 날에는 그 연락이 이어진다.
            if (AllConfirmed()) _messenger.OfferWanted();
        }

        /// <summary>오늘 업무를 마치고 다음 날로 넘어간다.</summary>
        public void FinishDay() => _dayTransition.Begin();

        /// <summary>창을 열어 둔 채 검안 정보를 받으면 특징을 바로 적고, 고른 사람이 있으면 확정할 수 있다고 안내한다.</summary>
        private void ShowAutopsy()
        {
            if (Now.Person != NONE && !Confirmed) Now.Message = _textIdentityPick;
            Refresh();
        }

        /// <summary>직업 산출 단추를 누르면 지난 검색 결과를 지우고 명단에서 직업을 찾는 연출을 시작한다. 연출 상태와 안내를 바꾼다.</summary>
        public void BeginMatch()
        {
            ClearResult(_textIdentityStart);
            Now.Message = _textIdentityMatching;
            _matching = true;
            _elapsed = _nextSwap = 0f;
            Now.JobsShown = 0;
            Refresh();
            Spin();
        }

        /// <summary>지난 시간에 맞춰 직업 버튼을 왼쪽부터 하나씩 늘리고 명단의 이름을 바꾼다. 모두 나오면 연출을 마친다.</summary>
        private void TickMatch()
        {
            _elapsed += Time.unscaledDeltaTime;
            int shown = _elapsed < _matchSeconds ? 0 : 1 + (int)((_elapsed - _matchSeconds) / _jobSeconds);
            if (shown > Case.JobCount)
            {
                EndMatch();
                GameSound.Play(SoundCue.RecordReturn);
                Refresh();
                return;
            }
            if (shown == Now.JobsShown && _elapsed < _nextSwap) return;
            _nextSwap = _elapsed + _swapSeconds;
            if (shown != Now.JobsShown)
            {
                Now.JobsShown = shown;
                GameSound.Play(SoundCue.DeskClick);
                Refresh();
            }
            Spin();
        }

        /// <summary>연출을 끝내고 직업 버튼을 모두 고를 수 있는 상태로 바꾼다. 안내에는 찾은 직업의 수가 나온다.</summary>
        private void EndMatch()
        {
            _matching = false;
            Now.JobsReady = true;
            Now.Message = _textIdentityJobs;
        }

        /// <summary>검색 결과와 고른 사람을 비우고 명단 자리의 안내를 message로 바꾼다.</summary>
        private void ClearResult(LocalizedString message)
        {
            Now.Found.Clear();
            Now.Person = NONE;
            Now.ListMessage = message;
        }

        /// <summary>멈춘 줄에는 결과를, 나머지 줄에는 명단에서 무작위로 고른 사람을 표시한다.</summary>
        private void Spin()
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                if (i < _stopped && i < Now.Found.Count) ShowRow(i, false);
                else _rows[i].Show(Case.LineOf(UnityEngine.Random.Range(0, Case.PeopleCount)), false, false, Color.black);
            }
        }

        /// <summary>결과 줄 번호 row에 찾은 사람을 표시하고 usable이면 고를 수 있게 한다. 다른 눈의 주인으로 확정됐거나 이미 틀린 사람은 표시를 붙여 흐리게 하고 고르지 못하게 한다.</summary>
        private void ShowRow(int row, bool usable)
        {
            if (row >= Now.Found.Count)
            {
                _rows[row].Show(null, false, usable, Color.black);
                return;
            }
            int person = Now.Found[row];
            bool taken = IsTaken(person);
            bool closed = IsClosed(person);
            string mark = taken ? _textIdentityTaken.GetLocalizedString()
                : closed ? "<color=#" + ColorUtility.ToHtmlStringRGB(_wrongText) + ">" + _textIdentityRejected.GetLocalizedString() + "</color>" : "";
            _rows[row].Show(Case.LineOf(person) + "<pos=" + _markPosition + "%>" + mark, person == Now.Person, usable && !closed, closed ? _closedText : Color.black);
        }

        /// <summary>고른 값과 검색 결과, 검안 정보 수신과 확정 여부로 창의 모든 칸과 안내를 갱신한다.</summary>
        private void Refresh()
        {
            if (!Confirmed && Now.Person != NONE && IsTaken(Now.Person))
            {
                Now.Person = NONE;
                Now.Message = _textIdentityTaken;
            }
            _awaitingHandover = _desktop.AwaitingHandover;
            bool usable = !_awaitingHandover && !Confirmed && !_searching && !_matching;
            int slot = 0;
            for (int category = 0; category < Now.Picks.Length; category++)
            {
                LocalizedString[] options = Case.Options(category);
                // 언어마다 직업의 정렬 순서가 달라서 같은 항목의 새 위치를 찾는다.
                if (category == IdentityCase.JOB && Now.SelectedJob is TableEntryReference job)
                    Now.Picks[category] = Array.FindIndex(options, option => option.TableEntryReference.Equals(job));
                int shown = category != IdentityCase.JOB || Now.JobsReady ? options.Length : Now.JobsShown;
                for (int i = 0; i < Case.SlotCount(category); i++)
                    _values[slot++].Show(i < shown ? options[i].GetLocalizedString() : null, Now.Picks[category] == i, usable, Color.black);
            }
            bool extractable = _messenger.AutopsyReceived && !Now.JobsReady && !_matching;
            _jobExtract.gameObject.SetActive(extractable);
            _jobExtract.interactable = usable;
            _jobNotice.text = extractable || Now.JobsReady || Now.JobsShown > 0 ? "" : (_matching ? _textIdentityMatching : _textIdentityJobWait).GetLocalizedString();
            for (int i = 0; i < _rows.Length; i++) ShowRow(i, usable);
            _notice.text = _searching || _matching || Now.Found.Count > 0 ? "" : string.Format((_awaitingHandover ? _textIdentityHandover : Now.ListMessage ?? _textIdentityStart).GetLocalizedString(), Case.MinimumPicks);
            _note.text = Now.Person == NONE ? "" : Case.NoteOf(Now.Person);
            for (int i = 0; i < _thumbnails.Length; i++)
            {
                if (i < _photos.Received) _photos.Project(_thumbnails[i].Photo, i);
                _thumbnails[i].Show(i < _photos.Received, i == Now.Photo ? _pickedBorder : _plainBorder);
            }
            _eyeFacts.text = _photos.Received > 0 ? _photos.SurveyOf(Now.Photo) : _textIdentityNoPhoto.GetLocalizedString();
            _autopsyShown = _messenger.AutopsyReceived;
            _bodyFacts.text = _messenger.AutopsyReceived
                ? string.Join("\n", Array.ConvertAll(Case.BodyFacts, key => key.GetLocalizedString())) : _textIdentityNoAutopsy.GetLocalizedString();
            _search.interactable = usable;
            _submit.gameObject.SetActive(!DayOver);
            _finishDay.SetActive(DayOver);
            _submit.interactable = usable && Now.Person != NONE && !IsClosed(Now.Person) && _messenger.AutopsyReceived;
            // 찾은 사람을 모두 고를 수 없으면 조건을 바꾸라는 안내가 앞선다.
            bool nobody = !Busy && !Confirmed && Now.Found.Count > 0 && Now.Found.TrueForAll(IsClosed);
            LocalizedString message = nobody ? _textIdentityNobody : Now.Message ?? _textIdentityGuide;
            _status.color = message == _textIdentityNobody || message == _textIdentityWrong ? _wrongText : Color.black;
            _status.text = _awaitingHandover ? "" : string.Format(message.GetLocalizedString(), Confirmed ? OwnerName : Case.JobCount.ToString());
        }
    }
}
