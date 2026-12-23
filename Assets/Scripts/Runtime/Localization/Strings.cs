using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

#if UNITY_EDITOR
using UnityEditor.Localization;
#endif

namespace EyeMaze
{
    /// <summary>
    /// Unity Localization의 Game String Table에서 문구를 읽는다.
    /// 조작 안내, 시스템 메시지, 오프닝 독백, 잠긴 문, 층 이름처럼 특정 사람에 속하지 않는 글을 둔다.
    /// 같은 key를 여러 줄에 쓰면 여러 줄짜리 글(예: 오프닝 독백)이 된다.
    /// 글 안의 {name} 같은 칸은 게임이 채운다 (key마다 쓸 수 있는 칸은 note에 적어 둔다).
    /// 현재 언어 칸이 비어 있으면 ko 칸을, 표에 없는 key는 코드에 적힌 기본 글을 쓴다.
    /// </summary>
    public static class Strings
    {
        public const string DefaultPath = "Game";
        /// <summary>씬 인스펙터 문구 표의 기본 경로. 공용 String Table을 사용한다.</summary>
        public const string SCENE_PATH = "Game";
        /// <summary>씬 문구 key 앞부분. 인스펙터 칸 값이 이것으로 시작하면 key로 본다.</summary>
        public const string SCENE_KEY_PREFIX = "scene.";
        /// <summary>원문 칸. </summary>
        public const string SOURCE_COLUMN = Loc.SOURCE_LANGUAGE;
        /// <summary>화자·대상 이름 번역 key 앞부분. name.원래이름</summary>
        public const string NAME_PREFIX = "name.";
        /// <summary>손님 3인칭 번역 key 앞부분. pron.원래이름</summary>
        public const string PRONOUN_PREFIX = "pron.";
        private const string NARRATION_SPEAKER = "-";
        /// <summary>이름을 모르는 화자. 이름 번역을 거치지 않고 그대로 보인다.</summary>
        public const string UNKNOWN_SPEAKER = "???";
        private const char HANGUL_FIRST = '가';
        private const char HANGUL_LAST = '힣';
        private const int HANGUL_FINAL_COUNT = 28;
        private const int HANGUL_FINAL_RIEUL = 8;

        /// <summary>숫자 0~9를 한국어로 읽었을 때의 받침 번호 (영, 일, 이, 삼, 사, 오, 육, 칠, 팔, 구)</summary>
        private static readonly int[] DIGIT_FINALS = { 21, 8, 0, 16, 0, 0, 1, 8, 8, 0 };
        /// <summary>없다고 이미 경고한 key</summary>
        private static readonly HashSet<string> MissingWarned = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => MissingWarned.Clear();

        /// <summary>게임 실행 중 Unity Locale을 준비하며 force가 켜지면 누락 경고 기록을 지운다.</summary>
        public static void Load(bool force = false)
        {
            if (force) MissingWarned.Clear();
            if (Application.isPlaying) Loc.Init();
        }

        /// <summary>편집된 String Table을 다시 조회할 수 있게 누락 경고 기록을 초기화한다.</summary>
        public static void Reload() => Load(true);

        /// <summary>
        /// key의 현재 언어 글을 가져온다. 여러 줄이면 줄바꿈으로 잇는다. {이름} 칸은 vars로 채운다.
        /// key, fallback(표에 없을 때 쓸 글), vars를 사용하며, 완성된 글을 반환한다.
        /// </summary>
        public static string Get(string key, string fallback, params (string name, object value)[] vars)
        {
            string s = Localized(key);
            if (string.IsNullOrEmpty(s)) s = fallback;
            if (s == null) return "";
            foreach ((string name, object value) in vars) s = Fill(s, name, value?.ToString() ?? "");
            return s;
        }

        /// <summary>
        /// key의 현재 언어 글을 가져온다. 표에 반드시 있어야 하는 key에 쓴다.
        /// 표에 없으면 key 이름을 그대로 보이고, 같은 key는 한 번만 경고한다.
        /// key와 vars를 사용하며, 완성된 글을 반환한다.
        /// </summary>
        public static string Get(string key, params (string name, object value)[] vars)
        {
            string value = Localized(key);
            if (string.IsNullOrEmpty(value) && MissingWarned.Add(key))
                Debug.LogWarning($"[Localization] key '{key}'가 없다. 화면에는 key 이름이 보인다.");
            if (string.IsNullOrEmpty(value)) value = key ?? "";
            foreach ((string name, object item) in vars) value = Fill(value, name, item?.ToString() ?? "");
            return value;
        }

        /// <summary>
        /// 씬 인스펙터 문구 칸의 값을 화면에 보일 글로 바꾼다. 값이 씬 문구 key면 그 key의 현재 언어 글을,
        /// 아직 옮기지 않은 글이면 적힌 글을 그대로 쓴다. key가 표에 없으면 key 이름이 보인다.
        /// value를 사용하며, 화면에 보일 글을 반환한다.
        /// </summary>
        public static string Scene(string value)
        {
            if (string.IsNullOrEmpty(value) || !value.StartsWith(SCENE_KEY_PREFIX, System.StringComparison.Ordinal)) return value ?? "";
            return Get(value);
        }

