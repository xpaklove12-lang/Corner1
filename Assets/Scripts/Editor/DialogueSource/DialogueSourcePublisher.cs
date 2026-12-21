using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// Markdown 대사 문서를 검사하고 게임이 읽는 대사 CSV로 반영한다.
    /// 생성한 CSV를 게임의 대화, 결말, 필드 대사 파서와 오프닝 장소 선택 규칙으로 검사하고, 오류가 없을 때만 기존 CSV 파일의 내용을 바꾼다.
    /// </summary>
    public static class DialogueSourcePublisher
    {
        public const string SOURCE_FOLDER = "Assets/Data/DialogueSource";
        public const string CSV_FOLDER = "Assets/Data/Dialogue";
        public const string FLAGS_CSV_PATH = "Assets/Data/Flags.csv";
        public const string UI_CSV_PATH = "Assets/Data/Loc/UI.csv";
        private const string WAKE_CHOICE_TOKEN = "[choice]";
        private const string SCENE_CSV_NAME = "Scene";

        /// <summary>씬 문구 파일의 일부 줄만 맡는 UI 형식 문서 이름. 반영하면 문서에 있는 key의 줄만 바꾼다.</summary>
        private static readonly string[] SCENE_TEXT_DOCUMENTS = { "EyeEvidence" };

        private static readonly Regex RowNumber = new Regex(@"(\d+)행");

        /// <summary>검사 결과. 생성한 CSV 글과 줄 목록을 함께 둔다.</summary>
        public class Check
        {
            public readonly List<DialogueSourceIssue> Errors = new List<DialogueSourceIssue>();
            public readonly List<string> Warnings = new List<string>();
            public string CsvText = "";
            public List<DialogueSourceCsv.Row> Rows = new List<DialogueSourceCsv.Row>();
        }

        /// <summary>
        /// Markdown 문서와 짝인 CSV 경로를 구한다. Flags는 Assets/Data/Flags.csv, UI는 Assets/Data/Loc/UI.csv, 씬 문구 문서는 Assets/Data/Loc/Scene.csv, 나머지는 Assets/Data/Dialogue 아래다.
        /// mdPath를 사용하며, 짝인 CSV 경로를 반환한다.
        /// </summary>
        public static string CsvPathOf(string mdPath)
        {
            string name = Path.GetFileNameWithoutExtension(mdPath);
            if (IsSceneTextDocument(mdPath)) return Strings.SCENE_PATH;
            if (string.Equals(name, "Flags", System.StringComparison.OrdinalIgnoreCase)) return FLAGS_CSV_PATH;
            if (string.Equals(name, "UI", System.StringComparison.OrdinalIgnoreCase)) return UI_CSV_PATH;
            return CSV_FOLDER + "/" + name + ".csv";
        }

        /// <summary>
        /// 씬 문구 파일의 일부 줄만 맡는 문서인지 본다.
        /// mdPath의 파일 이름과 SCENE_TEXT_DOCUMENTS를 사용하며, 씬 문구 문서면 true를 반환한다.
        /// </summary>
        public static bool IsSceneTextDocument(string mdPath)
        {
            string name = Path.GetFileNameWithoutExtension(mdPath);
            return Array.Exists(SCENE_TEXT_DOCUMENTS, d => string.Equals(d, name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// 문서로 CSV를 만들고 게임 규칙으로 검사한다. 파일은 바꾸지 않는다.
        /// doc과 name(CSV 이름)을 사용하며, 오류와 경고, 생성한 CSV를 담은 결과를 반환한다.
        /// </summary>
        public static Check Validate(DialogueSourceDocument doc, string name)
        {
            var check = new Check();
            DialogueMarkdown.Write(doc, check.Errors);
            check.Rows = DialogueSourceCsv.ToRows(doc);
            check.CsvText = DialogueSourceCsv.Write(DialogueSourceCsv.ColumnsOf(doc), check.Rows);

            if (doc.IsFlagDocument) { ValidateFlags(check, doc); return check; }
            if (doc.IsUiDocument)
            {
                ValidateUi(check, doc);
                if (name == SCENE_CSV_NAME) ValidateSceneTexts(check);
                return check;
            }

            var asset = new TextAsset(check.CsvText.TrimStart('﻿')) { name = name };
            try
            {
                DialogueScript dialogue = DialogueScript.Parse(asset);
                AddRuntime(check, "대화", dialogue.Errors);
                EndingScript ending = EndingScript.Parse(asset);
                AddRuntime(check, "결말", ending.Errors);
                foreach (string actor in TalkActors(check.Rows))
                    AddRuntime(check, $"필드 대사 {actor}", TalkScript.Parse(asset, actor).Errors);
                CheckEndingTargets(check, doc, ending);
                CheckDialogueFlow(check, doc);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
            CheckOpening(check);
            return check;
        }

        /// <summary>
        /// 문서를 검사하고, 오류가 없으면 짝인 대사 CSV의 내용을 바꾼다. 다른 곳에서 바뀐 CSV를 덮어쓸 때와 오프닝 줄이 바뀔 때는 확인을 받는다.
        /// mdPath와 doc을 사용하며, CSV와 개인 설정의 해시를 바꾸고 결과를 반환한다. message에는 상태 표시줄에 보일 글을 쓴다.
        /// </summary>
        public static Check Publish(string mdPath, DialogueSourceDocument doc, out string message)
        {
            string csvPath = CsvPathOf(mdPath);
            string name = Path.GetFileNameWithoutExtension(csvPath);
            Check check = Validate(doc, name);
            if (check.Errors.Count > 0)
            {
                message = $"오류 {check.Errors.Count}건으로 반영하지 않았다. CSV는 그대로다.";
                return check;
            }

            if (IsSceneTextDocument(mdPath))
            {
                MergeSceneTexts(check.Rows);
                message = $"{csvPath}에서 문서에 있는 {check.Rows.Count}줄을 반영했다.";
                return check;
            }

            string current = File.Exists(csvPath) ? File.ReadAllText(csvPath, new UTF8Encoding(false)) : null;
            if (current == check.CsvText)
            {
                DialogueEditorPrefs.Instance.SetCsvHash(csvPath, DialogueEditorPrefs.HashOf(current));
                message = "CSV가 이미 같은 내용이다.";
                return check;
            }

            if (current != null && !ConfirmOverwrite(csvPath, current, check.CsvText))
            {
                message = "반영을 취소했다. CSV는 그대로다.";
                return check;
            }

            List<string> soundLines = !doc.IsFlagDocument && !doc.IsUiDocument ? WakeLinesMoved(current, check.CsvText) : null;
            if (soundLines != null)
            {
                string text = "오프닝 독백(@wake) 줄의 수나 순서가 바뀌었다. 줄 번호로 붙인 효과음을 확인한다.\n\n" + string.Join("\n", soundLines);
                check.Warnings.Add(text.Replace("\n\n", " ").Replace("\n", " "));
                if (!EditorUtility.DisplayDialog("오프닝 효과음 확인", text, "반영", "취소"))
                {
                    message = "반영을 취소했다. CSV는 그대로다.";
                    return check;
                }
            }

            File.WriteAllText(csvPath, check.CsvText, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(csvPath, ImportAssetOptions.ForceUpdate);
            DialogueEditorPrefs.Instance.SetCsvHash(csvPath, DialogueEditorPrefs.HashOf(check.CsvText));
            if (doc.IsFlagDocument) Flags.ReloadDefinitions();
            else if (doc.IsUiDocument) Strings.Reload();
            else
            {
                DialogueScript.Invalidate();
                EndingScript.Invalidate();
                TalkScript.Invalidate();
            }
            message = $"{csvPath}에 반영했다 ({check.Rows.Count}줄).";
            return check;
        }

        /// <summary>
        /// Flags 문서의 항목 종류, 빈 ID, 중복 ID, CSV 형식을 검사한다.
        /// check와 doc을 사용하며, 문제를 check.Errors에 남긴다.
        /// </summary>
        private static void ValidateFlags(Check check, DialogueSourceDocument doc)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                if (e.Section != DialogueSourceDocument.SECTION_FLAG)
                    check.Errors.Add(new DialogueSourceIssue { Line = e.SourceLine, Entry = i, Message = $"[플래그] Flags 문서에는 flag 항목만 쓸 수 있다: {e.Section}" });
                else if (e.Id.Length == 0)
                    check.Errors.Add(new DialogueSourceIssue { Line = e.SourceLine, Entry = i, Message = "[플래그] ID가 비어 있다." });
                else if (!seen.Add(e.Id))
                    check.Errors.Add(new DialogueSourceIssue { Line = e.SourceLine, Entry = i, Message = $"[플래그] 같은 ID '{e.Id}'가 여러 번 나온다." });
            }
            var csvErrors = new List<string>();
            Csv.Parse(check.CsvText.TrimStart('﻿'), csvErrors);
            AddRuntime(check, "플래그", csvErrors);
        }

        /// <summary>
        /// UI 문구 문서의 항목 종류, 빈 키, CSV 형식을 검사한다.
        /// check와 doc을 사용하며, 문제를 check.Errors에 남긴다.
        /// </summary>
        private static void ValidateUi(Check check, DialogueSourceDocument doc)
        {
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                if (e.Section != DialogueSourceDocument.SECTION_UI)
                    check.Errors.Add(new DialogueSourceIssue { Line = e.SourceLine, Entry = i, Message = $"[UI] UI 문서에는 ui 항목만 쓸 수 있다: {e.Section}" });
                else if (e.Id.Length == 0)
                    check.Errors.Add(new DialogueSourceIssue { Line = e.SourceLine, Entry = i, Message = "[UI] 키가 비어 있다." });
            }
            var csvErrors = new List<string>();
            Csv.Parse(check.CsvText.TrimStart('﻿'), csvErrors);
            AddRuntime(check, "UI", csvErrors);
        }

        /// <summary>
        /// 씬 문구 문서는 key 하나가 줄 하나이므로, 한 항목에 문단이 둘 이상이라 같은 key가 여러 줄이 되면 오류로 남긴다.
        /// check의 줄 목록을 사용하며, 문제를 check.Errors에 남긴다.
        /// </summary>
        private static void ValidateSceneTexts(Check check)
        {
            var seen = new HashSet<string>();
            foreach (DialogueSourceCsv.Row row in check.Rows)
                if (!seen.Add(row["key"]))
                    check.Errors.Add(new DialogueSourceIssue { Line = row.SourceLine, Entry = row.Entry, Message = $"[씬 문구] 한 key에는 문단 하나만 쓴다. 줄을 나누려면 \\n을 쓴다: {row["key"]}" });
        }

        /// <summary>
        /// 문서의 줄을 씬 문구 파일에 합친다. 파일에 있는 key는 문서가 적은 칸만 바꾸고, 없는 key는 맨 뒤에 더한다. 문서에 없는 줄은 그대로 둔다.
        /// rows(문서로 만든 줄)와 씬 문구 파일을 사용하며, 씬 문구 파일과 읽어 둔 문구 표를 바꾼다.
        /// </summary>
        private static void MergeSceneTexts(List<DialogueSourceCsv.Row> rows)
        {
            List<Dictionary<string, string>> table = SceneTexts.Read(out List<string> columns);
            foreach (DialogueSourceCsv.Row row in rows)
            {
                string key = row["key"];
                Dictionary<string, string> target = table.Find(r => r.TryGetValue("key", out string k) && k == key);
                if (target == null)
                {
                    target = new Dictionary<string, string> { ["key"] = key };
                    table.Add(target);
                }
                foreach (KeyValuePair<string, string> cell in row.Cells)
                {
                    if (!columns.Contains(cell.Key)) columns.Add(cell.Key);
                    target[cell.Key] = cell.Value;
                }
            }
            SceneTexts.Write(columns, table);
        }

        /// <summary>
        /// CSV가 마지막 반영 뒤 다른 곳에서 바뀌었는지 보고, 바뀌었으면 달라지는 줄을 보여 주고 덮어쓸지 묻는다.
        /// csvPath, current, next를 사용하며, 덮어써도 되면 true를 반환한다.
        /// </summary>
        private static bool ConfirmOverwrite(string csvPath, string current, string next)
        {
            string recorded = DialogueEditorPrefs.Instance.CsvHash(csvPath);
            if (recorded.Length > 0 && recorded == DialogueEditorPrefs.HashOf(current)) return true;

            List<Csv.Row> a = DialogueSourceCsv.Read(current, new List<string>(), out List<string> aColumns);
            List<Csv.Row> b = DialogueSourceCsv.Read(next, new List<string>(), out List<string> bColumns);
            if (DialogueSourceCsv.Compare(a, aColumns, b, bColumns).Count == 0) return true;

            string reason = recorded.Length > 0
                ? "마지막으로 반영한 뒤 이 CSV가 다른 곳에서 바뀌었다. 반영하면 아래의 - 줄이 + 줄로 바뀐다. CSV에서 고친 내용은 Markdown에 들어오지 않는다."
                : "이 컴퓨터에서 이 CSV를 반영한 기록이 없다. 반영하면 아래의 - 줄이 + 줄로 바뀐다. CSV에서 고친 내용은 Markdown에 들어오지 않는다.";
            return DialogueCsvDiffWindow.Confirm(csvPath, reason, DiffLines(a, aColumns, b, bColumns));
        }

        /// <summary>
        /// 두 CSV의 줄 차이를 구한다. 줄을 칸 값으로 이은 글로 보고 가장 긴 공통 부분을 남긴다.
        /// a, b와 각 머리글을 사용하며, "  ", "- ", "+ "로 시작하는 줄 목록을 반환한다.
        /// </summary>
        public static List<string> DiffLines(List<Csv.Row> a, List<string> aColumns, List<Csv.Row> b, List<string> bColumns)
        {
            var columns = new List<string>(aColumns);
            foreach (string c in bColumns) if (!columns.Contains(c)) columns.Add(c);
            List<string> x = a.ConvertAll(r => RowText(r, columns));
            List<string> y = b.ConvertAll(r => RowText(r, columns));
            var lcs = new int[x.Count + 1, y.Count + 1];
            for (int i = x.Count - 1; i >= 0; i--)
                for (int j = y.Count - 1; j >= 0; j--)
                    lcs[i, j] = x[i] == y[j] ? lcs[i + 1, j + 1] + 1 : Mathf.Max(lcs[i + 1, j], lcs[i, j + 1]);

            var lines = new List<string>();
            int p = 0, q = 0;
            while (p < x.Count || q < y.Count)
            {
                if (p < x.Count && q < y.Count && x[p] == y[q]) { lines.Add("  " + x[p]); p++; q++; }
                else if (q < y.Count && (p >= x.Count || lcs[p, q + 1] >= lcs[p + 1, q])) { lines.Add("+ " + y[q]); q++; }
                else { lines.Add("- " + x[p]); p++; }
            }
            return lines;
        }

        /// <summary>
        /// 줄 하나를 비교용 글로 만든다. 빈칸은 빼고 열 이름=값으로 잇는다.
        /// r과 columns를 사용하며, 비교 글을 반환한다.
        /// </summary>
        private static string RowText(Csv.Row r, List<string> columns)
        {
            var sb = new StringBuilder();
            foreach (string c in columns)
            {
                string v = r[c];
                if (v.Length == 0) continue;
                if (sb.Length > 0) sb.Append(" | ");
                sb.Append(c == "section" || c == "id" || c == "text" ? v : c + "=" + v);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 런타임 파서의 오류를 Markdown 위치가 붙은 오류로 옮긴다. 오류 글의 CSV 줄 번호로 원래 제목을 찾는다.
        /// check, label, errors를 사용하며, check.Errors에 더한다.
        /// </summary>
        private static void AddRuntime(Check check, string label, List<string> errors)
        {
            foreach (string e in errors)
            {
                var issue = new DialogueSourceIssue { Message = $"[{label}] {e}" };
                Match m = RowNumber.Match(e);
                // 생성한 CSV는 1행이 머리글이고 줄 안에 줄바꿈이 없으므로 n행은 (n-2)번째 줄이다.
                int index = m.Success ? int.Parse(m.Groups[1].Value) - 2 : -1;
                if (index >= 0 && index < check.Rows.Count)
                {
                    issue.Line = check.Rows[index].SourceLine;
                    issue.Entry = check.Rows[index].Entry;
                }
                check.Errors.Add(issue);
            }
        }

        /// <summary>
        /// 필드 대사(talk) 줄의 actor를 모은다.
        /// rows를 사용하며, 겹치지 않는 actor 목록을 반환한다.
        /// </summary>
        private static List<string> TalkActors(List<DialogueSourceCsv.Row> rows)
        {
            var list = new List<string>();
            foreach (DialogueSourceCsv.Row r in rows)
                if (r["section"] == DialogueSourceDocument.SECTION_TALK && !list.Contains(r["actor"])) list.Add(r["actor"]);
            return list;
        }

        /// <summary>
        /// 선택지의 ending이 같은 문서의 결말을 가리키는지 본다.
        /// check, doc, ending을 사용하며, 없는 결말을 check.Errors에 남긴다.
        /// </summary>
        private static void CheckEndingTargets(Check check, DialogueSourceDocument doc, EndingScript ending)
        {
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                string target = e.Get("ending");
                if (e.Section != DialogueSourceDocument.SECTION_CHOICE || target.Length == 0) continue;
                if (ending.Endings.Exists(x => x.Id == target)) continue;
                check.Errors.Add(new DialogueSourceIssue { Line = e.SourceLine, Entry = i, Message = $"[결말] 선택지의 ending '{target}' 결말이 이 문서에 없다." });
            }
        }

        /// <summary>
        /// 상담 장면의 흐름에서 빠져나갈 수 없는 순환 갇힘(무한 루프)을 찾는다.
        /// 모든 선택지가 다른 장면으로만 이어지고 뒤로가기(back)도 막혀 있어 결말·@maze·@next·대화 종료로 빠져나갈 수 없는 장면을 오류로 보고한다.
        /// check와 doc을 사용하며, 문제가 있는 장면을 check.Errors에 남긴다.
        /// </summary>
        private static void CheckDialogueFlow(Check check, DialogueSourceDocument doc)
        {
            var sceneIndex = new Dictionary<string, int>();
            var scenes = new List<int>();
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                if (e.Section != DialogueSourceDocument.SECTION_SCENE || e.Id.Length == 0) continue;
                if (!sceneIndex.ContainsKey(e.Id)) sceneIndex[e.Id] = i;
                scenes.Add(i);
            }
            if (scenes.Count == 0) return;

            int rootEntry = -1;
            foreach (int s in scenes)
                if (doc.Entries[s].Get("trigger").Length == 0) { rootEntry = s; break; }

            // 출구(결말, @maze, @next, 빈 goto, 한마디 장면)에 도달할 수 있는 장면을 역방향으로 전파한다.
            var canExit = new HashSet<int>();
            var edges = new Dictionary<int, List<int>>();
            foreach (int s in scenes)
            {
                DialogueSourceEntry scene = doc.Entries[s];
                List<int> choices = doc.ChoicesOf(s);
                edges[s] = new List<int>();
                if (choices.Count == 0)
                {
                    if (scene.Get("trigger").Length > 0) canExit.Add(s);
                    continue;
                }
                bool exit = false;
                foreach (int c in choices)
                {
                    DialogueSourceEntry choice = doc.Entries[c];
                    string go = choice.Get("goto"), end = choice.Get("ending");
                    if (end.Length > 0 || go.Length == 0 || go == DialogueSourceEdits.MAZE_GOTO || go == DialogueSourceEdits.NEXT_SCENE_GOTO)
                    {
                        exit = true;
                        continue;
                    }
                    if (sceneIndex.TryGetValue(go, out int target)) edges[s].Add(target);
                }
                string back = scene.Get("back");
                if (rootEntry >= 0 && s != rootEntry && back != DialogueScript.NoBack && back != DialogueScript.NoExit)
                    edges[s].Add(rootEntry);
                if (exit) canExit.Add(s);
            }

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (int s in scenes)
                {
                    if (canExit.Contains(s)) continue;
                    foreach (int next in edges[s])
                    {
                        if (canExit.Contains(next)) { canExit.Add(s); changed = true; break; }
                    }
                }
            }

            foreach (int s in scenes)
            {
                if (canExit.Contains(s)) continue;
                DialogueSourceEntry scene = doc.Entries[s];
                if (doc.ChoicesOf(s).Count == 0) continue;
                check.Errors.Add(new DialogueSourceIssue
                {
                    Line = scene.SourceLine,
                    Entry = s,
                    Message = $"[진행 불가] '{scene.Id}' 장면이 순환에 갇혀 결말이나 다음 단계(@maze/@next)로 빠져나갈 수 없다.",
                });
            }
        }

        /// <summary>
        /// 오프닝 장소 선택과 분기·합류 규칙을 본다. wake_choice는 오프닝 독백 뒤에 오고 글이 있어야 하며,
        /// wake_choice와 오프닝 line의 goto는 문서 내 오프닝 line 또는 scene을 가리키고 순환(선택지 경유 포함)하지 않아야 한다.
        /// check를 사용하며, 오류와 경고를 check에 더한다.
        /// </summary>
        private static void CheckOpening(Check check)
        {
            var wakeIds = new HashSet<string>();
            var allLineIds = new HashSet<string>();
            var sceneIds = new HashSet<string>();
            var wakeEntryById = new Dictionary<string, DialogueSourceCsv.Row>();
            var wakeLineCountById = new Dictionary<string, int>();
            var wakeEdges = new Dictionary<string, List<(string target, DialogueSourceCsv.Row row)>>();
            string currentWakeId = "";

            foreach (DialogueSourceCsv.Row r in check.Rows)
            {
                if (r["section"] == DialogueSourceDocument.SECTION_SCENE && r["id"].Length > 0)
                {
                    sceneIds.Add(r["id"]);
                    continue;
                }
                if (r["section"] == DialogueSourceDocument.SECTION_LINE && r["id"].Length > 0)
                {
                    allLineIds.Add(r["id"]);
                }
                if (r["section"] == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(r["id"]))
                {
                    string id = r["id"];
                    currentWakeId = id;
                    wakeIds.Add(id);
                    if (!wakeEntryById.ContainsKey(id)) wakeEntryById[id] = r;
                    if (!wakeLineCountById.ContainsKey(id)) wakeLineCountById[id] = 0;
                    if (r["text"].Length > 0) wakeLineCountById[id]++;
                    if (!wakeEdges.ContainsKey(id)) wakeEdges[id] = new List<(string, DialogueSourceCsv.Row)>();
                    string go = r["goto"];
                    if (go.Length > 0 && go != EndingScript.EndGoto) wakeEdges[id].Add((go, r));
                    continue;
                }
                if (r["section"] == DialogueSourceDocument.SECTION_WAKE_CHOICE && r["id"] != EndingScript.UnlinkedWake && DialogueSourceDocument.IsWakeId(r["id"]))
                {
                    string go = r["goto"];
                    if (go.Length > 0 && go != EndingScript.EndGoto && currentWakeId.Length > 0 && r["id"] == currentWakeId)
                    {
                        if (!wakeEdges.ContainsKey(currentWakeId)) wakeEdges[currentWakeId] = new List<(string, DialogueSourceCsv.Row)>();
                        wakeEdges[currentWakeId].Add((go, r));
                    }
                }
            }

            foreach (KeyValuePair<string, int> kv in wakeLineCountById)
            {
                if (kv.Value == 0)
                    check.Errors.Add(Issue(wakeEntryById[kv.Key], $"[오프닝] '{kv.Key}' 대사창에 대사가 없어 진행할 수 없다."));
            }

            int wakeLines = 0;
            bool chosen = false;
            foreach (DialogueSourceCsv.Row r in check.Rows)
            {
                if (r["section"] == DialogueSourceDocument.SECTION_WAKE_CHOICE)
                {
                    if (r["id"] == EndingScript.UnlinkedWake)
                    {
                        check.Warnings.Add($"Markdown {r.SourceLine}줄: 앞 독백에 연결되지 않은 장소 선택지 '{r["text"]}'가 있다.");
                        continue;
                    }
                    if (!DialogueSourceDocument.IsWakeId(r["id"])) check.Errors.Add(Issue(r, $"[오프닝] wake_choice의 ID는 {EndingScript.Wake} 또는 {EndingScript.Wake}.이름이다."));
                    else if (wakeLines == 0) check.Errors.Add(Issue(r, "[오프닝] 장소 선택 앞에 오프닝 독백 줄이 없다."));
                    if (r["text"].Length == 0) check.Errors.Add(Issue(r, "[오프닝] 장소 선택지 글이 비어 있다."));
                    string go = r["goto"];
                    if (go.Length > 0 && go != EndingScript.EndGoto && !allLineIds.Contains(go) && !sceneIds.Contains(go))
                        check.Errors.Add(Issue(r, $"[오프닝] 장소 선택지의 goto '{go}' 대사창이 이 문서에 없다."));
                    chosen = true;
                    continue;
                }
                if (r["section"] != DialogueSourceDocument.SECTION_LINE || !DialogueSourceDocument.IsWakeId(r["id"])) continue;
                string lineGo = r["goto"];
                if (lineGo.Length > 0 && lineGo != EndingScript.EndGoto)
                {
                    if (lineGo == r["id"]) check.Errors.Add(Issue(r, $"[오프닝] '{r["id"]}'의 goto가 자기 자신을 가리킨다."));
                    else if (!allLineIds.Contains(lineGo) && !sceneIds.Contains(lineGo))
                        check.Errors.Add(Issue(r, $"[오프닝] '{r["id"]}'의 goto '{lineGo}' 대사창이 이 문서에 없다."));
                }
                string soundName = r["sound"];
                if (soundName.Length > 0 && !Enum.TryParse(soundName, true, out SoundCue _))
                    check.Errors.Add(Issue(r, $"[오프닝] '{r["id"]}'의 sound '{soundName}'은(는) 없는 SoundCue다."));
                if (r["text"].Length > 0) wakeLines++;
                if (!chosen && r["text"].Contains(WAKE_CHOICE_TOKEN))
                    check.Warnings.Add($"Markdown {r.SourceLine}줄: {WAKE_CHOICE_TOKEN}가 장소 선택보다 먼저 나와 빈칸으로 보인다.");
            }

            // 오프닝 line과 wake_choice를 거치는 모든 goto 경로에서 순환(무한 루프)을 찾는다.
            var reportedCycleEntries = new HashSet<int>();
            var visitState = new Dictionary<string, int>();
            void Dfs(string node)
            {
                visitState[node] = 1;
                if (wakeEdges.TryGetValue(node, out List<(string target, DialogueSourceCsv.Row row)> list))
                {
                    foreach (var edge in list)
                    {
                        if (!wakeIds.Contains(edge.target) || edge.target == node) continue;
                        visitState.TryGetValue(edge.target, out int st);
                        if (st == 1)
                        {
                            if (reportedCycleEntries.Add(edge.row.Entry))
                                check.Errors.Add(Issue(edge.row, $"[오프닝] '{node}' → '{edge.target}' 연결이 순환(무한 루프)을 만든다."));
                        }
                        else if (st == 0)
                        {
                            Dfs(edge.target);
                        }
                    }
                }
                visitState[node] = 2;
            }
            foreach (string id in wakeIds)
            {
                visitState.TryGetValue(id, out int st);
                if (st == 0) Dfs(id);
            }
        }

        /// <summary>
        /// 줄 위치가 붙은 오류를 만든다.
        /// r과 message를 사용하며, 새 오류를 반환한다.
        /// </summary>
        private static DialogueSourceIssue Issue(DialogueSourceCsv.Row r, string message) => new DialogueSourceIssue { Line = r.SourceLine, Entry = r.Entry, Message = message };

        /// <summary>
        /// 오프닝 독백(@wake) 줄의 수나 순서가 바뀌었는지 보고, 바뀌었으면 줄 번호에 걸린 효과음을 모은다.
        /// current(지금 CSV, 없으면 null)와 next를 사용하며, 바뀌지 않았으면 null을, 바뀌었으면 안내 줄 목록을 반환한다.
        /// </summary>
        private static List<string> WakeLinesMoved(string current, string next)
        {
            if (current == null || HasExplicitWakeSound(next)) return null;
            List<string> before = WakeLines(current), after = WakeLines(next);
            bool moved = before.Count != after.Count;
            for (int i = 0; !moved && i < before.Count; i++)
            {
                int j = after.IndexOf(before[i]);
                if (j >= 0 && j != i) moved = true;
            }
            if (!moved) return null;

            var lines = new List<string> { $"독백 줄 수: {before.Count} → {after.Count}" };
            foreach (string guid in AssetDatabase.FindAssets("t:SoundSettings"))
            {
                var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings == null) continue;
                SerializedProperty list = new SerializedObject(settings).FindProperty("_monologueLines");
                for (int i = 0; list != null && i < list.arraySize; i++)
                {
                    SerializedProperty entry = list.GetArrayElementAtIndex(i);
                    int index = entry.FindPropertyRelative("_lineIndex").intValue;
                    SerializedProperty cue = entry.FindPropertyRelative("_cue");
                    string cueName = cue != null && cue.enumValueIndex >= 0 && cue.enumValueIndex < cue.enumDisplayNames.Length ? cue.enumDisplayNames[cue.enumValueIndex] : "";
                    string was = index < before.Count ? before[index] : "(없음)";
                    string now = index < after.Count ? after[index] : "(없음)";
                    lines.Add($"{index}번 줄 효과음 {cueName}: \"{Short(was)}\" → \"{Short(now)}\"");
                }
            }
            return lines;
        }

        /// <summary>
        /// CSV에 sound 열로 효과음을 직접 지정한 오프닝 줄이 하나라도 있는지 본다.
        /// text를 사용하며, 직접 지정된 효과음이 있으면 true를 반환한다.
        /// </summary>
        private static bool HasExplicitWakeSound(string text)
        {
            foreach (Csv.Row r in DialogueSourceCsv.Read(text, new List<string>(), out _))
                if (r["section"] == Csv.SECTION_LINE && DialogueSourceDocument.IsWakeId(r["id"]) && r["sound"].Length > 0) return true;
            return false;
        }

        /// <summary>
        /// CSV 글에서 오프닝 독백 줄을 게임과 같은 순서로 모은다.
        /// text를 사용하며, 독백 줄 목록을 반환한다.
        /// </summary>
        private static List<string> WakeLines(string text)
        {
            var lines = new List<string>();
            foreach (Csv.Row r in DialogueSourceCsv.Read(text, new List<string>(), out _))
            {
                if (r["section"] != Csv.SECTION_LINE || !DialogueSourceDocument.IsWakeMainId(r["id"])) continue;
                string t = r["text"].Replace("\\n", "\n");
                if (t.Length > 0) lines.AddRange(t.Split('\n'));
            }
            return lines;
        }

        /// <summary>
        /// 안내용으로 글을 줄인다.
        /// s를 사용하며, 24자 이하로 줄인 글을 반환한다.
        /// </summary>
        private static string Short(string s) => s.Length > 24 ? s.Substring(0, 24) + "…" : s;
    }
}
