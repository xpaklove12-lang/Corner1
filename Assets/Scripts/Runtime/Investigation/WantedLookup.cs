using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;

using TMPro;

using Random = UnityEngine.Random;

namespace EyeMaze
{
    /// <summary>수배자를 조회하면 얼굴을 넘기면서 몽타주의 부위를 차례로 대조해 후보를 줄이고, 끝나면 찾은 사람의 글을 한 글자씩 적는다. 부위마다 찾은 사람과 같은지도 표시한다.</summary>
    public sealed class WantedLookup : MonoBehaviour
    {
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;
        private const int ALL_LETTERS = 99999;

        [Header("현지화 문구")]
        [Tooltip("{0}은 남은 후보의 수")]
        [SerializeField] private LocalizedString _textCount;
        [SerializeField] private LocalizedString _textSame;
        [SerializeField] private LocalizedString _textDifferent;

        [Header("사건")]
        [SerializeField] private CaseCalendar _calendar;

        [Header("화면")]
        [Tooltip("칸을 다 민 뒤에 대조를 시작한다")]
        [SerializeField] private WantedSlide _slide;
        [Tooltip("후보의 얼굴을 넘길 칸")]
        [SerializeField] private WantedFace _face;
        [Tooltip("대조하는 동안에는 남은 후보의 수를 적는다")]
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _record;
        [Tooltip("몽타주에서 대조하는 부위를 훑는 줄. 몽타주의 자식으로 둔다")]
        [SerializeField] private RectTransform _line;
        [Tooltip("부위 순서대로 놓은 일치 표시")]
        [SerializeField] private TMP_Text[] _marks;
        [SerializeField] private Color _sameColor = Color.green;
        [SerializeField] private Color _differentColor = Color.red;

