using System;
using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>기존 대화 재생기가 분기 값과 번역된 문구를 열 이름으로 읽는 행 형식이다.</summary>
    public static class Csv
    {
        /// <summary>대화에서 행의 단계를 나누는 열</summary>
        public const string SECTION = "section";
        /// <summary>인물·회차 CSV에서 Talk를 말하는 Client 또는 상담 인물을 나누는 열</summary>
        public const string ACTOR = "actor";
        public const string SECTION_TALK = "talk";
        public const string SECTION_LINE = "line";
        public const string SECTION_SCENE = "scene";
        public const string SECTION_CHOICE = "choice";
        public const string SECTION_REPLY = "reply";
        public const string SECTION_ENDING = "ending";
        public const string SECTION_FUSION = "fusion";
        /// <summary>옛 형식에서 장면과 선택지를 한 줄에 적던 section. 지금은 읽지 않고 오류로 알린다.</summary>
        public const string SECTION_OLD_DIALOGUE = "dialogue";

        /// <summary>
        /// 줄 목록에서 한 단계(section)의 줄만 고른다. section 열이 없는 옛 형식이면 모든 줄을 그대로 쓴다.
        /// rows, section, actor(비우면 모든 actor)를 사용하며, 고른 줄 목록을 반환한다.
        /// </summary>
        public static List<Row> Section(List<Row> rows, string section, string actor = null)
        {
            if (rows.Count == 0 || !rows[0].Has(SECTION)) return rows;
            var list = new List<Row>();
            foreach (Row r in rows)
            {
                if (!string.Equals(r[SECTION], section, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(actor) && r[ACTOR] != actor) continue;
                list.Add(r);
            }
            return list;
        }

        /// <summary>
        /// 통합 회차 CSV이면 그룹 id 열 이름을 id로, 옛 형식이면 oldColumn을 쓴다.
        /// rows와 oldColumn을 사용하며, 쓸 열 이름을 반환한다.
        /// </summary>
        public static string IdColumn(List<Row> rows, string oldColumn) => rows.Count > 0 && rows[0].Has(SECTION) ? "id" : oldColumn;
        /// <summary>CSV 한 줄. 머리글 이름으로 칸을 꺼낸다.</summary>
        public class Row
        {
            private readonly Dictionary<string, int> _columns;
            private readonly List<string> _cells;

            /// <summary>파일 안의 줄 번호 (1부터, 엑셀 행 번호와 같음)</summary>
            public int Line { get; }

            public Row(Dictionary<string, int> columns, List<string> cells, int line)
            {
                _columns = columns;
                _cells = cells;
                Line = line;
            }

            /// <summary>
            /// 머리글 이름의 칸 값을 꺼낸다.
            /// column을 사용하며, 앞뒤 공백을 뺀 값 또는 빈 문자열을 반환한다.
            /// </summary>
            public string this[string column]
            {
                get
                {
                    if (!_columns.TryGetValue(column, out int i) || i >= _cells.Count) return "";
                    string value = _cells[i].Trim();
                    return value;
                }
            }

            /// <summary>
            /// 칸 값을 정수로 읽는다. 비어 있으면 0이다.
            /// column과 errors를 사용하며, 읽은 값을 반환하고 못 읽으면 errors에 남긴다.
            /// </summary>
            public int Int(string column, List<string> errors)
            {
                string s = this[column];
                if (s.Length == 0) return 0;
                if (int.TryParse(s, out int v)) return v;
                errors?.Add($"{Line}행 '{column}' 칸이 정수가 아니다: {s}");
                return 0;
            }

            /// <summary>
            /// 칸 값을 실수로 읽는다. 비어 있으면 0이다.
            /// column과 errors를 사용하며, 읽은 값을 반환하고 못 읽으면 errors에 남긴다.
            /// </summary>
            public float Float(string column, List<string> errors)
            {
                string s = this[column];
                if (s.Length == 0) return 0f;
                if (float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) return v;
                errors?.Add($"{Line}행 '{column}' 칸이 숫자가 아니다: {s}");
                return 0f;
            }

            /// <summary>
            /// | 로 나눈 목록 칸을 읽는다.
            /// column을 사용하며, 빈 항목을 뺀 배열을 반환한다.
            /// </summary>
            public string[] List(string column)
            {
                string s = this[column];
                if (s.Length == 0) return Array.Empty<string>();
                var list = new List<string>();
                foreach (string part in s.Split('|'))
                {
                    string t = part.Trim();
                    if (t.Length > 0) list.Add(t);
                }
                return list.ToArray();
            }

            public bool Has(string column) => _columns.ContainsKey(column);

            /// <summary>
            /// 머리글의 열 이름을 파일에 적힌 순서대로 가져온다.
            /// 입력값은 없으며, 열 이름 목록을 반환한다.
            /// </summary>
            public List<string> ColumnNames()
            {
                var list = new List<string>(_columns.Keys);
                list.Sort((a, b) => _columns[a].CompareTo(_columns[b]));
                return list;
            }
        }

        /// <summary>대사 표를 읽어 분기 값과 현재 언어 문구를 가진 행 목록을 반환한다.</summary>
        public static List<Row> Read(GameDataTable asset, List<string> errors) =>
            asset != null && asset.IsAssigned ? asset.Read() : new List<Row>();
    }
}
