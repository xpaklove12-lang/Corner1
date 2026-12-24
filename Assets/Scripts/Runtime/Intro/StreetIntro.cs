using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 인트로의 장면 순서와 시간. 지금 장면과 그 장면에서 흐른 시간을 정해 그림에 넘긴다.
    /// </summary>
    public class StreetIntro : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("장면을 도형으로 그리는 그림")]
        [SerializeField] private StreetIntroSketch _sketch;
        [Tooltip("장면에 넣은 그림 파일을 보이는 칸")]
        [SerializeField] private Image _art;
        [Tooltip("마지막 장면에 나오는 게임 제목 글")]
        [SerializeField] private TMP_Text _titleLabel;
        [Tooltip("검은 화면 장면에 나오는 한 줄 글")]
        [SerializeField] private TMP_Text _cardLabel;

        [Header("장면")]
        [Tooltip("장면마다 머무는 시간(초). 순서는 스토리보드의 장면 번호와 같다")]
        [SerializeField] private float[] _cutSeconds = { 2.2f, 0.3f, 3.2f, 2.7f, 1.7f, 2f, 2.6f, 2.6f, 3f, 5.2f, 3f, 4.5f };
        [Tooltip("장면마다 넣을 그림 파일. 비워 둔 장면은 도형으로 그린다")]
        [SerializeField] private Sprite[] _cutArt = new Sprite[12];
        [Tooltip("게임 제목이 나오는 장면의 순서(0부터)")]
        [SerializeField, Min(0)] private int _titleCut = 11;
        [Tooltip("한 줄 글이 나오는 검은 화면 장면의 순서(0부터)")]
        [SerializeField, Min(0)] private int _cardCut = 10;

        [Header("글")]
        [Tooltip("게임 제목 글의 키")]
        [SerializeField] private LocalizedString _titleText;
        [Tooltip("검은 화면 장면에 나오는 한 줄 글")]
        [SerializeField] private LocalizedString _cardText;

        [Header("재생")]
        [Tooltip("초당 그림이 바뀌는 횟수")]
        [SerializeField, Range(1, 60)] private int _stepsPerSecond = 12;
        [Tooltip("빠른 동작이 있어 그림을 더 자주 바꾸는 장면의 순서(0부터)")]
        [SerializeField, Min(0)] private int _quickCut = 3;
        [Tooltip("그 장면이 시작된 뒤 그림을 더 자주 바꾸기 시작하는 시간(초)")]
        [SerializeField, Min(0f)] private float _quickFrom = 1.5f;
        [Tooltip("빠른 동작에서 초당 그림이 바뀌는 횟수")]
        [SerializeField, Range(1, 60)] private int _quickStepsPerSecond = 24;
        [Tooltip("제목 장면이 시작된 뒤 제목이 나타나기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _titleDelay = 0.5f;
        [Tooltip("제목이 서서히 나타나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _titleFadeSeconds = 1f;
        [Tooltip("한 줄 글이 서서히 나타나고 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _cardFadeSeconds = 0.6f;

        private float _time;
        private bool _started;

        /// <summary>모든 장면을 끝까지 보였는지</summary>
        public bool Finished => _time >= Duration;

        /// <summary>모든 장면의 시간을 더한 길이(초)</summary>
        public float Duration
        {
            get
            {
                float total = 0f;
                foreach (float seconds in _cutSeconds) total += seconds;
                return total;
            }
        }

        void Start()
        {
            _titleLabel.text = _titleText.GetLocalizedString();
            _cardLabel.text = _cardText.GetLocalizedString();
            Show(0f);
        }

        void Update()
        {
            // 씬을 불러오느라 길어진 첫 프레임 때문에 앞부분을 건너뛰지 않게 한다.
            if (_started) _time += Time.deltaTime;
            _started = true;
            Show(Mathf.Min(_time, Duration));
        }

        /// <summary>
        /// 그림이 끊어 바뀌는 시각을 구한다. 빠른 동작이 있는 구간은 더 자주 바뀐다.
        /// seconds(인트로가 시작된 뒤 흐른 시간), _cutSeconds, _quickCut, _quickFrom과 두 가지 초당 횟수를 사용하며, 지금 보일 그림의 시각을 반환한다.
        /// </summary>
        private float StepTime(float seconds)
        {
            float start = 0f;
            for (int i = 0; i < _quickCut && i < _cutSeconds.Length; i++) start += _cutSeconds[i];
            float end = _quickCut < _cutSeconds.Length ? start + _cutSeconds[_quickCut] : start;

            // 구간이 끝난 뒤 시각이 거꾸로 가지 않게 다음 그림이 바뀌는 때까지 이어 간다.
            bool quick = seconds >= start + _quickFrom && seconds < Mathf.Ceil(end * _stepsPerSecond) / _stepsPerSecond;
            int steps = quick ? _quickStepsPerSecond : _stepsPerSecond;
            return Mathf.Floor(seconds * steps) / steps;
        }

        /// <summary>
        /// seconds 시각의 화면을 만든다.
        /// seconds(인트로가 시작된 뒤 흐른 시간), _cutSeconds, _cutArt를 사용하며, 도형 그림과 그림 칸, 제목 글과 한 줄 글의 투명도를 바꾼다.
        /// </summary>
        public void Show(float seconds)
        {
            float stepped = StepTime(seconds);
            int cut = 0;
            float local = stepped;
            while (cut < _cutSeconds.Length - 1 && local >= _cutSeconds[cut])
            {
                local -= _cutSeconds[cut];
                cut++;
            }

            // 그림 파일을 넣은 장면은 도형 대신 그 그림을 보인다. 제목 그림은 검은 화면 위에 서서히 나타난다.
            Sprite art = cut < _cutArt.Length ? _cutArt[cut] : null;
            bool title = cut == _titleCut;
            float titleAlpha = title ? Mathf.Clamp01((local - _titleDelay) / _titleFadeSeconds) : 0f;
            _art.enabled = art != null;
            _art.sprite = art;
            _art.color = new Color(1f, 1f, 1f, title ? titleAlpha : 1f);
            _sketch.Show(art != null && !title ? StreetIntroSketch.NO_CUT : cut, local);
            _titleLabel.alpha = art != null ? 0f : titleAlpha;

            // 한 줄 글은 서서히 나타났다가 장면이 끝나기 전에 사라진다.
            _cardLabel.alpha = cut == _cardCut ? Mathf.Clamp01(Mathf.Min(local, _cutSeconds[cut] - local) / _cardFadeSeconds) : 0f;
        }
    }
}
