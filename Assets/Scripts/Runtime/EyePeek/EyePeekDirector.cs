using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 미로 만남과 따로 손님의 눈을 들여다보는 기믹을 맡는 매니저.
    /// 눈 그림만 참조하며, 미로 디렉터나 게임 흐름과는 서로 참조하지 않는다.
    /// </summary>
    public class EyePeekDirector : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("이 매니저가 움직이는 눈 그림")]
        [SerializeField] private EyeVisual _eye;

        [Header("눈꺼풀")]
        [Tooltip("눈꺼풀이 닫힌 정도 (0 = 뜸, 1 = 완전히 감김)")]
        [SerializeField, Range(0f, 1f)] private float _closed;

        void Update()
        {
            ApplyLid();
        }

        /// <summary>
        /// Inspector의 눈꺼풀 값을 눈 그림에 넘긴다.
        /// _closed를 사용하며, _eye의 Closed를 바꾼다.
        /// </summary>
        private void ApplyLid()
        {
            _eye.Closed = _closed;
        }
    }
}
