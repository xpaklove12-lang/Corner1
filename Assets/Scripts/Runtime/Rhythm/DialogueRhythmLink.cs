using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 손님의 말 한 줄이 대화 칸에 나올 때 그 글에서 봉우리를 뽑아 박자 파형 퍼즐을 시작하고, 말이 끝나면 닫는다.
    /// 봉우리는 글이 찍히는 속도에 맞춰 단어 끝과 문장부호 자리에 놓는다.
    /// </summary>
    public class DialogueRhythmLink : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private DialogueUI _dialogue;
        [SerializeField] private RhythmWavePuzzle _puzzle;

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
        [Tooltip("이 글자 수보다 짧은 줄에는 파형을 열지 않는다")]
        [SerializeField, Min(0)] private int _minChars = 8;

        private void OnEnable()
        {
            _dialogue.SpokenLineShown += OnLineShown;
            _dialogue.SpokenLineEnded += OnLineEnded;
        }

        private void OnDisable()
        {
            _dialogue.SpokenLineShown -= OnLineShown;
            _dialogue.SpokenLineEnded -= OnLineEnded;
        }

        /// <summary>
        /// 말 한 줄이 나오면 글에서 봉우리를 뽑아 퍼즐 한 판을 시작한다.
        /// raw(보이는 글)를 사용하며, 퍼즐 상태를 바꾼다.
        /// </summary>
        private void OnLineShown(string raw)
        {
            List<float> times = new List<float>();
            List<float> heights = new List<float>();
            BuildPeaks(raw, times, heights);
            if (times.Count == 0) { _puzzle.Close(); return; }
            _puzzle.StartLine(times, heights, Mathf.CeilToInt(times.Count * _requiredRatio));
        }

        /// <summary>
        /// 말이 끝나면 퍼즐을 닫는다.
        /// 입력값은 없으며, 퍼즐 상태를 바꾼다.
        /// </summary>
        private void OnLineEnded() => _puzzle.Close();

        /// <summary>
        /// 글에서 단어 끝과 문장부호 자리를 찾아, 찍히는 시각에 맞는 봉우리를 만든다.
        /// text를 사용하며, times와 heights에 봉우리를 채운다.
        /// </summary>
        private void BuildPeaks(string text, List<float> times, List<float> heights)
        {
            if (string.IsNullOrEmpty(text) || text.Length < _minChars) return;
            float t = 0f;
            float lastPeak = _firstDelay - _minGap;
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
                if (length < 2 || t < _firstDelay || t - lastPeak < _minGap) continue;
                times.Add(t);
                heights.Add(Mathf.Clamp(0.5f + length * 0.1f, 0.5f, 1f));
                lastPeak = t;
                if (times.Count >= _maxPeaks) break;
            }
        }
    }
}
