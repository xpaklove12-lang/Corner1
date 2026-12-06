using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 인물·회차 CSV(Data/Dialogue/인물_DayN.csv)에서 한 actor의 section=talk 행, 곧 필드에서 말을 걸었을 때 나오는 대사를 읽은 결과.
    /// 줄 하나가 대사 한 줄이고, 같은 id 값을 가진 줄들이 한 번의 대화가 된다 (Space로 한 줄씩 넘김).
    /// 열: id, need, set, speaker, key (그 밖의 열은 메모로 무시). 글은 key가 가리키는 대사 문구 표(Dialogue_파일이름)의 항목이고, 읽을 때마다 현재 언어로 가져온다. section 열이 없는 옛 형식 파일(Data/Talk/이름.csv)은 group 열을 대화 id로 읽는다.
    ///
    /// 말을 걸면 위에서부터 need 플래그가 모두 켜진 첫 group을 보여준다. 그래서 조건이 까다로운 group을 위에 둔다.
    /// 예약된 group: enter(컷신으로 들어와서 하는 말), reveal(이 사람과의 대화 뒤 다음 사람이 들어올 때의 서술).
    /// </summary>
    public class TalkScript
    {
        public const string Enter = "enter";
        public const string Reveal = "reveal";

        /// <summary>speaker 칸에 이 값을 쓰면 이름 없는 서술이 된다</summary>
        public const string Narration = "-";

        /// <summary>speaker 칸에 이 값을 쓰면 이름 자리에 ???를 보이고 초상화는 말을 건 사람 것을 쓴다 (아직 누군지 모를 때)</summary>
        public const string Unknown = "???";

        /// <summary>대사 한 줄</summary>
        public class Line
        {
            /// <summary>비면 말 건 사람, "-"면 서술, 그 밖에는 그 이름의 사람</summary>
            public string Speaker;
            /// <summary>글을 담은 대사 문구 표 이름</summary>
            public string Table;
            /// <summary>글의 key</summary>
            public string Key;
            public int Row;
            /// <summary>현재 언어의 글</summary>
            public string Text => LocText.Get(Table, Key, "");
        }

        /// <summary>한 번의 대화</summary>
        public class Group
        {
            public string Id;
            public string[] Need = Array.Empty<string>();
            public string[] Set = Array.Empty<string>();
            public int Row;
            public readonly List<Line> Lines = new List<Line>();

            public bool IsReserved => Id == Enter || Id == Reveal;
        }

        private readonly List<Group> _groups = new List<Group>();

        public string Name { get; private set; }
        public IReadOnlyList<Group> Groups => _groups;
        public List<string> Errors { get; } = new List<string>();

        /// <summary>
        /// id로 대화를 찾는다.
        /// id를 사용하며, 찾은 대화 또는 null을 반환한다.
        /// </summary>
        public Group Find(string id)
        {
            foreach (Group g in _groups) if (g.Id == id) return g;
            return null;
        }

        /// <summary>
        /// 말을 걸었을 때 보여줄 대화를 고른다. 위에서부터 need가 모두 켜진 첫 대화 (enter/reveal 제외).
        /// 플래그를 사용하며, 고른 대화 또는 null을 반환한다.
        /// </summary>
        public Group Pick()
        {
            foreach (Group g in _groups)
                if (!g.IsReserved && Flags.AllSet(g.Need)) return g;
            return null;
        }

        // 같은 파일이라도 actor마다 다른 대사이므로 (파일, actor)로 기억한다.
        private static readonly Dictionary<(TextAsset, string), TalkScript> Cache = new Dictionary<(TextAsset, string), TalkScript>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        /// <summary>기억해 둔 대사를 모두 지운다. 다음에 Get을 부르면 CSV를 다시 읽는다.</summary>
        public static void Invalidate() => Cache.Clear();

        /// <summary>
        /// CSV에서 한 actor의 대사를 가져온다. 처음 한 번만 읽는다.
        /// asset과 actor를 사용하며, 대사 또는 null을 반환한다. 오류는 Console에 한 번 보여준다.
        /// </summary>
        public static TalkScript Get(TextAsset asset, string actor)
        {
            if (asset == null) return null;
            actor = actor ?? "";
            if (Cache.TryGetValue((asset, actor), out TalkScript s)) return s;
            s = Parse(asset, actor);
            Cache[(asset, actor)] = s;
            foreach (string e in s.Errors) Debug.LogError($"[필드 대화 CSV] {asset.name} ({actor}): {e}", asset);
            return s;
        }

        /// <summary>
        /// CSV에서 한 actor의 talk 행을 읽어 대화 묶음을 만든다. 통합 회차 CSV에서 actor가 비면 talk 행이 없는 것으로 본다.
        /// asset과 actor를 사용하며, 새 대사를 반환한다.
        /// </summary>
        public static TalkScript Parse(TextAsset asset, string actor)
        {
            var s = new TalkScript { Name = asset != null ? asset.name : "" };
            List<Csv.Row> all = Csv.Read(asset, s.Errors);
            string idColumn = Csv.IdColumn(all, "group");
            bool unified = idColumn != "group";
            List<Csv.Row> rows = unified && string.IsNullOrEmpty(actor) ? new List<Csv.Row>() : Csv.Section(all, Csv.SECTION_TALK, actor);
            foreach (Csv.Row r in rows)
            {
                string id = r[idColumn];
                if (id.Length == 0) { s.Errors.Add($"{r.Line}행 {idColumn} 칸이 비어 있다."); continue; }
                Group g = s.Find(id);
                if (g == null)
                {
                    g = new Group { Id = id, Row = r.Line };
                    s._groups.Add(g);
                }
                if (r["need"].Length > 0) g.Need = Merge(g.Need, r.List("need"));
                if (r["set"].Length > 0) g.Set = Merge(g.Set, r.List("set"));
                string key = r["key"];
                if (key.Length == 0) continue;
                g.Lines.Add(new Line { Speaker = r["speaker"], Table = LocText.DIALOGUE_PREFIX + s.Name, Key = key, Row = r.Line });
            }
            foreach (Group g in s._groups)
                if (g.Lines.Count == 0) s.Errors.Add($"{g.Row}행 '{g.Id}' 대화에 대사(key)가 없다.");
            return s;
        }

        private static string[] Merge(string[] a, string[] b)
        {
            var list = new List<string>(a);
            foreach (string x in b) if (!list.Contains(x)) list.Add(x);
            return list.ToArray();
        }
    }
}
