using System.Collections.Generic;
using System;

using UnityEngine.Localization;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 플래그 판정 데이터와 LocalizedString 참조를 보관한다.
    /// Definitions의 ID, 조건식 및 문구 참조를 사용하며, 플래그 정의를 제공한다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/플래그 정의", fileName = "FlagDefinitions")]
    public class FlagDefinitions : ScriptableObject
    {
        /// <summary>플래그 한 개의 판정 규칙과 번역 문구</summary>
        [Serializable]
        public class Definition
        {
            [SerializeField] private string _id = "";
            [SerializeField] private string _condition = "";
            [SerializeField] private LocalizedString _titleKey = new LocalizedString();
            [SerializeField] private LocalizedString _textKey = new LocalizedString();
            [SerializeField] private LocalizedString _voiceKey = new LocalizedString();
            public string Id => _id;
            public string Condition => _condition;
            public LocalizedString TitleKey => _titleKey;
            public LocalizedString TextKey => _textKey;
            public LocalizedString VoiceKey => _voiceKey;
        }

        [Header("정의")]
        [SerializeField] private List<Definition> _definitions = new List<Definition>();
        public IReadOnlyList<Definition> Definitions => _definitions;
    }
}
