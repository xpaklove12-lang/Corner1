using System;

using UnityEngine;

namespace MemoryRoute
{
    /// <summary>
    /// 직전 장면에 따라 바뀌는 독백 한 쌍. 직전 장면 이름이 일치하면 기본 독백 대신 이 독백을 보여준다.
    /// </summary>
    [Serializable]
    public class MonologueVariant
    {
        [Header("직전 장면 → 독백")]
        [Tooltip("바로 앞에 온 장면 이름. 첫 장면이면 \"시작점\"을 적는다.")]
        [SerializeField] private string _previousSceneName;
        [SerializeField, TextArea(1, 3)] private string _monologue;

        public string PreviousSceneName => _previousSceneName;
        public string Monologue => _monologue;

        /// <summary>
        /// Unity 직렬화를 위한 빈 생성자다.
        /// </summary>
        public MonologueVariant()
        {
        }

        /// <summary>
        /// 직전 장면 이름 previousSceneName과 독백 monologue로 쌍을 만든다.
        /// 기본 의뢰 데이터를 채울 때 사용한다.
        /// </summary>
        public MonologueVariant(string previousSceneName, string monologue)
        {
            _previousSceneName = previousSceneName;
            _monologue = monologue;
        }
    }
}