        [Header("대조")]
        [Tooltip("처음 후보의 수와, 일치하는 부위가 하나씩 늘 때마다 남는 후보의 수")]
        [SerializeField] private int[] _counts = { 1284, 212, 31 };
        [Tooltip("부위 하나를 대조하는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _partSeconds = 0.75f;
        [Tooltip("대조를 시작할 때 얼굴 하나를 보이는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _firstFaceSeconds = 0.05f;
        [Tooltip("대조가 끝날 때 얼굴 하나를 보이는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _lastFaceSeconds = 0.2f;
        [Tooltip("두 번째 조회부터 대조를 빠르게 하는 배율")]
        [SerializeField, Min(1f)] private float _repeatSpeed = 2.2f;
        [Tooltip("찾은 사람의 이름과 신상을 1초에 적는 글자 수")]
        [SerializeField, Min(1f)] private float _lettersPerSecond = 30f;

        private int[] _parts;
        private int[] _shown;
        private int _suspect;
        // 대조를 마친 부위의 수
        private int _checked;
        private float _elapsed;
        private float _nextFace;
        private float _speed = 1f;
        private float _letters = ALL_LETTERS;
        // 한 번이라도 조회를 마쳤는지. 다음 조회부터 빠르게 한다
        private bool _repeated;

        private WantedList List => _calendar.Today.WantedList;
        /// <summary>조회를 시작해 아직 찾은 사람을 보이기 전인지</summary>
        internal bool Running { get; private set; }

        /// <summary>찾은 사람과 몽타주에서 같은 부위의 수</summary>
        internal int SameCount => Enumerable.Range(0, _parts.Length).Count(IsSame);

        /// <summary>대조를 마치고 찾은 사람을 보일 때가 되면 알린다.</summary>
        internal event Action Finished;

        void Update()
        {
            if (!_slide.Settled) return;
            float step = Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            if (Running) Compare(step * _speed);
            else if (_letters < ALL_LETTERS) Write(_letters + step * _lettersPerSecond);
        }

        /// <summary>몽타주 parts로 번호 suspect인 수배자를 찾는 과정을 시작한다. 칸을 다 밀 때까지는 기다린다.</summary>
        internal void Begin(IReadOnlyList<int> parts, int suspect)
        {
            Clear();
            _parts = parts.ToArray();
            _shown = parts.ToArray();
            _suspect = suspect;
            _speed = _repeated ? _repeatSpeed : 1f;
            Running = true;
        }

        /// <summary>대조를 멈추고 훑는 줄과 일치 표시를 지운다.</summary>
        internal void Clear()
        {
            Running = false;
            _checked = 0;
            _elapsed = _nextFace = 0f;
            _line.gameObject.SetActive(false);
            foreach (TMP_Text mark in _marks) mark.gameObject.SetActive(false);
            Write(ALL_LETTERS);
        }

        /// <summary>대조를 마친 부위마다 찾은 사람과 같은지를 현재 언어와 색으로 표시한다.</summary>
        internal void ShowMarks()
        {
            for (int i = 0; i < _marks.Length; i++)
            {
                _marks[i].gameObject.SetActive(i < _checked);
                if (i >= _checked) continue;
                _marks[i].text = (IsSame(i) ? _textSame : _textDifferent).GetLocalizedString();
                _marks[i].color = IsSame(i) ? _sameColor : _differentColor;
            }
        }

        /// <summary>몽타주의 부위 순서 feature가 찾은 사람과 같으면 참을 반환한다.</summary>
        private bool IsSame(int feature) => List.Suspects[_suspect].Parts[feature] == _parts[feature];

        /// <summary>대조를 step초만큼 진행해 훑는 줄, 넘어가는 얼굴, 남은 후보의 수를 그린다. 부위를 모두 대조했으면 마무리한다.</summary>
        private void Compare(float step)
        {
            _elapsed += step;
            float progress = _elapsed / _partSeconds;
            if (progress >= _checked + 1)
            {
                _checked++;
                ShowMarks();
                if (_checked == _parts.Length)
                {
                    Finish();
                    return;
                }
                GameSound.Play(SoundCue.PhotoTurn);
            }

            PlaceLine(progress - _checked);
            if (_elapsed >= _nextFace)
            {
                _nextFace = _elapsed + Mathf.Lerp(_firstFaceSeconds, _lastFaceSeconds, progress / _parts.Length);
                TurnFace();
            }
            _name.text = string.Format(_textCount.GetLocalizedString(), Remaining(progress - _checked).ToString("N0"));
            _record.text = string.Empty;
        }

        /// <summary>몽타주에서 지금 대조하는 부위의 위에서 아래까지 가운데 amount(0~1)만큼 내려온 자리에 줄을 놓는다.</summary>
        private void PlaceLine(float amount)
        {
            WantedList.Feature feature = List.Features[_checked];
            float height = feature.Bottom + feature.Height * (1f - Mathf.Clamp01(amount));
            _line.gameObject.SetActive(true);
            _line.anchorMin = new Vector2(0f, height);
            _line.anchorMax = new Vector2(1f, height);
        }

        /// <summary>다른 후보의 얼굴로 넘긴다. 일치한 부위는 몽타주와 같은 그림으로 멈추고, 나머지는 직전과 다른 그림을 무작위로 고른다.</summary>
        private void TurnFace()
        {
            for (int i = 0; i < _shown.Length; i++)
            {
                int count = List.Features[i].Count;
                _shown[i] = i < _checked && IsSame(i) ? _parts[i] : (_shown[i] - 1 + Random.Range(1, count)) % count + 1;
            }
            _face.Show(List, _shown);
        }

        /// <summary>대조를 마친 부위까지 일치한 수에 맞는 후보의 수를 반환한다. 방금 일치했으면 부위를 대조한 정도 amount에 따라 앞의 수에서 줄어든다.</summary>
        private int Remaining(float amount)
        {
            int same = Enumerable.Range(0, _checked).Count(IsSame);
            int now = _counts[Mathf.Min(same, _counts.Length - 1)];
            if (_checked == 0 || !IsSame(_checked - 1)) return now;
            // 줄어든 수를 읽을 수 있게 부위 하나를 대조하는 시간의 절반 안에 다 줄인다.
            return Mathf.RoundToInt(Mathf.Lerp(_counts[Mathf.Min(same - 1, _counts.Length - 1)], now, amount * 2f));
        }

        /// <summary>대조를 마치고 찾은 사람을 보이게 Finished로 알린 뒤, 그 글을 처음부터 적기 시작한다.</summary>
        private void Finish()
        {
            Running = false;
            _repeated = true;
            _line.gameObject.SetActive(false);
            GameSound.Play(SoundCue.LookupDone);
            Write(0f);
            Finished?.Invoke();
        }

        /// <summary>이름에 이어 신상까지 앞에서 letters만큼의 글자만 보인다. 다 적었으면 글자 수를 제한하지 않는다.</summary>
        private void Write(float letters)
        {
            _letters = letters > 0f && letters >= _name.text.Length + _record.text.Length ? ALL_LETTERS : letters;
            _name.maxVisibleCharacters = (int)_letters;
            _record.maxVisibleCharacters = _letters >= ALL_LETTERS ? ALL_LETTERS : Mathf.Max(0, (int)_letters - _name.text.Length);
        }
    }
}
