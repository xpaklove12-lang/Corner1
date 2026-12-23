using UnityEngine;
using UnityEngine.UI;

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
        [SerializeField] private float[] _cutSeconds = { 6f, 2f, 2.5f, 3.5f, 5f, 1.5f, 4f, 1f, 7.5f, 4f };
        [Tooltip("장면마다 넣을 그림 파일. 비워 둔 장면은 도형으로 그린다")]
        [SerializeField] private Sprite[] _cutArt = new Sprite[10];
        [Tooltip("게임 제목이 나오는 장면의 순서(0부터)")]
        [SerializeField, Min(0)] private int _titleCut = 9;
        [Tooltip("한 줄 글이 나오는 검은 화면 장면의 순서(0부터)")]
        [SerializeField, Min(0)] private int _cardCut = 7;

        [Header("글")]
        [Tooltip("게임 제목 글의 키")]
        [SerializeField, SceneText] private string _titleText = "scene.titlescreen.title.0";
        [Tooltip("검은 화면 장면에 나오는 한 줄 글")]
        [SerializeField, SceneText] private string _cardText = "죽은 자는 말이 없다.";

        [Header("재생")]
        [Tooltip("초당 그림이 바뀌는 횟수")]
        [SerializeField, Range(1, 60)] private int _stepsPerSecond = 12;
        [Tooltip("제목 장면이 시작된 뒤 제목이 나타나기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _titleDelay = 0.5f;
        [Tooltip("제목이 서서히 나타나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _titleFadeSeconds = 1f;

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
            _titleLabel.text = Strings.Scene(_titleText);
            _cardLabel.text = Strings.Scene(_cardText);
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
        /// seconds 시각의 화면을 만든다.
        /// seconds(인트로가 시작된 뒤 흐른 시간), _cutSeconds, _cutArt를 사용하며, 도형 그림과 그림 칸, 제목 글과 한 줄 글의 투명도를 바꾼다.
        /// </summary>
        public void Show(float seconds)
        {
            float stepped = Mathf.Floor(seconds * _stepsPerSecond) / _stepsPerSecond;
            int cut = 0;
            float local = stepped;
            while (cut < _cutSeconds.Length - 1 && local >= _cutSeconds[cut])
            {
                local -= _cutSeconds[cut];
                cut++;
            }

            // 그림 파일을 넣은 장면은 도형 대신 그 그림을 보인다.
            Sprite art = cut < _cutArt.Length ? _cutArt[cut] : null;
            _art.enabled = art != null;
            _art.sprite = art;
            _sketch.Show(art != null ? StreetIntroSketch.NO_CUT : cut, local);
            _titleLabel.alpha = cut == _titleCut ? Mathf.Clamp01((local - _titleDelay) / _titleFadeSeconds) : 0f;

            // 한 줄 글은 그 장면의 첫 순간부터 끝까지 또렷하게 보인다.
            _cardLabel.alpha = cut == _cardCut ? 1f : 0f;
        }
    }
}
