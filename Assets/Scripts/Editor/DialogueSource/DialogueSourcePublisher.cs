using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;

namespace EyeMaze
{
    /// <summary>공통 표에서 그래프를 읽고 게임 규칙을 확인한 뒤 같은 표에 저장한다.</summary>
    public static class DialogueSourcePublisher
    {
        private const string WAKE_CHOICE_TOKEN = "[choice]";

        private static readonly Regex RowNumber = new Regex(@"(\d+)행");

        /// <summary>검사 결과. 생성한 자산 글과 줄 목록을 함께 둔다.</summary>
        public class Check
        {
            public readonly List<DialogueSourceIssue> Errors = new List<DialogueSourceIssue>();
            public readonly List<string> Warnings = new List<string>();
            public string CsvText = "";
            public List<DialogueSourceCsv.Row> Rows = new List<DialogueSourceCsv.Row>();
        }

        /// <summary>Game 표에서 한국어 원문을 읽어 편집기와 연출의 기준으로 반환한다.</summary>
        public static StringTable SourceTable =>
            LocalizationEditorSettings.GetStringTableCollection("Game")?.GetTable("ko") as StringTable;

        /// <summary>공통 표에 등록된 문서 이름을 모아 대사 전용 여부에 따라 반환한다.</summary>
        public static List<string> Documents(bool dialogueOnly = false)
        {
            var table = SourceTable;
            if (table == null) return new List<string>();
            return table.SharedData.Entries.Select(entry => entry.Metadata.GetMetadata<DialogueMetadata>())
                .Where(data => data != null && !string.IsNullOrEmpty(data.Document)
                    && (!dialogueOnly || (data.Section != "ui" && data.Section != "flag")))
                .Select(data => data.Document).Distinct().OrderBy(name => name).ToList();
        }

        /// <summary>문서 이름으로 공통 설정과 한국어 원문을 모아 편집할 그래프를 반환한다.</summary>
        public static DialogueSourceDocument Load(string name)
        {
            var table = SourceTable;
            var doc = new DialogueSourceDocument();
            if (table == null) return doc;
            DialogueSourceEntry entry = null;
            foreach (var row in DialogueMetadata.Rows(table.SharedData, name))
            {
                DialogueMetadata data = row.Data;
                if (!data.Continuation || entry == null || entry.Section != data.Section)
                {
                    entry = new DialogueSourceEntry
                    {
                        Section = data.Section,
                        Id = DialogueSourceDocument.IsTopSection(data.Section) ? data.Id : "",
                        SourceLine = data.Order + 1
                    };
                    if (data.Section == "ui") entry.Id = row.Key;
                    foreach (string key in data.Keys) entry.Set(key, data.Get(key));
                    if (data.Section == "flag")
                    {
                        string prefix = "flag." + data.Id + ".";
                        entry.Set("title", Original(table, prefix + "title"));
                        entry.Set("voice", Original(table, prefix + "voice"));
                    }
                    doc.Entries.Add(entry);
                }
                entry.LineKeys.Add(row.Key);
                string text = Original(table, row.Key);
                if (text.Length > 0 || data.Continuation) entry.Texts.Add(text);
            }
            doc.Columns.AddRange(DialogueSourceCsv.ColumnsOf(doc));
            return doc;
        }

        /// <summary>표와 키에서 한국어 글을 읽어 편집기 줄바꿈 표기로 반환한다.</summary>
        private static string Original(StringTable table, string key) =>
            (table.GetEntry(key)?.Value ?? "").Replace("\n", "\\n");

        /// <summary>표와 키, 편집한 글을 받아 한국어 값의 변경 여부를 반환한다.</summary>
        private static bool WriteText(StringTable table, string key, string text)
        {
            string value = text.Replace("\\n", "\n");
            if (table.GetEntry(key)?.Value == value) return false;
            table.AddEntry(key, value);
            return true;
        }

