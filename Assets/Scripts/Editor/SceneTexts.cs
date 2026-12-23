using System.Collections.Generic;

using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;

namespace EyeMaze
{
    /// <summary>
    /// Unity Localization Game String Table의 씬 문구를 편집한다.
    /// key와 언어별 문구를 사용하며, String Table 값을 반환하거나 바꾼다.
    /// </summary>
    public static class SceneTexts
    {
        private static readonly string[] COLUMNS = { "key", "context", "maxlen", "ko", "en", "ja", "note", "en_ok", "ja_ok", "ko_synced" };

        /// <summary>
        /// 씬 문구 항목을 key와 언어별 값으로 읽는다.
        /// 입력값은 없으며, Unity String Table에 있는 scene. 키 목록과 열 이름을 반환한다.
        /// </summary>
        public static List<Dictionary<string, string>> Read(out List<string> columns)
        {
            columns = new List<string>(COLUMNS);
            var rows = new List<Dictionary<string, string>>();
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("Game");
            if (collection == null) return rows;
            foreach (SharedTableData.SharedTableEntry shared in collection.SharedData.Entries)
            {
                if (!shared.Key.StartsWith(Strings.SCENE_KEY_PREFIX, System.StringComparison.Ordinal)) continue;
                var row = new Dictionary<string, string> { ["key"] = shared.Key };
                foreach (string code in new[] { "ko", "en", "ja" })
                {
                    StringTable table = collection.GetTable(code) as StringTable;
                    row[code] = table?.GetEntry(shared.Id)?.Value ?? "";
                }
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>
        /// 씬 문구 값을 Unity String Table에 저장한다.
        /// rows의 key, ko, en, ja 값을 사용하며, Game String Table을 바꾼다.
        /// </summary>
        public static void Write(List<string> columns, List<Dictionary<string, string>> rows)
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("Game");
            if (collection == null) return;
            foreach (Dictionary<string, string> row in rows)
            {
                string key = row.TryGetValue("key", out string entryKey) ? entryKey : "";
                if (string.IsNullOrEmpty(key)) continue;
                foreach (string code in new[] { "ko", "en", "ja" })
                {
                    StringTable table = collection.GetTable(code) as StringTable;
                    if (table == null) continue;
                    string value = row.TryGetValue(code, out string translated) ? translated : "";
                    StringTableEntry entry = table.GetEntry(key);
                    if (entry == null) table.AddEntry(key, value);
                    else entry.Value = value;
                    EditorUtility.SetDirty(table);
                }
            }
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
            Strings.Reload();
        }

        /// <summary>
        /// String Table의 한국어 값을 바꾼다. 키가 없으면 새 항목을 만든다.
        /// key와 source를 사용하며, Game String Table을 바꾼다.
        /// </summary>
        public static void SetSource(string key, string source)
        {
            List<Dictionary<string, string>> rows = Read(out List<string> columns);
            Dictionary<string, string> row = rows.Find(item => item.GetValueOrDefault("key", "") == key);
            if (row == null)
            {
                row = new Dictionary<string, string> { ["key"] = key };
                rows.Add(row);
            }
            row["ko"] = source ?? "";
            Write(columns, rows);
        }
    }
}
