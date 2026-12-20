using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 펼친 조각의 마음의 목소리를 판독기의 눈 안에 다시 띄운다. 한 줄씩 눈 가운데에서 나와 제자리에 떠 있고, 조각을 닫을 때까지 사라지지 않는다.
    /// 목소리가 떠 있는 동안에는 글이 잘 보이도록 눈의 불빛을 낮춘다.
    /// </summary>
    public class EyeReaderVoice : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("보이는 눈이 든 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("목소리 한 줄씩을 쓰는 글. 부모의 가운데가 눈의 가운데다. 조각 하나의 목소리 줄 수보다 적으면 남는 줄은 나오지 않는다")]
        [SerializeField] private TMP_Text[] _lines = new TMP_Text[0];

        [Header("움직임")]
        [Tooltip("다음 줄이 나오기까지의 간격(초)")]
        [SerializeField, Min(0f)] private float _lineInterval = 0.8f;
        [Tooltip("한 줄이 눈 가운데에서 제자리까지 떠오르는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _emergeSeconds = 1f;
        [Tooltip("줄과 줄 사이의 간격")]
        [SerializeField, Min(0f)] private float _lineGap = 18f;
        [Tooltip("떠 있는 동안 위아래로 출렁이는 폭")]
        [SerializeField, Min(0f)] private float _bob = 3f;
        [Tooltip("떠 있는 동안 진하기가 일렁이는 폭")]
        [SerializeField, Range(0f, 1f)] private float _shimmer = 0.15f;
        [Tooltip("조각을 닫은 뒤 글이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.3f;

        private string _flag = "";
        private int _count;
        private float _time;
        private float _alpha;
        // 줄마다 떠 있을 높이
        private float[] _heights;

        void Awake()
        {
            _heights = new float[_lines.Length];
            foreach (TMP_Text line in _lines) line.alpha = 0f;
        }

        void OnEnable() => Loc.LanguageChanged += WriteLines;

        void OnDisable() => Loc.LanguageChanged -= WriteLines;

        void LateUpdate()
        {
            // 눈 속으로 들어가거나 물러나면 조각이 펼쳐져 있어도 글을 감춘다.
            bool shown = _flag.Length > 0 && _count > 0 && _reader.CanUseScreen;
            _reader.SetSpeaking(shown);
            _alpha = Mathf.MoveTowards(_alpha, shown ? 1f : 0f, Time.deltaTime / _fadeSeconds);
            _time += Time.deltaTime;
            for (int i = 0; i < _lines.Length; i++) PlaceLine(i);
        }

        /// <summary>
        /// 띄울 목소리를 정한다. 같은 조각이면 이어 가고, 다른 조각이면 첫 줄부터 다시 띄운다.
        /// flag(조각 플래그, 없으면 빈 글)를 사용하며, _flag와 _time, _alpha, 줄의 글을 바꾼다.
        /// </summary>
        public void Show(string flag)
        {
            if (flag == _flag) return;
            _flag = flag;
            // 닫을 때는 쓰던 글이 옅어지며 사라지게 그대로 둔다.
            if (flag.Length == 0) return;
            _time = 0f;
            _alpha = 0f;
            WriteLines();
        }

        /// <summary>
        /// 조각의 목소리를 줄마다 쓰고, 줄들이 눈 가운데에 모이도록 떠 있을 높이를 정한다.
        /// _flag와 Flags의 목소리, _lineGap을 사용하며, 줄의 글과 _count, _heights를 바꾼다.
        /// </summary>
        private void WriteLines()
        {
            IReadOnlyList<string> voice = Flags.VoiceOf(_flag);
            if (voice.Count == 0)
            {
                _count = 0;
                return;
            }
            _count = Mathf.Min(voice.Count, _lines.Length);
            float total = _lineGap * (_count - 1);
            for (int i = 0; i < _count; i++)
            {
                _lines[i].text = Strings.Scene(voice[i]);
                _lines[i].ForceMeshUpdate();
                total += _lines[i].preferredHeight;
            }
            float top = total * 0.5f;
            for (int i = 0; i < _count; i++)
            {
                float height = _lines[i].preferredHeight;
                _heights[i] = top - height * 0.5f;
                top -= height + _lineGap;
            }
        }

        /// <summary>
        /// 줄 하나를 눈 가운데에서 떠 있을 자리로 옮기며 드러내고, 다 나온 뒤에는 천천히 출렁이게 한다.
        /// index와 _time, _alpha, 움직임 설정을 사용하며, 그 줄의 자리와 크기, 진하기를 바꾼다.
        /// </summary>
        private void PlaceLine(int index)
        {
            TMP_Text line = _lines[index];
            float emerge = index < _count ? Mathf.SmoothStep(0f, 1f, (_time - index * _lineInterval) / _emergeSeconds) : 0f;
            line.rectTransform.anchoredPosition = new Vector2(0f, (_heights[index] + _bob * Mathf.Sin(_time * 1.3f + index * 2.1f)) * emerge);
            line.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, emerge);
            line.alpha = emerge * _alpha * (1f - _shimmer * (0.5f + 0.5f * Mathf.Sin(_time * 2f + index * 1.7f)));
        }
    }
}