        /// <summary>검사를 통과한 문서와 행을 받아 원문과 공통 정보를 저장하고 번역을 유지한다.</summary>
        private static void SaveDocument(string name, DialogueSourceDocument doc, Check check)
        {
            var table = SourceTable;
            var shared = table.SharedData;
            var previous = DialogueMetadata.Rows(shared, name).ToDictionary(row => row.Key, row => row.Data);
            var used = new HashSet<string>();
            bool textChanged = false;
            int next = 0;
            int last = -1;
            int order = 0;
            Undo.RecordObjects(new UnityEngine.Object[] { table, shared }, "대사 저장");
            foreach (var row in check.Rows)
            {
                var entry = doc.Entries[row.Entry];
                bool continuation = last == row.Entry;
                last = row.Entry;
                if (doc.IsUiDocument && continuation) continue;
                string key = row.Key;
                string value = row["text"];
                if (doc.IsUiDocument)
                {
                    key = entry.Id;
                    value = string.Join("\\n", entry.Texts);
                }
                else if (doc.IsFlagDocument)
                {
                    string prefix = "flag." + entry.Id + ".";
                    key = prefix + "text";
                }
                else if (string.IsNullOrEmpty(key) || used.Contains(key))
                {
                    do key = "dialogue." + name.ToLowerInvariant() + "." + (next++).ToString("D4");
                    while (shared.GetEntry(key) != null);
                }
                string original = entry.KeyAt(0);
                if ((doc.IsUiDocument || doc.IsFlagDocument) && original.Length > 0 && original != key && previous.ContainsKey(original))
                {
                    if (doc.IsFlagDocument)
                    {
                        string oldPrefix = "flag." + previous[original].Id + ".";
                        string newPrefix = "flag." + entry.Id + ".";
                        shared.RenameKey(oldPrefix + "title", newPrefix + "title");
                        shared.RenameKey(oldPrefix + "voice", newPrefix + "voice");
                    }
                    shared.RenameKey(original, key);
                    previous.Remove(original);
                }
                if (doc.IsFlagDocument)
                {
                    string prefix = "flag." + entry.Id + ".";
                    textChanged |= WriteText(table, prefix + "title", row["title"]);
                    textChanged |= WriteText(table, prefix + "voice", row["voice"]);
                }
                used.Add(key);
                textChanged |= WriteText(table, key, value);
                var metadata = shared.GetEntry(key).Metadata;
                var data = metadata.GetMetadata<DialogueMetadata>();
                if (data == null)
                {
                    data = new DialogueMetadata();
                    metadata.AddMetadata(data);
                }
                var settings = new Dictionary<string, string>();
                if (!continuation)
                    foreach (var setting in entry.Settings)
                        if (!doc.IsFlagDocument || (setting.Key != "title" && setting.Key != "voice"))
                            settings[setting.Key] = setting.Value;
                data.Set(name, order++, continuation, entry.Section, doc.IsUiDocument ? key : row["id"], settings);
            }
            // 삭제한 줄은 진행에서 제외하고 기존 번역과 외부 참조 키는 보존한다.
            foreach (var pair in previous)
                if (!used.Contains(pair.Key)) shared.GetEntry(pair.Key).Metadata.RemoveMetadata(pair.Value);
            EditorUtility.SetDirty(shared);
            AssetDatabase.SaveAssetIfDirty(shared);
            if (textChanged)
            {
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
            }
            FxLineSource.MarkChanged();
            Strings.Reload();
            if (doc.IsFlagDocument) Flags.ReloadDefinitions();
            DialogueScript.Invalidate();
            EndingScript.Invalidate();
            TalkScript.Invalidate();
        }

        /// <summary>
        /// 문서로 자산을 만들고 게임 규칙으로 검사한다. 파일은 바꾸지 않는다.
        /// doc과 name(자산 이름)을 사용하며, 오류와 경고, 생성한 자산을 담은 결과를 반환한다.
        /// </summary>
        public static Check Validate(DialogueSourceDocument doc, string name)
        {
            var check = new Check();
            if (doc.Entries.Count == 0)
                check.Errors.Add(new DialogueSourceIssue { Message = "마지막 항목은 지울 수 없다." });
            check.Rows = DialogueSourceCsv.ToRows(doc);
            check.CsvText = DialogueSourceCsv.Write(DialogueSourceCsv.ColumnsOf(doc), check.Rows);

            if (doc.IsFlagDocument) { ValidateFlags(check, doc); return check; }
            if (doc.IsUiDocument)
            {
                ValidateUi(check, doc);
                if (name == "EyeEvidence") ValidateSceneTexts(check);
                return check;
            }

            var errors = new List<string>();
            var asset = new GameDataTable(name, Csv.Parse(check.CsvText.TrimStart('\uFEFF'), errors));
            AddRuntime(check, "대사", errors);
            DialogueScript dialogue = DialogueScript.Parse(asset);
            AddRuntime(check, "대화", dialogue.Errors);
            EndingScript ending = EndingScript.Parse(asset);
            AddRuntime(check, "결말", ending.Errors);
            foreach (string actor in TalkActors(check.Rows))
                AddRuntime(check, $"필드 대사 {actor}", TalkScript.Parse(asset, actor).Errors);
            CheckEndingTargets(check, doc, ending);
            CheckDialogueFlow(check, doc);
            CheckOpening(check);
            return check;
        }

