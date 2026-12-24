using System;
using System.Collections.Generic;
using System.Globalization;

using UnityEngine;
using UnityEngine.Localization.Tables;

namespace EyeMaze
{
    /// <summary>
    /// 플래그 관리자. 게임 전체에서 켜진 플래그(문자열 id)를 기억한다.
    /// 기억 파편을 줍거나, 대화 선택지(set 칸)를 고르면 켜지고,
    /// 대화 선택지의 need 칸은 여기서 켜져 있는지를 본다.
    ///
    /// 플래그 정의 자산에서 condition 칸을 채운 플래그는 "계산 플래그"다. 직접 켜지 않고, 볼 때마다 조건으로 계산한다.
    /// 예) dilation_0_5 = dilation>=0.5,  not_asked = !asked_piano,  ready = dilation>=0.5 &amp; clue_sheet_music
    /// </summary>
    public static class Flags
    {
        // 선택지 spring 수치 제거
        /// <summary>condition에서 쓸 수 있는 수치 이름 (값은 디렉터가 Values로 알려준다)</summary>
        public static readonly string[] KnownValues = { "dilation" };

        private static readonly HashSet<string> On = new HashSet<string>();
        private static readonly Dictionary<string, Condition> Computed = new Dictionary<string, Condition>();
        private static readonly Dictionary<string, string> Titles = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Voices = new Dictionary<string, string>();
        private static UnityEngine.Object _defsAsset;
        private static bool _built;
        private static int _depth;

        /// <summary>플래그가 바뀔 때마다 불린다 (플래그 관리자 창 갱신용)</summary>
        public static event Action Changed;

        /// <summary>수치 이름(dilation 등)의 지금 값을 알려준다. 모르는 이름이면 null</summary>
        public static Func<string, float?> Values { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            On.Clear();
            _built = false;
        }

        /// <summary>
        /// 플래그 정의 자산을 읽어 계산 플래그를 등록한다. 같은 자산이면 다시 읽지 않는다.
        /// asset과 force를 사용하며, 계산 플래그 목록을 바꾼다.
        /// </summary>
        public static void LoadDefinitions(FlagDefinitions asset, bool force = false)
        {
            if (asset == null || (asset == _defsAsset && !force)) return;
            ApplyDefinitions(asset, asset.Definitions);
        }

        /// <summary>Game 공통 표와 갱신 여부를 받아 파편 판정과 번역 키를 갱신한다.</summary>
        public static void LoadSharedDefinitions(SharedTableData shared, bool force = false)
        {
            if (shared == null || (shared == _defsAsset && !force)) return;
            ApplyDefinitions(shared, DialogueMetadata.FlagsOf(shared));
        }

        /// <summary>출처 자산과 정의 목록을 받아 현재 조건과 문구 키를 교체한다.</summary>
        private static void ApplyDefinitions(UnityEngine.Object asset, IReadOnlyList<FlagDefinitions.Definition> definitions)
        {
            _defsAsset = asset;
            Computed.Clear();
            Titles.Clear();
            Texts.Clear();
            Voices.Clear();
            var errors = new List<string>();
            for (int i = 0; i < definitions.Count; i++)
            {
                FlagDefinitions.Definition definition = definitions[i];
                string id = definition.Id;
                if (id.Length > 0 && definition.TitleKey.Length > 0) Titles[id] = definition.TitleKey;
                if (id.Length > 0 && definition.TextKey.Length > 0) Texts[id] = definition.TextKey;
                if (id.Length > 0 && definition.VoiceKey.Length > 0) Voices[id] = definition.VoiceKey;
                string cond = definition.Condition;
                if (id.Length == 0 || cond.Length == 0) continue;
                Condition c = Condition.Parse(cond, errors, i + 1);
                if (c != null) Computed[id] = c;
            }
            foreach (string e in errors) Debug.LogError($"[FlagDefinitions] {e}", asset);
            Changed?.Invoke();
        }

        /// <summary>
        /// 마지막으로 읽은 플래그 정의 자산을 다시 읽어 조건과 문구 키를 갱신한다.
        /// </summary>
        public static void ReloadDefinitions()
        {
            if (_defsAsset is SharedTableData shared) LoadSharedDefinitions(shared, true);
            else LoadDefinitions(_defsAsset as FlagDefinitions, true);
        }

        /// <summary>
        /// 플래그에 붙은 힌트 제목(플래그 정의 자산의 title 칸)을 가져온다. 파편 이름으로 쓴다.
        /// id를 사용하며, 제목 또는 (없으면) null을 반환한다.
        /// </summary>
        public static string TitleOf(string id) => !string.IsNullOrEmpty(id) && Titles.TryGetValue(id, out string key) ? OptionalText(key) : null;

