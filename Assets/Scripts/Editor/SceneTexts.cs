using System.Collections.Generic;
using System.IO;
using System.Text;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>
    /// 씬 문구 파일(Data/Loc/Scene.csv)을 읽고 쓰는 에디터 도구. 인스펙터의 씬 문구 칸이 원문을 고칠 때 쓴다.
    /// 파일의 열은 공용 문구 파일(Data/Loc/UI.csv)과 같다.
    /// </summary>
    public static class SceneTexts
    {
        private const string KEY_COLUMN = "key";
        /// <summary>파일이 없거나 머리글을 읽지 못할 때 쓰는 열 순서. 공용 문구 파일과 같다.</summary>
        private static readonly string[] DEFAULT_COLUMNS = { "key", "context", "maxlen", "ko", "en", "ja", "note", "en_ok", "ja_ok", "ko_synced" };

        /// <summary>
        /// 씬 문구 파일을 읽는다. 파일이 없으면 기본 머리글과 빈 줄 목록을 돌려준다.
        /// Strings.SCENE_PATH의 파일을 사용하며, 줄마다 열 이름과 값을 담은 목록을 반환하고 머리글을 columns에 쓴다.
        /// </summary>
        public static List<Dictionary<string, string>> Read(out List<string> columns)
        {
            columns = new List<string>(DEFAULT_COLUMNS);
            var rows = new List<Dictionary<string, string>>();
            string full = Path.GetFullPath(Strings.SCENE_PATH);
            if (!File.Exists(full) || !Csv.TryDecodeUtf8(File.ReadAllBytes(full), out string text)) return rows;

            string header = text.Split('\n')[0].Trim();
            if (header.Length > 0)
            {
                columns.Clear();
                foreach (string c in header.Split(',')) if (c.Trim().Length > 0) columns.Add(c.Trim());
            }
            foreach (Csv.Row r in Csv.Parse(text, null))
            {
                var cells = new Dictionary<string, string>();
                foreach (string c in columns) cells[c] = r[c];
                rows.Add(cells);
            }
            return rows;
        }

        /// <summary>
        /// 씬 문구 파일을 UTF-8(BOM 포함)로 쓰고 다시 임포트한 뒤 문구 표를 다시 읽는다. 내용이 같으면 쓰지 않는다.
        /// columns와 rows를 사용하며, Strings.SCENE_PATH의 파일과 읽어 둔 문구 표를 바꾼다.
        /// </summary>
        public static void Write(List<string> columns, List<Dictionary<string, string>> rows)
        {
            var sb = new StringBuilder();
            sb.Append(string.Join(",", columns)).Append("\r\n");
            foreach (Dictionary<string, string> row in rows)
            {
                var cells = new List<string>(columns.Count);
                foreach (string c in columns) cells.Add(Cell(row.TryGetValue(c, out string v) ? v : ""));
                sb.Append(string.Join(",", cells)).Append("\r\n");
            }
            string csv = sb.ToString();
            string full = Path.GetFullPath(Strings.SCENE_PATH);
            if (File.Exists(full) && Csv.TryDecodeUtf8(File.ReadAllBytes(full), out string old) && old == csv) return;
            File.WriteAllText(full, csv, new UTF8Encoding(true));
            AssetDatabase.ImportAsset(Strings.SCENE_PATH);
            // 다시 읽지 않으면 인스펙터가 저장하기 전의 글을 계속 보인다.
            Strings.Reload();
        }

        /// <summary>
        /// key의 원문(ko)을 바꾼다. 파일에 key가 없으면 줄을 더한다.
        /// key와 source(원문, 줄바꿈 포함)를 사용하며, 씬 문구 파일을 바꾼다.
        /// </summary>
        public static void SetSource(string key, string source)
        {
            List<Dictionary<string, string>> rows = Read(out List<string> columns);
            Dictionary<string, string> row = rows.Find(r => r.GetValueOrDefault(KEY_COLUMN, "") == key);
            if (row == null)
            {
                row = new Dictionary<string, string> { [KEY_COLUMN] = key };
                rows.Add(row);
            }
            row[Strings.SOURCE_COLUMN] = Escape(source);
            Write(columns, rows);
        }

        /// <summary>
        /// 글 속 줄바꿈을 CSV에 쓰는 \n 표기로 바꾼다.
        /// text를 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        private static string Escape(string text) => (text ?? "").Replace("\r\n", "\n").Replace("\n", "\\n");

        /// <summary>
        /// CSV 칸 값을 쓴다. 쉼표, 따옴표, 줄바꿈, 앞뒤 공백이 있으면 따옴표로 감싼다.
        /// v를 사용하며, 쓸 칸 글을 반환한다.
        /// </summary>
        private static string Cell(string v)
        {
            v = v ?? "";
            bool quote = v.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 || (v.Length > 0 && (char.IsWhiteSpace(v[0]) || char.IsWhiteSpace(v[v.Length - 1])));
            return quote ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        }
    }
}
