using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>
    /// Obsidian 시나리오 노트와 Unity 대사 문서를 버튼을 누를 때만 맞춘다.
    /// Obsidian의 "Unity에 적용"은 노트를 Assets/Data/Scenario/에 사본으로 쓰고, 대사 편집기가 그 사본을 가져와 대사 문서를 바꾼다.
    /// 대사 편집기의 "시나리오에 적용"은 대사 문서를 시나리오로 되돌려 노트와 사본에 쓴다.
    /// 마지막으로 맞춘 시나리오 글(기준본)은 기기마다 UserSettings에 두고, 양쪽에서 따로 고친 내용이 있는지 판단할 때 쓴다.
    /// </summary>
    public static class ScenarioSync
    {
        public const string SCENARIO_FOLDER = "Assets/Data/Scenario";
        private const string BASELINE_FOLDER = "UserSettings/DialogueEditor/scenario";

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        // 사본마다 마지막으로 본 수정 시각과, 가져오기를 미룬 글
        private static readonly Dictionary<string, DateTime> SeenTimes = new Dictionary<string, DateTime>();
        private static readonly Dictionary<string, string> Declined = new Dictionary<string, string>();
        // 사본마다 읽어 둔 [파일] 목록과 그때의 수정 시각
        private static readonly Dictionary<string, (DateTime time, List<string> files)> FileCache = new Dictionary<string, (DateTime, List<string>)>();

        /// <summary>
        /// 프로젝트의 시나리오 사본 경로를 모은다.
        /// 입력값은 없으며, 이름순 애셋 경로 목록을 반환한다.
        /// </summary>
        public static List<string> Snapshots()
        {
            var list = new List<string>();
            if (!Directory.Exists(SCENARIO_FOLDER)) return list;
            foreach (string f in Directory.GetFiles(SCENARIO_FOLDER, "*.md")) list.Add(f.Replace('\\', '/'));
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        /// <summary>
        /// 대사 문서가 어느 시나리오 사본에서 오는지 찾는다.
        /// docName(대사 문서 이름)을 사용하며, 사본 경로 또는 (시나리오에 없으면) null을 반환한다.
        /// </summary>
        public static string SnapshotOf(string docName)
        {
            foreach (string snapshot in Snapshots())
                if (FilesOf(snapshot).Contains(docName)) return snapshot;
            return null;
        }

        /// <summary>
        /// 사본이 다루는 대사 문서 이름을 모은다. 수정 시각이 같으면 읽어 둔 것을 쓴다.
        /// snapshot을 사용하며, 이름 목록을 반환한다.
        /// </summary>
        private static List<string> FilesOf(string snapshot)
        {
            DateTime time = File.GetLastWriteTimeUtc(snapshot);
            if (FileCache.TryGetValue(snapshot, out var cached) && cached.time == time) return cached.files;
            var files = new List<string>(ScenarioFormat.Parse(File.ReadAllText(snapshot, Utf8)).FileOrder);
            FileCache[snapshot] = (time, files);
            return files;
        }

        /// <summary>
        /// 사본 이름을 구한다. 노트 이름과 같다.
        /// snapshot을 사용하며, 확장자를 뺀 파일 이름을 반환한다.
        /// </summary>
        public static string NameOf(string snapshot) => Path.GetFileNameWithoutExtension(snapshot);

        /// <summary>
        /// 가져오지 않은 사본이 있는지 본다. 기준본과 글이 다르면 가져올 것이 있다.
        /// snapshot을 사용하며, 가져올 것이 있으면 true를 반환한다.
        /// </summary>
        public static bool HasPendingImport(string snapshot) => File.Exists(snapshot) && File.ReadAllText(snapshot, Utf8) != ReadBaseline(snapshot);

        /// <summary>
        /// 새로 바뀐 사본을 찾아 가져온다. Obsidian에서 "Unity에 적용"을 누르면 사본이 바뀌므로, 대사 편집기가 주기적으로 부른다.
        /// 가져오기를 한 번 미룬 글은 다시 바뀔 때까지 묻지 않는다.
        /// issues를 사용하며, 가져온 사본이 있으면 상태 글을, 없으면 null을 반환한다. 문법 오류는 issues에 남긴다.
        /// </summary>
        public static string Poll(List<DialogueSourceIssue> issues)
        {
            foreach (string snapshot in Snapshots())
            {
                DateTime time = File.GetLastWriteTimeUtc(snapshot);
                if (SeenTimes.TryGetValue(snapshot, out DateTime seen) && seen == time) continue;
                SeenTimes[snapshot] = time;
                string text = File.ReadAllText(snapshot, Utf8);
                if (text == ReadBaseline(snapshot)) continue;
                if (Declined.TryGetValue(snapshot, out string declined) && declined == text) continue;
                return Import(snapshot, issues);
            }
            return null;
        }

        /// <summary>
        /// 시나리오 사본을 대사 문서로 가져온다. Unity에서 시나리오로 보내지 않은 수정이 있는 문서가 있으면 먼저 묻는다.
        /// 기존 문서의 머리글과 머리 글은 지킨다.
        /// snapshot과 issues를 사용하며, 대사 문서와 기준본을 바꾸고 상태 글을 반환한다. 문법 오류가 있으면 아무것도 바꾸지 않는다.
        /// </summary>
        public static string Import(string snapshot, List<DialogueSourceIssue> issues)
        {
            string text = File.ReadAllText(snapshot, Utf8);
            ScenarioFormat.Parsed parsed = ScenarioFormat.Parse(text);
            if (parsed.Issues.Count > 0)
            {
                issues.AddRange(parsed.Issues);
                return $"{Path.GetFileName(snapshot)}에 문법 오류 {parsed.Issues.Count}건이 있어 가져오지 않았다.";
            }
            if (parsed.FileOrder.Count == 0) return $"{Path.GetFileName(snapshot)}에 [파일 이름] 챕터가 없다.";

            string baseline = ReadBaseline(snapshot);
            ScenarioFormat.Parsed before = baseline != null ? ScenarioFormat.Parse(baseline) : null;
            var unsent = new List<string>();
            foreach (string file in parsed.FileOrder)
            {
                DialogueSourceDocument current = LoadDoc(file);
                if (current == null) continue;
                List<ScenarioFormat.Row> expected = before != null && before.Files.TryGetValue(file, out var rows) ? rows : parsed.Files[file];
                if (!ScenarioFormat.SameRows(ScenarioFormat.RowsOf(current), expected)) unsent.Add(file);
            }
            if (unsent.Count > 0)
            {
                string reason = baseline != null
                    ? "Unity에서 고치고 시나리오에 적용하지 않은 대사 문서가 있다. 가져오면 그 수정이 사라진다."
                    : "이 시나리오를 처음 가져온다. 아래 대사 문서를 시나리오 내용으로 바꾼다.";
                if (!EditorUtility.DisplayDialog("시나리오 가져오기", $"{reason}\n\n{string.Join("\n", unsent)}", "가져오기", "나중에"))
                {
                    Declined[snapshot] = text;
                    return "시나리오 가져오기를 미뤘다. 도구 막대의 \"시나리오 가져오기\"로 다시 가져온다.";
                }
            }

            var pending = new Dictionary<string, DialogueSourceDocument>();
            foreach (string file in parsed.FileOrder)
            {
                var current = LoadDoc(file);
                if (current != null && (current.IsUiDocument || current.IsFlagDocument))
                    return $"시나리오에서 {file} 문서를 덮어쓸 수 없다.";
                var doc = ScenarioFormat.BuildDocument(parsed.Files[file], current?.Columns);
                if (current != null) MatchKeys(current, doc);
                issues.AddRange(DialogueSourcePublisher.Validate(doc, file).Errors);
                pending.Add(file, doc);
            }
            if (issues.Count > 0) return "시나리오 검사 오류로 저장하지 않았다.";
            foreach (var pair in pending)
            {
                if (DialogueSourcePublisher.Publish(pair.Key, pair.Value, out var check, out string message)) continue;
                issues.AddRange(check.Errors);
                return message;
            }
            WriteBaseline(snapshot, text);
            Declined.Remove(snapshot);
            return $"시나리오 {Path.GetFileName(snapshot)}를 가져왔다 ({string.Join(", ", parsed.FileOrder)}). Game 표에 저장했다.";
        }

        /// <summary>
        /// 대사 문서를 시나리오로 되돌려 Obsidian 노트, 사본, 기준본에 쓴다. 노트가 처음이면 노트 파일을 고르게 한다.
        /// Obsidian에서 고치고 적용하지 않은 내용이 노트에 있으면 차이를 보여 주고 덮어쓸지 묻는다.
        /// snapshot과 issues를 사용하며, 상태 글을 반환한다. 되돌리지 못하면 issues에 남기고 아무것도 쓰지 않는다.
        /// </summary>
        public static string ApplyToScenario(string snapshot, List<DialogueSourceIssue> issues)
        {
            string name = NameOf(snapshot);
            string note = DialogueEditorPrefs.Instance.NotePathOf(name);
            if (note.Length == 0 || !File.Exists(note))
            {
                note = EditorUtility.OpenFilePanel($"{name} 시나리오 노트 고르기 (Obsidian)", "", "md");
                if (string.IsNullOrEmpty(note)) return "시나리오 노트를 고르지 않아 적용하지 않았다.";
                DialogueEditorPrefs.Instance.SetNotePath(name, note);
            }

            string baseline = ReadBaseline(snapshot) ?? File.ReadAllText(snapshot, Utf8);
            var docs = new Dictionary<string, DialogueSourceDocument>();
            foreach (string file in ScenarioFormat.Parse(baseline).FileOrder) docs[file] = LoadDoc(file);
            var renderIssues = new List<DialogueSourceIssue>();
            string next = ScenarioFormat.Render(baseline, docs, renderIssues);
            if (renderIssues.Count > 0)
            {
                issues.AddRange(renderIssues);
                return "기준본 시나리오를 읽지 못해 적용하지 않았다.";
            }

            string current = File.ReadAllText(note, Utf8);
            if (current != baseline && current != next)
            {
                string reason = "Obsidian 노트가 마지막으로 맞춘 뒤 바뀌었다(Obsidian에서 \"Unity에 적용\"을 누르지 않은 수정). 적용하면 아래의 - 줄이 + 줄로 바뀌고 그 수정이 사라진다.";
                if (!DialogueCsvDiffWindow.Confirm(note, reason, TextDiff(current, next))) return "시나리오에 적용하지 않았다.";
            }
            if (current == next && File.ReadAllText(snapshot, Utf8) == next)
            {
                WriteBaseline(snapshot, next);
                return "시나리오가 이미 같은 내용이다.";
            }

            File.WriteAllText(note, next, Utf8);
            File.WriteAllText(snapshot, next, Utf8);
            AssetDatabase.ImportAsset(snapshot);
            WriteBaseline(snapshot, next);
            SeenTimes[snapshot] = File.GetLastWriteTimeUtc(snapshot);
            return $"시나리오 노트 {Path.GetFileName(note)}에 적용했다.";
        }

        /// <summary>
        /// 두 글의 줄 차이를 구한다.
        /// a와 b를 사용하며, "  ", "- ", "+ "로 시작하는 줄 목록을 반환한다.
        /// </summary>
        public static List<string> TextDiff(string a, string b)
        {
            string[] x = a.Replace("\r", "").Split('\n'), y = b.Replace("\r", "").Split('\n');
            var lcs = new int[x.Length + 1, y.Length + 1];
            for (int i = x.Length - 1; i >= 0; i--)
                for (int j = y.Length - 1; j >= 0; j--)
                    lcs[i, j] = x[i] == y[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            var lines = new List<string>();
            int p = 0, q = 0;
            while (p < x.Length || q < y.Length)
            {
                if (p < x.Length && q < y.Length && x[p] == y[q]) { lines.Add("  " + x[p]); p++; q++; }
                else if (q < y.Length && (p >= x.Length || lcs[p, q + 1] >= lcs[p + 1, q])) { lines.Add("+ " + y[q]); q++; }
                else { lines.Add("- " + x[p]); p++; }
            }
            return lines;
        }

        /// <summary>기존 문서와 가져온 문서를 비교해 같은 항목의 번역 키를 이어 붙인다.</summary>
        private static void MatchKeys(DialogueSourceDocument current, DialogueSourceDocument next)
        {
            var remaining = new List<DialogueSourceEntry>(current.Entries);
            foreach (var entry in next.Entries)
            {
                var old = remaining.Find(item => item.Section == entry.Section && item.Id == entry.Id && item.Text == entry.Text)
                    ?? remaining.Find(item => item.Section == entry.Section && item.Id == entry.Id);
                if (old == null) continue;
                remaining.Remove(old);
                var keys = new List<string>(old.LineKeys);
                foreach (string text in entry.Texts)
                {
                    int index = old.Texts.FindIndex(value => value == text);
                    string key = index >= 0 ? old.KeyAt(index) : "";
                    entry.LineKeys.Add(keys.Remove(key) ? key : "");
                }
                if (old.Texts.Count != entry.Texts.Count) continue;
                for (int i = 0; i < entry.LineKeys.Count; i++)
                    if (entry.LineKeys[i].Length == 0 && keys.Remove(old.KeyAt(i))) entry.LineKeys[i] = old.KeyAt(i);
            }
        }

        /// <summary>공통 표에서 이름에 맞는 문서를 읽어 반환하고 없으면 null을 반환한다.</summary>
        private static DialogueSourceDocument LoadDoc(string file)
        {
            var doc = DialogueSourcePublisher.Load(file);
            return doc.Entries.Count == 0 ? null : doc;
        }

        /// <summary>
        /// 기준본 경로를 구한다.
        /// snapshot을 사용하며, UserSettings 안의 경로를 반환한다.
        /// </summary>
        private static string BaselinePath(string snapshot) => $"{BASELINE_FOLDER}/{NameOf(snapshot)}.md";

        /// <summary>
        /// 기준본을 읽는다.
        /// snapshot을 사용하며, 기준본 글 또는 (처음이면) null을 반환한다.
        /// </summary>
        private static string ReadBaseline(string snapshot)
        {
            string path = BaselinePath(snapshot);
            return File.Exists(path) ? File.ReadAllText(path, Utf8) : null;
        }

        /// <summary>
        /// 기준본을 쓴다.
        /// snapshot과 text를 사용하며, UserSettings의 기준본 파일을 바꾼다.
        /// </summary>
        private static void WriteBaseline(string snapshot, string text)
        {
            Directory.CreateDirectory(BASELINE_FOLDER);
            File.WriteAllText(BaselinePath(snapshot), text, Utf8);
        }
    }
}
