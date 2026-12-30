using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈 주인을 찾은 뒤 안구 기록의 빈칸에 맞는 말을 골라 채우고 도장을 찍어 저장하는 컴퓨터 창. 눈마다 채운 정도를 따로 보관한다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class EyeRecordWindow : MonoBehaviour
    {
        private const int NONE = -1;
        private const int PLACE = 0;
        private const int DEED = 1;
        private const int BLANK_COUNT = 2;

        /// <summary>눈 하나의 기록을 채운 정도</summary>
        private sealed class Progress
        {
            internal bool[] Filled { get; } = new bool[BLANK_COUNT];
            /// <summary>빈칸마다 골랐다가 틀린 말의 번호</summary>
            internal HashSet<int>[] Rejected { get; } = { new(), new() };
            internal bool Stamped { get; set; }
        }

        [Header("현지화 문구")]
        [Tooltip("눈 주인을 찾기 전의 안내")]
        [SerializeField] private LocalizedString _textLocked;
        [Tooltip("채울 곳이 남았을 때의 안내")]
        [SerializeField] private LocalizedString _textGuide;
        [SerializeField] private LocalizedString _textWrong;
        [Tooltip("모두 채웠을 때의 안내")]
        [SerializeField] private LocalizedString _textReady;
        [SerializeField] private LocalizedString _textSaved;

        [Header("기록")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private IdentityWindow _identity;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _received;
        [SerializeField] private TMP_Text _culprit;
        [SerializeField] private TMP_Text _owner;
        [Tooltip("찾은 곳, 그날 순서")]
        [SerializeField] private Button[] _blanks;
        [Tooltip("찾은 곳, 그날 순서")]
        [SerializeField] private TMP_Text[] _lines;
        [Tooltip("빈칸과 채운 말의 색")]
        [SerializeField] private Color _written = new Color32(15, 51, 128, 255);
        [Tooltip("고른 말을 한 글자 적는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _letterSeconds = 0.09f;
        private readonly CaseStates<Progress> _progress = new CaseStates<Progress>();
        // 아직 채워 저장하지 않은 눈
        private readonly List<CaseDay> _remaining = new List<CaseDay>();
        private Action _complete;
        private CaseDay _day;
        // 지금 글자가 적히고 있는 칸
        private int _typing = NONE;
        private int _shown;
        private float _elapsed;

        [Header("고를 말")]
        [SerializeField] private Button[] _choices;
        [SerializeField] private TMP_Text[] _choiceLabels;
        [SerializeField] private Color _wrongColor = new Color32(168, 24, 24, 255);
        private Color _statusColor;
        // 지금 말을 고르고 있는 칸
        private int _choosing = NONE;
        private bool _wrong;

        [Header("저장")]
        [SerializeField] private TMP_Text _status;
        [Tooltip("모두 채운 뒤에 나오는 단추")]
        [SerializeField] private Button _save;
        [SerializeField] private RectTransform _stamp;
        [SerializeField] private Graphic _stampFrame;
        [SerializeField] private TMP_Text _stampLabel;
        [Tooltip("도장이 찍히기 직전의 크기 배율")]
        [SerializeField, Min(1f)] private float _stampScale = 1.7f;
        [SerializeField, Min(0.01f)] private float _stampSeconds = 0.14f;
        [Tooltip("도장을 찍은 뒤 다음으로 넘어가기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1.5f;
        private bool _stamping;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>채워야 할 기록이 남아 있는지</summary>
        internal bool Filling => _remaining.Count > 0;
        internal CaseDay Case => _day;
        private EyeRecord Record => _day.EyeRecord;
        private Progress Now => _progress.Of(_day);
        private bool Fillable => _remaining.Contains(_day) && !Now.Stamped;
        private bool AllFilled => IsFilled(PLACE) && IsFilled(DEED) && _typing == NONE;

        void Awake()
        {
            _statusColor = _status.color;
            for (int i = 0; i < _blanks.Length; i++)
            {
                int blank = i;
                _blanks[i].onClick.AddListener(() => Choose(blank));
            }
            for (int i = 0; i < _choices.Length; i++)
            {
                int choice = i;
                _choices[i].onClick.AddListener(() => Pick(choice));
            }
            _save.onClick.AddListener(Save);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            if (_typing != NONE) TickLetters();
            else if (_stamping) TickStamp();
        }

        /// <summary>눈 days의 기록을 모두 채워 저장하면 complete를 한 번 실행하게 한다.</summary>
        internal void Begin(IEnumerable<CaseDay> days, Action complete)
        {
            _remaining.AddRange(days);
            _complete = complete;
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>눈 day의 기록을 표시한다. 도장을 찍거나 글자를 적는 동안에는 보던 기록을 유지한다.</summary>
        internal void Show(CaseDay day)
        {
            if (_stamping || _typing != NONE || _day == day) return;
            _day = day;
            _choosing = NONE;
            _wrong = false;
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>빈칸 blank의 자료를 반환한다.</summary>
        private EyeRecord.Blank BlankOf(int blank) => blank == PLACE ? Record.Place : Record.Deed;

        /// <summary>빈칸 blank가 처음부터 적혀 있거나 이미 채워졌는지 반환한다.</summary>
        private bool IsFilled(int blank) => BlankOf(blank).Given || Now.Filled[blank];

        /// <summary>빈칸 blank를 고르고 그 칸에 넣을 수 있는 말을 보인다.</summary>
        private void Choose(int blank)
        {
            if (_typing != NONE) return;
            _choosing = blank;
            _wrong = false;
            Refresh();
        }

        /// <summary>고른 칸에 말 choice를 넣는다. 맞으면 적기 시작하고, 틀리면 그 말만 잠근다.</summary>
        private void Pick(int choice)
        {
            _wrong = choice != BlankOf(_choosing).Answer;
            if (_wrong)
            {
                Now.Rejected[_choosing].Add(choice);
                GameSound.Play(SoundCue.LookupFail);
            }
            else
            {
                Now.Filled[_choosing] = true;
                _typing = _choosing;
                _choosing = NONE;
                _shown = 0;
                _elapsed = 0f;
            }
            Refresh();
        }

        /// <summary>고른 말을 시간에 맞춰 한 글자씩 적고, 다 적으면 안내를 갱신한다.</summary>
        private void TickLetters()
        {
            _elapsed += Time.unscaledDeltaTime;
            int length = WordOf(_typing).Length;
            int letters = Mathf.Min(Mathf.FloorToInt(_elapsed / _letterSeconds), length);
            if (letters == _shown) return;
            _shown = letters;
            GameSound.Play(SoundCue.SurveyWrite);
            if (_shown < length)
            {
                WriteLine(_typing);
                return;
            }
            _typing = NONE;
            Refresh();
        }

        /// <summary>빈칸 blank에 맞는 말을 현재 언어로 반환한다.</summary>
        private string WordOf(int blank) => BlankOf(blank).Choices[BlankOf(blank).Answer].GetLocalizedString();

        /// <summary>빈칸 blank의 줄에 밑줄이나 지금까지 적힌 말을 넣어 표시한다. 아직 적지 않은 글자는 자리만 비워 줄이 흔들리지 않게 한다.</summary>
        private void WriteLine(int blank)
        {
            string color = ColorUtility.ToHtmlStringRGB(_written);
            string word = "______";
            if (IsFilled(blank))
            {
                word = WordOf(blank);
                int shown = blank == _typing ? Mathf.Min(_shown, word.Length) : word.Length;
                if (shown < word.Length) word = word[..shown] + "<alpha=#00>" + word[shown..];
            }
            word = $"<b><color=#{color}>{word}</color></b><alpha=#FF>";
            _lines[blank].text = blank == PLACE ? word : string.Format(Record.DeedLine.GetLocalizedString(), word);
        }

        /// <summary>보고 있는 눈의 기록을 채운 정도에 맞춰 현재 언어로 표시하고, 할 수 있는 단추만 켠다.</summary>
        private void Refresh()
        {
            _heading.text = Record.Heading.GetLocalizedString();
            _received.text = Record.Received.GetLocalizedString();
            _culprit.text = Record.Culprit.GetLocalizedString();
            bool named = Fillable || Now.Stamped || _identity.IsConfirmed(_day);
            _owner.text = !named ? "" : Record.Owner.IsEmpty ? _day.Identity.OwnerName : Record.Owner.GetLocalizedString();
            for (int i = 0; i < _blanks.Length; i++)
            {
                WriteLine(i);
                _blanks[i].interactable = Fillable && !_stamping && !IsFilled(i);
            }
            RefreshChoices();
            RefreshStatus();
            _save.gameObject.SetActive(Fillable && !_stamping && AllFilled);
            _stamp.gameObject.SetActive(_stamping || Now.Stamped);
            _stampLabel.text = Record.Stamp.GetLocalizedString();
            _stampLabel.color = _stampFrame.color = Record.StampColor;
        }

        /// <summary>말을 고르는 중이면 그 칸의 보기를 켜고, 틀렸던 말은 누르지 못하게 한다.</summary>
        private void RefreshChoices()
        {
            LocalizedString[] words = _choosing == NONE ? Array.Empty<LocalizedString>() : BlankOf(_choosing).Choices;
            for (int i = 0; i < _choices.Length; i++)
            {
                _choices[i].gameObject.SetActive(i < words.Length);
                if (i >= words.Length) continue;
                _choiceLabels[i].text = words[i].GetLocalizedString();
                _choices[i].interactable = !Now.Rejected[_choosing].Contains(i);
            }
        }

        /// <summary>채운 정도와 방금 고른 말의 판정에 맞는 안내를 적는다.</summary>
        private void RefreshStatus()
        {
            LocalizedString text = _stamping || Now.Stamped ? _textSaved
                : !Fillable ? _textLocked
                : _wrong ? _textWrong
                : AllFilled ? _textReady : _textGuide;
            _status.text = text.GetLocalizedString();
            _status.color = _wrong ? _wrongColor : _statusColor;
        }

        /// <summary>모두 채운 기록을 저장하고 도장을 찍기 시작한다.</summary>
        private void Save()
        {
            if (_stamping) return;
            _stamping = true;
            _elapsed = 0f;
            _stamp.localScale = Vector3.one * _stampScale;
            GameSound.Play(SoundCue.IdentityPress);
            Refresh();
        }

        /// <summary>도장을 제 크기까지 줄이고 잠시 보인 뒤, 남은 눈의 기록을 열거나 모두 끝났음을 알린다.</summary>
        private void TickStamp()
        {
            _elapsed += Time.unscaledDeltaTime;
            _stamp.localScale = Vector3.one * Mathf.Lerp(_stampScale, 1f, _elapsed / _stampSeconds);
            if (_elapsed < _stampSeconds + _holdSeconds) return;
            _stamping = false;
            Now.Stamped = true;
            _remaining.Remove(_day);
            if (Filling)
            {
                _desktop.OpenRecord(_remaining[0]);
                return;
            }
            Refresh();
            _complete();
        }
    }
}
