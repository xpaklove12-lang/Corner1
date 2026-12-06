using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 언어별 폰트 설정 에셋 (Data/Loc/LocConfig.asset).
    /// 지원 언어 목록과 시작 언어 규칙은 Localization Settings(Data/Loc/LocalizationSettings.asset)에 있고, 여기에는 언어마다 화면 글 폰트만 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/언어 설정", fileName = "LocConfig")]
    public class LocConfig : ScriptableObject
    {
        /// <summary>언어 하나의 폰트</summary>
        [Serializable]
        public class Language
        {
            [Tooltip("언어 코드. Localization Settings의 Locale 코드와 같다. 예: ko, en, ja")]
            [SerializeField] private string _code = "";
            [Tooltip("이 언어의 화면 글 폰트. 비우면 씬에 지정된 폰트를 쓴다")]
            [SerializeField] private Font _font;

            public string Code => _code;
            public Font Font => _font;
        }

        [Header("언어별 폰트")]
        [SerializeField] private List<Language> _languages = new List<Language>();

        public IReadOnlyList<Language> Languages => _languages;

        /// <summary>
        /// 언어 코드로 목록의 항목을 찾는다.
        /// code를 사용하며, 찾은 항목 또는 null을 반환한다.
        /// </summary>
        public Language Find(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            foreach (Language l in _languages) if (l != null && l.Code == code) return l;
            return null;
        }

        void OnValidate()
        {
            var seen = new HashSet<string>();
            foreach (Language l in _languages)
            {
                if (l == null) continue;
                if (string.IsNullOrEmpty(l.Code)) Debug.LogWarning("[LocConfig] 언어 코드가 빈 항목이 있다.", this);
                else if (!seen.Add(l.Code)) Debug.LogWarning($"[LocConfig] 언어 코드 '{l.Code}'가 두 번 있다.", this);
            }
        }
    }
}
