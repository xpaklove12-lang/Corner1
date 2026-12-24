using System;
using System.Collections.Generic;
using System.Text;

namespace EyeMaze
{
    /// <summary>
    /// 편집기 대사 모델과 대사 CSV를 서로 바꾼다.
    /// 2단계 항목의 첫 문단이 설정을 가진 첫 줄이 되고, 다음 문단은 같은 종류와 ID의 줄이 된다. choice 줄의 id는 위 장면 ID, reply 줄의 id는 빈칸이다.
    /// </summary>
    public static class DialogueSourceCsv
    {
        /// <summary>CSV로 나갈 한 줄과 그 줄이 나온 편집기 위치</summary>
        public class Row
        {
            public readonly Dictionary<string, string> Cells = new Dictionary<string, string>();
            public string Key { get; set; } = "";
            public int Entry;
            public int SourceLine;

            /// <summary>
            /// 칸 값을 꺼낸다.
            /// column을 사용하며, 값 또는 빈 문자열을 반환한다.
            /// </summary>
            public string this[string column] => Cells.TryGetValue(column, out string v) ? v : "";
        }

        private static readonly string[] FLAG_DEFAULT_COLUMNS = { "id", "description", "source", "condition", "title", "text", "voice", "memo" };
        private static readonly string[] UI_DEFAULT_COLUMNS = { "key", "context", "maxlen", "ko", "note" };

        /// <summary>
        /// 문서를 CSV 줄 목록으로 바꾼다. Flags·UI 문서는 각 CSV 열 구조에 맞춰 변환한다.
        /// doc을 사용하며, 문서 순서의 줄 목록을 반환한다.
        /// </summary>
        public static List<Row> ToRows(DialogueSourceDocument doc)
        {
            if (doc.IsFlagDocument) return ToFlagRows(doc);
            if (doc.IsUiDocument) return ToUiRows(doc);
            var rows = new List<Row>();
            string scene = "";
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                if (e.Section == DialogueSourceDocument.SECTION_SCENE) scene = e.Id;
                else if (DialogueSourceDocument.IsTopSection(e.Section)) scene = "";
                string id = e.Section == DialogueSourceDocument.SECTION_CHOICE ? scene : e.Section == DialogueSourceDocument.SECTION_REPLY ? "" : e.Id;

                // 빈 줄을 건너뛸 때 원래 줄에 연결된 번역 키를 유지한다.
                var indices = new List<int>();
                for (int j = 0; j < e.Texts.Count; j++) if (!string.IsNullOrWhiteSpace(e.Texts[j])) indices.Add(j);
                int count = Math.Max(1, indices.Count);
                for (int t = 0; t < count; t++)
                {
                    var row = new Row { Entry = i, SourceLine = e.SourceLine };
                    row.Cells["section"] = e.Section;
                    row.Cells["id"] = id;
                    int index = t < indices.Count ? indices[t] : 0;
                    row.Key = e.KeyAt(index);
                    row.Cells["text"] = t < indices.Count ? e.Texts[index].Trim() : "";
                    if (t == 0) foreach (DialogueSourceSetting s in e.Settings) row.Cells[s.Key] = s.Value;
                    rows.Add(row);
                }
            }
            return rows;
        }

        /// <summary>
        /// 플래그·파편 문서를 Game 표 줄 목록으로 바꾼다.
        /// doc을 사용하며, 문서 순서의 줄 목록을 반환한다.
        /// </summary>
        private static List<Row> ToFlagRows(DialogueSourceDocument doc)
        {
            var rows = new List<Row>();
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                var row = new Row { Entry = i, SourceLine = e.SourceLine };
                row.Cells["id"] = e.Id;
                row.Cells["text"] = e.Text.Trim();
                foreach (DialogueSourceSetting s in e.Settings) row.Cells[s.Key] = s.Value;
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>
        /// 공용 UI 문구 문서를 Game 표 줄 목록으로 바꾼다. 같은 키에 문단이 여러 개면 줄마다 같은 key를 쓴다.
        /// doc을 사용하며, 문서 순서의 줄 목록을 반환한다.
        /// </summary>
        private static List<Row> ToUiRows(DialogueSourceDocument doc)
        {
            var rows = new List<Row>();
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = doc.Entries[i];
                List<string> texts = e.Texts.FindAll(x => x.Trim().Length > 0);
                int count = Math.Max(1, texts.Count);
                for (int t = 0; t < count; t++)
                {
                    var row = new Row { Entry = i, SourceLine = e.SourceLine };
                    row.Cells["key"] = e.Id;
                    row.Cells["ko"] = t < texts.Count ? texts[t].Trim() : "";
                    if (t == 0) foreach (DialogueSourceSetting s in e.Settings) row.Cells[s.Key] = s.Value;
                    rows.Add(row);
                }
            }
            return rows;
        }

