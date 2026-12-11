using System;
using System.Collections.Generic;

using UnityEngine;

namespace MemoryRoute
{
    /// <summary>
    /// 기억 장면 하나의 데이터. 장면 이름, 장면 설명(연속성 단서 포함), 기본 독백, 직전 장면별 독백 목록을 가진다.
    /// </summary>
    [Serializable]
    public class MemoryScene
    {
        [Header("장면")]
        [SerializeField] private string _name;
        [Tooltip("회색 박스에서 장면 그림 대신 보여줄 설명. 연속성 단서는 순서와 상관없이 항상 같다.")]
        [SerializeField, TextArea(2, 4)] private string _description;

        [Header("독백")]
        [SerializeField, TextArea(1, 3)] private string _defaultMonologue;
        [SerializeField] private List<MonologueVariant> _monologueVariants = new List<MonologueVariant>();

        public string Name => _name;
        public string Description => _description;

        /// <summary>
        /// Unity 직렬화를 위한 빈 생성자다.
        /// </summary>
        public MemoryScene()
        {
        }

        /// <summary>
        /// 장면 이름, 설명, 기본 독백, 직전 장면별 독백 목록으로 장면을 만든다.
        /// 기본 의뢰 데이터를 채울 때 사용한다.
        /// </summary>
        public MemoryScene(string name, string description, string defaultMonologue, params MonologueVariant[] variants)
        {
            _name = name;
            _description = description;
            _defaultMonologue = defaultMonologue;
            _monologueVariants = new List<MonologueVariant>(variants);
        }

        /// <summary>
        /// 직전 장면 이름 previousSceneName에 맞는 독백을 찾는다.
        /// 맞는 쌍이 있으면 그 독백을, 없으면 기본 독백을 반환한다.
        /// </summary>
        public string GetMonologue(string previousSceneName)
        {
            foreach (MonologueVariant variant in _monologueVariants)
            {
                if (variant.PreviousSceneName == previousSceneName)
                {
                    return variant.Monologue;
                }
            }

            return _defaultMonologue;
        }
    }
}
