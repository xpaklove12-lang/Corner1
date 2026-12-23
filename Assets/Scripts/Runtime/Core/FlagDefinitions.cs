using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 플래그 판정 데이터와 Localization 문구 키를 보관한다.
    /// Definitions의 ID, 조건식 및 String Table 키를 사용하며, 플래그 정의를 제공한다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/플래그 정의", fileName = "FlagDefinitions")]
    public class FlagDefinitions : ScriptableObject
    {
        /// <summary>플래그 한 개의 판정 규칙과 번역 키</summary>
        [Serializable]
        public class Definition
        {
            [SerializeField] private string _id = "";
            [SerializeField] private string _condition = "";
            [SerializeField] private string _titleKey = "";
            [SerializeField] private string _textKey = "";
            [SerializeField] private string _voiceKey = "";
            public string Id => _id;
            public string Condition => _condition;
            public string TitleKey => _titleKey;
            public string TextKey => _textKey;
            public string VoiceKey => _voiceKey;

            /// <summary>
            /// 플래그 ID, 조건식 및 문구 키를 설정한다.
            /// id, condition, titleKey, textKey와 voiceKey를 사용하며, 정의 값을 바꾼다.
            /// </summary>
            public void Set(string id, string condition, string titleKey, string textKey, string voiceKey)
            {
                _id = id;
                _condition = condition;
                _titleKey = titleKey;
                _textKey = textKey;
                _voiceKey = voiceKey;
            }
        }

        [Header("정의")]
        [SerializeField] private List<Definition> _definitions = new List<Definition>();
        public IReadOnlyList<Definition> Definitions => _definitions;

        /// <summary>
        /// 전체 플래그 정의를 복사한다.
        /// definitions를 사용하며, _definitions를 바꾼다.
        /// </summary>
        public void SetDefinitions(IList<Definition> definitions) => _definitions = new List<Definition>(definitions);
    }
}
