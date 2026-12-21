using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>달튼의 진심에 관한 해석과 각각의 해석에 어긋나는 기억을 정의한다.</summary>
    [Serializable]
    internal sealed class IrisDeduction
    {
        [Serializable]
        private sealed class Interpretation
        {
            [SerializeField, SceneText] private string _text;
            [Tooltip("해석과 모순되는 조각과 생각의 번호. 둘 다 1부터 세며 모순이 없는 해석은 0, 0으로 둔다.")]
            [SerializeField] private Vector2Int _counterexample;

            internal string Text => Strings.Scene(_text);
            internal Vector2Int Counterexample => _counterexample;
        }

        [SerializeField, SceneText] private string _question = "달튼의 진심은 무엇일까?";
        [SerializeField] private Interpretation[] _options;

        internal string Question => Strings.Scene(_question);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal string Answer => Array.Find(_options, option => option.Counterexample == Vector2Int.zero).Text;
#endif

        /// <summary>선택지 index를 받아 그 자리에 표시할 해석을 반환한다.</summary>
        internal string Text(int index) => _options[index].Text;

        /// <summary>선택한 해석 index가 기억과 양립하는지 반환하고, 모순되면 다시 살필 조각과 생각의 배열 위치를 넘긴다.</summary>
        internal bool Fits(int index, out int fragment, out int line)
        {
            Vector2Int source = _options[index].Counterexample;
            fragment = source.x - 1;
            line = source.y - 1;
            return source == Vector2Int.zero;
        }
    }
}
