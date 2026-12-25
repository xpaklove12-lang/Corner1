using System;
using System.Collections;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace EyeMaze
{
    /// <summary>
    /// Unity Localization의 SelectedLocale 변경을 게임 UI에 알리고 플레이어 선택을 저장한다.
    /// Locale 코드를 사용하며, Unity SelectedLocale과 LanguageChanged 알림을 바꾼다.
    /// </summary>
    public static class Loc
    {
        /// <summary>현재 프로젝트 원문 언어 코드</summary>
        public const string SOURCE_LANGUAGE = "ko";
        private const string LANGUAGE_PREF_KEY = "EyeMaze.Language";
        private static string _current = SOURCE_LANGUAGE;
        private static bool _initialized;

        /// <summary>Unity Locale이 바뀐 뒤 고정 UI가 갱신할 때 쓴다.</summary>
        public static event Action LanguageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _current = SOURCE_LANGUAGE;
            _initialized = false;
            LanguageChanged = null;
        }

        /// <summary>현재 Unity Locale 코드</summary>
        public static string Current
        {
            get
            {
                EnsureInitialized();
                return _current;
            }
        }

        /// <summary>현재 Locale이 원문 언어인지</summary>
        public static bool IsSource => Current == SOURCE_LANGUAGE;

        /// <summary>
        /// Unity Localization을 초기화하고 저장된 플레이어 Locale을 선택한다.
        /// 입력값은 없으며, SelectedLocale과 Locale 변경 알림을 준비한다.
        /// </summary>
        public static void Init() => EnsureInitialized();

        /// <summary>
        /// 번역 초기화가 성공할 때까지 기다리는 열거자를 반환하고 준비되면 ready를 한 번 호출한다.
        /// </summary>
        internal static IEnumerator WhenReady(Action ready)
        {
            var operation = LocalizationSettings.InitializationOperation;
            if (!operation.IsDone) yield return operation;
            if (operation.Status == AsyncOperationStatus.Succeeded) ready();
            else Debug.LogError($"번역 초기화 실패 {operation.OperationException}");
        }

        /// <summary>
        /// Unity Localization 초기화를 마치고 Locale 변경을 구독한다.
        /// 입력값은 없으며, 선택된 Locale에 따라 _current를 설정한다.
        /// </summary>
        private static void EnsureInitialized()
        {
            if (_initialized) return;
            var initialization = LocalizationSettings.InitializationOperation;
            if (!initialization.IsDone) initialization.WaitForCompletion();
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            string saved = PlayerPrefs.GetString(LANGUAGE_PREF_KEY, "");
            Locale selected = string.IsNullOrEmpty(saved) ? null : LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(saved));
            selected ??= SystemLocale();
            if (selected == null) return;
            _current = selected.Identifier.Code;
            _initialized = true;
            LocalizationSettings.SelectedLocale = selected;
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }

        /// <summary>운영체제 언어로 등록된 Locale을 찾고, 지원하지 않으면 한국어 Locale을 반환한다.</summary>
        private static Locale SystemLocale()
        {
            string code = FromSystemLanguage(Application.systemLanguage);
            var locales = LocalizationSettings.AvailableLocales;
            Locale system = string.IsNullOrEmpty(code) ? null : locales.GetLocale(new LocaleIdentifier(code));
            return system ?? locales.GetLocale(new LocaleIdentifier(SOURCE_LANGUAGE));
        }

        /// <summary>
        /// Unity Locale의 식별 코드로 OS 언어를 바꾼다.
        /// language를 사용하며, Locale 코드 또는 지원되지 않는 언어면 빈 문자열을 반환한다.
        /// </summary>
        public static string FromSystemLanguage(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.English: return "en";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified: return "zh-Hans";
                case SystemLanguage.ChineseTraditional: return "zh-Hant";
                default: return "";
            }
        }

        /// <summary>
        /// 플레이어가 고른 Unity Locale을 선택하고 저장한다.
        /// code를 사용하며, 프로젝트에 있는 Locale이면 true를 반환한다.
        /// </summary>
        public static bool SetLanguage(string code)
        {
            if (string.IsNullOrEmpty(code)) return false;
            EnsureInitialized();
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(code));
            if (locale == null) return false;
            PlayerPrefs.SetString(LANGUAGE_PREF_KEY, locale.Identifier.Code);
            PlayerPrefs.Save();
            LocalizationSettings.SelectedLocale = locale;
            OnSelectedLocaleChanged(locale);
            return true;
        }

        /// <summary>
        /// 저장한 Locale을 지우고 Unity Localization 시작 Locale을 다시 적용한다.
        /// 입력값은 없으며, PlayerPrefs와 SelectedLocale을 바꾼다.
        /// </summary>
        public static void ClearSavedLanguage()
        {
            EnsureInitialized();
            PlayerPrefs.DeleteKey(LANGUAGE_PREF_KEY);
            PlayerPrefs.Save();
            Locale locale = SystemLocale();
            LocalizationSettings.SelectedLocale = locale;
            OnSelectedLocaleChanged(locale);
        }

        /// <summary>
        /// Unity Localization이 바꾼 Locale을 게임 UI에 알린다.
        /// locale을 사용하며, _current와 LanguageChanged를 바꾼다.
        /// </summary>
        private static void OnSelectedLocaleChanged(Locale locale)
        {
            if (locale == null || _current == locale.Identifier.Code) return;
            _current = locale.Identifier.Code;
            DialogueScript.Invalidate();
            EndingScript.Invalidate();
            TalkScript.Invalidate();
            LanguageChanged?.Invoke();
        }
    }
}
