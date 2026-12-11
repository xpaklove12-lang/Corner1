using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace EyeMaze
{
    /// <summary>
    /// Markdown 대사 원본을 읽고 쓴다.
    /// 제목이 줄의 종류와 ID이고(## line·scene·talk·ending·wake_choice, ### choice, #### reply), 제목 바로 아래 dialogue 설정 블록에 이름: 값을 쓰고, 그 아래 문단이 대사다.
    /// 머리말의 columns 속성이 CSV 머리글 순서다.
    /// </summary>
    public static class DialogueMarkdown
    {
        public const string SETTINGS_FENCE = "```dialogue";
        private const string FENCE = "```";
        private const string COLUMNS_KEY = "columns";

        private static readonly Regex HeadingPattern = new Regex(@"^(#{1,6})[ \t]+(.*?)[ \t]*#*[ \t]*$");

        /// <summary>
        /// Markdown 글을 문서 모델로 읽는다.
        /// text를 사용하며, 읽은 문서를 반환하고 문법 오류를 issues에 위치와 함께 남긴다.
        /// </summary>
        public static DialogueSourceDocument Parse(string text, List<DialogueSourceIssue> issues)
        {
            var doc = new DialogueSourceDocument();
            string[] lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int i = ReadFrontmatter(doc, lines, issues);

            var preamble = new StringBuilder();
            DialogueSourceEntry entry = null;
            int entryIndex = -1;
            // 지금 항목에 본문이나 빈 줄 아닌 것이 나온 뒤에는 설정 블록을 받지 않는다.
            bool bodyStarted = false;
            var paragraph = new List<string>();
            int paragraphLine = 0;

            for (; i < lines.Length; i++)
            {
                string line = lines[i];
                int number = i + 1;
                Match heading = HeadingPattern.Match(line);
                if (heading.Success)
                {
                    FlushParagraph(entry, entryIndex, paragraph, paragraphLine, issues);
                    int level = heading.Groups[1].Value.Length;
                    if (entry == null && level == 1) { preamble.AppendLine(line); continue; }
                    entry = ReadHeading(doc, level, heading.Groups[2].Value, number, issues);
                    entryIndex = entry != null ? doc.Entries.Count - 1 : -1;
                    bodyStarted = false;
                    continue;
                }

                if (line.TrimStart().StartsWith(FENCE))
                {
                    FlushParagraph(entry, entryIndex, paragraph, paragraphLine, issues);
                    bool settings = line.Trim() == SETTINGS_FENCE;
                    int close = FindFenceEnd(lines, i + 1);
                    if (entry == null)
                    {
                        if (settings) Add(issues, number, -1, "설정 블록 위에 대사 제목이 없다.");
                        else AppendRaw(preamble, lines, i, close);
                    }
                    else if (!settings) Add(issues, number, entryIndex, "대사 본문에는 dialogue 설정 블록 외의 코드 블록을 쓸 수 없다.");
                    else if (bodyStarted) Add(issues, number, entryIndex, "설정 블록은 제목 바로 아래, 본문보다 먼저 쓴다.");
                    else ReadSettings(entry, entryIndex, lines, i + 1, close, issues);
                    if (close < 0) { Add(issues, number, entryIndex, "코드 블록이 ```로 닫히지 않았다."); break; }
                    i = close;
                    bodyStarted = entry != null;
                    continue;
                }

                if (entry == null) { preamble.AppendLine(line); continue; }
                if (line.Trim().Length == 0)
                {
                    FlushParagraph(entry, entryIndex, paragraph, paragraphLine, issues);
                    continue;
                }
                if (paragraph.Count == 0) paragraphLine = number;
                paragraph.Add(line.Trim());
                bodyStarted = true;
            }
            FlushParagraph(entry, entryIndex, paragraph, paragraphLine, issues);
            doc.Preamble = preamble.ToString().Trim('\n', '\r', ' ', '\t');
            CheckStructure(doc, issues);
            return doc;
        }

        /// <summary>
        /// 문서 모델을 Markdown 글로 쓴다. 같은 모델은 언제나 같은 글이 된다.
        /// doc을 사용하며, Markdown 글을 반환하고 Markdown으로 쓸 수 없는 대사는 issues에 남긴다.
        /// </summary>
        public static string Write(DialogueSourceDocument doc, List<DialogueSourceIssue> issues)
        {
            var sb = new StringBuilder();
            sb.Append("---\n").Append(COLUMNS_KEY).Append(":\n");
            foreach (string c in doc.Columns) sb.Append("  - ").Append(c).Append('\n');
            foreach (string extra in doc.ExtraFrontmatter) sb.Append(extra).Append('\n');
            sb.Append("---\n");
            if (doc.Preamble.Length > 0) sb.Append('\n').Append(doc.Preamble).Append('\n');

            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                sb.Append('\n').Append('#', DialogueSourceDocument.LevelOf(e.Section)).Append(' ').Append(e.Section);
                if (e.Id.Length > 0) sb.Append(' ').Append(e.Id);
                sb.Append('\n');
                if (e.Settings.Count > 0)
                {
                    sb.Append('\n').Append(SETTINGS_FENCE).Append('\n');
                    foreach (DialogueSourceSetting s in e.Settings)
                    {
                        if (s.Value.IndexOf('\n') >= 0) Add(issues, e.SourceLine, i, $"설정 {s.Key}의 값에 줄바꿈이 있다.");
                        sb.Append(s.Key).Append(": ").Append(s.Value.Replace("\n", " ")).Append('\n');
                    }
                    sb.Append(FENCE).Append('\n');
                }
                foreach (string t in e.Texts)
                {
                    // 편집 중 비운 칸은 쓰지 않는다.
                    if (t.Trim().Length == 0) continue;
                    string problem = TextProblem(t);
                    if (problem != null) Add(issues, e.SourceLine, i, problem);
                    sb.Append('\n').Append(t).Append('\n');
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// 대사 한 줄이 Markdown 본문 문단 하나로 다시 읽히는지 본다.
        /// text를 사용하며, 문제가 있으면 이유를, 없으면 null을 반환한다.
        /// </summary>
        public static string TextProblem(string text)
        {
            if (text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0) return "대사 한 줄 안에 줄바꿈이 있다.";
            if (text.Trim().Length == 0) return "빈 대사 문단이 있다.";
            if (HeadingPattern.IsMatch(text)) return $"대사가 # 제목처럼 시작한다: {text}";
            if (text.TrimStart().StartsWith(FENCE)) return $"대사가 ``` 로 시작한다: {text}";
            return null;
        }

        /// <summary>
        /// 문서 맨 앞의 --- 머리말을 읽는다. columns 목록은 CSV 머리글이 되고, 나머지 줄은 그대로 둔다.
        /// doc, lines를 사용하며, 본문이 시작하는 줄 위치를 반환하고 doc.Columns와 ExtraFrontmatter를 채운다.
        /// </summary>
        private static int ReadFrontmatter(DialogueSourceDocument doc, string[] lines, List<DialogueSourceIssue> issues)
        {
            if (lines.Length == 0 || lines[0].Trim() != "---") { Add(issues, 1, -1, "맨 앞에 columns 머리말(---)이 없다."); return 0; }
            int end = -1;
            for (int i = 1; i < lines.Length; i++) if (lines[i].Trim() == "---") { end = i; break; }
            if (end < 0) { Add(issues, 1, -1, "머리말이 ---로 닫히지 않았다."); return 0; }

            bool inColumns = false;
            for (int i = 1; i < end; i++)
            {
                string line = lines[i];
                string trimmed = line.Trim();
                if (inColumns && trimmed.StartsWith("- "))
                {
                    doc.Columns.Add(trimmed.Substring(2).Trim());
                    continue;
                }
                inColumns = false;
                if (trimmed.StartsWith(COLUMNS_KEY + ":"))
                {
                    string rest = trimmed.Substring(COLUMNS_KEY.Length + 1).Trim();
                    if (rest.StartsWith("[") && rest.EndsWith("]"))
                    {
                        foreach (string c in rest.Substring(1, rest.Length - 2).Split(',')) if (c.Trim().Length > 0) doc.Columns.Add(c.Trim());
                    }
                    else if (rest.Length == 0) inColumns = true;
                    else Add(issues, i + 1, -1, "columns는 목록으로 쓴다.");
                    continue;
                }
                doc.ExtraFrontmatter.Add(line);
            }
            if (doc.Columns.Count == 0) Add(issues, 1, -1, "머리말에 columns 목록이 없다.");
            string[] required = doc.IsFlagDocument ? new[] { "id", "text" }
                : doc.IsUiDocument ? new[] { "key", "ko" }
                : DialogueSourceDocument.STRUCTURE_COLUMNS;
            foreach (string s in required)
                if (doc.Columns.Count > 0 && !doc.Columns.Contains(s)) Add(issues, 1, -1, $"columns에 {s}가 없다.");
            return end + 1;
        }

        /// <summary>
        /// 대사 제목 한 줄을 읽어 새 항목을 만든다.
        /// doc, level, title, number를 사용하며, 만든 항목을 doc에 더해 반환하고 문제가 있으면 issues에 남기고 null을 반환한다.
        /// </summary>
        private static DialogueSourceEntry ReadHeading(DialogueSourceDocument doc, int level, string title, int number, List<DialogueSourceIssue> issues)
        {
            string[] words = title.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            string section = words.Length > 0 ? words[0].ToLowerInvariant() : "";
            if (!DialogueSourceDocument.IsSection(section))
            {
                Add(issues, number, -1, $"'{title}'는 대사 제목이 아니다. line, scene, talk, ending, wake_choice, choice, reply 중 하나로 시작한다.");
                return null;
            }
            int expected = DialogueSourceDocument.LevelOf(section);
            bool validLevel = level == expected || (section == DialogueSourceDocument.SECTION_WAKE_CHOICE && level == 2);
            if (!validLevel) Add(issues, number, doc.Entries.Count, $"{section}는 {new string('#', expected)} 제목으로 쓴다.");
            var entry = new DialogueSourceEntry { Section = section, SourceLine = number };
            if (DialogueSourceDocument.IsTopSection(section))
            {
                if (words.Length < 2) Add(issues, number, doc.Entries.Count, $"{section} 제목에 ID가 없다.");
                else if (words.Length > 2) Add(issues, number, doc.Entries.Count, $"{section} 제목의 ID에 띄어쓰기가 있다: {title}");
                if (words.Length >= 2) entry.Id = words[1];
            }
            else if (words.Length > 1) Add(issues, number, doc.Entries.Count, $"{section} 제목에는 ID를 쓰지 않는다: {title}");
            doc.Entries.Add(entry);
            return entry;
        }

        /// <summary>
        /// 설정 블록의 이름: 값 줄을 읽는다.
        /// entry, index, lines, 블록 범위를 사용하며, entry.Settings를 채우고 모르는 이름이나 겹친 이름은 issues에 남긴다.
        /// </summary>
        private static void ReadSettings(DialogueSourceEntry entry, int index, string[] lines, int from, int close, List<DialogueSourceIssue> issues)
        {
            int to = close < 0 ? lines.Length : close;
            for (int k = from; k < to; k++)
            {
                string line = lines[k].Trim();
                if (line.Length == 0) continue;
                int colon = line.IndexOf(':');
                if (colon <= 0) { Add(issues, k + 1, index, $"설정은 '이름: 값'으로 쓴다: {line}"); continue; }
                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();
                if (Array.IndexOf(DialogueSourceDocument.STRUCTURE_COLUMNS, key) >= 0) { Add(issues, k + 1, index, $"{key}는 설정으로 쓰지 않는다. 제목과 본문으로 쓴다."); continue; }
                if (!DialogueSourceDocument.IsKnownKey(key)) { Add(issues, k + 1, index, $"모르는 설정 '{key}'. 쓸 수 있는 이름: {string.Join(", ", DialogueSourceDocument.KNOWN_KEYS)}"); continue; }
                if (entry.Settings.Exists(s => s.Key == key)) { Add(issues, k + 1, index, $"설정 '{key}'가 두 번 나온다."); continue; }
                if (value.Length > 0) entry.Settings.Add(new DialogueSourceSetting { Key = key, Value = value });
            }
        }

        /// <summary>
        /// 모은 문단을 항목의 대사로 넣는다. 한 문단이 두 줄 이상이면 오류다.
        /// entry, index, paragraph, line을 사용하며, entry.Texts에 더하고 paragraph를 비운다.
        /// </summary>
        private static void FlushParagraph(DialogueSourceEntry entry, int index, List<string> paragraph, int line, List<DialogueSourceIssue> issues)
        {
            if (paragraph.Count == 0) return;
            if (paragraph.Count > 1) Add(issues, line, index, "대사 한 줄은 한 문단의 한 줄로 쓴다. 줄을 나누려면 사이에 빈 줄을 둔다.");
            if (entry != null) entry.Texts.Add(string.Join(" ", paragraph));
            paragraph.Clear();
        }

        /// <summary>
        /// 문서 전체에서 제목 순서와 본문 수를 확인한다.
        /// doc을 사용하며, choice·reply 소속 오류와 본문이 여러 문단인 단일 항목을 issues에 남긴다.
        /// </summary>
        private static void CheckStructure(DialogueSourceDocument doc, List<DialogueSourceIssue> issues)
        {
            string top = "";
            string previous = "";
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                if (DialogueSourceDocument.IsTopSection(e.Section)) top = e.Section;
                else if (e.Section == DialogueSourceDocument.SECTION_CHOICE && top != DialogueSourceDocument.SECTION_SCENE)
                    Add(issues, e.SourceLine, i, "choice는 scene 아래에 쓴다.");
                else if (e.Section == DialogueSourceDocument.SECTION_REPLY && previous != DialogueSourceDocument.SECTION_CHOICE && previous != DialogueSourceDocument.SECTION_REPLY)
                    Add(issues, e.SourceLine, i, "reply는 choice 아래에 쓴다.");
                if (!DialogueSourceDocument.IsMultiRow(e.Section) && e.Texts.Count > 1)
                    Add(issues, e.SourceLine, i, $"{e.Section}에는 대사 문단을 하나만 쓴다. 반응 줄을 더하려면 reply 제목을 새로 쓴다.");
                previous = e.Section;
            }
        }

        /// <summary>
        /// 코드 블록이 닫히는 줄을 찾는다.
        /// lines와 from을 사용하며, 닫는 ``` 줄 위치(없으면 -1)를 반환한다.
        /// </summary>
        private static int FindFenceEnd(string[] lines, int from)
        {
            for (int k = from; k < lines.Length; k++) if (lines[k].Trim() == FENCE) return k;
            return -1;
        }

        /// <summary>
        /// 첫 대사 제목 앞의 코드 블록을 머리 글에 그대로 옮긴다.
        /// sb, lines, from, close를 사용하며, sb에 줄을 더한다.
        /// </summary>
        private static void AppendRaw(StringBuilder sb, string[] lines, int from, int close)
        {
            int to = close < 0 ? lines.Length - 1 : close;
            for (int k = from; k <= to; k++) sb.AppendLine(lines[k]);
        }

        /// <summary>
        /// 오류 한 건을 더한다.
        /// issues, line, entry, message를 사용하며, issues에 더한다.
        /// </summary>
        private static void Add(List<DialogueSourceIssue> issues, int line, int entry, string message)
        {
            issues?.Add(new DialogueSourceIssue { Line = line, Entry = entry, Message = message });
        }
    }
}
