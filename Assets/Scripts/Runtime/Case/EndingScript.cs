using System.Collections.Generic;
using System.Globalization;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 인물·회차 CSV(Data/Dialogue/인물_DayN.csv)에서 ending 줄(엔딩)과 line 줄(사람별 문구)을 읽은 결과.
    /// - 엔딩(section=ending): 열 id, text, situation, after. 줄 하나가 엔딩 대사 한 줄이고, 같은 id끼리 한 엔딩이다. situation/after는 그 엔딩의 첫 줄에 쓴다.
    /// - 사람별 문구(section=line): id를 @wake(기상 독백), @call(호출 단말을 누를 때 서술), @greet(처음 마주 앉자마자 나오는 말), @idle(기다릴 때 상황),
    ///   @intro(눈 속에 들어왔을 때), @gaze(미로를 처음 들여다볼 때 상대의 첫마디), @abyss(심연에 들어왔을 때), @alone(손님이 나가 혼자 남았을 때 독백)로 쓰고 text에 글을 적는다.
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
        public const string EndGoto = "@end";
        public const string UnlinkedWake = "@wake.unlinked";
        public const string Call = "@call";
        // 손님이 나가 혼자 남았을 때 기록 전에 나오는 독백 id
        public const string Alone = "@alone";
        // 실패 선택지를 골라 동요할 때 눈 안에 떠다니는 문구 id
        public const string Panic = "@panic";
        public const string TRUTH = "truth";
        public const string HALF = "half";
        public const string LEAVE = "leave";
        public const string TRUTH_TRUST = "truth_trust";
        public const string KEY_FLAG = "key_flag";
        public const string LEAVE_TRUST = "leave_trust";
        public const string BURDEN_LIMIT = "burden_limit";

        /// <summary>조합 단계 하나의 의문, 결론, 대화 중 심정 문구</summary>
        public class FusionDef
        {
            public string Id { get; }
            public string Question { get; }
            public string Conclusion { get; }
            public List<string> Thoughts { get; } = new List<string>();

            public FusionDef(string id, string question, string conclusion)
            {
                Id = id;
                Question = question;
                Conclusion = conclusion;
            }
        }

        private readonly List<EndingDef> _endings = new List<EndingDef>();
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
        private readonly Dictionary<string, FusionDef> _fusions = new Dictionary<string, FusionDef>();
        // speaker 칸에 player를 적은 문구 줄. 책상 화면에서 손님 그림을 어둡게 할 줄이다.
        private readonly HashSet<string> _thoughtLines = new HashSet<string>();

        public string Name { get; private set; }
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
        /// 사람별 문구(@intro 등)를 가져온다.
        /// id를 사용하며, 글 또는 (없으면) null을 반환한다.
        /// </summary>
        public string Text(string id) => _texts.TryGetValue(id, out string s) ? s : null;

        /// <summary>
        /// 조합 단계 문구(의문, 결론, 대화 중 심정)를 결과 플래그 id로 가져온다.
        /// id를 사용하며, 조합 문구 또는 (없으면) null을 반환한다.
        /// </summary>
        public FusionDef Fusion(string id) => !string.IsNullOrEmpty(id) && _fusions.TryGetValue(id, out FusionDef f) ? f : null;

        /// <summary>
        /// 사람별 문구 중 주인공의 생각(speaker=player)으로 표시한 줄인지 본다.
        /// line(대화 칸에 뜬 한 줄)을 사용하며, 생각 줄이면 true를 반환한다.
        /// </summary>
        public bool IsThought(string line) => _thoughtLines.Contains(line);

        private static readonly Dictionary<GameDataTable, EndingScript> Cache = new Dictionary<GameDataTable, EndingScript>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        /// <summary>기억해 둔 엔딩을 모두 지운다. 다음에 Get을 부르면 CSV를 다시 읽는다.</summary>
        public static void Invalidate() => Cache.Clear();

        /// <summary>
        /// CSV를 읽은 엔딩을 가져온다. 처음 한 번만 읽는다.
        /// asset을 사용하며, 엔딩 또는 null을 반환한다. 오류는 Console에 한 번 보여준다.
        /// </summary>
        public static EndingScript Get(GameDataTable asset)
        {
            if (asset == null || !asset.IsAssigned) return null;
            if (Cache.TryGetValue(asset, out EndingScript s)) return s;
            s = Parse(asset);
            Cache[asset] = s;
            foreach (string e in s.Errors) Debug.LogError($"[엔딩 CSV] {asset.Name}: {e}", asset.Shared);
            return s;
        }

        /// <summary>
        /// CSV를 읽어 엔딩 목록과 사람별 문구를 만든다.
        /// asset을 사용하며, 새 엔딩 묶음을 반환한다.
        /// </summary>
        public static EndingScript Parse(GameDataTable asset)
        {
            var s = new EndingScript { Name = asset != null ? asset.Name : "" };
            var byId = new Dictionary<string, EndingDef>();
            var firstRow = new Dictionary<string, int>();
            var firstFusionRow = new Dictionary<string, int>();
            List<Csv.Row> all = Csv.Read(asset, s.Errors);
            foreach (Csv.Row r in all)
            {
                string section = r[Csv.SECTION].ToLowerInvariant();
                bool isLine = section == Csv.SECTION_LINE;
                bool isFusion = section == Csv.SECTION_FUSION;
                if (!isLine && !isFusion && section != Csv.SECTION_ENDING) continue;
                string id = r["id"];
                if (id.Length == 0) { s.Errors.Add($"{r.Line}행 id 칸이 비어 있다."); continue; }
                string line = r["text"].Replace("\\n", "\n");

                if (isLine)
                {
                    if (!IsTextId(id)) s.Errors.Add($"{r.Line}행 '{id}'는 모르는 문구 id다 ({Wake}, {Call}, {Greet}, {Idle}, {Intro}, {Gaze}, {Abyss}, {Alone}, {Panic} 중 하나).");
                    if (line.Length == 0) continue;
                    string speaker = r["speaker"];
                    if (speaker.Length > 0 && speaker != DialogueScript.PlayerSpeaker) s.Errors.Add($"{r.Line}행 line 줄의 speaker는 비우거나 {DialogueScript.PlayerSpeaker}(주인공의 생각)만 쓴다: {speaker}");
                    if (speaker == DialogueScript.PlayerSpeaker) s._thoughtLines.Add(line);
                    s._texts[id] = s._texts.TryGetValue(id, out string prev) ? prev + "\n" + line : line;
                    continue;
                }

                if (isFusion)
                {
                    if (id.StartsWith("@")) { s.Errors.Add($"{r.Line}행 '{id}' 문구는 fusion이 아니라 line 줄에 쓴다."); continue; }
                    if (!s._fusions.TryGetValue(id, out FusionDef f))
                    {
                        f = new FusionDef(id, r["question"].Replace("\\n", "\n"), r["conclusion"].Replace("\\n", "\n"));
                        s._fusions[id] = f;
                        firstFusionRow[id] = r.Line;
                    }
                    else if (r["question"].Length > 0 || r["conclusion"].Length > 0)
                        s.Errors.Add($"{r.Line}행 '{id}' 조합의 question/conclusion은 첫 줄({firstFusionRow[id]}행)에만 쓴다.");
                    if (line.Length > 0) f.Thoughts.Add(line);
                    continue;
                }
                if (id.StartsWith("@")) { s.Errors.Add($"{r.Line}행 '{id}' 문구는 ending이 아니라 line 줄에 쓴다."); continue; }

                if (!byId.TryGetValue(id, out EndingDef e))
                {
                    e = new EndingDef(id, r["situation"].Replace("\\n", "\n"), r["after"].Replace("\\n", "\n"));
                    byId[id] = e;
                    firstRow[id] = r.Line;
                    s._endings.Add(e);
                }
                else if (r["situation"].Length > 0 || r["after"].Length > 0 || HasRule(r))
                    s.Errors.Add($"{r.Line}행 '{id}' 엔딩의 situation/after와 판정 기준은 첫 줄({firstRow[id]}행)에만 쓴다.");
                if (firstRow[id] == r.Line) ReadRule(s, r, id);
                if (line.Length > 0) e.Lines.Add(line);
            }
            // 신뢰와 부담감을 없애며 truth_trust, leave_trust, burden_limit이 빠졌다는 오류를 지움
            foreach (EndingDef e in s._endings)
            {
                if (e.Lines.Count == 0) s.Errors.Add($"{firstRow[e.Id]}행 '{e.Id}' 엔딩에 대사(line)가 없다.");
            }
            foreach (FusionDef f in s._fusions.Values)
            {
                if (f.Question.Length == 0 && f.Conclusion.Length == 0 && f.Thoughts.Count == 0)
                    s.Errors.Add($"{firstFusionRow[f.Id]}행 '{f.Id}' 조합에 question, conclusion, 심정 대사가 모두 비어 있다.");
            }
            return s;
        }


        /// <summary>
        /// 오프닝 독백 계열 id(@wake 또는 @wake.이름)인지 본다.
        /// id를 사용하며, 오프닝 독백 id면 true를 반환한다.
        /// </summary>
        public static bool IsWakeId(string id) =>
            id == Wake || (!string.IsNullOrEmpty(id) && id.StartsWith(Wake + ".", System.StringComparison.Ordinal) && id.Length > Wake.Length + 1);

        /// <summary>
        /// 오프닝 메인 독백 구간(@wake 또는 자동 분리된 @wake.part_N)인지 본다.
        /// id를 사용하며, 메인 독백 구간이면 true를 반환한다.
        /// </summary>
        public static bool IsWakeMainId(string id) =>
            id == Wake || (!string.IsNullOrEmpty(id) && id.StartsWith(Wake + ".part_", System.StringComparison.Ordinal));

        /// <summary>
        /// line 줄에 쓸 수 있는 사람별 문구 id인지 본다.
        /// id를 사용하며, 정해진 문구 id면 true를 반환한다.
        /// </summary>
        private static bool IsTextId(string id) => IsWakeId(id) || id == Call || id == Greet || id == Idle || id == Intro || id == Gaze || id == Abyss || id == Alone || id == Panic;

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
