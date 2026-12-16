using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace EyeMaze
{
    /// <summary>
    /// 줄 목록 파일의 종류. 대사는 장면 가기로 갈 수 있고, 게임 순간과 대화창 밖 글은 그 순간에서 멈추기로 본다.
    /// </summary>
    public enum FxLineKind { Dialogue, Moment, Text }

    /// <summary>
    /// 연출 편집기의 대사 줄 목록을 대사 CSV(Assets/Data/Dialogue)에서 읽는다. 파일, 장면 id, 줄 순서로 묶고, 선택지 글은 뺀다.
    /// 줄은 화면 글의 첫 줄(GameFx.LineKey)로 적어 게임이 넘기는 열쇠와 맞춘다. 답 줄은 줄바꿈마다 나눈다.
    /// 맨 위에 게임 순간을, 맨 아래에 대화창 밖 글(시작 독백, 조각 설명, 조합 의문과 결론)을 따로 묶는다.
    /// </summary>
    public static class FxLineSource
    {
        public const string FOLDER = "Assets/Data/Dialogue";
        public const string MOMENT_FILE = "게임 순간";
        public const string TEXT_FILE = "대화창 밖 글";
        // 대화창 밖 글의 묶음 이름 앞머리. 편집기가 이 앞머리로 그 글이 뜨는 씬을 정한다.
        public const string TEXT_MONOLOGUE = "시작 독백 · ";
        public const string TEXT_FRAGMENT = "조각 설명 · ";
        public const string TEXT_QUESTION = "조합 의문 · ";
        public const string TEXT_CONCLUSION = "조합 결론 · ";

        private const string WAKE_ID = "@wake";
        private const string PANIC_ID = "@panic";
        private const string FLAGS_PATH = "Assets/Data/Flags.csv";
        // 조각 설명을 대화 칸 한 장씩으로 나누는 규칙. 게임의 조각 설명 대화와 같아야 열쇠가 맞는다.
        private const string FRAGMENT_PAGE_SPLIT = @"(?<=[.!?…][""”]?)\s+|\n+";

        /// <summary>
        /// 대사 CSV가 바뀔 때마다 1씩 늘어나는 번호다. 편집기 창은 자기가 읽은 번호와 다르면 줄 목록을 다시 읽는다.
        /// </summary>
        public static int Version { get; private set; }

        /// <summary>
        /// 대사 파일 하나와 그 안의 장면 묶음.
        /// </summary>
        public class LineFile
        {
            public string Name { get; }
            public FxLineKind Kind { get; }
            public List<LineGroup> Groups { get; } = new List<LineGroup>();

            /// <summary>
            /// 파일 이름으로 빈 묶음을 만든다.
            /// name과 kind(파일 종류, 기본은 대사)를 사용하며, Name과 Kind를 정한다.
            /// </summary>
            public LineFile(string name, FxLineKind kind = FxLineKind.Dialogue)
            {
                Name = name;
                Kind = kind;
            }

            /// <summary>
            /// 이름으로 묶음을 찾고, 없으면 끝에 새로 만든다.
            /// id를 사용하며, 찾았거나 만든 묶음을 반환한다.
            /// </summary>
            public LineGroup GroupOf(string id)
            {
                foreach (LineGroup group in Groups)
                {
                    if (group.Id == id) return group;
                }
                LineGroup made = new LineGroup(id);
                Groups.Add(made);
                return made;
            }

            /// <summary>
            /// 묶음에 줄을 더한다. 빈 줄과 이미 있는 줄은 넣지 않는다.
            /// id(묶음 이름)와 line을 사용하며, 그 묶음의 Lines를 바꾼다.
            /// </summary>
            public void Add(string id, string line)
            {
                line = (line ?? "").Trim();
                if (line.Length == 0) return;
                LineGroup group = GroupOf(id);
                if (!group.Lines.Contains(line)) group.Lines.Add(line);
            }
        }

        /// <summary>
        /// 장면 id 하나와 그 장면의 줄들.
        /// </summary>
        public class LineGroup
        {
            public string Id { get; }
            public List<string> Lines { get; } = new List<string>();
            /// <summary>답 줄마다 그 답으로 이어지는 선택지 글. 장면 바로 가기가 그 선택지를 저절로 고를 때 쓴다</summary>
            public Dictionary<string, string> ReplyChoices { get; } = new Dictionary<string, string>();
            /// <summary>답 줄마다 그 답이 나오는 선택지 글 전부. 같은 답이 여러 선택지에 있으면 여럿이다</summary>
            public Dictionary<string, List<string>> ReplyChoiceLists { get; } = new Dictionary<string, List<string>>();

            /// <summary>
            /// 답 줄이 나오는 선택지 글들을 돌려준다.
            /// line을 사용하며, 선택지 글 목록을 반환한다. 답 줄이 아니면 빈 목록이다.
            /// </summary>
            public List<string> ChoicesFor(string line)
            {
                return ReplyChoiceLists.TryGetValue(line, out List<string> choices) ? choices : new List<string>();
            }

            /// <summary>
            /// 장면 id로 빈 묶음을 만든다.
            /// id를 사용하며, Id를 정한다.
            /// </summary>
            public LineGroup(string id)
            {
                Id = id;
            }
        }

        /// <summary>
        /// 대사 CSV가 바뀌었다고 표시한다.
        /// Version을 1 늘린다.
        /// </summary>
        public static void MarkChanged()
        {
            Version++;
        }

        /// <summary>
        /// 대사 파일에서 line보다 위에 적힌 줄들을 적힌 순서대로 모은다. 대화가 알려 준 장면(nodeId)에서 line을 먼저 찾고,
        /// 그 장면에 없으면(선택지가 바로 여는 엔딩처럼 장면 id가 앞 장면에 머무는 때) 파일에서 처음 나오는 line을 쓴다.
        /// files, fileName, nodeId, line을 사용하며, 위 줄 목록을, 그 파일이나 줄을 찾지 못하면 null을 반환한다.
        /// </summary>
        public static List<string> LinesBefore(List<LineFile> files, string fileName, string nodeId, string line)
        {
            LineFile file = files.Find(f => f.Name == fileName);
            if (file == null) return null;
            LineGroup home = file.Groups.Find(g => g.Id == nodeId && g.Lines.Contains(line)) ?? file.Groups.Find(g => g.Lines.Contains(line));
            if (home == null) return null;
            List<string> before = new List<string>();
            foreach (LineGroup group in file.Groups)
            {
                if (group == home)
                {
                    before.AddRange(group.Lines.GetRange(0, group.Lines.IndexOf(line)));
                    return before;
                }
                before.AddRange(group.Lines);
            }
            return null;
        }

        /// <summary>
        /// 대사 CSV를 모두 읽어 줄 목록을 만든다.
        /// 대사 폴더의 CSV를 사용하며, 파일 순서대로 묶은 목록을 반환한다.
        /// </summary>
        public static List<LineFile> Load()
        {
            List<LineFile> files = new List<LineFile> { MomentFile() };
            LineFile texts = new LineFile(TEXT_FILE, FxLineKind.Text);
            files.AddRange(LoadDialogue(texts));
            AddFragmentTexts(texts);
            if (texts.Groups.Count > 0) files.Add(texts);
            return files;
        }

        /// <summary>
        /// 게임 순간 목록을 줄 목록 파일 하나로 만든다. 씬 묶음마다 순간 열쇠를 줄로 넣는다.
        /// FxMoments를 사용하며, 게임 순간 파일을 반환한다.
        /// </summary>
        private static LineFile MomentFile()
        {
            LineFile file = new LineFile(MOMENT_FILE, FxLineKind.Moment);
            foreach (FxMoments.Moment moment in FxMoments.All) file.Add(moment.Group, moment.Key);
            return file;
        }

        /// <summary>
        /// Flags.csv의 조각 설명을 게임의 조각 설명 대화처럼 문장마다 나눠 대화창 밖 글 파일에 조각 제목별로 넣는다.
        /// Flags.csv와 texts를 사용하며, texts의 묶음을 바꾼다.
        /// </summary>
        private static void AddFragmentTexts(LineFile texts)
        {
            if (!File.Exists(FLAGS_PATH)) return;
            List<string> errors = new List<string>();
            foreach (Csv.Row row in Csv.Parse(File.ReadAllText(FLAGS_PATH, Encoding.UTF8), errors))
            {
                string text = (row["text"] ?? "").Replace("\\n", "\n");
                if (text.Trim().Length == 0) continue;
                string title = (row["title"] ?? "").Trim();
                string group = TEXT_FRAGMENT + (title.Length > 0 ? title : row["id"] ?? "");
                foreach (string page in Regex.Split(text.Trim(), FRAGMENT_PAGE_SPLIT)) texts.Add(group, page);
            }
        }

        /// <summary>
        /// 대사 CSV를 모두 읽어 대사 줄 목록을 만든다. 대화 칸이 아닌 곳에 뜨는 시작 독백과 조합 의문·결론은 texts에 따로 넣는다.
        /// 대사 폴더의 CSV와 texts를 사용하며, 파일 순서대로 묶은 대사 목록을 반환하고 texts의 묶음을 바꾼다.
        /// </summary>
        private static List<LineFile> LoadDialogue(LineFile texts)
        {
            List<LineFile> files = new List<LineFile>();
            if (!Directory.Exists(FOLDER)) return files;
            string[] paths = Directory.GetFiles(FOLDER, "*.csv");
            System.Array.Sort(paths);
            foreach (string path in paths)
            {
                List<string> errors = new List<string>();
                List<Csv.Row> rows = Csv.Parse(File.ReadAllText(path, Encoding.UTF8), errors);
                LineFile file = new LineFile(Path.GetFileNameWithoutExtension(path));
                Dictionary<string, LineGroup> groups = new Dictionary<string, LineGroup>();
                string sceneId = "";
                string choiceText = "";
                foreach (Csv.Row row in rows)
                {
                    string section = row[Csv.SECTION] ?? "";
                    string rowId = row["id"] ?? "";
                    // 선택지 글은 대화 칸에 뜨지 않고 버튼으로만 보여 연출을 붙이지 않는다. 뒤따르는 답 줄을 위해 글만 기억한다.
                    if (section.EndsWith(Csv.SECTION_CHOICE))
                    {
                        if (rowId.Length > 0) sceneId = rowId;
                        choiceText = (row["text"] ?? "").Trim();
                        continue;
                    }
                    // 답 줄은 id 칸이 비어 있어 바로 위 장면의 id를 이어 쓴다.
                    if (rowId.Length > 0)
                    {
                        sceneId = rowId;
                        choiceText = "";
                    }
                    // 조합 속마음(fusion) 줄은 대화 칸이 아니라 마음의 목소리로 뜬다. 조합 화면 가운데에 뜨는 의문과 결론만 대화창 밖 글로 넣는다.
                    if (section == Csv.SECTION_FUSION)
                    {
                        texts.Add(TEXT_QUESTION + file.Name, GameFx.LineKey((row["question"] ?? "").Replace("\\n", "\n")));
                        texts.Add(TEXT_CONCLUSION + file.Name, GameFx.LineKey((row["conclusion"] ?? "").Replace("\\n", "\n")));
                        continue;
                    }
                    string id = sceneId;
                    // 시작 독백(@wake)은 공통 대화 화면이 아니라 독백 화면에 떠서 대화창 밖 글로 넣는다.
                    if (id == WAKE_ID || id.StartsWith(WAKE_ID + "."))
                    {
                        if (section == Csv.SECTION_LINE) texts.Add(TEXT_MONOLOGUE + file.Name, GameFx.LineKey((row["text"] ?? "").Replace("\\n", "\n")));
                        continue;
                    }
                    // 동요 문구(@panic)는 대화 칸이 아니라 눈 둘레 글자로 떠서 연출이 재생되지 않는다.
                    if (id == PANIC_ID) continue;
                    string text = (row["text"] ?? "").Replace("\\n", "\n");
                    // 답 줄은 줄바꿈마다 한 화면씩 뜨고, 나머지 줄은 한 행이 한 화면이라 첫 줄이 열쇠다.
                    string[] pieces = section == Csv.SECTION_REPLY ? text.Split('\n') : new[] { GameFx.LineKey(text) };
                    // 엔딩의 상황 글은 엔딩 줄 앞에 대화 칸에 먼저 뜨므로 줄 목록에도 넣는다.
                    string situation = section == Csv.SECTION_ENDING ? GameFx.LineKey(row["situation"] ?? "") : "";
                    if (situation.Length > 0) pieces = new[] { situation, pieces[0] };
                    foreach (string piece in pieces)
                    {
                        string line = piece.Trim();
                        if (line.Length == 0) continue;
                        if (!groups.TryGetValue(id, out LineGroup group))
                        {
                            group = new LineGroup(id);
                            groups[id] = group;
                            file.Groups.Add(group);
                        }
                        if (!group.Lines.Contains(line)) group.Lines.Add(line);
                        if (section == Csv.SECTION_REPLY && choiceText.Length > 0 && !group.ReplyChoices.ContainsKey(line)) group.ReplyChoices[line] = choiceText;
                        // 같은 답이 다른 선택지에도 있으면 목록에서 선택지마다 따로 고를 수 있게 모두 기억한다.
                        if (section == Csv.SECTION_REPLY && choiceText.Length > 0)
                        {
                            if (!group.ReplyChoiceLists.TryGetValue(line, out List<string> choices))
                            {
                                choices = new List<string>();
                                group.ReplyChoiceLists[line] = choices;
                            }
                            if (!choices.Contains(choiceText)) choices.Add(choiceText);
                        }
                    }
                }
                if (file.Groups.Count > 0) files.Add(file);
            }
            return files;
        }
    }
}
