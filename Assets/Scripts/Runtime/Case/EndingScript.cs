using System.Collections.Generic;
using System.Globalization;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 인물·회차 CSV(Data/Dialogue/인물_DayN.csv)에서 ending 줄(엔딩)과 line 줄(사람별 문구)을 읽은 결과.
    /// 글은 CSV에 없고, key 칸이 가리키는 대사 문구 표(Dialogue_파일이름)의 항목에 있다. 글은 읽을 때마다 현재 언어로 가져온다.
    /// - 엔딩(section=ending): 열 id, key. 줄 하나가 엔딩 대사 한 줄이고, 같은 id끼리 한 엔딩이다. 상황 글과 필드 뒤 대사는 그 엔딩 첫 줄 key 뒤에 .situation, .after를 붙인 항목이다.
    /// - 사람별 문구(section=line): id를 @wake(기상 독백), @call(호출 단말을 누를 때 서술), @greet(처음 마주 앉자마자 나오는 말), @idle(기다릴 때 상황),
    ///   @intro(눈 속에 들어왔을 때), @gaze(미로를 처음 들여다볼 때 상대의 첫마디), @abyss(심연에 들어왔을 때), @alone(손님이 나가 혼자 남았을 때 독백)로 쓰고 key 칸에 글의 key를 적는다.
    ///   같은 id를 여러 줄 쓰면 줄바꿈으로 이어진다. speaker 칸이 player인 줄은 주인공의 생각이다.
    /// - 엔딩 판정 기준: truth 첫 줄의 truth_trust(정수)와 key_flag(열쇠 파편 Flag ID, 비우면 파편 조건 없음),
    ///   leave 첫 줄의 leave_trust(정수)와 burden_limit(0 초과 1 이하 실수).
    /// </summary>
    public class EndingScript
    {
        public const string Intro = "@intro";
        public const string Idle = "@idle";
        public const string Abyss = "@abyss";
        // 처음 마주 앉자마자 상대가 먼저 하는 말 id 추가
        public const string Greet = "@greet";
        // 미로를 처음 들여다볼 때 안내 한 줄 아래에 붙는 상대의 첫마디 id 추가
        public const string Gaze = "@gaze";
        public const string Wake = "@wake";
        public const string Call = "@call";
        // 손님이 나가 혼자 남았을 때 기록 전에 나오는 독백 id
        public const string Alone = "@alone";
        public const string TRUTH = "truth";
        public const string HALF = "half";
        public const string LEAVE = "leave";
        public const string TRUTH_TRUST = "truth_trust";
        public const string KEY_FLAG = "key_flag";
        public const string LEAVE_TRUST = "leave_trust";
        public const string BURDEN_LIMIT = "burden_limit";
        /// <summary>엔딩 첫 줄 key 뒤에 붙여 상황 글 항목을 찾는다</summary>
        public const string SITUATION_SUFFIX = ".situation";
        /// <summary>엔딩 첫 줄 key 뒤에 붙여 필드로 돌아온 뒤 대사 항목을 찾는다</summary>
        public const string AFTER_SUFFIX = ".after";

        private readonly List<EndingDef> _endings = new List<EndingDef>();
        // 사람별 문구 id마다 그 줄들의 key. 위에서 아래 순서다.
        private readonly Dictionary<string, List<string>> _textKeys = new Dictionary<string, List<string>>();
        // speaker 칸에 player를 적은 문구 줄의 key. 책상 화면에서 손님 그림을 어둡게 할 줄이다.
        private readonly List<string> _thoughtKeys = new List<string>();

        public string Name { get; private set; }
        /// <summary>이 파일의 글을 담은 대사 문구 표 이름</summary>
        public string Table { get; private set; }
        /// <summary>truth 판정 신뢰 기준 (CSV에 없으면 null)</summary>
        public int? TruthTrust { get; private set; }
        /// <summary>truth 판정에 필요한 열쇠 파편 Flag ID (비면 파편 조건 없음)</summary>
        public string KeyFlag { get; private set; } = "";
        /// <summary>leave 판정 신뢰 기준 (CSV에 없으면 null)</summary>
        public int? LeaveTrust { get; private set; }
        /// <summary>leave 판정 부담 기준 0~1 (CSV에 없으면 null)</summary>
        public float? BurdenLimit { get; private set; }
        public List<EndingDef> Endings => _endings;
        public List<string> Errors { get; } = new List<string>();

        /// <summary>
        /// 사람별 문구(@intro 등)를 현재 언어로 가져온다. 같은 id의 줄들은 줄바꿈으로 잇는다.
        /// id를 사용하며, 글 또는 (없으면) null을 반환한다.
        /// </summary>
        public string Text(string id)
        {
            if (!_textKeys.TryGetValue(id, out List<string> keys)) return null;
            var lines = new List<string>(keys.Count);
            foreach (string k in keys)
            {
                string line = LocText.Get(Table, k, "");
                if (line.Length > 0) lines.Add(line);
            }
            return lines.Count > 0 ? string.Join("\n", lines) : null;
        }

        /// <summary>
        /// 사람별 문구 중 주인공의 생각(speaker=player)으로 표시한 줄인지 본다.
        /// line(대화 칸에 뜬 한 줄)을 사용하며, 생각 줄이면 true를 반환한다.
        /// </summary>
        public bool IsThought(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            foreach (string k in _thoughtKeys) if (LocText.Get(Table, k, "") == line) return true;
            return false;
        }

        private static readonly Dictionary<TextAsset, EndingScript> Cache = new Dictionary<TextAsset, EndingScript>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        /// <summary>기억해 둔 엔딩을 모두 지운다. 다음에 Get을 부르면 CSV를 다시 읽는다.</summary>
        public static void Invalidate() => Cache.Clear();

        /// <summary>
        /// CSV를 읽은 엔딩을 가져온다. 처음 한 번만 읽는다.
        /// asset을 사용하며, 엔딩 또는 null을 반환한다. 오류는 Console에 한 번 보여준다.
        /// </summary>
        public static EndingScript Get(TextAsset asset)
        {
            if (asset == null) return null;
            if (Cache.TryGetValue(asset, out EndingScript s)) return s;
            s = Parse(asset);
            Cache[asset] = s;
            foreach (string e in s.Errors) Debug.LogError($"[엔딩 CSV] {asset.name}: {e}", asset);
            return s;
        }

        /// <summary>
        /// CSV를 읽어 엔딩 목록과 사람별 문구를 만든다.
        /// asset을 사용하며, 새 엔딩 묶음을 반환한다.
        /// </summary>
        public static EndingScript Parse(TextAsset asset)
        {
            var s = new EndingScript { Name = asset != null ? asset.name : "" };
            s.Table = LocText.DIALOGUE_PREFIX + s.Name;
            var byId = new Dictionary<string, EndingDef>();
            var firstRow = new Dictionary<string, int>();
            List<Csv.Row> all = Csv.Read(asset, s.Errors);
            foreach (Csv.Row r in all)
            {
                string section = r[Csv.SECTION].ToLowerInvariant();
                bool isLine = section == Csv.SECTION_LINE;
                if (!isLine && section != Csv.SECTION_ENDING) continue;
                string id = r["id"];
                if (id.Length == 0) { s.Errors.Add($"{r.Line}행 id 칸이 비어 있다."); continue; }
                string key = r["key"];

                if (isLine)
                {
                    if (!IsTextId(id)) s.Errors.Add($"{r.Line}행 '{id}'는 모르는 문구 id다 ({Wake}, {Call}, {Greet}, {Idle}, {Intro}, {Gaze}, {Abyss}, {Alone} 중 하나).");
                    if (key.Length == 0) continue;
                    string speaker = r["speaker"];
                    if (speaker.Length > 0 && speaker != DialogueScript.PlayerSpeaker) s.Errors.Add($"{r.Line}행 line 줄의 speaker는 비우거나 {DialogueScript.PlayerSpeaker}(주인공의 생각)만 쓴다: {speaker}");
                    if (speaker == DialogueScript.PlayerSpeaker) s._thoughtKeys.Add(key);
                    if (!s._textKeys.TryGetValue(id, out List<string> keys)) s._textKeys[id] = keys = new List<string>();
                    keys.Add(key);
                    continue;
                }
                if (id.StartsWith("@")) { s.Errors.Add($"{r.Line}행 '{id}' 문구는 ending이 아니라 line 줄에 쓴다."); continue; }

                if (!byId.TryGetValue(id, out EndingDef e))
                {
                    e = new EndingDef(id, s.Table, key + SITUATION_SUFFIX, key + AFTER_SUFFIX);
                    byId[id] = e;
                    firstRow[id] = r.Line;
                    s._endings.Add(e);
                }
                else if (HasRule(r))
                    s.Errors.Add($"{r.Line}행 '{id}' 엔딩의 판정 기준은 첫 줄({firstRow[id]}행)에만 쓴다.");
                if (firstRow[id] == r.Line) ReadRule(s, r, id);
                if (key.Length > 0) e.AddLineKey(key);
            }
            // 신뢰와 부담감을 없애며 truth_trust, leave_trust, burden_limit이 빠졌다는 오류를 지움
            foreach (EndingDef e in s._endings)
            {
                if (e.LineCount == 0) s.Errors.Add($"{firstRow[e.Id]}행 '{e.Id}' 엔딩에 대사(line)가 없다.");
            }
            return s;
        }

        /// <summary>
        /// line 줄에 쓸 수 있는 사람별 문구 id인지 본다.
        /// id를 사용하며, 정해진 문구 id면 true를 반환한다.
        /// </summary>
        private static bool IsTextId(string id) => id == Wake || id == Call || id == Greet || id == Idle || id == Intro || id == Gaze || id == Abyss || id == Alone;

        /// <summary>
        /// 줄에 판정 기준 칸(truth_trust, key_flag, leave_trust, burden_limit) 중 하나라도 적혀 있는지 본다.
        /// r을 사용하며, 적혀 있으면 true를 반환한다.
        /// </summary>
        private static bool HasRule(Csv.Row r) => r[TRUTH_TRUST].Length > 0 || r[KEY_FLAG].Length > 0 || r[LEAVE_TRUST].Length > 0 || r[BURDEN_LIMIT].Length > 0;

        /// <summary>
        /// 엔딩 첫 줄의 판정 기준을 읽는다. truth에는 신뢰 기준과 열쇠 파편, leave에는 신뢰·부담 기준만 쓸 수 있다.
        /// s, r, id를 사용하며, 읽은 값을 s의 기준 속성에 쓰고 문제는 s.Errors에 남긴다.
        /// </summary>
        private static void ReadRule(EndingScript s, Csv.Row r, string id)
        {
            bool truth = id == TRUTH, leave = id == LEAVE;
            if (!truth && (r[TRUTH_TRUST].Length > 0 || r[KEY_FLAG].Length > 0)) s.Errors.Add($"{r.Line}행 truth_trust와 key_flag는 truth 엔딩에만 쓴다.");
            if (!leave && (r[LEAVE_TRUST].Length > 0 || r[BURDEN_LIMIT].Length > 0)) s.Errors.Add($"{r.Line}행 leave_trust와 burden_limit은 leave 엔딩에만 쓴다.");
            if (truth)
            {
                if (r[TRUTH_TRUST].Length > 0)
                {
                    if (int.TryParse(r[TRUTH_TRUST], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) s.TruthTrust = v;
                    else s.Errors.Add($"{r.Line}행 truth_trust '{r[TRUTH_TRUST]}'가 정수가 아니다.");
                }
                s.KeyFlag = r[KEY_FLAG];
            }
            if (!leave) return;
            if (r[LEAVE_TRUST].Length > 0)
            {
                if (int.TryParse(r[LEAVE_TRUST], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) s.LeaveTrust = v;
                else s.Errors.Add($"{r.Line}행 leave_trust '{r[LEAVE_TRUST]}'가 정수가 아니다.");
            }
            if (r[BURDEN_LIMIT].Length > 0)
            {
                if (!float.TryParse(r[BURDEN_LIMIT], NumberStyles.Float, CultureInfo.InvariantCulture, out float b)) s.Errors.Add($"{r.Line}행 burden_limit '{r[BURDEN_LIMIT]}'가 수가 아니다.");
                else if (b <= 0f || b > 1f) s.Errors.Add($"{r.Line}행 burden_limit {r[BURDEN_LIMIT]}은 0 초과 1 이하여야 한다.");
                else s.BurdenLimit = b;
            }
        }
    }
}
