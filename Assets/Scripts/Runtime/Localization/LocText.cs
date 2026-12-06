using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace EyeMaze
{
    /// <summary>
    /// Unity Localization 문구 표에서 글을 가져온다.
    /// key가 실행 중에 정해지는 글(층 이름, 인물 이름, 대사 줄, 파편 힌트)을 표 이름과 key로 찾고,
    /// 글 속 {이름} 칸을 채우며 받침에 맞는 조사를 붙인다.
    /// 현재 언어에 글이 없으면 원문 언어(ko) 글을, 그것도 없으면 대체 글을 쓴다.
    /// </summary>
    public static class LocText
    {
        /// <summary>공용 문구 표. 조작 안내, 시스템 메시지, 오프닝 독백, 층 이름, 인물 이름</summary>
        public const string UI = "UI";
        /// <summary>씬 인스펙터 문구 표</summary>
        public const string SCENE = "Scene";
        /// <summary>파편 이름과 힌트 글 표. key는 플래그id.title, 플래그id.text</summary>
        public const string FLAGS = "Flags";
        /// <summary>회상 대사 표</summary>
        public const string FLASHBACKS = "Flashbacks";
        /// <summary>대사 파일의 표 이름 앞부분. 뒤에 대사 파일 이름이 붙는다.</summary>
        public const string DIALOGUE_PREFIX = "Dialogue_";
        /// <summary>원문 언어 코드</summary>
        public const string SOURCE_LANGUAGE = "ko";
        /// <summary>화자·대상 이름 번역 key 앞부분. name.원래이름</summary>
        public const string NAME_PREFIX = "name.";
        /// <summary>손님 3인칭 번역 key 앞부분. pron.원래이름</summary>
        public const string PRONOUN_PREFIX = "pron.";
        /// <summary>이름을 모르는 화자. 이름 번역을 거치지 않고 그대로 보인다.</summary>
        public const string UNKNOWN_SPEAKER = "???";

        private const string NARRATION_SPEAKER = "-";
        private const char HANGUL_FIRST = '가';
        private const char HANGUL_LAST = '힣';
        private const int HANGUL_FINAL_COUNT = 28;
        private const int HANGUL_FINAL_RIEUL = 8;

        /// <summary>숫자 0~9를 한국어로 읽었을 때의 받침 번호 (영, 일, 이, 삼, 사, 오, 육, 칠, 팔, 구)</summary>
        private static readonly int[] DIGIT_FINALS = { 21, 8, 0, 16, 0, 0, 1, 8, 8, 0 };
        /// <summary>없다고 이미 경고한 표와 key</summary>
        private static readonly HashSet<string> MissingWarned = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => MissingWarned.Clear();

        /// <summary>현재 언어 코드. 언어를 아직 고르지 못했으면 원문 언어 코드다.</summary>
        public static string Language
        {
            get
            {
                Locale locale = LocalizationSettings.SelectedLocale;
                return locale != null ? locale.Identifier.Code : SOURCE_LANGUAGE;
            }
        }

        /// <summary>
        /// 표에서 key의 현재 언어 글을 찾는다. 현재 언어 글이 비었으면 원문 언어 글을 쓴다.
        /// table과 key를 사용하며, 찾으면 글을 text에 쓰고 true를 반환한다.
        /// </summary>
        public static bool TryGet(string table, string key, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(table) || string.IsNullOrEmpty(key)) return false;
            LocalizedStringDatabase db = LocalizationSettings.StringDatabase;
            if (TryEntry(db.GetTable(table), key, out text)) return true;
            Locale source = LocalizationSettings.ProjectLocale;
            return source != null && TryEntry(db.GetTable(table, source), key, out text);
        }

        /// <summary>
        /// 문구 표 하나에서 key의 글을 꺼낸다.
        /// table과 key를 사용하며, 빈 글이 아니면 text에 쓰고 true를 반환한다.
        /// </summary>
        private static bool TryEntry(StringTable table, string key, out string text)
        {
            text = null;
            StringTableEntry entry = table != null ? table.GetEntry(key) : null;
            if (entry == null || string.IsNullOrEmpty(entry.Value)) return false;
            text = entry.GetLocalizedString();
            return true;
        }

        /// <summary>
        /// 표에서 key의 글을 가져온다. 없으면 fallback을 쓴다. {이름} 칸은 vars로 채운다.
        /// table, key, fallback, vars를 사용하며, 완성된 글을 반환한다.
        /// </summary>
        public static string Get(string table, string key, string fallback, params (string name, object value)[] vars)
        {
            string s = TryGet(table, key, out string text) ? text : fallback;
            return Fill(s, vars);
        }

        /// <summary>
        /// 표에 반드시 있어야 하는 key의 글을 가져온다. 없으면 key 이름을 보이고, 같은 key는 한 번만 경고한다.
        /// table, key, vars를 사용하며, 완성된 글을 반환한다.
        /// </summary>
        public static string Require(string table, string key, params (string name, object value)[] vars)
        {
            if (TryGet(table, key, out string text)) return Fill(text, vars);
            if (MissingWarned.Add(table + "/" + key)) Debug.LogWarning($"[문구 표 {table}] key '{key}'가 없다. 화면에는 key 이름이 보인다.");
            return key ?? "";
        }

        /// <summary>
        /// 고정 문구 칸의 현재 언어 글을 가져와 {이름} 칸을 vars로 채운다.
        /// text와 vars를 사용하며, 완성된 글 또는 (칸이 비었으면) 빈 문자열을 반환한다.
        /// </summary>
        public static string Get(LocalizedString text, params (string name, object value)[] vars)
        {
            if (text == null || text.IsEmpty) return "";
            return Fill(text.GetLocalizedString(), vars);
        }

        /// <summary>
        /// 고정 문구 칸이 가리키는 글을 가져오고, 칸이 비었거나 표에 글이 없으면 fallback을 쓴다.
        /// text와 fallback을 사용하며, 화면에 보일 글을 반환한다.
        /// </summary>
        public static string GetOr(LocalizedString text, string fallback)
        {
            if (text == null || text.IsEmpty) return fallback ?? "";
            return TryGet(text.TableReference.TableCollectionName, KeyOf(text), out string s) ? s : fallback ?? "";
        }

        /// <summary>
        /// 고정 문구 칸이 가리키는 key 이름을 꺼낸다. key 대신 번호로 연결돼 있으면 표에서 이름을 찾는다.
        /// text를 사용하며, key 이름 또는 빈 문자열을 반환한다.
        /// </summary>
        private static string KeyOf(LocalizedString text)
        {
            TableEntryReference entry = text.TableEntryReference;
            if (entry.ReferenceType == TableEntryReference.Type.Name) return entry.Key;
            StringTable table = LocalizationSettings.StringDatabase.GetTable(text.TableReference);
            return table != null ? entry.ResolveKeyName(table.SharedData) ?? "" : "";
        }

        /// <summary>
        /// 한 줄씩 넘기는 글(오프닝 독백 등)을 줄 목록으로 가져온다. key.1, key.2처럼 번호가 끊길 때까지 읽고, 번호가 없으면 key 하나를 한 줄로 쓴다.
        /// table과 key를 사용하며, 줄 목록 또는 (표에 없으면) null을 반환한다.
        /// </summary>
        public static List<string> Lines(string table, string key)
        {
            var lines = new List<string>();
            for (int i = 1; TryGet(table, key + "." + i, out string line); i++) lines.Add(line);
            if (lines.Count == 0 && TryGet(table, key, out string single)) lines.Add(single);
            return lines.Count > 0 ? lines : null;
        }

        /// <summary>
        /// 화자·대상의 원래 이름을 현재 언어 이름으로 바꾼다. name.원래이름 key가 없으면 원래 이름을 쓴다.
        /// 빈 이름, 서술(-), ???는 바꾸지 않는다. 초상화 찾기 같은 판정에는 원래 이름을 그대로 쓴다.
        /// original을 사용하며, 화면에 보일 이름을 반환한다.
        /// </summary>
        public static string Name(string original)
        {
            if (string.IsNullOrEmpty(original) || original == NARRATION_SPEAKER || original == UNKNOWN_SPEAKER) return original;
            return Get(UI, NAME_PREFIX + original, original);
        }

        /// <summary>
        /// 글 속 {이름} 칸을 vars로 모두 채운다.
        /// s와 vars를 사용하며, 채운 글을 반환한다.
        /// </summary>
        public static string Fill(string s, params (string name, object value)[] vars)
        {
            if (s == null) return "";
            if (vars == null) return s;
            foreach ((string name, object value) in vars) s = Fill(s, name, value?.ToString() ?? "");
            return s;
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
            int at = s.IndexOf(open, StringComparison.Ordinal);
            while (at >= 0)
            {
                int close = s.IndexOf('}', at + open.Length);
                if (close < 0) break;
                string[] pair = s.Substring(at + open.Length, close - at - open.Length).Split('/');
                string particle = pair.Length == 2 ? Particle(value, pair[0], pair[1]) : "";
                s = s.Substring(0, at) + value + particle + s.Substring(close + 1);
                at = s.IndexOf(open, at + value.Length + particle.Length, StringComparison.Ordinal);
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
    }
}
