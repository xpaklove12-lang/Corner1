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

            /// <summary>해석 text와 이 해석에서 놓친 조각 fragment 및 생각 line의 번호를 저장한다.</summary>
            internal Interpretation(string text, int fragment, int line)
            {
                _text = text;
                _counterexample = new Vector2Int(fragment, line);
            }
        }

        [SerializeField, SceneText] private string _question = "달튼의 진심은 무엇일까?";
        [SerializeField] private Interpretation[] _options =
        {
            new Interpretation("코나의 죽음은 전부\n휴머노이드 탓이라고 확신한다.", 2, 1),
            new Interpretation("살고 싶다. 혼자서는 무너질까 봐\n누군가 곁에 있어 주길 바란다.", 0, 0),
            new Interpretation("조카를 위해 살기로 결심했으니\n이제 혼자서도 버틸 수 있다.", 3, 3)
        };

        internal string Question => Strings.Scene(_question);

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