        /// <summary>
        /// 플래그에 붙은 힌트 글(플래그 정의 자산의 text 칸)을 가져온다. 파편을 주울 때 나오는 글이다.
        /// id를 사용하며, 글 또는 (없으면) null을 반환한다.
        /// </summary>
        public static string TextOf(string id) => !string.IsNullOrEmpty(id) && Texts.TryGetValue(id, out string key) ? OptionalText(key) : null;

        /// <summary>문구 키로 현재 언어의 글을 읽어 반환하고 원문도 비어 있으면 null을 반환한다.</summary>
        private static string OptionalText(string key)
        {
            string value = Strings.Localized(key);
            return string.IsNullOrEmpty(value) ? null : value;
        }

        /// <summary>
        /// 플래그에 붙은 마음의 목소리 줄들(플래그 정의 자산의 voice 칸)을 가져온다. 눈 속에서 조각을 얻을 때 떠다니는 글이다.
        /// id를 사용하며, 줄 목록 또는 (없으면) 빈 목록을 반환한다.
        /// </summary>
        public static IReadOnlyList<string> VoiceOf(string id)
        {
            if (string.IsNullOrEmpty(id) || !Voices.TryGetValue(id, out string key)) return Array.Empty<string>();
            return SplitVoice(Strings.Localized(key));
        }

        /// <summary>
        /// voice 칸 글을 "/"로 나눠 줄 목록으로 만든다. 줄 앞뒤 빈칸과 빈 줄은 뺀다.
        /// cell을 사용하며, 나눈 줄 배열을 반환한다.
        /// </summary>
        private static string[] SplitVoice(string cell)
        {
            var lines = new List<string>();
            foreach (string part in cell.Split('/'))
            {
                string line = part.Trim();
                if (line.Length > 0) lines.Add(line);
            }
            return lines.ToArray();
        }

        /// <summary>
        /// 계산 플래그인지 본다.
        /// id를 사용하며, condition이 있는 플래그면 true를 반환한다.
        /// </summary>
        public static bool IsComputed(string id) => !string.IsNullOrEmpty(id) && Computed.ContainsKey(id);

        /// <summary>
        /// 플래그가 켜져 있는지 본다. 계산 플래그는 지금 값으로 조건을 계산한다. 빈 id는 항상 켜진 것으로 본다.
        /// id를 사용하며, 켜져 있으면 true를 반환한다.
        /// </summary>
        public static bool IsOn(string id)
        {
            if (string.IsNullOrEmpty(id)) return true;
            if (Computed.TryGetValue(id, out Condition c))
            {
                // 계산 플래그끼리 서로를 부르며 끝없이 도는 것을 막는다.
                if (_depth > 16) { Debug.LogError($"[Flags] '{id}' 조건이 서로를 계속 부른다 (순환)."); return false; }
                _depth++;
                try { return c.Evaluate(); }
                finally { _depth--; }
            }
            Build();
            return On.Contains(id);
        }

        /// <summary>
        /// 목록의 플래그가 모두 켜져 있는지 본다.
        /// ids를 사용하며, 모두 켜져 있으면(또는 목록이 비면) true를 반환한다.
        /// </summary>
        public static bool AllSet(IReadOnlyList<string> ids)
        {
            if (ids == null) return true;
            for (int i = 0; i < ids.Count; i++) if (!IsOn(ids[i])) return false;
            return true;
        }

        /// <summary>
        /// 플래그를 켜거나 끈다. 계산 플래그는 직접 바꿀 수 없다.
        /// id와 on을 사용하며, 켜진 플래그 목록을 바꾸고 Changed를 부른다.
        /// </summary>
        public static void Set(string id, bool on = true)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (IsComputed(id)) { Debug.LogWarning($"[Flags] '{id}'는 계산 플래그라 직접 켜고 끌 수 없다 (플래그 정의 자산의 condition을 따른다)."); return; }
            Build();
            bool changed = on ? On.Add(id) : On.Remove(id);
            if (changed) Changed?.Invoke();
        }

        /// <summary>
        /// 모든 플래그를 끈 뒤, 씬의 파편 상태에서 다시 채운다.
        /// 입력값은 없으며, 켜진 플래그 목록을 바꾼다.
        /// </summary>
        public static void ResetAll()
        {
            On.Clear();
            _built = false;
            Build();
            Changed?.Invoke();
        }

        /// <summary>
        /// 지금 켜진 플래그 목록을 복사해 가져온다.
        /// 켜진 플래그 목록을 사용하며, 복사한 목록을 반환한다.
        /// </summary>
        public static HashSet<string> Snapshot()
        {
            Build();
            return new HashSet<string>(On);
        }

