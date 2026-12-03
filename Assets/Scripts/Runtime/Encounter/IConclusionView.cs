using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 결론 구슬 연출을 그리는 UI가 읽는 상태. 바꾸는 일은 디렉터가 한다.
    /// </summary>
    public interface IConclusionView
    {
        /// <summary>추리 문의 정답을 골라 결론 구슬 연출을 보여 주는 중인지. 이때는 선택지와 대화 칸을 숨기고 움직일 수 없다.</summary>
        bool Active { get; }

        /// <summary>결론 구슬 연출에서 하나로 합쳐지는 단서들</summary>
        IReadOnlyList<string> Clues { get; }

        /// <summary>결론 구슬 아래에 새겨지는 결론 문장. 고른 정답의 글이다.</summary>
        string Text { get; }

        /// <summary>결론 구슬이 날아가 박힐 문의 월드 위치</summary>
        Vector3 GateWorld { get; }

        /// <summary>빨간 문 질문에서 시작한 결론 연출인지. 이때는 결론 구슬이 문으로 날아가지 않고 구슬 넣는 장면으로 넘어간다.</summary>
        bool ToAbyss { get; }
    }
}
