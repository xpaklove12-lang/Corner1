using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>맞춘 몽타주로 경찰 자료를 검색해 신문 기사를 찾고, 기사의 단체 사진에서 한 사람을 골라 확정하는 컴퓨터 창. 틀린 사람을 거듭 확정하면 수사에서 제외된다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class ArchiveWindow : MonoBehaviour
    {
        private const int NONE = -1;
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        [Header("현지화 문구")]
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

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private WantedWindow _wanted;

        [Header("찾는 얼굴")]
        [SerializeField] private WantedFace _montage;
        [SerializeField] private TMP_Text _status;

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
        // 확정하고 답이나 다시 하기를 기다리는 중인지
        private bool _waiting;
        private bool _solved;

        private ArchiveCase Case => _calendar.Today.WantedList.Archive;
        private bool ArticleFound => _turned >= _turns;
        internal DesktopWindow Window => GetComponent<DesktopWindow>();

        void Awake()
        {
            for (int i = 0; i < _people.Length; i++)
            {
                int person = i;
                _people[i].onClick.AddListener(() => Pick(person));
            }
            foreach (CaseDay first in _calendar.DaysSoFar)
                foreach (CaseDay day in first.Others.Prepend(first))
                {
                    CaseDay.Shot[] shots = day.Frames.SelectMany(frame => frame.Photos).Take(day.PhotoTotal).ToArray();
                    for (int i = 0; i < shots.Length; i++) _shots.Add((day, shots[i], i + 1));
                }
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            if (!ArticleFound && _turned == 0) GameSound.Play(SoundCue.LookupStart);
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            if (ArticleFound) return;
            _untilTurn -= Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            if (_untilTurn > 0f) return;
            _turned++;
            _untilTurn = Mathf.Lerp(_turnSeconds.x, _turnSeconds.y, (float)_turned / _turns);
            GameSound.Play(ArticleFound ? SoundCue.LookupDone : SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>기사와 나흘 동안의 눈 사진을 번갈아 보인다.</summary>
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
            bool usable = ArticleFound && !_waiting && !_solved;
            bool viewing = _eyePanel.activeSelf;
            _montage.Show(_calendar.Today.WantedList, _wanted.Parts);
            _page.gameObject.SetActive(!ArticleFound);
            if (!ArticleFound) _page.texture = _pages[_turned % _pages.Length];
            _article.SetActive(ArticleFound);

            _crowd.blocksRaycasts = usable;
            for (int i = 0; i < _people.Length; i++) _people[i].interactable = !_cleared.Contains(i);
            _frame.gameObject.SetActive(_picked != NONE && !_solved);
            if (_picked != NONE) Surround((RectTransform)_people[_picked].transform);
            _closeup.SetActive(_solved);
            _cover.SetActive(!_solved);
            _caption.text = (_solved ? _textCaptionFound : _textCaption).GetLocalizedString();

            _status.text = (!ArticleFound ? _textSearching : _solved ? _textDone : _cleared.Count > 0 ? _textLastChance : _textGuide).GetLocalizedString();
            _eyes.interactable = ArticleFound;
            _eyesLabel.text = (viewing ? _textArticle : _textEyes).GetLocalizedString();
            _confirm.interactable = usable && _picked != NONE && !viewing;
            if (viewing) ShowEye();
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
