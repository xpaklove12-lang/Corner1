using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.Localization.Tables;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>열린 창의 미저장 변경만 항목과 언어별로 보관한다.</summary>
    [Serializable]
    internal sealed class DialogueChanges
    {
        [Serializable]
        private sealed class Edit
        {
            [SerializeField] private StringTable _table;
            [SerializeField] private long _id;
            [SerializeField] private string _original;
            [SerializeField] private string _value;

            internal StringTable Table => _table;
            internal long Id => _id;
            internal string Original => _original;
            internal string Value { get => _value; set => _value = value; }

            /// <summary>표와 항목 번호로 편집 전 값을 기억해 외부 변경을 구분한다.</summary>
            internal Edit(StringTable table, long id)
            {
                _table = table;
                _id = id;
                _original = Saved(table, id);
            }
        }

        [SerializeField] private List<Edit> _edits = new List<Edit>();

        internal int Count => _edits.Count;

        /// <summary>표에서 항목 번호에 해당하는 저장값을 읽고 미번역이면 빈 문자열을 반환한다.</summary>
        private static string Saved(StringTable table, long id) => table.GetEntry(id)?.Value ?? "";

        internal DialogueTables Tables { get; set; }
        internal Action<string, Action> Record { get; set; }

        /// <summary>해당 표와 번호의 편집 중인 변경을 찾고 없으면 null을 반환한다.</summary>
        private Edit Find(StringTable table, long id) => _edits.Find(e => e.Id == id && e.Table == table);

        /// <summary>항목 번호와 선택적 언어 표를 기준으로 수정한 값이 있는지 반환한다.</summary>
        internal bool Changed(long id, StringTable table = null) => _edits.Any(e => e.Id == id && (table == null || e.Table == Tables.Resolve(table, id)));

        /// <summary>입력한 언어와 항목의 초안이 있으면 초안, 없으면 표 값을 반환한다.</summary>
        internal string Text(StringTable table, long id)
        {
            table = Tables.Resolve(table, id);
            return Find(table, id)?.Value ?? Saved(table, id);
        }

        /// <summary>항목의 새 번역을 되돌릴 수 있게 초안에 반영하고 원래 값으로 돌아오면 변경 목록에서 뺀다.</summary>
        internal void Set(StringTable table, long id, string text)
        {
            table = Tables.Resolve(table, id);
            Edit edit = Find(table, id);
            if (text == Saved(table, id) || text == edit?.Original)
            {
                if (edit != null) Record("문구 수정", () => _edits.Remove(edit));
                return;
            }
            Record("문구 수정", () =>
            {
                if (edit == null) _edits.Add(edit = new Edit(table, id));
                edit.Value = text;
            });
        }

        /// <summary>취소한 언어와 항목의 변경만 되돌릴 수 있게 버려 표의 최신 값을 표시한다.</summary>
        internal void Revert(StringTable table, long id) =>
            Record("문구 되돌리기", () => _edits.RemoveAll(e => e.Table == Tables.Resolve(table, id) && e.Id == id));

        /// <summary>열린 창의 모든 초안을 버린다.</summary>
        internal void Clear() => _edits.Clear();

        /// <summary>숫자 서식 인자의 순서와 무관하게 문구에 필요한 번호 목록을 반환한다.</summary>
        private static string Arguments(string value) => string.Join(",", Regex.Matches(value, @"\{(\d+)(?:[:,][^{}]*)?\}")
            .Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(n => n));

        /// <summary>저장 전에 전체 초안의 충돌과 서식을 검사하고 오류가 있으면 해당 번호와 원인을 반환한다.</summary>
        internal string Validate(StringTable source, out long id)
        {
            foreach (Edit edit in _edits)
            {
                id = edit.Id;
                var entry = Tables.GetEntry(edit.Id);
                if (entry == null || !edit.Table || edit.Table.SharedData != Tables.Resolve(source, id).SharedData) return "삭제된 항목이나 표가 있습니다.";
                string name = entry.Key + "  /  " + edit.Table.LocaleIdentifier.Code + "\n";
                if (Saved(edit.Table, edit.Id) != edit.Original) return name + "표가 외부에서 변경됐습니다. 초안을 복사한 뒤 이 칸을 되돌려 주세요.";
                if (string.IsNullOrWhiteSpace(edit.Value)) return name + "빈 문구는 저장할 수 없습니다.";
                if (entry.Key == "case.desktop.clock" && !CaseTime.IsValid(edit.Value, true))
                    return name + "시와 분이 나오는 서식을 입력하세요. 예시  HH:mm";
                if ((entry.Key == "case.date" || entry.Key.EndsWith(".case.date")) && !CaseTime.IsValid(edit.Value, false))
                    return name + "연월일이 나오는 서식을 입력하세요. 예시  yyyy-MM-dd";
                string original = Saved(Tables.Resolve(source, id), edit.Id);
                if (Arguments(original) != Arguments(edit.Value)) return name + "원문의 {0} 같은 인자 번호를 유지해 주세요.";
                if (original.Contains("{") || edit.Value.Contains("{") || edit.Value.Contains("}"))
                {
                    try { string.Format(edit.Value, new object[32]); }
                    catch (FormatException) { return name + "중괄호와 서식 인자를 확인하세요."; }
                }
            }
            id = 0;
            return null;
        }

        /// <summary>검사된 변경을 언어별 Game 표에 직접 쓰고 수정한 표만 저장한 뒤 초안을 비운다.</summary>
        internal void Save()
        {
            StringTable[] tables = _edits.Select(e => e.Table).Distinct().ToArray();
            Undo.RegisterCompleteObjectUndo(tables, "Game 문구 전체 저장");
            foreach (Edit edit in _edits)
            {
                var entry = edit.Table.GetEntry(edit.Id);
                if (entry == null) edit.Table.AddEntry(edit.Id, edit.Value);
                else entry.Value = edit.Value;
            }
            foreach (StringTable table in tables)
            {
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
            }
            Clear();
        }
    }
}
