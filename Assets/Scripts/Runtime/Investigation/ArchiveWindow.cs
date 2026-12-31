using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈마다 까마귀가 찍힌 사진을 한 장씩 넣어 경찰 자료를 검색하고, 찾은 기사의 단체 사진에서 한 사람을 골라 확정하는 컴퓨터 창. 틀린 사람을 거듭 확정하면 수사에서 제외된다. 오늘의 눈으로 찾는 날에는 사진을 한 장만 넣고, 사람을 고르지 않는 기사가 나온다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class ArchiveWindow : MonoBehaviour
    {
        private const int NONE = -1;
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        /// <summary>눈 하나의 사진을 넣는 칸과 그 이름</summary>
        [System.Serializable]
        private sealed class Slot
        {
            [SerializeField] private RectTransform _rect;
            [SerializeField] private TMP_Text _label;

            internal RectTransform Rect => _rect;
            internal TMP_Text Label => _label;
            /// <summary>이 칸에 넣을 사진이 나온 눈</summary>
            internal CaseDay Day { get; set; }
            /// <summary>그 눈이 몇 번째로 받은 눈인지</summary>
            internal int Eye { get; set; }
            /// <summary>넣은 사진의 번호</summary>
            internal int Photo { get; set; } = NONE;
        }

        [Header("현지화 문구")]
        [Tooltip("사진을 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textPhotoGuide;
        [Tooltip("다른 눈의 사진을 넣으려 했을 때의 안내")]
        [SerializeField] private LocalizedString _textOtherEye;
        [Tooltip("맞는 사진이 일부일 때의 안내. {0}에 맞는 수가 들어간다")]
        [SerializeField] private LocalizedString _textSome;
        [SerializeField] private LocalizedString _textNone;
        [Tooltip("칸의 이름. {0}에 몇 번째 눈인지가 들어간다")]
        [SerializeField] private LocalizedString _textSlot;
        [Tooltip("크게 보던 사진에서 사진 고르기로 돌아가는 단추")]
        [SerializeField] private LocalizedString _textPhotos;
        [Tooltip("신문을 넘기는 동안의 안내")]
        [SerializeField] private LocalizedString _textSearching;
        [Tooltip("신문을 찾은 뒤 사람을 고르기 전의 안내")]
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("이미 아닌 것으로 밝혀진 사람이 있을 때의 안내")]
        [SerializeField] private LocalizedString _textLastChance;
        [SerializeField] private LocalizedString _textDone;
        [SerializeField] private LocalizedString _textEyes;
        [SerializeField] private LocalizedString _textArticle;
        [Tooltip("맞는 사람을 확정하기 전의 사진 설명")]
        [SerializeField] private LocalizedString _textCaption;
        [Tooltip("맞는 사람을 확정한 뒤의 사진 설명")]
        [SerializeField] private LocalizedString _textCaptionFound;

        [Header("오늘의 눈으로 찾는 날의 문구")]
        [Tooltip("사진을 넣기 전의 안내")]
        [SerializeField] private LocalizedString _textOneGuide;
        [SerializeField] private LocalizedString _textOneNone;
        [Tooltip("기사를 찾은 뒤의 안내. {0}에 보는 기사의 순서가, {1}에 기사의 수가 들어간다")]
        [SerializeField] private LocalizedString _textOneFound;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseMessenger _messenger;

        [Header("찾는 얼굴")]
        [SerializeField] private WantedFace _montage;
        [Tooltip("오늘의 눈으로 찾는 날에 몽타주 대신 넣은 사진을 보이는 칸")]
        [SerializeField] private RawImage _face;
        [SerializeField] private TMP_Text _status;

        [Header("사진 넣기")]
        [Tooltip("기사를 찾기 전에만 보인다")]
        [SerializeField] private GameObject _picker;
        [Tooltip("받은 순서대로 눈마다 하나씩 쓰는 칸")]
        [SerializeField] private Slot[] _slots;
        [Tooltip("받은 눈 사진 수만큼 쓴다")]
        [SerializeField] private RecordPhoto[] _photos;
        [SerializeField] private Button _search;
        private LocalizedString _message;
        private int _same;
        private bool _matched;

        [Header("넘어가는 신문")]
        [SerializeField] private RawImage _page;
        [Tooltip("차례로 되풀이해 넘기는 신문")]
        [SerializeField] private Texture2D[] _pages = new Texture2D[0];
        [Tooltip("기사에서 멈추기까지 넘기는 신문의 수")]
        [SerializeField, Min(1)] private int _turns = 14;
        [Tooltip("처음과 마지막 신문이 머무는 시간(초). 점점 느려진다")]
        [SerializeField] private Vector2 _turnSeconds = new Vector2(0.07f, 0.34f);

        [Header("찾은 기사")]
        [SerializeField] private GameObject _article;
        [Tooltip("오늘의 눈으로 찾는 날에 나오는, 사람을 고르지 않는 기사들. 오래된 것부터 넣는다")]
        [SerializeField] private GameObject[] _plainArticles = new GameObject[0];
        [SerializeField] private Button _previousArticle;
        [SerializeField] private Button _nextArticle;
        [Tooltip("단체 사진의 왼쪽부터 놓은 사람 단추. 단추 색의 Disabled가 아닌 것으로 밝혀진 사람의 색이다")]
        [SerializeField] private Button[] _people;
        [Tooltip("사람 단추를 모두 묶은 것. 답을 기다리는 동안 누르지 못하게 한다")]
        [SerializeField] private CanvasGroup _crowd;
        [Tooltip("고른 사람을 두르는 테두리")]
        [SerializeField] private RectTransform _frame;
        [SerializeField] private TMP_Text _caption;
        [Tooltip("이름이 적힌 자리를 가리는 띠")]
        [SerializeField] private GameObject _cover;
        [Tooltip("맞는 사람을 확정하면 나오는 확대한 얼굴")]
        [SerializeField] private GameObject _closeup;

        [Header("눈 사진")]
        [SerializeField] private GameObject _eyePanel;
        [SerializeField] private RawImage _eyePhoto;
        [SerializeField] private TMP_Text _eyeCaption;

        [Header("단추")]
        [SerializeField] private Button _eyes;
        [SerializeField] private TMP_Text _eyesLabel;
        [SerializeField] private Button _confirm;

        // 확정했다가 아닌 것으로 밝혀진 사람들의 번호
        private readonly HashSet<int> _cleared = new HashSet<int>();
        private readonly List<(CaseDay day, CaseDay.Shot shot, int number)> _shots = new List<(CaseDay, CaseDay.Shot, int)>();
        private int _picked = NONE;
        private int _shot;
        // 넘긴 신문의 수
        private int _turned;
        private float _untilTurn;
        // 보고 있는 기사의 순서
        private int _reading;
        // 오늘의 눈으로 찾은 기사를 마지막까지 넘겨 봤는지
        private bool _readAll;
        // 확정하고 답이나 다시 하기를 기다리는 중인지
        private bool _waiting;
        private bool _solved;

        private ArchiveCase Case => _calendar.Today.Archive;
        /// <summary>검색에 쓴 눈 사진과 그 눈이 몇 번째인지를 칸의 순서대로 담은 목록</summary>
        internal IReadOnlyList<(int eye, CaseDay.Shot shot)> Evidence =>
            _slots.Where(slot => slot.Day != null).Select(slot => (slot.Eye, _shots[slot.Photo].shot)).ToArray();
        private bool Stopped => _turned >= _turns;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();

        void Awake()
        {
            for (int i = 0; i < _people.Length; i++)
            {
                int person = i;
                _people[i].onClick.AddListener(() => Pick(person));
            }
            int eyes = 0;
            int order = 0;
            foreach (CaseDay first in _calendar.DaysSoFar)
                foreach (CaseDay day in first.Others.Prepend(first))
                {
                    order++;
                    if (Case.OnePhoto && first != _calendar.Today) continue;
                    CaseDay.Shot[] shots = day.Frames.SelectMany(frame => frame.Photos).Take(day.PhotoTotal).ToArray();
                    for (int i = 0; i < shots.Length; i++) _shots.Add((day, shots[i], i + 1));
                    if (eyes >= _slots.Length) continue;
                    _slots[eyes].Eye = order;
                    _slots[eyes++].Day = day;
                }
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Rect.gameObject.SetActive(i < eyes);
                _slots[i].Label.gameObject.SetActive(i < eyes);
            }
            foreach (RecordPhoto photo in _photos)
            {
                photo.Clicked += Enlarge;
                photo.Dropped += Drop;
            }
            _search.onClick.AddListener(Search);
            _previousArticle.onClick.AddListener(() => TurnArticle(-1));
            _nextArticle.onClick.AddListener(() => TurnArticle(1));
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            if (!_matched || Stopped) return;
            _untilTurn -= Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            if (_untilTurn > 0f) return;
            _turned++;
            _untilTurn = Mathf.Lerp(_turnSeconds.x, _turnSeconds.y, (float)_turned / _turns);
            GameSound.Play(Stopped ? SoundCue.LookupDone : SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>기사나 사진 고르기와 이제까지 받은 눈 사진을 번갈아 보인다.</summary>
        public void ToggleEyes()
        {
            _eyePanel.SetActive(!_eyePanel.activeSelf);
            Refresh();
        }

        /// <summary>다음 눈 사진으로 넘긴다.</summary>
        public void NextEye() => TurnEye(1);

        /// <summary>이전 눈 사진으로 넘긴다.</summary>
        public void PreviousEye() => TurnEye(-1);

        /// <summary>고른 사람을 확정한다. 맞으면 얼굴과 이름을 드러내고 이어지는 대화를 시작하며, 틀리면 오세림의 답이 올 때까지 사진을 잠근다.</summary>
        public void Confirm()
        {
            int person = _picked;
            if (Case.Matches(person))
            {
                _solved = true;
                GameSound.Play(SoundCue.LookupDone);
                Refresh();
                _messenger.FinishArchive(Case);
                return;
            }
            _waiting = true;
            Refresh();
            _messenger.RejectArchive(_cleared.Count + 1 < Case.Chances ? Case.WrongReply : Case.RemovedReply, () => ReceiveAnswer(person));
        }

        /// <summary>누른 사진 photo를 크게 보인다.</summary>
        private void Enlarge(RecordPhoto photo)
        {
            _shot = System.Array.IndexOf(_photos, photo);
            _eyePanel.SetActive(true);
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>끌던 사진 photo를 놓은 자리의 칸에 넣는다. 다른 눈의 칸이면 돌려보내고, 칸 밖이면 넣었던 칸에서 뺀다.</summary>
        private void Drop(RecordPhoto photo)
        {
            int index = System.Array.IndexOf(_photos, photo);
            Slot target = System.Array.Find(_slots, slot => slot.Day != null && photo.IsOver(slot.Rect));
            _message = null;
            if (target != null && target.Day != _shots[index].day)
            {
                _message = _textOtherEye;
                GameSound.Play(SoundCue.LookupFail);
            }
            else
            {
                foreach (Slot slot in _slots) if (slot.Photo == index) slot.Photo = NONE;
                if (target != null) target.Photo = index;
                GameSound.Play(SoundCue.PhotoTurn);
            }
            Refresh();
        }

        /// <summary>넣은 사진 가운데 찾는 사진의 수를 센다. 모두 맞으면 신문을 넘기기 시작하고, 아니면 맞는 수만 알린다.</summary>
        private void Search()
        {
            Slot[] used = _slots.Where(slot => slot.Day != null).ToArray();
            _same = used.Count(slot => Case.Accepts(_shots[slot.Photo].shot, _shots[slot.Photo].number));
            _matched = _same == used.Length;
            _message = Case.OnePhoto ? _textOneNone : _same > 0 ? _textSome : _textNone;
            // 크게 보던 사진이 넘어가는 신문이나 사진 칸을 가리지 않게 한다.
            _eyePanel.SetActive(false);
            GameSound.Play(_matched ? SoundCue.LookupStart : SoundCue.LookupFail);
            Refresh();
        }

        /// <summary>눈 사진을 자기 자리나 넣은 칸에 놓고, 칸의 이름과 검색 단추를 갱신한다.</summary>
        private void ShowPicker()
        {
            for (int i = 0; i < _photos.Length; i++)
            {
                bool shown = i < _shots.Count;
                _photos[i].gameObject.SetActive(shown);
                if (!shown) continue;
                int photo = i;
                _photos[i].Show(_shots[i].shot);
                _photos[i].Place(System.Array.Find(_slots, slot => slot.Photo == photo)?.Rect);
            }
            foreach (Slot slot in _slots) slot.Label.text = string.Format(_textSlot.GetLocalizedString(), slot.Eye);
            _search.interactable = System.Array.TrueForAll(_slots, slot => slot.Day == null || slot.Photo != NONE);
        }

        /// <summary>단체 사진에서 번호 person인 사람을 고른다.</summary>
        private void Pick(int person)
        {
            _picked = person;
            Refresh();
        }

        /// <summary>눈 사진을 step만큼 넘기고, 끝을 넘으면 반대쪽 끝으로 잇는다.</summary>
        private void TurnEye(int step)
        {
            _shot = (_shot + step + _shots.Count) % _shots.Count;
            GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>찾은 기사를 step만큼 넘긴다. 마지막 기사를 처음 보면 _readAll을 켜고 한서진의 연락을 예약한다.</summary>
        private void TurnArticle(int step)
        {
            _reading += step;
            GameSound.Play(SoundCue.PhotoTurn);
            bool finished = !_readAll && _reading == _plainArticles.Length - 1;
            _readAll |= finished;
            Refresh();
            if (finished) _messenger.FinishArticle();
        }

        /// <summary>틀린 사람 person에 대한 답을 다 받으면 그 사람을 고르지 못하게 하고, 기회를 모두 썼으면 수사에서 제외된다.</summary>
        private void ReceiveAnswer(int person)
        {
            _cleared.Add(person);
            _picked = NONE;
            _waiting = _cleared.Count >= Case.Chances;
            if (isActiveAndEnabled) Refresh();
            if (_waiting) _messenger.DismissArchive(Restart);
        }

        /// <summary>찾은 기사는 그대로 두고 고른 사람과 틀린 표시만 지워 다시 고르게 한다.</summary>
        private void Restart()
        {
            _cleared.Clear();
            _picked = NONE;
            _waiting = false;
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>검색과 선택, 확정 상태에 맞춰 창의 모든 칸과 안내를 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            bool usable = Stopped && !_waiting && !_solved;
            bool viewing = _eyePanel.activeSelf;
            ShowFace();
            _picker.SetActive(!_matched);
            _search.gameObject.SetActive(!_matched);
            _confirm.gameObject.SetActive(_matched && !Case.OnePhoto);
            if (!_matched) ShowPicker();
            _page.gameObject.SetActive(_matched && !Stopped);
            if (!Stopped) _page.texture = _pages[_turned % _pages.Length];
            _article.SetActive(Stopped && !Case.OnePhoto);
            ShowPlainArticle(Stopped && Case.OnePhoto);

            _crowd.blocksRaycasts = usable;
            for (int i = 0; i < _people.Length; i++) _people[i].interactable = !_cleared.Contains(i);
            _frame.gameObject.SetActive(_picked != NONE && !_solved);
            if (_picked != NONE) Surround((RectTransform)_people[_picked].transform);
            _closeup.SetActive(_solved);
            _cover.SetActive(!_solved);
            _caption.text = (_solved ? _textCaptionFound : _textCaption).GetLocalizedString();

            _status.text = !_matched ? string.Format((_message ?? (Case.OnePhoto ? _textOneGuide : _textPhotoGuide)).GetLocalizedString(), _same)
                : Stopped && Case.OnePhoto ? string.Format(_textOneFound.GetLocalizedString(), _reading + 1, _plainArticles.Length)
                : (!Stopped ? _textSearching : _solved ? _textDone : _cleared.Count > 0 ? _textLastChance : _textGuide).GetLocalizedString();
            _eyes.interactable = !_matched || Stopped;
            _eyesLabel.text = (!viewing ? _textEyes : _matched ? _textArticle : _textPhotos).GetLocalizedString();
            _confirm.interactable = usable && _picked != NONE && !viewing;
            if (viewing) ShowEye();
        }

        /// <summary>찾는 얼굴의 칸에 맞춘 몽타주를 보인다. 오늘의 눈으로 찾는 날에는 칸에 넣은 사진을 보이고, 맞는 사진이면 얼굴을 확대한다.</summary>
        private void ShowFace()
        {
            _montage.gameObject.SetActive(!Case.OnePhoto);
            int photo = Case.OnePhoto ? _slots[0].Photo : NONE;
            _face.gameObject.SetActive(photo != NONE);
            if (!Case.OnePhoto) _montage.Show(Case.Montage, Case.Montage.Answer);
            if (photo == NONE) return;
            CaseDay.Shot shot = _shots[photo].shot;
            _face.texture = PicturePrinter.Of(shot.Photo);
            _face.color = _matched ? Case.FaceView : new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
        }

        /// <summary>shown이 참이면 _reading 순서의 기사 하나만 보이고, 더 넘길 기사가 있는 쪽의 단추만 누를 수 있게 한다.</summary>
        private void ShowPlainArticle(bool shown)
        {
            for (int i = 0; i < _plainArticles.Length; i++) _plainArticles[i].SetActive(shown && i == _reading);
            _previousArticle.gameObject.SetActive(shown);
            _nextArticle.gameObject.SetActive(shown);
            _previousArticle.interactable = _reading > 0;
            _nextArticle.interactable = _reading < _plainArticles.Length - 1;
        }

        /// <summary>고른 사람의 자리 target에 테두리를 맞춘다.</summary>
        private void Surround(RectTransform target)
        {
            _frame.anchorMin = target.anchorMin;
            _frame.anchorMax = target.anchorMax;
        }

        /// <summary>_shot 순서의 눈 사진을 판독 사진과 같은 자리와 배율로 보이고, 사건 번호와 그 눈의 사진 순서를 적는다.</summary>
        private void ShowEye()
        {
            (CaseDay day, CaseDay.Shot shot, int number) = _shots[_shot];
            _eyePhoto.texture = PicturePrinter.Of(shot.Photo);
            _eyePhoto.color = new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
            _eyeCaption.text = $"{day.Number}   {number} / {day.PhotoTotal}";
        }
    }
}