        /// <summary>
        /// 현재 켜진 플래그와 플래그 정의 자산에 등록된 모든 플래그 id를 중복 없이 정렬해 반환한다.
        /// On, Titles, Texts, Computed를 사용하며, 정렬된 플래그 id 목록을 반환한다.
        /// </summary>
        public static IReadOnlyList<string> AllKnownIds()
        {
            Build();
            var set = new HashSet<string>(On);
            foreach (string id in Titles.Keys) set.Add(id);
            foreach (string id in Texts.Keys) set.Add(id);
            foreach (string id in Computed.Keys) set.Add(id);
            var list = new List<string>(set);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        /// <summary>
        /// 켜진 플래그를 적어 둔 목록과 똑같이 되돌린다.
        /// saved를 사용하며, 켜진 플래그 목록을 바꾸고 Changed를 부른다.
        /// </summary>
        public static void Restore(HashSet<string> saved)
        {
            On.Clear();
            On.UnionWith(saved);
            _built = true;
            Changed?.Invoke();
        }

        /// <summary>
        /// 처음 한 번 플래그 목록을 쓸 준비가 됐다고 표시한다.
        /// 입력값은 없으며, _built를 켠다.
        /// </summary>
        private static void Build() => _built = true;

        /// <summary>
        /// 계산 플래그의 조건. &amp;로 이어진 항이 모두 참이면 참이다.
        /// 항: 플래그 이름 / !플래그 이름 / 수치 비교(dilation&gt;=0.5, dilation&lt;0.5 …)
        /// </summary>
        public class Condition
        {
            private enum Kind { Flag, NotFlag, Compare }

            private struct Term
            {
                public Kind Kind;
                public string Name;
                public string Op;
                public float Number;
            }

            private static readonly string[] Ops = { ">=", "<=", "!=", "==", ">", "<" };
            private readonly List<Term> _terms = new List<Term>();

            /// <summary>조건 안에서 쓰는 다른 플래그 이름들 (검사용)</summary>
            public IEnumerable<string> FlagNames { get { foreach (Term t in _terms) if (t.Kind != Kind.Compare) yield return t.Name; } }

            /// <summary>
            /// 조건 글을 읽는다.
            /// text, errors, line을 사용하며, 읽은 조건 또는 (틀리면) null을 반환하고 errors에 남긴다.
            /// </summary>
            public static Condition Parse(string text, List<string> errors, int line)
            {
                var c = new Condition();
                foreach (string raw in text.Split('&'))
                {
                    string s = raw.Trim();
                    if (s.Length == 0) { errors?.Add($"{line}행 condition에 빈 항이 있다: {text}"); return null; }
                    string op = null;
                    int at = -1;
                    foreach (string o in Ops) { at = s.IndexOf(o, StringComparison.Ordinal); if (at > 0) { op = o; break; } }
                    if (op != null)
                    {
                        string name = s.Substring(0, at).Trim();
                        string num = s.Substring(at + op.Length).Trim();
                        if (!float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                        { errors?.Add($"{line}행 condition '{s}'의 오른쪽이 숫자가 아니다."); return null; }
                        if (Array.IndexOf(KnownValues, name) < 0)
                        { errors?.Add($"{line}행 condition '{s}'의 '{name}'은 모르는 수치다. ({string.Join(", ", KnownValues)} 중 하나)"); return null; }
                        c._terms.Add(new Term { Kind = Kind.Compare, Name = name, Op = op, Number = v });
                    }
                    else if (s.StartsWith("!")) c._terms.Add(new Term { Kind = Kind.NotFlag, Name = s.Substring(1).Trim() });
                    else c._terms.Add(new Term { Kind = Kind.Flag, Name = s });
                }
                return c;
            }

            /// <summary>
            /// 지금 플래그와 수치로 조건을 계산한다.
            /// Flags와 Values를 사용하며, 모든 항이 참이면 true를 반환한다.
            /// </summary>
            public bool Evaluate()
            {
                foreach (Term t in _terms)
                {
                    switch (t.Kind)
                    {
                        case Kind.Flag: if (!IsOn(t.Name)) return false; break;
                        case Kind.NotFlag: if (IsOn(t.Name)) return false; break;
                        default:
                            float? v = Values?.Invoke(t.Name);
                            if (v == null || !Compare(v.Value, t.Op, t.Number)) return false;
                            break;
                    }
                }
                return true;
            }

            private static bool Compare(float a, string op, float b)
            {
                const float eps = 1e-4f;
                switch (op)
                {
                    case ">=": return a >= b - eps;
                    case "<=": return a <= b + eps;
                    case ">": return a > b + eps;
                    case "<": return a < b - eps;
                    case "==": return Mathf.Abs(a - b) <= eps;
                    default: return Mathf.Abs(a - b) > eps;
                }
            }
        }
    }
}
