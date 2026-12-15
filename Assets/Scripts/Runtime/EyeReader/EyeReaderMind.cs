using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 판독기의 눈 오른쪽 칸. 위의 막대로 보이는 눈을 얼마나 알아냈는지 알리고, 아래 창에 그 눈에서 나오는 마음의 소리를 한 글자씩 쓴다.
    /// </summary>
    public class EyeReaderMind : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("보이는 눈을 알려 주는 판독기")]
        [SerializeField] private EyeReader _reader;

        [Header("진행도")]
        [SerializeField] private TMP_Text _progressTitle;
        [SerializeField, SceneText] private string _progressLabel;
        [Tooltip("진행도만큼 차는 막대. 부모의 너비 안에서 늘어난다")]
        [SerializeField] private RectTransform _progressBar;
        [Tooltip("눈을 들여다보고 왔을 때 차는 정도. 나머지는 주인 이름을 적으면 찬다")]
        [SerializeField, Range(0f, 1f)] private float _seenAmount = 0.5f;
        [Tooltip("막대가 비었다가 다 차는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fillSeconds = 0.8f;

        [Header("마음의 소리")]
        [SerializeField] private TMP_Text _voice;
        [Tooltip("마음의 소리가 정해지지 않은 눈에 쓰는 글")]
        [SerializeField, SceneText] private string _silentText;
        [Tooltip("1초에 나오는 글자 수")]
        [SerializeField, Min(1f)] private float _lettersPerSecond = 14f;

        private float _amount;
        private float _letters;
        private int _shownEye = NONE;
        private bool _shownSeen;

        void Start()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void LateUpdate()
        {
            int eye = _reader.HasEye ? _reader.Selected : NONE;
            if (eye != _shownEye || _reader.SelectedSeen != _shownSeen)
            {
                // 다른 눈으로 넘기면 막대가 그 눈의 값에서 바로 시작한다.
                if (eye != _shownEye) _amount = Goal();
                Refresh();
                _letters = 0f;
            }

            _amount = Mathf.MoveTowards(_amount, Goal(), Time.deltaTime / _fillSeconds);
            if (!Mathf.Approximately(_progressBar.anchorMax.x, _amount)) _progressBar.anchorMax = new Vector2(_amount, 1f);

            // 판독기에 다가가 있는 동안에만 글자가 나온다.
            if (_reader.CanOperate) _letters += _lettersPerSecond * Time.deltaTime;
            _voice.maxVisibleCharacters = Mathf.FloorToInt(_letters);
        }

        /// <summary>
        /// 진행도 제목과 마음의 소리를 보이는 눈에 맞춰 현재 언어로 다시 쓴다.
        /// 판독기의 보이는 눈과 그 눈의 글을 사용하며, 화면 글과 _shownEye, _shownSeen을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            _shownEye = _reader.HasEye ? _reader.Selected : NONE;
            _shownSeen = _reader.SelectedSeen;
            _progressTitle.text = Strings.Scene(_progressLabel);
            string voice = _reader.SelectedVoice;
            _voice.text = _shownEye == NONE ? "" : Strings.Scene(string.IsNullOrEmpty(voice) ? _silentText : voice);
        }

        /// <summary>
        /// 보이는 눈을 얼마나 알아냈는지 구한다.
        /// 눈을 보고 왔는지와 주인 이름을 적었는지를 사용하며, 0~1 사이의 값을 반환한다.
        /// </summary>
        private float Goal()
        {
            if (!_reader.HasEye) return 0f;
            float seen = _reader.SelectedSeen ? _seenAmount : 0f;
            bool named = EyeReaderProgress.OwnerOf(_reader.Selected).Length > 0;
            return seen + (named ? 1f - _seenAmount : 0f);
        }
    }
}