        /// <summary>
        /// CSV 머리글을 정한다. 문서의 columns 순서를 쓰고, 문서에서 쓴 설정 중 columns에 없는 것은 뒤에 더한다.
        /// doc을 사용하며, 열 이름 목록을 반환한다.
        /// </summary>
        public static List<string> ColumnsOf(DialogueSourceDocument doc)
        {
            var columns = new List<string>(doc.Columns);
            if (doc.IsFlagDocument)
            {
                if (columns.Count == 0) columns.AddRange(FLAG_DEFAULT_COLUMNS);
            }
            else if (doc.IsUiDocument)
            {
                if (columns.Count == 0) columns.AddRange(UI_DEFAULT_COLUMNS);
            }
            else
            {
                foreach (string s in DialogueSourceDocument.STRUCTURE_COLUMNS) if (!columns.Contains(s)) columns.Insert(Math.Min(columns.Count, Array.IndexOf(DialogueSourceDocument.STRUCTURE_COLUMNS, s)), s);
            }
            foreach (string key in DialogueSourceDocument.KNOWN_KEYS)
            {
                if (columns.Contains(key)) continue;
                foreach (DialogueSourceEntry e in doc.Entries)
                    if (e.Settings.Exists(s => s.Key == key)) { columns.Add(key); break; }
            }
            return columns;
        }

        /// <summary>
        /// 줄 목록을 CSV 글로 쓴다. 맨 앞에 UTF-8 BOM을 두고 줄 끝은 LF다.
        /// columns와 rows를 사용하며, CSV 글을 반환한다.
        /// </summary>
        public static string Write(List<string> columns, List<Row> rows)
        {
            var sb = new StringBuilder();
            sb.Append('﻿');
            sb.Append(string.Join(",", columns.ConvertAll(Quote))).Append('\n');
            foreach (Row r in rows)
            {
                for (int c = 0; c < columns.Count; c++)
                {
                    if (c > 0) sb.Append(',');
                    sb.Append(Quote(r[columns[c]]));
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>
        /// 쉼표, 따옴표, 줄바꿈, 앞뒤 공백이 있는 칸을 따옴표로 감싼다.
        /// value를 사용하며, CSV 칸 글을 반환한다.
        /// </summary>
        public static string Quote(string value)
        {
            value = value ?? "";
            bool needs = value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 || (value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[value.Length - 1])));
            return needs ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }

        /// <summary>
        /// CSV 글을 게임 파서(Csv.Parse)로 읽는다. 맨 앞 BOM은 뺀다.
        /// text를 사용하며, 줄 목록을 반환하고 머리글 열 이름을 columns에, 읽기 오류를 errors에 남긴다.
        /// </summary>
        public static List<Csv.Row> Read(string text, List<string> errors, out List<string> columns)
        {
            text = (text ?? "").TrimStart('﻿');
            columns = new List<string>();
            foreach (string line in text.Replace("\r", "").Split('\n'))
            {
                string t = line.Trim();
                if (t.Replace(",", "").Trim().Length == 0 || t.StartsWith("#")) continue;
                List<Csv.Row> header = Csv.Parse(line + "\n" + line, null);
                if (header.Count > 0) columns = header[0].ColumnNames();
                break;
            }
            return Csv.Parse(text, errors);
        }

    }
}
