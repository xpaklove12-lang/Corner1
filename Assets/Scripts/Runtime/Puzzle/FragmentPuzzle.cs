using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 온전한 구슬 파편을 먹을 때 여는 퍼즐과 손동작의 공통 바탕이다.
    /// 디렉터는 파편에 붙은 퍼즐을 이 멤버로만 열고, 닫고, 되돌린다.
    /// </summary>
    public abstract class FragmentPuzzle : MonoBehaviour
    {
        /// <summary>열려 있는지 (나타남, 푸는 중, 풀린 뒤 머묾, 사라짐 모두)</summary>
        public abstract bool IsOpen { get; }
        /// <summary>다 풀었는지. 리셋하면 다시 false가 된다</summary>
        public bool IsSolved { get; protected set; }

        /// <summary>
        /// 퍼즐을 연다. 이미 열렸거나 풀린 퍼즐이면 아무것도 하지 않는다.
        /// onSolved(다 푼 뒤 부를 콜백), onClosed(닫힌 뒤 부를 콜백, 풀었으면 true), origin(파편의 월드 좌표), tint(파편 색)를 사용하며, 퍼즐 단계를 바꾼다.
        /// </summary>
        public abstract void Open(Action onSolved, Action<bool> onClosed, Vector3 origin, Color tint);

        /// <summary>
        /// 퍼즐을 처음 상태로 되돌린다. 열려 있으면 콜백 없이 바로 닫는다.
        /// 입력값은 없으며, 퍼즐 상태와 IsSolved를 바꾼다.
        /// </summary>
        public abstract void ResetState();

        /// <summary>
        /// 다 푼 뒤 파편 글을 읽는 동안 기다리던 퍼즐을 닫는다. 닫힌 뒤 onClosed(true)를 부른다.
        /// 입력값은 없으며, 퍼즐 단계를 바꾼다.
        /// </summary>
        public abstract void Close();
    }
}
