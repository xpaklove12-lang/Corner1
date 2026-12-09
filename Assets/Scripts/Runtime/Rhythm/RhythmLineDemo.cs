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
        [Tooltip("켜면 마지막 줄 뒤에 처음으로 돌아가 되풀이한다")]
        [SerializeField] private bool _loop = true;

        private IEnumerator Start()
        {
            yield return null;
            do
            {
                foreach (DemoLine line in _lines)
                {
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
