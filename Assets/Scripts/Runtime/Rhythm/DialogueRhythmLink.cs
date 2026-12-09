using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 손님의 말 한 줄이 대화 칸에 나올 때 그 글에서 봉우리를 뽑아 박자 파형 퍼즐을 시작하고, 말이 끝나면 닫는다.
    /// 봉우리는 글이 찍히는 속도에 맞춰 단어 끝과 문장부호 자리에 놓는다. 거짓말 줄은 붉은 큰 봉우리를 Space로 잡고, 나머지 줄은 잔잔한 파형만 흐른다.
    /// </summary>
    public class DialogueRhythmLink : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("대화 칸. 시험 씬처럼 대화 칸이 없으면 비워 두고 OnLineShown을 직접 부른다")]
        [SerializeField] private DialogueUI _dialogue;
        [Tooltip("대화를 자동으로 넘기려고 부른다")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private RhythmWavePuzzle _puzzle;

        [Header("자동 넘기기")]
        [Tooltip("켜면 거짓말이 아닌 반응 줄은 글이 다 찍힌 뒤 저절로 넘어간다. 마지막 줄과 선택지는 직접 고른다")]
        [SerializeField] private bool _autoAdvance = true;
        [Tooltip("글이 다 찍힌 뒤 다음 줄로 넘어가기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1.2f;

        [Header("거짓말")]
        [Tooltip("대사 파일의 speaker=lie 말고 글로 거짓말 줄을 더 정할 때 쓴다. 줄에 이 글이 들어 있으면 붉은 파형이 나오고 Space로 반격한다. 나머지 줄은 잔잔한 파형만 흐른다")]
        [SerializeField] private List<string> _lieLines = new List<string>();

        [Header("잔잔한 파형")]
        [Tooltip("잔잔한 파형 봉우리의 높이 범위(0~1)")]
        [SerializeField] private Vector2 _calmHeight = new Vector2(0.12f, 0.3f);

        [Header("봉우리")]
        [Tooltip("글이 찍히는 속도(초당 글자 수). 대화 글의 찍기 속도와 맞춘다")]
        [SerializeField, Min(1f)] private float _charsPerSecond = 40f;
        [Tooltip("문장부호 뒤에서 글이 멈추는 시간(초)")]
        [SerializeField, Min(0f)] private float _punctuationPause = 0.12f;
        [Tooltip("한 줄에서 만드는 봉우리의 가장 많은 수")]
        [SerializeField, Min(1)] private int _maxPeaks = 4;
        [Tooltip("봉우리 사이의 가장 짧은 시간(초). 너무 가까우면 누를 수 없다")]
        [SerializeField, Min(0.2f)] private float _minGap = 0.7f;
        [Tooltip("첫 봉우리가 나오기 전 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _firstDelay = 1.2f;
        [Tooltip("잡아야 하는 봉우리 비율. 올림해서 최소 1개다")]
        [SerializeField, Range(0.1f, 1f)] private float _requiredRatio = 0.6f;
        [Tooltip("거짓말 줄에서 만드는 붉은 봉우리의 가장 적은 수. 글이 짧아도 이만큼은 나온다")]
        [SerializeField, Min(1)] private int _minLiePeaks = 3;

        // 글이 다 찍힌 채 기다린 시간
        private float _idle;

        private void Update()
        {
            DialogueRunner talk = _director != null ? _director.Dialogue : null;
            bool canAdvance = _autoAdvance && talk != null && talk.IsReadingResponse && !talk.ReadingLastResponseLine
                && !Typewriter.AnyTyping && !_puzzle.LieRunning && !ModalInput.Blocks(Modal.Encounter);
            if (!canAdvance) { _idle = 0f; return; }
            _idle += Time.deltaTime;
            if (_idle < _holdSeconds) return;
            _idle = 0f;
            talk.NextResponseLine();
        }

        private void Start()
        {
            // 첫 줄 전에도 파형이 잔잔하게 흐르게 한다.
            _puzzle.Open();
        }

        private void OnEnable()
        {
            if (_dialogue == null) return;
            _dialogue.LineShown += OnLineShown;
            _dialogue.LineEnded += OnLineEnded;
        }

        private void OnDisable()
        {
            if (_dialogue == null) return;
            _dialogue.LineShown -= OnLineShown;
            _dialogue.LineEnded -= OnLineEnded;
        }

        /// <summary>
        /// 말 한 줄이 나오면 글에서 봉우리를 뽑아 퍼즐 한 판을 시작한다.
        /// raw(보이는 글)와 markedLie(대사 파일이 거짓말로 표시한 줄인지)를 사용하며, 퍼즐 상태를 바꾼다.
        /// </summary>
        public void OnLineShown(string raw, bool markedLie)
        {
            _idle = 0f;
            List<float> times = new List<float>();
            List<float> heights = new List<float>();
            bool lie = markedLie || IsLie(raw);
            BuildPeaks(raw, times, heights, lie);
            _puzzle.Open();
            if (times.Count == 0) return;
            if (lie) _puzzle.StartLie(times, heights, Mathf.CeilToInt(times.Count * _requiredRatio));
            else _puzzle.ScheduleCalm(times, heights);
        }

        /// <summary>
        /// 이 줄이 손님의 거짓말인지 본다.
        /// raw(보이는 글)와 거짓말 줄 목록을 사용하며, 목록의 글이 줄에 들어 있으면 true를 반환한다.
        /// </summary>
        private bool IsLie(string raw)
        {
            foreach (string lie in _lieLines)
            {
                if (!string.IsNullOrEmpty(lie) && raw.Contains(lie)) return true;
            }
            return false;
        }

        /// <summary>
        /// 줄이 끝나도 파형은 계속 흐르므로 아무것도 하지 않는다.
        /// 입력값은 없다.
        /// </summary>
        public void OnLineEnded() { }

        /// <summary>
        /// 글에서 단어 끝과 문장부호 자리를 찾아, 찍히는 시각에 맞는 봉우리를 만든다.
        /// text를 사용하며, times와 heights에 봉우리를 채운다.
        /// </summary>
        private void BuildPeaks(string text, List<float> times, List<float> heights, bool lie)
        {
            if (string.IsNullOrEmpty(text)) return;
            float t = 0f;
            float firstDelay = lie ? _firstDelay : 0f;
            float minGap = lie ? _minGap : 0.1f;
            float lastPeak = firstDelay - minGap;
            int wordStart = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!char.IsWhiteSpace(c)) t += 1f / _charsPerSecond;
                bool punct = ".,!?…".IndexOf(c) >= 0;
                if (punct) t += _punctuationPause;
                bool wordEnd = punct || (i == text.Length - 1) || char.IsWhiteSpace(c);
                if (!wordEnd) continue;
                int length = i - wordStart + 1;
                wordStart = i + 1;
                if (length < 2) continue;
                // 거짓말 줄은 글이 짧아도 누를 수 있게 첫 봉우리 시각과 봉우리 간격을 지켜 뒤로 민다.
                float peakTime = lie ? Mathf.Max(t, lastPeak + minGap) : t;
                if (peakTime - lastPeak < minGap) continue;
                times.Add(peakTime);
                heights.Add(lie ? Mathf.Clamp(0.5f + length * 0.1f, 0.5f, 1f) : Mathf.Lerp(_calmHeight.x, _calmHeight.y, Mathf.Clamp01(length / 6f)));
                lastPeak = peakTime;
                if (lie && times.Count >= _maxPeaks) break;
            }
            if (!lie) return;
            // 글에서 봉우리가 모자라면 같은 간격으로 채워 거짓말 줄에는 늘 누를 봉우리가 있게 한다.
            while (times.Count < _minLiePeaks)
            {
                lastPeak += minGap;
                times.Add(lastPeak);
                heights.Add(1f);
            }
        }
    }
}