        /// <summary>
        /// 화자·대상의 원래 이름을 현재 언어 이름으로 바꾼다. name.원래이름 key가 없으면 원래 이름을 쓴다.
        /// 빈 이름, 서술(-), ???는 바꾸지 않는다. 초상화 찾기 같은 판정에는 원래 이름을 그대로 쓴다.
        /// original을 사용하며, 화면에 보일 이름을 반환한다.
        /// </summary>
        public static string Name(string original)
        {
            if (string.IsNullOrEmpty(original) || original == NARRATION_SPEAKER || original == UNKNOWN_SPEAKER) return original;
            return Get(NAME_PREFIX + original, original);
        }

        /// <summary>
        /// 글 속 {name} 칸을 value로 채운다. {name|이/가}처럼 조사를 함께 적으면 value의 끝 글자 받침에 맞는 쪽을 붙인다.
        /// 앞쪽은 받침이 있을 때, 뒤쪽은 없을 때 쓴다. 뒤쪽이 "로"이면 ㄹ 받침에도 뒤쪽을 쓴다.
        /// s, name, value를 사용하며, 채운 글을 반환한다.
        /// </summary>
        public static string Fill(string s, string name, string value)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            s = s.Replace("{" + name + "}", value);
            string open = "{" + name + "|";
            int at = s.IndexOf(open, System.StringComparison.Ordinal);
            while (at >= 0)
            {
                int close = s.IndexOf('}', at + open.Length);
                if (close < 0) break;
                string[] pair = s.Substring(at + open.Length, close - at - open.Length).Split('/');
                string particle = pair.Length == 2 ? Particle(value, pair[0], pair[1]) : "";
                s = s.Substring(0, at) + value + particle + s.Substring(close + 1);
                at = s.IndexOf(open, at + value.Length + particle.Length, System.StringComparison.Ordinal);
            }
            return s;
        }

        /// <summary>
        /// 낱말 끝 글자의 받침에 맞는 조사를 고른다. 한글이 아니면 숫자 읽기로 판단하고, 그 밖의 글자는 받침이 없는 것으로 본다.
        /// word, withFinal(받침 있을 때), withoutFinal(받침 없을 때)을 사용하며, 고른 조사를 반환한다.
        /// </summary>
        private static string Particle(string word, string withFinal, string withoutFinal)
        {
            if (string.IsNullOrEmpty(word)) return withoutFinal;
            char last = word[word.Length - 1];
            int final;
            if (last >= HANGUL_FIRST && last <= HANGUL_LAST) final = (last - HANGUL_FIRST) % HANGUL_FINAL_COUNT;
            else if (last >= '0' && last <= '9') final = DIGIT_FINALS[last - '0'];
            else final = 0;
            if (final == 0) return withoutFinal;
            if (final == HANGUL_FINAL_RIEUL && withoutFinal == "로") return withoutFinal;
            return withFinal;
        }

        /// <summary>
        /// key의 현재 언어 글을 줄 목록으로 가져온다 (오프닝 독백처럼 한 줄씩 넘기는 글). 줄마다 번역이 비어 있으면 원문을 쓴다.
        /// key를 사용하며, 줄 목록의 복사본 또는 (표에 없으면) null을 반환한다.
        /// </summary>
        public static List<string> Lines(string key)
        {
            string value = Localized(key);
            return string.IsNullOrEmpty(value) ? null : new List<string>(value.Split('\n'));
        }

        /// <summary>
        /// key의 원문(ko) 글을 가져온다. 언어와 상관없이 원문을 보여야 하는 에디터 표시에 쓴다.
        /// key를 사용하며, 여러 줄이면 줄바꿈으로 이은 원문 또는 (표에 없으면) null을 반환한다.
        /// </summary>
        public static string Source(string key)
        {
            string value = Localized(key, Loc.SOURCE_LANGUAGE);
            return string.IsNullOrEmpty(value) ? null : value;
        }

        /// <summary>
        /// String Table에서 언어별 문구를 가져온다. 번역이 없으면 한국어 값을 쓴다.
        /// key와 language를 사용하며, 문구 또는 빈 문자열을 반환한다.
        /// </summary>
        public static string Localized(string key, string language = null)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string code = language ?? (Application.isPlaying ? Loc.Current : Loc.SOURCE_LANGUAGE);
            string value = EntryValue(key, code);
            if (string.IsNullOrEmpty(value) && code != Loc.SOURCE_LANGUAGE)
                value = EntryValue(key, Loc.SOURCE_LANGUAGE);
            return value ?? "";
        }

        /// <summary>key와 언어 코드로 Unity 표에서 항목을 찾아 문구를 반환하고, 없는 항목은 null로 남긴다.</summary>
        private static string EntryValue(string key, string code)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                var collection = LocalizationEditorSettings.GetStringTableCollection(DefaultPath);
                var editorTable = collection?.GetTable(code) as StringTable;
                return editorTable?.GetEntry(key)?.Value;
            }
#endif
            Loc.Init();
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(code));
            if (locale == null) return null;
            var table = LocalizationSettings.StringDatabase.GetTable(DefaultPath, locale);
            return table?.GetEntry(key)?.GetLocalizedString();
        }
    }
}