        /// <summary>문서 이름과 그래프를 검사하고 저장 성공 여부와 상태 글을 반환한다.</summary>
        public static bool Publish(string name, DialogueSourceDocument doc, out Check check, out string message)
        {
            check = Validate(doc, name);
            var table = SourceTable;
            if (table == null) check.Errors.Add(new DialogueSourceIssue { Message = "Game 한국어 표가 없다." });
            if (table != null && (doc.IsUiDocument || doc.IsFlagDocument))
            {
                var seen = new HashSet<string>();
                foreach (var entry in doc.Entries)
                {
                    string key = doc.IsFlagDocument ? "flag." + entry.Id + ".text" : entry.Id;
                    var existing = table.SharedData.GetEntry(key);
                    bool renamed = entry.KeyAt(0) != key;
                    string prefix = "flag." + entry.Id + ".";
                    bool reserved = doc.IsFlagDocument && renamed && (table.SharedData.GetEntry(prefix + "title") != null
                        || table.SharedData.GetEntry(prefix + "voice") != null);
                    if (!seen.Add(key) || reserved || (existing != null && (renamed || existing.Metadata.GetMetadata<DialogueMetadata>()?.Document != name)))
                        check.Errors.Add(new DialogueSourceIssue { Line = entry.SourceLine, Message = $"이미 사용 중인 키다. {key}" });
                }
            }
            if (check.Errors.Count > 0)
            {
                message = $"오류 {check.Errors.Count}건으로 저장하지 않았다.";
                return false;
            }
            if (!doc.IsFlagDocument && !doc.IsUiDocument)
            {
                var before = Load(name);
                string current = DialogueSourceCsv.Write(before.Columns, DialogueSourceCsv.ToRows(before));
                var moved = WakeLinesMoved(current, check.CsvText);
                if (moved != null && !EditorUtility.DisplayDialog("오프닝 효과음 확인", string.Join("\n", moved), "저장", "취소"))
                {
                    message = "저장을 취소했다.";
                    return false;
                }
            }
            SaveDocument(name, doc, check);
            message = $"Game 표에 저장했다 ({check.Rows.Count}줄).";
            return true;
        }

        /// <summary>
        /// Flags 문서의 항목 종류, 빈 ID, 중복 ID, 자산 형식을 검사한다.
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
        /// UI 문구 문서의 항목 종류, 빈 키, 자산 형식을 검사한다.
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
        /// 런타임 파서의 오류를 Game 위치가 붙은 오류로 옮긴다. 오류 글의 자산 줄 번호로 원래 제목을 찾는다.
        /// check, label, errors를 사용하며, check.Errors에 더한다.
        /// </summary>
        private static void AddRuntime(Check check, string label, List<string> errors)
        {
            foreach (string e in errors)
            {
                var issue = new DialogueSourceIssue { Message = $"[{label}] {e}" };
                Match m = RowNumber.Match(e);
                // 생성한 자산은 1행이 머리글이고 줄 안에 줄바꿈이 없으므로 n행은 (n-2)번째 줄이다.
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
                        check.Warnings.Add($"Game {r.SourceLine}줄: 앞 독백에 연결되지 않은 장소 선택지 '{r["text"]}'가 있다.");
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
                    check.Warnings.Add($"Game {r.SourceLine}줄: {WAKE_CHOICE_TOKEN}가 장소 선택보다 먼저 나와 빈칸으로 보인다.");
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
        /// current(지금 자산, 없으면 null)와 next를 사용하며, 바뀌지 않았으면 null을, 바뀌었으면 안내 줄 목록을 반환한다.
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
        /// 자산에 sound 열로 효과음을 직접 지정한 오프닝 줄이 하나라도 있는지 본다.
        /// text를 사용하며, 직접 지정된 효과음이 있으면 true를 반환한다.
        /// </summary>
        private static bool HasExplicitWakeSound(string text)
        {
            foreach (Csv.Row r in DialogueSourceCsv.Read(text, new List<string>(), out _))
                if (r["section"] == Csv.SECTION_LINE && DialogueSourceDocument.IsWakeId(r["id"]) && r["sound"].Length > 0) return true;
            return false;
        }

        /// <summary>
        /// 자산 글에서 오프닝 독백 줄을 게임과 같은 순서로 모은다.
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
