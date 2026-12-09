using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 시험 씬용 임시 대사 진행기다. 정해 둔 줄을 한 줄씩 띄우고 파형 연결에 알린다.
    /// 거짓 줄은 반격 판을 풀어야 넘어가고, 나머지 줄은 저절로 넘어간다.
    /// </summary>
    public class RhythmLineDemo : MonoBehaviour
    {
        [Serializable]
        private class DemoLine
        {
            [Tooltip("<lie>…</lie>로 감싼 부분만 거짓말이다")]
            public string Text;
            [Tooltip("켜면 손님의 거짓말 줄이다")]
            public bool Lie;
        }

        [Header("연결")]
        [SerializeField] private Text _text;
        [SerializeField] private DialogueRhythmLink _link;
        [SerializeField] private RhythmWavePuzzle _puzzle;

        [Header("대사")]
        [SerializeField] private List<DemoLine> _lines = new List<DemoLine>();
        [Tooltip("글이 다 찍힌 뒤 다음 줄로 넘어가기까지 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1.2f;
        [Tooltip("문양이 다 그려지고 다가가기가 끝난 뒤 보여 줄 말")]
        [SerializeField] private string _clearLine = "거짓말했죠.";
        [Tooltip("그 말 뒤에 보여 줄 클리어 글")]
        [SerializeField] private string _clearText = "CLEAR";
        [Tooltip("켜면 마지막 줄 뒤에 처음으로 돌아가 되풀이한다")]
        [SerializeField] private bool _loop = true;

        private bool _finished;

        /// <summary>
        /// 문양이 다 그려지고 다가가기가 끝나면 부른다. 대사 진행을 멈추고 마무리 말과 클리어 글을 보인다.
        /// 입력값은 없으며, 대사 진행 상태와 글 칸을 바꾼다.
        /// </summary>
        public void OnArrived()
        {
            _finished = true;
            StopAllCoroutines();
            _puzzle.Close();
            StartCoroutine(FinishRoutine());
        }

        private IEnumerator FinishRoutine()
        {
            Typewriter.SetText(_text, _clearLine);
            yield return null;
            while (Typewriter.AnyTyping) yield return null;
            yield return new WaitForSeconds(1.5f);
            Typewriter.SetText(_text, _clearText);
        }

        // 지금 보이는 줄의 원래 글. 반격에 성공하면 거짓말 부분을 붉게 다시 보인다
        private DemoLine _current;

        /// <summary>
        /// 반격에 성공하면 지금 줄의 거짓말 부분을 붉게 보인다.
        /// 입력값은 없으며, 글 칸의 글을 바꾼다.
        /// </summary>
        private void OnCaught()
        {
            if (_current == null) return;
            _text.GetComponent<Typewriter>().KeepProgressOnNextText();
            Typewriter.SetText(_text, LieMarkup.Colorize(_current.Text, _current.Lie, new Color(1f, 0.28f, 0.3f, 1f)));
        }

        private IEnumerator Start()
        {
            yield return null;
            _puzzle.RoundSolved.AddListener(OnCaught);
            do
            {
                foreach (DemoLine line in _lines)
                {
                    _current = line;
                    Typewriter.SetText(_text, line.Text.Replace("<lie>", "").Replace("</lie>", ""));
                    _link.OnLineShown(line.Text, line.Lie);
                    yield return null;
                    while (Typewriter.AnyTyping) yield return null;
                    while (_puzzle.LieRunning) yield return null;
                    yield return new WaitForSeconds(_holdSeconds);
                    _link.OnLineEnded();
                }
            }
            while (_loop);
        }
    }
}
