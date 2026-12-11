using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace EyeMaze
{
    /// <summary>
    /// Script Writer 시나리오 노트와 대사 문서를 서로 바꾼다.
    /// 시나리오의 `# 챕터` 아래 `[파일 이름]`이 있으면 그 챕터가 같은 이름의 대사 문서가 된다. `[문구 @wake]`, `:장면ID`, `* 선택지`, `[결말 id]`, `[talk id]`와 `[goto x]` 같은 설정 명령으로 게임 정보를 적는다.
    /// 되돌릴 때는 기준본 시나리오와 지금 문서를 행 단위로 맞추고, 두 쪽의 정규 렌더를 줄 단위로 비교해 바뀐 줄만 기준본 원문에 적용한다. 그래서 게임과 무관한 줄과 원래 줄 모양이 남는다.
    /// </summary>
    public static class ScenarioFormat
    {
        public const string FILE_COMMAND = "파일";
        public const string LINE_COMMAND = "문구";
        public const string ENDING_COMMAND = "결말";
        public const string TALK_COMMAND = "talk";
        private const string CHOICE_TOKEN = "[choice]";
        private const string DEFAULT_WAKE_TOKEN = "choice1";

        private static readonly Regex DialoguePattern = new Regex(@"^([^\s:：#*+\-\[(\/>%][^:：]{0,23}?)\s*[:：](?:[ \t]+|$)");
        private static readonly Regex ParenSpeakerPattern = new Regex(@"^(\([^()]{1,12}\))\s*[:：](?:[ \t]+|$)");
        private static readonly Regex TaggedPattern = new Regex(@"^(.*?[^\s(])\s*\(([^()]{1,10})\)$");
        private static readonly Regex WakeTokenPattern = new Regex(@"^choice\d*$");

        /// <summary>대사 문서의 CSV 한 줄과, 그 줄이 시나리오 어디에서 왔는지에 대한 단서</summary>
        public class Row
        {
            public string Section = "";
            public string Id = "";
            public string Text = "";
            public readonly List<DialogueSourceSetting> Settings = new List<DialogueSourceSetting>();

            // 아래는 되돌릴 때만 쓰는 단서다. 줄 번호는 0부터이고, 없으면 -1이다.
            public int Origin = -1;
            public string Speaker;
            public int HeaderOrigin = -1;
            public string WakeToken;
            public int LabelOrigin = -1;
            public bool Auto;
            public bool ExplicitGoto;
            public int SharedGotoOrigin = -1;
            public bool Shared;
            public readonly Dictionary<string, int> SettingOrigins = new Dictionary<string, int>();

            /// <summary>
            /// 설정 값을 꺼낸다.
            /// key를 사용하며, 값 또는 빈 문자열을 반환한다.
            /// </summary>
            public string Get(string key)
            {
                foreach (DialogueSourceSetting s in Settings) if (s.Key == key) return s.Value;
                return "";
            }

            /// <summary>
            /// 설정 값을 넣는다. 이미 있으면 바꾼다.
            /// key, value, origin(명령 줄 번호)을 사용하며, Settings와 SettingOrigins를 바꾼다.
            /// </summary>
            public void Set(string key, string value, int origin)
            {
                DialogueSourceSetting found = Settings.Find(s => s.Key == key);
                if (found != null) found.Value = value;
                else Settings.Add(new DialogueSourceSetting { Key = key, Value = value });
                if (origin >= 0) SettingOrigins[key] = origin;
            }

            /// <summary>
            /// 행을 비교할 때 쓰는 열쇠를 만든다. 종류, ID, 글, 설정(순서 포함)이 같으면 같은 행이다.
            /// 입력값은 없으며, 열쇠 글을 반환한다.
            /// </summary>
            public string Key()
            {
                var sb = new StringBuilder(Section).Append('\u0001').Append(Id).Append('\u0001').Append(Text);
                foreach (DialogueSourceSetting s in Settings) sb.Append('\u0001').Append(s.Key).Append('=').Append(s.Value);
                return sb.ToString();
            }

            /// <summary>
            /// 다른 행의 되돌리기 단서를 가져온다.
            /// other를 사용하며, 이 행의 단서 필드를 바꾼다.
            /// </summary>
            public void CopyHints(Row other)
            {
                Origin = other.Origin;
                Speaker = other.Speaker;
                HeaderOrigin = other.HeaderOrigin;
                WakeToken = other.WakeToken;
                LabelOrigin = other.LabelOrigin;
                Auto = other.Auto;
                ExplicitGoto = other.ExplicitGoto;
                SharedGotoOrigin = other.SharedGotoOrigin;
                Shared = other.Shared;
                SettingOrigins.Clear();
                foreach (KeyValuePair<string, int> kv in other.SettingOrigins) SettingOrigins[kv.Key] = kv.Value;
            }

            /// <summary>
            /// 행을 복사한다.
            /// 입력값은 없으며, 같은 내용과 단서의 새 행을 반환한다.
            /// </summary>
            public Row Clone()
            {
                var r = new Row { Section = Section, Id = Id, Text = Text };
                foreach (DialogueSourceSetting s in Settings) r.Settings.Add(new DialogueSourceSetting { Key = s.Key, Value = s.Value });
                r.CopyHints(this);
                return r;
            }
        }

        /// <summary>시나리오를 읽은 결과</summary>
        public class Parsed
        {
            public string Player = "";
            public readonly List<string> Characters = new List<string>();
            public readonly List<string> FileOrder = new List<string>();
            public readonly Dictionary<string, List<Row>> Files = new Dictionary<string, List<Row>>();
            // 파일마다 [파일 이름] 줄 번호. 새 줄을 넣을 자리가 없을 때 이 줄 뒤에 넣는다.
            public readonly Dictionary<string, int> FileLines = new Dictionary<string, int>();
            // 줄 번호는 1부터다.
            public readonly List<DialogueSourceIssue> Issues = new List<DialogueSourceIssue>();
        }

        // ---------------------------------------------------------------- 읽기

        private enum Kind { Blank, Pass, Chapter, Choice, Label, Command, Dialogue, Action }

        private class Line
        {
            public Kind Kind;
            public int Indent;
            public string Text = "";
            public string Speaker = "";
            public string Character = "";
            public string Tag;
        }

        private class ChoiceBuild
        {
            public Row Choice;
            public readonly List<Row> Replies = new List<Row>();
        }

        private class SceneBuild
        {
            public Row Scene;
            public bool HasSituation;
            public readonly List<ChoiceBuild> Choices = new List<ChoiceBuild>();
            public readonly List<Row> Shared = new List<Row>();
            public string SharedGoto = "";
            public int SharedGotoOrigin = -1;
        }

        /// <summary>읽는 동안의 상태. 한 파일(챕터)을 다 읽으면 행 목록으로 펼친다.</summary>
        private class Reader
        {
            public Parsed Result;
            public string File;
            public readonly List<object> Items = new List<object>();
            public readonly HashSet<string> Labels = new HashSet<string>();
            public readonly List<(string target, int line)> Gotos = new List<(string, int)>();
            public string Block;
            public string BlockId = "";
            public int BlockHeader = -1;
            public SceneBuild Scene;
            public ChoiceBuild Choice;
            public int MenuIndent = -1;
            public string WakeToken;
            public int WakeHeader = -1;
            public bool InWakeMenu;
            public string CurrentWakeToken = DEFAULT_WAKE_TOKEN;
            public readonly List<(string key, string value, int line)> Pending = new List<(string, string, int)>();
        }

        /// <summary>
        /// 시나리오 글을 읽어 파일별 행 목록을 만든다. `[파일 이름]`이 없는 챕터의 줄은 읽지 않는다.
        /// text를 사용하며, 읽은 결과를 반환하고 문법 오류는 시나리오 줄 번호와 함께 Issues에 남긴다.
        /// </summary>
        public static Parsed Parse(string text)
        {
            var parsed = new Parsed();
            string[] lines = SplitLines(text);
            int i = ReadFrontmatter(parsed, lines);
            var reader = new Reader { Result = parsed };
            bool blockComment = false, gameplay = false;

            for (; i < lines.Length; i++)
            {
                string raw = lines[i].TrimEnd('\r');
                string trimmed = raw.Trim();
                if (blockComment) { if (trimmed.EndsWith("%%")) blockComment = false; continue; }
                if (trimmed.StartsWith("%%") && !(trimmed.Length >= 4 && trimmed.EndsWith("%%"))) { blockComment = true; continue; }
                if (Regex.IsMatch(trimmed, @"^\[\s*게임\s*플레이\s*시작\s*\]$")) { gameplay = true; continue; }
                if (Regex.IsMatch(trimmed, @"^\[\s*게임\s*플레이\s*끝\s*\]$")) { gameplay = false; continue; }
                if (gameplay) continue;

                Line line = Classify(raw);
                if (line.Kind == Kind.Chapter) { CloseFile(reader); continue; }
                if (line.Kind == Kind.Command && CommandName(line.Text, out string name, out string value) && name == FILE_COMMAND)
                {
                    CloseFile(reader);
                    OpenFile(reader, value.Trim(), i);
                    continue;
                }
                if (reader.File == null) continue;
                ReadLine(reader, line, i);
            }
            CloseFile(reader);
            return parsed;
        }

        /// <summary>
        /// 글을 줄로 나눈다. 줄 끝의 \r은 남겨 원래 줄바꿈을 지킨다.
        /// text를 사용하며, 줄 배열을 반환한다.
        /// </summary>
        public static string[] SplitLines(string text) => (text ?? "").Split('\n');

        /// <summary>
        /// 머리말에서 주인공(player)과 인물(characters)을 읽는다.
        /// parsed와 lines를 사용하며, 본문이 시작하는 줄 위치를 반환한다.
        /// </summary>
        private static int ReadFrontmatter(Parsed parsed, string[] lines)
        {
            if (lines.Length == 0 || lines[0].Trim() != "---") return 0;
            for (int i = 1; i < lines.Length; i++)
            {
                string t = lines[i].Trim();
                if (t == "---" || t == "...") return i + 1;
                int colon = t.IndexOf(':');
                if (colon <= 0) continue;
                string key = t.Substring(0, colon).Trim(), value = t.Substring(colon + 1).Trim();
                if (key == "player") parsed.Player = value;
                else if (key == "characters")
                    foreach (string c in value.Trim('[', ']').Split(',', '，', '、')) if (c.Trim().Length > 0) parsed.Characters.Add(c.Trim());
            }
            return lines.Length;
        }

        /// <summary>
        /// 시나리오 한 줄의 종류를 정한다. 규칙은 Script Writer 플러그인의 줄 분류와 같다.
        /// raw를 사용하며, 분류한 줄을 반환한다. 게임과 무관한 줄은 Pass다.
        /// </summary>
        private static Line Classify(string raw)
        {
            string lead = Regex.Match(raw, @"^[ \t]*").Value;
            var line = new Line { Indent = lead.Replace("\t", "    ").Length };
            string t = raw.Substring(lead.Length);
            if (t.Trim().Length == 0) { line.Kind = Kind.Blank; return line; }

            Match m;
            if ((m = Regex.Match(t, @"^(#{1,6})([ \t]+|$)")).Success) { line.Kind = m.Groups[1].Length == 1 ? Kind.Chapter : Kind.Pass; return line; }
            if (t.StartsWith("//") || Regex.IsMatch(t, @"^%%.*%%\s*$")) { line.Kind = Kind.Pass; return line; }
            if ((m = Regex.Match(t, @"^[*+\-](?:[ \t]+|$)")).Success) { line.Kind = Kind.Choice; line.Text = t.Substring(m.Length).Trim(); return line; }
            if ((m = Regex.Match(t, @"^:([^\s:]+)\s*$")).Success) { line.Kind = Kind.Label; line.Text = m.Groups[1].Value; return line; }
            if (Regex.IsMatch(t, @"^\[\s*등장(인물)?\s*[:：]") || Regex.IsMatch(t, @"^\[\s*조건\s*[:：]")) { line.Kind = Kind.Pass; return line; }
            if (Regex.IsMatch(t, @"^\[(?!\[).*\]\s*$")) { line.Kind = Kind.Command; line.Text = t.Trim().Substring(1, t.Trim().Length - 2).Trim(); return line; }
            if ((m = ParenSpeakerPattern.Match(t)).Success)
            {
                line.Kind = Kind.Dialogue;
                line.Speaker = line.Character = m.Groups[1].Value;
                line.Text = t.Substring(m.Length).Trim();
                return line;
            }
            if (Regex.IsMatch(t, @"^\(.*\)\s*$")) { line.Kind = Kind.Pass; return line; }
            if ((m = DialoguePattern.Match(t)).Success)
            {
                string name = m.Groups[1].Value.Trim();
                if (name.Length > 0 && !Regex.IsMatch(name, @"\]\(|https?$", RegexOptions.IgnoreCase))
                {
                    line.Kind = Kind.Dialogue;
                    line.Speaker = name;
                    Match tagged = TaggedPattern.Match(name);
                    line.Character = tagged.Success ? tagged.Groups[1].Value : name;
                    line.Tag = tagged.Success ? tagged.Groups[2].Value.Trim() : null;
                    line.Text = t.Substring(m.Length).Trim();
                    return line;
                }
            }
            line.Kind = Kind.Action;
            line.Text = t.Trim();
            return line;
        }

        /// <summary>
        /// 명령 줄 글을 이름과 값으로 나눈다. `[파일 X]`, `[파일: X]`, `[goto x]`, `[choice1]` 모두 읽는다.
        /// text를 사용하며, 이름과 값을 name, value에 쓰고 이름이 있으면 true를 반환한다.
        /// </summary>
        private static bool CommandName(string text, out string name, out string value)
        {
            Match m = Regex.Match(text, @"^([^\s:：]+)\s*[:：]?\s*(.*)$");
            name = m.Success ? m.Groups[1].Value : "";
            value = m.Success ? m.Groups[2].Value.Trim() : "";
            return name.Length > 0;
        }

        /// <summary>
        /// 새 파일(챕터)을 읽기 시작한다.
        /// reader, name, line을 사용하며, 읽기 상태를 그 파일로 초기화한다.
        /// </summary>
        private static void OpenFile(Reader reader, string name, int line)
        {
            if (name.Length == 0) { Issue(reader.Result, line, "[파일] 뒤에 대사 파일 이름이 없다."); return; }
            if (reader.Result.Files.ContainsKey(name)) { Issue(reader.Result, line, $"[파일 {name}]이 두 번 나온다."); return; }
            reader.File = name;
            reader.Result.FileOrder.Add(name);
            reader.Result.Files[name] = new List<Row>();
            reader.Result.FileLines[name] = line;
            reader.Items.Clear();
            reader.Labels.Clear();
            reader.Gotos.Clear();
            reader.Block = null;
            reader.Scene = null;
            reader.Choice = null;
            reader.MenuIndent = -1;
            reader.WakeToken = null;
            reader.InWakeMenu = false;
            reader.CurrentWakeToken = DEFAULT_WAKE_TOKEN;
            reader.Pending.Clear();
        }

        /// <summary>
        /// 파일 안의 한 줄을 읽는다. 선택지 아래로 들여쓴 줄은 그 선택지의 설정과 반응, 들여쓰지 않은 줄은 장면·문구·결말의 흐름이다.
        /// reader, line, i(줄 번호, 0부터)를 사용하며, 읽기 상태와 행 목록을 바꾼다.
        /// </summary>
        private static void ReadLine(Reader reader, Line line, int i)
        {
            if (line.Kind == Kind.Blank || line.Kind == Kind.Pass) return;

            // 선택지 아래로 들여쓴 줄
            if (reader.MenuIndent >= 0 && line.Indent > reader.MenuIndent && line.Kind != Kind.Choice)
            {
                if (reader.InWakeMenu) { Issue(reader.Result, i, "장소 선택지 아래에는 줄을 들여 쓸 수 없다."); return; }
                ReadChoiceChild(reader, line, i);
                return;
            }

            if (line.Kind == Kind.Choice)
            {
                if (reader.MenuIndent >= 0 && line.Indent > reader.MenuIndent) { Issue(reader.Result, i, "선택지 안의 선택지는 쓸 수 없다."); return; }
                ReadChoice(reader, line, i);
                return;
            }

            // 들여쓰지 않은 줄이 오면 선택지 묶음이 끝난다.
            reader.MenuIndent = -1;
            reader.Choice = null;
            reader.InWakeMenu = false;

            switch (line.Kind)
            {
                case Kind.Label:
                    if (line.Text.StartsWith("@")) { Issue(reader.Result, i, $"문구는 라벨이 아니라 [{LINE_COMMAND} {line.Text}]로 쓴다."); return; }
                    CloseBlock(reader, i);
                    if (!reader.Labels.Add(line.Text)) Issue(reader.Result, i, $"장면 라벨 :{line.Text}이 두 번 나온다.");
                    reader.Scene = new SceneBuild { Scene = new Row { Section = DialogueSourceDocument.SECTION_SCENE, Id = line.Text, LabelOrigin = i } };
                    reader.Items.Add(reader.Scene);
                    return;
                case Kind.Command:
                    ReadCommand(reader, line, i);
                    return;
                default:
                    ReadGameLine(reader, line, i);
                    return;
            }
        }

        /// <summary>
        /// 들여쓰지 않은 명령 줄을 읽는다. 블록을 여는 명령(문구, 결말, talk, choiceN)과 설정 명령을 나눈다.
        /// reader, line, i를 사용하며, 읽기 상태를 바꾼다.
        /// </summary>
        private static void ReadCommand(Reader reader, Line line, int i)
        {
            CommandName(line.Text, out string name, out string value);
            if (name == LINE_COMMAND || name == ENDING_COMMAND || name == TALK_COMMAND)
            {
                if (value.Length == 0) { Issue(reader.Result, i, $"[{name}] 뒤에 ID가 없다."); return; }
                if (name == LINE_COMMAND && Array.IndexOf(DialogueSourceEdits.LINE_IDS, value) < 0)
                    Issue(reader.Result, i, $"[{LINE_COMMAND} {value}]는 모르는 문구다. {string.Join(", ", DialogueSourceEdits.LINE_IDS)} 중 하나를 쓴다.");
                CloseBlock(reader, i);
                reader.Block = name == LINE_COMMAND ? DialogueSourceDocument.SECTION_LINE : name == ENDING_COMMAND ? DialogueSourceDocument.SECTION_ENDING : DialogueSourceDocument.SECTION_TALK;
                reader.BlockId = value;
                reader.BlockHeader = i;
                return;
            }
            if (WakeTokenPattern.IsMatch(name) && value.Length == 0)
            {
                reader.WakeToken = name;
                reader.WakeHeader = i;
                return;
            }
            if (!DialogueSourceDocument.IsKnownKey(name) || name == "speaker" && reader.Block != DialogueSourceDocument.SECTION_TALK)
            {
                Issue(reader.Result, i, $"모르는 명령 [{line.Text}]. 블록은 [{LINE_COMMAND} @…], [{ENDING_COMMAND} id], [{TALK_COMMAND} id], 설정은 [{string.Join("], [", DialogueSourceDocument.KNOWN_KEYS)}]이다.");
                return;
            }
            if (value.Length == 0) { Issue(reader.Result, i, $"[{name}] 뒤에 값이 없다."); return; }
            if (name == "goto") reader.Gotos.Add((value, i));

            SceneBuild scene = reader.Scene;
            if (scene != null && scene.Choices.Count > 0)
            {
                // 선택지 묶음 뒤의 공통 goto
                if (name != "goto") { Issue(reader.Result, i, "선택지 묶음 뒤에 들여쓰지 않고 쓸 수 있는 설정은 [goto]뿐이다. 선택지 아래로 들여 쓴다."); return; }
                scene.SharedGoto = value;
                scene.SharedGotoOrigin = i;
                return;
            }
            if (scene != null) { scene.Scene.Set(name, value, i); return; }
            if (reader.Block == null) { Issue(reader.Result, i, $"[{name}]가 붙을 장면이나 문구가 없다."); return; }
            reader.Pending.Add((name, value, i));
        }

        /// <summary>
        /// 들여쓰지 않은 대사·지문 줄을 읽는다. 장면이 열려 있으면 상황 글이나 공통 줄, 아니면 지금 블록의 줄이 된다.
        /// reader, line, i를 사용하며, 행 목록을 바꾼다.
        /// </summary>
        private static void ReadGameLine(Reader reader, Line line, int i)
        {
            SceneBuild scene = reader.Scene;
            if (scene != null)
            {
                Row row = MakeRow(reader, line, i, DialogueSourceDocument.SECTION_REPLY, "");
                if (row == null) return;
                if (scene.Choices.Count > 0) { row.Shared = true; scene.Shared.Add(row); return; }
                if (scene.HasSituation) { Issue(reader.Result, i, "장면에는 상황 글 한 줄만 쓴다. 선택지를 먼저 쓰거나 [문구]로 나눈다."); return; }
                SetSituation(scene, row);
                return;
            }
            if (reader.Block == null) { Issue(reader.Result, i, $"이 줄이 어디에 속하는지 없다. 위에 [{LINE_COMMAND} @…], :장면ID, [{ENDING_COMMAND} id] 중 하나를 쓴다."); return; }
            Row lineRow = MakeRow(reader, line, i, reader.Block, reader.BlockId);
            if (lineRow == null) return;
            lineRow.HeaderOrigin = reader.BlockHeader;
            foreach ((string key, string value, int at) in reader.Pending) lineRow.Set(key, value, at);
            reader.Pending.Clear();
            reader.Items.Add(lineRow);
        }

        /// <summary>
        /// `* 선택지` 줄을 읽는다. 장소 선택 머리(`[choice1]`) 뒤면 장소 선택지, 아니면 지금 장면의 선택지다. 장면이 없거나 이미 선택지가 끝난 장면이면 바로 앞 줄을 상황 글로 하는 장면을 만든다.
        /// reader, line, i를 사용하며, 읽기 상태와 행 목록을 바꾼다.
        /// </summary>
        private static void ReadChoice(Reader reader, Line line, int i)
        {
            if (line.Text.Length == 0) { Issue(reader.Result, i, "선택지 글이 비어 있다."); return; }
            if (reader.WakeToken != null || reader.InWakeMenu)
            {
                if (!reader.InWakeMenu)
                {
                    reader.InWakeMenu = true;
                    reader.CurrentWakeToken = reader.WakeToken;
                }
                reader.MenuIndent = line.Indent;
                reader.Items.Add(new Row
                {
                    Section = DialogueSourceDocument.SECTION_WAKE_CHOICE, Id = EndingScript.Wake, Text = line.Text,
                    Origin = i, HeaderOrigin = reader.WakeHeader, WakeToken = reader.CurrentWakeToken,
                });
                reader.WakeToken = null;
                return;
            }

            SceneBuild scene = reader.Scene;
            bool continuing = reader.MenuIndent >= 0 && scene != null;
            if (!continuing && (scene == null || scene.Choices.Count > 0)) scene = StartAutoScene(reader, i);
            reader.MenuIndent = line.Indent;
            var choice = new ChoiceBuild { Choice = new Row { Section = DialogueSourceDocument.SECTION_CHOICE, Id = scene.Scene.Id, Text = ReplaceToken(reader, line.Text), Origin = i } };
            scene.Choices.Add(choice);
            reader.Choice = choice;
        }

        /// <summary>
        /// 선택지 아래로 들여쓴 줄을 읽는다. 명령은 선택지 설정, 대사·지문은 반응 줄이다.
        /// reader, line, i를 사용하며, 지금 선택지를 바꾼다.
        /// </summary>
        private static void ReadChoiceChild(Reader reader, Line line, int i)
        {
            ChoiceBuild choice = reader.Choice;
            switch (line.Kind)
            {
                case Kind.Command:
                    CommandName(line.Text, out string name, out string value);
                    if (!DialogueSourceDocument.IsKnownKey(name) || name == "speaker") { Issue(reader.Result, i, $"선택지 아래에 쓸 수 없는 명령 [{line.Text}]."); return; }
                    if (value.Length == 0) { Issue(reader.Result, i, $"[{name}] 뒤에 값이 없다."); return; }
                    if (name == "goto") { reader.Gotos.Add((value, i)); choice.Choice.ExplicitGoto = true; }
                    choice.Choice.Set(name, value, i);
                    return;
                case Kind.Label:
                    Issue(reader.Result, i, "선택지 아래에는 장면 라벨을 쓸 수 없다.");
                    return;
                default:
                    Row row = MakeRow(reader, line, i, DialogueSourceDocument.SECTION_REPLY, "");
                    if (row != null) choice.Replies.Add(row);
                    return;
            }
        }

        /// <summary>
        /// 라벨 없이 시작한 선택지 묶음을 위해 장면을 만든다. 바로 앞의 게임 줄(공통 줄이나 문구 줄)을 꺼내 상황 글로 쓴다.
        /// reader와 i를 사용하며, 새 장면을 반환하고 행 목록을 바꾼다.
        /// </summary>
        private static SceneBuild StartAutoScene(Reader reader, int i)
        {
            Row situation = null;
            if (reader.Scene != null && reader.Scene.Shared.Count > 0)
            {
                situation = reader.Scene.Shared[reader.Scene.Shared.Count - 1];
                reader.Scene.Shared.RemoveAt(reader.Scene.Shared.Count - 1);
            }
            else if (reader.Scene == null && reader.Items.Count > 0 && reader.Items[reader.Items.Count - 1] is Row last
                     && last.Section == DialogueSourceDocument.SECTION_LINE && (last.Settings.Count == 0 || OnlyThought(last)))
            {
                situation = (Row)reader.Items[reader.Items.Count - 1];
                reader.Items.RemoveAt(reader.Items.Count - 1);
            }
            // 번호는 파일 안 모든 장면 중 몇 번째인지다. 앞 장면에 라벨을 붙여도 뒤 자동 장면의 ID가 바뀌지 않는다.
            int number = 1;
            foreach (object item in reader.Items) if (item is SceneBuild) number++;
            var scene = new SceneBuild { Scene = new Row { Section = DialogueSourceDocument.SECTION_SCENE, Id = "auto_" + number, Auto = true } };
            if (situation != null) SetSituation(scene, situation);
            CloseBlock(reader, i);
            reader.Scene = scene;
            reader.Items.Add(scene);
            return scene;
        }

        /// <summary>
        /// 행의 설정이 주인공 생각 표시 하나뿐인지 본다. 이런 줄은 장면 상황 글로 옮길 수 있다.
        /// row를 사용하며, 그렇다면 true를 반환한다.
        /// </summary>
        private static bool OnlyThought(Row row) => row.Section == DialogueSourceDocument.SECTION_LINE && row.Settings.Count == 1 && row.Get("speaker") == DialogueScript.PlayerSpeaker;

        /// <summary>
        /// 행을 장면의 상황 글로 쓴다. 생각 표시는 장면 설정으로 옮긴다.
        /// scene과 row를 사용하며, 장면 행의 글과 단서를 바꾼다.
        /// </summary>
        private static void SetSituation(SceneBuild scene, Row row)
        {
            Row s = scene.Scene;
            s.Text = row.Text;
            s.Origin = row.Origin;
            s.Speaker = row.Speaker;
            if (row.Get("speaker") == DialogueScript.PlayerSpeaker) s.Set("speaker", DialogueScript.PlayerSpeaker, -1);
            scene.HasSituation = true;
        }

        /// <summary>
        /// 대사·지문 줄로 행을 만든다. 다른 인물의 대사는 큰따옴표 말, 주인공의 괄호 줄이나 꼬리표 줄은 생각, 지문은 서술이 된다.
        /// reader, line, i, section, id를 사용하며, 새 행 또는 (빈 대사면) null을 반환한다.
        /// </summary>
        private static Row MakeRow(Reader reader, Line line, int i, string section, string id)
        {
            var row = new Row { Section = section, Id = id, Origin = i };
            string content = line.Text.Trim();
            if (content.Length == 0) return null;
            if (line.Kind == Kind.Action)
            {
                row.Text = ReplaceToken(reader, content);
                if (section == DialogueSourceDocument.SECTION_TALK) row.Set("speaker", TalkScript.Narration, -1);
                return row;
            }
            row.Speaker = line.Speaker;
            if (section == DialogueSourceDocument.SECTION_TALK)
            {
                row.Text = ReplaceToken(reader, content);
                row.Set("speaker", line.Speaker, -1);
                return row;
            }
            bool player = reader.Result.Player.Length > 0 && line.Character == reader.Result.Player;
            bool paren = content.StartsWith("(") && content.EndsWith(")") && content.Length >= 2;
            if (player && (line.Tag != null || paren))
            {
                row.Text = ReplaceToken(reader, line.Tag == null ? content.Substring(1, content.Length - 2).Trim() : content);
                row.Set("speaker", DialogueScript.PlayerSpeaker, -1);
                return row;
            }
            row.Text = "\"" + ReplaceToken(reader, content) + "\"";
            return row;
        }

        /// <summary>
        /// 장소 선택 이름(`[choice1]`)을 게임의 치환 표기 `[choice]`로 바꾼다.
        /// reader와 text를 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        private static string ReplaceToken(Reader reader, string text) => text.Replace("[" + reader.CurrentWakeToken + "]", CHOICE_TOKEN);

        /// <summary>
        /// 지금 장면이나 문구 블록을 닫는다. 아직 붙지 않은 설정이 있으면 오류다.
        /// reader와 i를 사용하며, 읽기 상태를 바꾼다.
        /// </summary>
        private static void CloseBlock(Reader reader, int i)
        {
            foreach ((string key, string _, int at) in reader.Pending) Issue(reader.Result, at, $"[{key}] 뒤에 붙을 줄이 없다.");
            reader.Pending.Clear();
            reader.Block = null;
            reader.Scene = null;
            reader.Choice = null;
            reader.MenuIndent = -1;
        }

        /// <summary>
        /// 파일을 다 읽고 행 목록으로 펼친다. 선택지 뒤 공통 줄은 각 선택지 반응 끝에 복사하고, goto가 없는 선택지는 공통 goto나 바로 다음 장면으로 잇는다.
        /// reader를 사용하며, Result.Files의 그 파일 행 목록을 채운다.
        /// </summary>
        private static void CloseFile(Reader reader)
        {
            if (reader.File == null) return;
            CloseBlock(reader, -1);
            List<Row> rows = reader.Result.Files[reader.File];
            var sceneIds = new HashSet<string>();
            foreach (object item in reader.Items) if (item is SceneBuild sb) sceneIds.Add(sb.Scene.Id);
            for (int k = 0; k < reader.Items.Count; k++)
            {
                if (reader.Items[k] is Row row) { rows.Add(row); continue; }
                var scene = (SceneBuild)reader.Items[k];
                string next = k + 1 < reader.Items.Count && reader.Items[k + 1] is SceneBuild following ? following.Scene.Id : "";
                rows.Add(scene.Scene);
                foreach (ChoiceBuild choice in scene.Choices)
                {
                    if (choice.Choice.Get("goto").Length == 0 && choice.Choice.Get("ending").Length == 0)
                    {
                        if (scene.SharedGoto.Length > 0)
                        {
                            choice.Choice.Set("goto", scene.SharedGoto, -1);
                            choice.Choice.SharedGotoOrigin = scene.SharedGotoOrigin;
                        }
                        else if (next.Length > 0) choice.Choice.Set("goto", next, -1);
                    }
                    rows.Add(choice.Choice);
                    rows.AddRange(choice.Replies);
                    foreach (Row shared in scene.Shared) rows.Add(shared.Clone());
                }
            }
            foreach ((string target, int line) in reader.Gotos)
                if (!target.StartsWith("@") && !sceneIds.Contains(target)) Issue(reader.Result, line, $"[goto {target}]의 장면 :{target}이 이 파일에 없다.");
            reader.File = null;
            reader.Items.Clear();
        }

        /// <summary>
        /// 오류 한 건을 더한다.
        /// parsed, line(0부터, 없으면 -1), message를 사용하며, Issues에 더한다.
        /// </summary>
        private static void Issue(Parsed parsed, int line, string message) => parsed.Issues.Add(new DialogueSourceIssue { Line = line + 1, Message = "시나리오 " + message });

        // ---------------------------------------------------------------- 대사 문서와 행

        /// <summary>
        /// 행 목록으로 대사 문서를 만든다. 같은 종류와 ID가 이어지고 설정이 없는 줄은 앞 항목의 문단으로 합친다.
        /// rows와 columns(기존 문서의 머리글, 없으면 null)를 사용하며, 새 문서를 반환한다.
        /// </summary>
        public static DialogueSourceDocument BuildDocument(List<Row> rows, List<string> columns)
        {
            var doc = new DialogueSourceDocument();
            if (columns != null && columns.Count > 0) doc.Columns.AddRange(columns);
            else
            {
                doc.Columns.AddRange(DialogueSourceDocument.STRUCTURE_COLUMNS);
                foreach (string key in DialogueSourceDocument.KNOWN_KEYS)
                    if (rows.Exists(r => r.Settings.Exists(s => s.Key == key))) doc.Columns.Add(key);
            }
            foreach (Row r in rows)
            {
                DialogueSourceEntry last = doc.Entries.Count > 0 ? doc.Entries[doc.Entries.Count - 1] : null;
                bool merge = last != null && DialogueSourceDocument.IsMultiRow(r.Section) && last.Section == r.Section && last.Id == r.Id
                    && r.Settings.Count == 0 && r.Text.Length > 0 && last.Texts.Count > 0;
                if (merge) { last.Texts.Add(r.Text); continue; }
                var entry = new DialogueSourceEntry { Section = r.Section, Id = DialogueSourceDocument.IsTopSection(r.Section) ? r.Id : "" };
                foreach (DialogueSourceSetting s in r.Settings) entry.Settings.Add(new DialogueSourceSetting { Key = s.Key, Value = s.Value });
                if (r.Text.Length > 0) entry.Texts.Add(r.Text);
                doc.Entries.Add(entry);
            }
            return doc;
        }

        /// <summary>
        /// 대사 문서를 행 목록으로 바꾼다. 단서는 비어 있다.
        /// doc을 사용하며, 행 목록을 반환한다.
        /// </summary>
        public static List<Row> RowsOf(DialogueSourceDocument doc)
        {
            var rows = new List<Row>();
            foreach (DialogueSourceCsv.Row c in DialogueSourceCsv.ToRows(doc))
            {
                var row = new Row { Section = c["section"], Id = c["id"], Text = c["text"] };
                foreach (KeyValuePair<string, string> kv in OrderedSettings(doc, c)) row.Settings.Add(new DialogueSourceSetting { Key = kv.Key, Value = kv.Value });
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>
        /// CSV 줄의 설정을 문서에 적힌 순서대로 꺼낸다.
        /// doc과 c를 사용하며, (이름, 값) 목록을 반환한다.
        /// </summary>
        private static List<KeyValuePair<string, string>> OrderedSettings(DialogueSourceDocument doc, DialogueSourceCsv.Row c)
        {
            var list = new List<KeyValuePair<string, string>>();
            // 여러 줄 항목은 첫 줄에만 설정이 있으므로 CSV 줄에 실제로 들어간 설정만 꺼낸다.
            foreach (DialogueSourceSetting s in doc.Entries[c.Entry].Settings)
                if (c.Cells.ContainsKey(s.Key)) list.Add(new KeyValuePair<string, string>(s.Key, s.Value));
            return list;
        }

        /// <summary>
        /// 두 행 목록이 같은 내용인지 본다.
        /// a와 b를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        public static bool SameRows(List<Row> a, List<Row> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i].Key() != b[i].Key()) return false;
            return true;
        }

        // ---------------------------------------------------------------- 되돌리기

        /// <summary>
        /// 대사 문서들을 기준본 시나리오에 되돌려 쓴다. 기준본의 [파일] 챕터만 다루고, 문서가 없는 파일은 그대로 둔다.
        /// baseline(마지막으로 맞춘 시나리오 글)과 docs(파일 이름 → 지금 문서)를 사용하며, 새 시나리오 글을 반환한다. 기준본을 읽지 못하면 issues에 남기고 기준본을 그대로 반환한다.
        /// </summary>
        public static string Render(string baseline, Dictionary<string, DialogueSourceDocument> docs, List<DialogueSourceIssue> issues)
        {
            Parsed parsed = Parse(baseline);
            if (parsed.Issues.Count > 0)
            {
                issues?.AddRange(parsed.Issues);
                return baseline;
            }
            string[] lines = SplitLines(baseline);
            bool crlf = Array.Exists(lines, l => l.EndsWith("\r"));
            var deleted = new HashSet<int>();
            var inserts = new Dictionary<int, List<string>>();

            foreach (string file in parsed.FileOrder)
            {
                if (!docs.TryGetValue(file, out DialogueSourceDocument doc) || doc == null) continue;
                List<Row> before = parsed.Files[file];
                List<Row> after = RowsOf(doc);
                InheritHints(before, after);
                string npc = FirstNpc(parsed);
                List<(string text, int origin)> c0 = Canon(before, parsed.Player, npc);
                List<(string text, int origin)> c1 = Canon(after, parsed.Player, npc);
                ApplyLineDiff(c0, c1, parsed.FileLines[file], deleted, inserts);
            }

            var output = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                if (!deleted.Contains(i)) output.Add(lines[i]);
                if (!inserts.TryGetValue(i, out List<string> added)) continue;
                foreach (string a in added) output.Add(a + (crlf ? "\r" : ""));
            }
            return string.Join("\n", output);
        }

        /// <summary>
        /// 기준본 행과 지금 행을 LCS로 맞춰, 같은 행은 기준본의 단서를 물려받게 한다. 고친 행은 고치기 전 행의 화자를, 새 문구 행은 앞 행의 블록 머리를 물려받는다.
        /// before와 after를 사용하며, after 행의 단서를 바꾼다.
        /// </summary>
        private static void InheritHints(List<Row> before, List<Row> after)
        {
            int n = before.Count, m = after.Count;
            var lcs = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    lcs[i, j] = before[i].Key() == after[j].Key() ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);

            int p = 0, q = 0;
            var removed = new List<Row>();
            while (p < n || q < m)
            {
                if (p < n && q < m && before[p].Key() == after[q].Key())
                {
                    after[q].CopyHints(before[p]);
                    removed.Clear();
                    p++; q++;
                }
                else if (q < m && (p >= n || lcs[p, q + 1] >= lcs[p + 1, q]))
                {
                    Row fresh = after[q];
                    if (removed.Count > 0)
                    {
                        Row old = removed[0];
                        removed.RemoveAt(0);
                        if (old.Section == fresh.Section) { fresh.Speaker = old.Speaker; fresh.HeaderOrigin = old.HeaderOrigin; fresh.WakeToken = old.WakeToken; }
                    }
                    q++;
                }
                else { removed.Add(before[p]); p++; }
            }

            for (int j = 1; j < m; j++)
            {
                Row r = after[j], prev = after[j - 1];
                if (r.HeaderOrigin < 0 && prev.Section == r.Section && prev.Id == r.Id) r.HeaderOrigin = prev.HeaderOrigin;
                if (r.WakeToken == null && prev.WakeToken != null) r.WakeToken = prev.WakeToken;
            }
        }

        /// <summary>
        /// 행 목록을 정규 시나리오 줄로 쓴다. 줄마다 기준본의 줄 번호(없으면 -1)를 붙인다.
        /// 같은 행과 단서는 언제나 같은 줄이 되므로, 고치지 않은 부분은 기준본과 지금 문서에서 똑같이 나온다.
        /// rows, player, npc(화자를 모를 때 쓰는 인물)를 사용하며, (줄, 원래 줄 번호) 목록을 반환한다.
        /// </summary>
        private static List<(string, int)> Canon(List<Row> rows, string player, string npc)
        {
            var output = new List<(string, int)>();
            HashSet<string> referenced = ReferencedScenes(rows);
            int lastHeader = int.MinValue;
            string lastSection = "", lastId = "", token = DEFAULT_WAKE_TOKEN;
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                switch (r.Section)
                {
                    case DialogueSourceDocument.SECTION_SCENE:
                    {
                        int end = i + 1;
                        while (end < rows.Count && (rows[end].Section == DialogueSourceDocument.SECTION_CHOICE || rows[end].Section == DialogueSourceDocument.SECTION_REPLY)) end++;
                        string next = end < rows.Count && rows[end].Section == DialogueSourceDocument.SECTION_SCENE ? rows[end].Id : "";
                        CanonScene(rows, i, end, next, referenced, player, ref npc, token, output);
                        lastHeader = int.MinValue;
                        lastSection = lastId = "";
                        i = end - 1;
                        break;
                    }
                    case DialogueSourceDocument.SECTION_WAKE_CHOICE:
                        token = r.WakeToken ?? token;
                        if (i == 0 || rows[i - 1].Section != DialogueSourceDocument.SECTION_WAKE_CHOICE) output.Add(("[" + token + "]", r.HeaderOrigin));
                        output.Add(("* " + r.Text, r.Origin));
                        break;
                    default:
                    {
                        bool header = r.HeaderOrigin >= 0 ? r.HeaderOrigin != lastHeader : !(lastSection == r.Section && lastId == r.Id);
                        if (header) output.Add((HeaderLine(r), r.HeaderOrigin));
                        lastHeader = r.HeaderOrigin >= 0 ? r.HeaderOrigin : int.MinValue;
                        lastSection = r.Section;
                        lastId = r.Id;
                        foreach (DialogueSourceSetting s in r.Settings)
                        {
                            // 화자는 줄 글 앞의 이름으로 나타낸다.
                            if (s.Key == "speaker") continue;
                            output.Add(($"[{s.Key} {s.Value}]", OriginOf(r, s.Key)));
                        }
                        output.Add((TextLine(r, player, ref npc, token), r.Origin));
                        break;
                    }
                }
            }
            return output;
        }

        /// <summary>
        /// 장면 하나(장면, 선택지, 반응, 공통 줄)를 정규 줄로 쓴다.
        /// rows, start, end(장면 범위), next(바로 다음 장면 ID), referenced(goto 줄로 가리키는 장면), player, npc, token, output을 사용하며, output에 줄을 더한다.
        /// </summary>
        private static void CanonScene(List<Row> rows, int start, int end, string next, HashSet<string> referenced, string player, ref string npc, string token, List<(string, int)> output)
        {
            Row scene = rows[start];
            // 자동 장면은 goto 줄이 가리킬 때만 라벨을 쓴다.
            if (!scene.Auto || referenced.Contains(scene.Id)) output.Add((":" + scene.Id, scene.LabelOrigin));
            foreach (DialogueSourceSetting s in scene.Settings)
                if (s.Key != "speaker") output.Add(($"[{s.Key} {s.Value}]", OriginOf(scene, s.Key)));
            if (scene.Text.Length > 0) output.Add((TextLine(scene, player, ref npc, token), scene.Origin));

            var choices = new List<(Row choice, List<Row> replies)>();
            for (int i = start + 1; i < end; i++)
            {
                if (rows[i].Section == DialogueSourceDocument.SECTION_CHOICE) choices.Add((rows[i], new List<Row>()));
                else if (choices.Count > 0) choices[choices.Count - 1].replies.Add(rows[i]);
            }

            // 모든 선택지 끝에 같은 원래 줄에서 온 공통 줄이 남아 있으면 한 번만 쓴다.
            int shared = 0;
            if (choices.Count > 0)
                while (true)
                {
                    bool same = true;
                    Row first = null;
                    foreach ((Row _, List<Row> replies) in choices)
                    {
                        if (replies.Count <= shared) { same = false; break; }
                        Row r = replies[replies.Count - 1 - shared];
                        if (!r.Shared || r.Origin < 0) { same = false; break; }
                        if (first == null) first = r;
                        else if (r.Origin != first.Origin || r.Key() != first.Key()) { same = false; break; }
                    }
                    if (!same) break;
                    shared++;
                }

            // 모든 선택지가 같은 공통 goto를 쓰면 묶음 뒤에 한 번만 쓴다.
            int sharedGoto = choices.Count > 0 ? choices[0].choice.SharedGotoOrigin : -1;
            string sharedGotoValue = choices.Count > 0 ? choices[0].choice.Get("goto") : "";
            foreach ((Row c, List<Row> _) in choices)
                if (c.SharedGotoOrigin < 0 || c.SharedGotoOrigin != sharedGoto || c.Get("goto") != sharedGotoValue) sharedGoto = -1;

            foreach ((Row c, List<Row> replies) in choices)
            {
                output.Add(("* " + Token(c.Text, token), c.Origin));
                foreach (DialogueSourceSetting s in c.Settings)
                {
                    if (s.Key == "goto")
                    {
                        if (sharedGoto >= 0) continue;
                        if (!c.ExplicitGoto && c.SharedGotoOrigin < 0 && s.Value == next) continue;
                        if (c.SharedGotoOrigin >= 0)
                        {
                            output.Add(($"\t[goto {s.Value}]", -1));
                            continue;
                        }
                    }
                    output.Add(($"\t[{s.Key} {s.Value}]", OriginOf(c, s.Key)));
                }
                for (int k = 0; k < replies.Count - shared; k++) output.Add(("\t" + TextLine(replies[k], player, ref npc, token), replies[k].Origin));
            }
            if (choices.Count > 0)
            {
                List<Row> first = choices[0].replies;
                for (int k = first.Count - shared; k < first.Count; k++) output.Add((TextLine(first[k], player, ref npc, token), first[k].Origin));
            }
            if (sharedGoto >= 0) output.Add(($"[goto {sharedGotoValue}]", sharedGoto));
        }

        /// <summary>
        /// goto 줄로 가리키는 장면을 모은다. 바로 다음 장면으로 자동으로 이어지는 선택지는 goto 줄을 쓰지 않으므로 빼고 본다.
        /// rows를 사용하며, 장면 ID 집합을 반환한다.
        /// </summary>
        private static HashSet<string> ReferencedScenes(List<Row> rows)
        {
            var set = new HashSet<string>();
            string next = "";
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Section == DialogueSourceDocument.SECTION_SCENE)
                {
                    int end = i + 1;
                    while (end < rows.Count && (rows[end].Section == DialogueSourceDocument.SECTION_CHOICE || rows[end].Section == DialogueSourceDocument.SECTION_REPLY)) end++;
                    next = end < rows.Count && rows[end].Section == DialogueSourceDocument.SECTION_SCENE ? rows[end].Id : "";
                    continue;
                }
                if (rows[i].Section != DialogueSourceDocument.SECTION_CHOICE) continue;
                string go = rows[i].Get("goto");
                bool auto = !rows[i].ExplicitGoto && rows[i].SharedGotoOrigin < 0 && go == next;
                if (go.Length > 0 && !auto) set.Add(go);
            }
            return set;
        }

        /// <summary>
        /// 문구·결말·필드 대사 블록의 머리 줄을 만든다.
        /// r을 사용하며, 머리 줄 글을 반환한다.
        /// </summary>
        private static string HeaderLine(Row r)
        {
            string name = r.Section == DialogueSourceDocument.SECTION_LINE ? LINE_COMMAND : r.Section == DialogueSourceDocument.SECTION_ENDING ? ENDING_COMMAND : TALK_COMMAND;
            return $"[{name} {r.Id}]";
        }

        /// <summary>
        /// 행의 글을 시나리오 줄로 쓴다. 큰따옴표 말은 화자 이름을 붙이고, 생각은 주인공 이름과 괄호로, 서술은 그대로 쓴다.
        /// r, player, npc(화자를 모를 때 쓰고, 화자가 나오면 갱신), token을 사용하며, 줄 글을 반환한다.
        /// </summary>
        private static string TextLine(Row r, string player, ref string npc, string token)
        {
            string text = Token(r.Text, token);
            if (r.Section == DialogueSourceDocument.SECTION_TALK)
            {
                string who = r.Get("speaker");
                return who == TalkScript.Narration || who.Length == 0 ? text : $"{who}: {text}";
            }
            if (r.Get("speaker") == DialogueScript.PlayerSpeaker)
            {
                bool tagged = r.Speaker != null && TaggedPattern.IsMatch(r.Speaker);
                return tagged ? $"{r.Speaker}: {text}" : $"{player}: ({text})";
            }
            if (text.Length >= 2 && text.StartsWith("\"") && text.EndsWith("\""))
            {
                string speaker = string.IsNullOrEmpty(r.Speaker) ? npc : r.Speaker;
                if (speaker != player) npc = speaker;
                return $"{speaker}: {text.Substring(1, text.Length - 2)}";
            }
            return text;
        }

        /// <summary>
        /// 게임의 `[choice]` 표기를 시나리오의 장소 선택 이름으로 바꾼다.
        /// text와 token을 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        private static string Token(string text, string token) => text.Replace(CHOICE_TOKEN, "[" + token + "]");

        /// <summary>
        /// 설정이 나온 원래 줄 번호를 찾는다.
        /// r과 key를 사용하며, 줄 번호(없으면 -1)를 반환한다.
        /// </summary>
        private static int OriginOf(Row r, string key) => r.SettingOrigins.TryGetValue(key, out int o) ? o : -1;

        /// <summary>
        /// 화자를 모르는 새 말에 쓸 인물을 고른다. 머리말 인물 중 주인공이 아닌 첫 인물이다.
        /// parsed를 사용하며, 인물 이름을 반환한다.
        /// </summary>
        private static string FirstNpc(Parsed parsed)
        {
            foreach (string c in parsed.Characters) if (c != parsed.Player) return c;
            return "?";
        }

        /// <summary>
        /// 두 정규 렌더의 줄 차이를 기준본 원문에 옮긴다. 남는 줄은 원문 줄을 그대로 두고, 빠지는 줄은 지우고, 새 줄은 바로 앞에 남거나 지워진 원문 줄 뒤에 넣는다.
        /// c0, c1, fileLine([파일] 줄 번호), deleted, inserts를 사용하며, deleted와 inserts에 더한다.
        /// </summary>
        private static void ApplyLineDiff(List<(string text, int origin)> c0, List<(string text, int origin)> c1, int fileLine, HashSet<int> deleted, Dictionary<int, List<string>> inserts)
        {
            int n = c0.Count, m = c1.Count;
            var lcs = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    lcs[i, j] = c0[i].text == c1[j].text ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);

            int p = 0, q = 0, anchor = fileLine;
            while (p < n || q < m)
            {
                if (p < n && q < m && c0[p].text == c1[q].text)
                {
                    if (c0[p].origin >= 0) anchor = c0[p].origin;
                    p++; q++;
                }
                else if (q < m && (p >= n || lcs[p, q + 1] >= lcs[p + 1, q]))
                {
                    if (!inserts.TryGetValue(anchor, out List<string> list)) inserts[anchor] = list = new List<string>();
                    list.Add(c1[q].text);
                    q++;
                }
                else
                {
                    if (c0[p].origin >= 0) { deleted.Add(c0[p].origin); anchor = c0[p].origin; }
                    p++;
                }
            }
        }
    }
}
