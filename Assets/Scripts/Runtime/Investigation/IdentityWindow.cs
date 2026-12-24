using System.Collections.Generic;
using System;

using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈과 시신에서 알아낸 값으로 실종자 명단을 검색해 눈 주인의 신원을 확인하는 컴퓨터 창.</summary>
    public sealed class IdentityWindow : MonoBehaviour
    {
        private const int NONE = IdentityCase.NONE;

        /// <summary>누르면 골라지는 칸 하나의 글과 선택 표시</summary>
        [Serializable]
        private sealed class Option
        {
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _text;
            [SerializeField] private GameObject _mark;

            /// <summary>글 text와 선택 여부 chosen, 조작 가능 여부 usable을 칸에 표시한다. 글이 없으면 칸을 숨긴다.</summary>
            internal void Show(string text, bool chosen, bool usable)
            {
                _button.gameObject.SetActive(text != null);
                _text.text = text;
                _text.color = chosen ? Color.white : Color.black;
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
        [SerializeField] private LocalizedString _textIdentityGuide;
        [SerializeField] private LocalizedString _textIdentityNone;
        [SerializeField] private LocalizedString _textIdentityMany;
        [SerializeField] private LocalizedString _textIdentityPick;
        [SerializeField] private LocalizedString _textIdentityWait;
        [SerializeField] private LocalizedString _textIdentityDone;
        [SerializeField] private LocalizedString _textIdentityWrong;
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

        [Header("검색")]
        [Tooltip("검색 값 칸. 직업, 나이대, 주 사용 손, 신체 특징, 성별의 값 순서대로 이어서 둔다. 직업은 늘 앞의 여섯 칸을 쓴다")]
        [SerializeField] private Option[] _values;
        [SerializeField] private Button _search;
        [Tooltip("결과 줄. 맞는 사람이 이 수보다 많으면 너무 많다고 알린다")]
        [SerializeField] private Option[] _rows;
        [Tooltip("명단 자리에 나오는 안내")]
        [SerializeField] private TMP_Text _notice;
        [SerializeField] private TMP_Text _note;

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

        [Header("검색 연출 시간")]
        [SerializeField, Min(0f)] private float _spinSeconds = 0.8f;
        [SerializeField, Min(0.01f)] private float _stopSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float _swapSeconds = 0.05f;

        [Header("직업 버튼 연출")]
        [Tooltip("직업 버튼이 나오기 전에 직업 줄에 보이는 안내")]
        [SerializeField] private TMP_Text _jobNotice;
        [Tooltip("검안서를 받으면 직업 줄에 나오는 단추. 누르면 직업 버튼이 나온다")]
        [SerializeField] private Button _jobExtract;
        [Tooltip("명단 대조를 시작하고 첫 직업 버튼이 나올 때까지의 시간")]
        [SerializeField, Min(0f)] private float _matchSeconds = 0.8f;
        [Tooltip("직업 버튼이 하나씩 나오는 간격")]
        [SerializeField, Min(0.01f)] private float _jobSeconds = 0.2f;

        private readonly int[] _picks = new int[IdentityCase.CATEGORY_COUNT];
        private readonly List<int> _found = new List<int>();
        private int _person = NONE;
        private int _photo;
        private bool _autopsyShown;
        private bool _awaitingHandover;
        private LocalizedString _listMessage;
        private LocalizedString _message;
        private bool _searching;
        private float _elapsed;
        private float _nextSwap;
        private int _stopped;
        private bool _matching;
        private bool _jobsReady;
        private int _jobsShown;

        private IdentityCase Case => _calendar.Today.Identity;
        internal bool Confirmed { get; private set; }
        internal string OwnerName => Case.NameOf(_person);

        void Awake()
        {
            Array.Fill(_picks, NONE);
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
            if (stopped > 0 && stopped >= _found.Count)
            {
                _searching = false;
                GameSound.Play(_found.Count > 0 ? SoundCue.RecordReturn : SoundCue.OrbWrong);
                Refresh();
                return;
            }
            if (stopped == _stopped && _elapsed < _nextSwap) return;
            _stopped = stopped;
            _nextSwap = _elapsed + _swapSeconds;
            Spin();
        }

        /// <summary>검색 값 칸 번호 index를 고르거나 다시 눌러 비운다. 값이 바뀌면 지난 결과를 지운다.</summary>
        public void SelectValue(int index)
        {
            int category = 0;
            while (index >= Case.SlotCount(category)) index -= Case.SlotCount(category++);
            _picks[category] = _picks[category] == index ? NONE : index;
            ClearResult(_textIdentityStart);
            _message = _textIdentityGuide;
            Refresh();
        }

        /// <summary>고른 값에 맞는 사람을 명단에서 모으고 검색 연출을 시작한다. 결과나 안내 문구를 바꾼다.</summary>
        public void Search()
        {
            ClearResult(_textIdentityNone);
            _message = _textIdentityGuide;
            int picked = 0;
            foreach (int pick in _picks) if (pick != NONE) picked++;
            for (int i = 0; i < Case.PeopleCount; i++) if (Case.Matches(i, _picks)) _found.Add(i);
            if (picked < Case.MinimumPicks || _found.Count > _rows.Length) ClearResult(_textIdentityMany);
            _searching = true;
            _elapsed = _nextSwap = 0f;
            _stopped = 0;
            GameSound.Play(SoundCue.Select);
            Refresh();
            Spin();
        }

        /// <summary>결과에서 누른 줄 번호 index의 사람을 고르고 비고와 다음에 할 일을 보여 준다.</summary>
        public void SelectPerson(int index)
        {
            _person = _found[index];
            _message = _messenger.AutopsyReceived ? _textIdentityPick : _textIdentityWait;
            Refresh();
        }

        /// <summary>받은 순서 index의 사진을 골라 조사 글을 보여 준다. 이미 고른 사진이면 사진 창에서 크게 연다.</summary>
        public void SelectPhoto(int index)
        {
            if (_photo == index)
            {
                _desktop.OpenPhotos();
                _photos.SelectSite(index);
                return;
            }
            _photo = index;
            Refresh();
        }

        /// <summary>고른 사람이 눈 주인이면 신원을 확정하고, 아니면 결과를 지워 다시 검색하게 한다.</summary>
        public void Submit()
        {
            Confirmed = Case.IsOwner(_person);
            _message = Confirmed ? _textIdentityDone : _textIdentityWrong;
            GameSound.Play(Confirmed ? SoundCue.Select : SoundCue.OrbWrong);
            if (!Confirmed) ClearResult(_textIdentityStart);
            else _desktop.UpdateDocument();
            Refresh();
        }

        /// <summary>오늘 업무를 마치고 다음 날로 넘어간다.</summary>
        public void FinishDay() => _dayTransition.Begin();

        /// <summary>창을 열어 둔 채 검안서를 받으면 특징을 바로 적고, 고른 사람이 있으면 확정할 수 있다고 안내한다.</summary>
        private void ShowAutopsy()
        {
            if (_person != NONE && !Confirmed) _message = _textIdentityPick;
            Refresh();
        }

        /// <summary>직업 산출 단추를 누르면 지난 검색 결과를 지우고 명단에서 직업을 찾는 연출을 시작한다. 연출 상태와 안내를 바꾼다.</summary>
        public void BeginMatch()
        {
            ClearResult(_textIdentityStart);
            _message = _textIdentityMatching;
            _matching = true;
            _elapsed = _nextSwap = 0f;
            _jobsShown = 0;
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
            if (shown == _jobsShown && _elapsed < _nextSwap) return;
            _nextSwap = _elapsed + _swapSeconds;
            if (shown != _jobsShown)
            {
                _jobsShown = shown;
                GameSound.Play(SoundCue.DeskClick);
                Refresh();
            }
            Spin();
        }

        /// <summary>연출을 끝내고 직업 버튼을 모두 고를 수 있는 상태로 바꾼다. 안내에는 찾은 직업의 수가 나온다.</summary>
        private void EndMatch()
        {
            _matching = false;
            _jobsReady = true;
            _message = _textIdentityJobs;
        }

        /// <summary>검색 결과와 고른 사람을 비우고 명단 자리의 안내를 message로 바꾼다.</summary>
        private void ClearResult(LocalizedString message)
        {
            _found.Clear();
            _person = NONE;
            _listMessage = message;
        }

        /// <summary>멈춘 줄에는 결과를, 나머지 줄에는 명단에서 무작위로 고른 사람을 표시한다.</summary>
        private void Spin()
        {
            for (int i = 0; i < _rows.Length; i++)
                _rows[i].Show(Case.LineOf(i < _stopped && i < _found.Count ? _found[i] : UnityEngine.Random.Range(0, Case.PeopleCount)), false, false);
        }

        /// <summary>고른 값과 검색 결과, 검안서 수신과 확정 여부로 창의 모든 칸과 안내를 갱신한다.</summary>
        private void Refresh()
        {
            _awaitingHandover = _desktop.AwaitingHandover;
            bool usable = !_awaitingHandover && !Confirmed && !_searching && !_matching;
            int slot = 0;
            for (int category = 0; category < _picks.Length; category++)
            {
                LocalizedString[] options = Case.Options(category);
                int shown = category != IdentityCase.JOB || _jobsReady ? options.Length : _jobsShown;
                for (int i = 0; i < Case.SlotCount(category); i++)
                    _values[slot++].Show(i < shown ? options[i].GetLocalizedString() : null, _picks[category] == i, usable);
            }
            bool extractable = _messenger.AutopsyReceived && !_jobsReady && !_matching;
            _jobExtract.gameObject.SetActive(extractable);
            _jobExtract.interactable = usable;
            _jobNotice.text = extractable || _jobsReady || _jobsShown > 0 ? "" : (_matching ? _textIdentityMatching : _textIdentityJobWait).GetLocalizedString();
            for (int i = 0; i < _rows.Length; i++)
                _rows[i].Show(i < _found.Count ? Case.LineOf(_found[i]) : null, i < _found.Count && _found[i] == _person, usable);
            _notice.text = _searching || _matching || _found.Count > 0 ? "" : (_awaitingHandover ? _textIdentityHandover : _listMessage ?? _textIdentityStart).GetLocalizedString();
            _note.text = _person == NONE ? "" : Case.NoteOf(_person);
            for (int i = 0; i < _thumbnails.Length; i++)
            {
                _photos.Project(_thumbnails[i].Photo, i);
                _thumbnails[i].Show(i < _photos.Received, i == _photo ? _pickedBorder : _plainBorder);
            }
            _eyeFacts.text = _photos.Received > 0 ? _photos.SurveyOf(_photo) : _textIdentityNoPhoto.GetLocalizedString();
            _autopsyShown = _messenger.AutopsyReceived;
            _bodyFacts.text = _messenger.AutopsyReceived
                ? string.Join("\n", Array.ConvertAll(Case.BodyFacts, key => key.GetLocalizedString())) : _textIdentityNoAutopsy.GetLocalizedString();
            _search.interactable = usable;
            bool dayOver = Confirmed && _calendar.HasNext;
            _submit.gameObject.SetActive(!dayOver);
            _finishDay.SetActive(dayOver);
            _submit.interactable = usable && _person != NONE && _messenger.AutopsyReceived;
            _status.text = _awaitingHandover ? "" : string.Format((_message ?? _textIdentityGuide).GetLocalizedString(), Confirmed ? OwnerName : Case.JobCount.ToString());
        }
    }
}
