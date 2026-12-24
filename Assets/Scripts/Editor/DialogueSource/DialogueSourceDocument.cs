using System;
using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// Game 표에서 읽은 문서 모델. 항목 순서가 게임 진행 순서다.
    /// 노드 화면, 속성 칸, CSV 생성이 이 모델 하나를 같이 쓴다.
    /// </summary>
    public class DialogueSourceDocument
    {
        public const string SECTION_LINE = "line";
        public const string SECTION_SCENE = "scene";
        public const string SECTION_TALK = "talk";
        public const string SECTION_ENDING = "ending";
        public const string SECTION_WAKE_CHOICE = "wake_choice";
        public const string SECTION_FUSION = "fusion";
        public const string SECTION_FLAG = "flag";
        public const string SECTION_UI = "ui";
        public const string SECTION_CHOICE = "choice";
        public const string SECTION_REPLY = "reply";

        /// <summary>CSV의 구조 열. 설정 블록에는 쓸 수 없다.</summary>
        public static readonly string[] STRUCTURE_COLUMNS = { "section", "id", "text" };

        /// <summary>설정 블록에 쓸 수 있는 이름. 게임의 대화, 결말, 필드 대사, 플래그, UI 문구 파서가 읽는 열과 메모, 번역 번호다.</summary>
        public static readonly string[] KNOWN_KEYS =
        {
            "goto", "need", "set", "dilation", "ending", "ending_need", "emotion", "back", "trigger", "speaker",
            "situation", "after", "actor", "question", "conclusion", "truth_trust", "key_flag", "leave_trust", "burden_limit", "sound", "tid", "memo",
            "description", "source", "condition", "title", "voice",
            "context", "maxlen", "note",
        };

        /// <summary>제목에 ID를 쓰는 2단계 종류</summary>
        public static readonly string[] TOP_SECTIONS = { SECTION_LINE, SECTION_SCENE, SECTION_TALK, SECTION_ENDING, SECTION_WAKE_CHOICE, SECTION_FUSION, SECTION_FLAG, SECTION_UI };

        /// <summary>Game 표에 대응하는 플래그·파편 문서인지</summary>
        public bool IsFlagDocument => Entries.Count > 0 ? Entries[0].Section == SECTION_FLAG : Columns.Contains("description") || Columns.Contains("condition");

        /// <summary>Game 표에 대응하는 공용 UI 문구 문서인지</summary>
        public bool IsUiDocument => Entries.Count > 0 ? Entries[0].Section == SECTION_UI : Columns.Contains("key") && Columns.Contains("ko");

        // CSV 머리글 순서. 머리말의 columns 속성에서 읽는다.
        public List<string> Columns { get; } = new List<string>();
        // columns 외에 머리말에 적힌 줄. Obsidian 속성을 지우지 않도록 그대로 둔다.
        public List<string> ExtraFrontmatter { get; } = new List<string>();
        // 첫 대사 제목 앞의 글. CSV에는 나가지 않는다.
        public string Preamble { get; set; } = "";
        public List<DialogueSourceEntry> Entries { get; } = new List<DialogueSourceEntry>();

        /// <summary>
        /// 종류가 제목 ID를 쓰는 2단계 항목인지 본다.
        /// section을 사용하며, 2단계 종류면 true를 반환한다.
        /// </summary>
        public static bool IsTopSection(string section) => Array.IndexOf(TOP_SECTIONS, section) >= 0;

        /// <summary>
        /// 종류가 알려진 대사 종류인지 본다.
        /// section을 사용하며, 알려진 종류면 true를 반환한다.
        /// </summary>
        public static bool IsSection(string section) => IsTopSection(section) || section == SECTION_CHOICE || section == SECTION_REPLY;

        /// <summary>
        /// 본문 문단을 여러 개 써서 CSV 여러 줄이 되는 종류인지 본다.
        /// section을 사용하며, line, scene, ending, talk, wake_choice, fusion, ui이면 true를 반환한다.
        /// </summary>
        public static bool IsMultiRow(string section) => section == SECTION_LINE || section == SECTION_SCENE || section == SECTION_ENDING || section == SECTION_TALK || section == SECTION_WAKE_CHOICE || section == SECTION_FUSION || section == SECTION_UI;

        /// <summary>
        /// 설정 블록에 쓸 수 있는 이름인지 본다.
        /// key를 사용하며, 알려진 이름이면 true를 반환한다.
        /// </summary>
        public static bool IsKnownKey(string key) => Array.IndexOf(KNOWN_KEYS, key) >= 0;

        /// <summary>
        /// 오프닝 독백 계열 ID(@wake 또는 @wake.이름)인지 본다.
        /// id를 사용하며, 오프닝 독백 ID면 true를 반환한다.
        /// </summary>
        public static bool IsWakeId(string id) => id == EndingScript.Wake || IsWakeBranchId(id);

        /// <summary>
        /// 오프닝 독백의 분기·구간 ID(@wake.이름)인지 본다.
        /// id를 사용하며, @wake. 뒤에 이름이 있으면 true를 반환한다.
        /// </summary>
        public static bool IsWakeBranchId(string id) =>
            !string.IsNullOrEmpty(id) && id.StartsWith(EndingScript.Wake + ".", StringComparison.Ordinal) && id.Length > EndingScript.Wake.Length + 1;

        /// <summary>
        /// 오프닝 메인 독백 구간(@wake 또는 자동 분리된 @wake.part_N)인지 본다.
        /// id를 사용하며, 메인 독백 구간이면 true를 반환한다.
        /// </summary>
        public static bool IsWakeMainId(string id) => EndingScript.IsWakeMainId(id);

        /// <summary>
        /// 문서를 통째로 복사한다.
        /// 입력값은 없으며, 같은 내용의 새 문서를 반환한다.
        /// </summary>
        public DialogueSourceDocument Clone()
        {
            var copy = new DialogueSourceDocument { Preamble = Preamble };
            copy.Columns.AddRange(Columns);
            copy.ExtraFrontmatter.AddRange(ExtraFrontmatter);
            foreach (DialogueSourceEntry e in Entries) copy.Entries.Add(e.Clone());
            return copy;
        }

        /// <summary>
        /// 2단계 항목이 차지하는 범위의 끝을 구한다. 장면이면 그 아래 선택지와 반응까지다.
        /// index를 사용하며, 다음 2단계 항목의 위치(없으면 항목 수)를 반환한다.
        /// </summary>
        public int BlockEnd(int index)
        {
            int i = index + 1;
            while (i < Entries.Count && !IsTopSection(Entries[i].Section)) i++;
            return i;
        }

        /// <summary>
        /// 선택지가 차지하는 범위의 끝을 구한다. 그 아래 반응까지다.
        /// index(선택지 위치)를 사용하며, 다음 선택지나 2단계 항목의 위치를 반환한다.
        /// </summary>
        public int ChoiceEnd(int index)
        {
            int i = index + 1;
            while (i < Entries.Count && Entries[i].Section == SECTION_REPLY) i++;
            return i;
        }

        /// <summary>
        /// 항목이 속한 2단계 항목을 찾는다.
        /// index를 사용하며, 위로 올라가 처음 만나는 2단계 항목의 위치(없으면 -1)를 반환한다.
        /// </summary>
        public int OwnerOf(int index)
        {
            for (int i = index; i >= 0; i--) if (IsTopSection(Entries[i].Section)) return i;
            return -1;
        }

        /// <summary>
        /// 장면 아래의 선택지 위치를 차례로 모은다.
        /// scene(장면 위치)을 사용하며, 선택지 위치 목록을 반환한다.
        /// </summary>
        public List<int> ChoicesOf(int scene)
        {
            var list = new List<int>();
            int end = BlockEnd(scene);
            for (int i = scene + 1; i < end; i++) if (Entries[i].Section == SECTION_CHOICE) list.Add(i);
            return list;
        }

        /// <summary>
        /// 선택지 아래의 반응 위치를 차례로 모은다.
        /// choice(선택지 위치)를 사용하며, 반응 위치 목록을 반환한다.
        /// </summary>
        public List<int> RepliesOf(int choice)
        {
            var list = new List<int>();
            int end = ChoiceEnd(choice);
            for (int i = choice + 1; i < end; i++) list.Add(i);
            return list;
        }

        /// <summary>
        /// ID로 장면을 찾는다.
        /// id를 사용하며, 처음 나오는 장면 위치(없으면 -1)를 반환한다.
        /// </summary>
        public int FindScene(string id) => FindTop(SECTION_SCENE, id);

        /// <summary>
        /// 종류와 ID로 2단계 항목을 찾는다.
        /// section과 id를 사용하며, 처음 나오는 위치(없으면 -1)를 반환한다.
        /// </summary>
        public int FindTop(string section, string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < Entries.Count; i++) if (Entries[i].Section == section && Entries[i].Id == id) return i;
            return -1;
        }

        /// <summary>
        /// 종류의 ID를 문서 순서대로 겹치지 않게 모은다.
        /// section을 사용하며, ID 목록을 반환한다.
        /// </summary>
        public List<string> IdsOf(string section)
        {
            var list = new List<string>();
            foreach (DialogueSourceEntry e in Entries) if (e.Section == section && e.Id.Length > 0 && !list.Contains(e.Id)) list.Add(e.Id);
            return list;
        }
    }

    /// <summary>
    /// 대사 항목 하나. 종류, 제목 ID, 설정, 본문 문단을 가진다.
    /// </summary>
    public class DialogueSourceEntry
    {
        public string Section = "";
        // 2단계 제목의 ID. choice와 reply는 비운다.
        public string Id = "";
        public readonly List<DialogueSourceSetting> Settings = new List<DialogueSourceSetting>();
        public readonly List<string> Texts = new List<string>();
        public readonly List<string> LineKeys = new List<string>();

        /// <summary>줄 위치에 해당하는 번역 키를 반환한다. 새 줄에는 빈 키를 쓴다.</summary>
        public string KeyAt(int index) => index < LineKeys.Count ? LineKeys[index] : "";

        /// <summary>원본 항목과 줄 위치를 받아 글과 키를 함께 복사한다.</summary>
        public void CopyLine(DialogueSourceEntry source, int index)
        {
            Texts.Add(source.Texts[index]);
            LineKeys.Add(source.KeyAt(index));
        }

        /// <summary>두 줄 위치를 받아 글과 번역 키를 함께 이동한다.</summary>
        public void MoveLine(int from, int to)
        {
            while (LineKeys.Count < Texts.Count) LineKeys.Add("");
            DialogueSourceEdits.MoveItem(Texts, from, to);
            DialogueSourceEdits.MoveItem(LineKeys, from, to);
        }

        /// <summary>줄 위치와 새 문장들을 받아 첫 줄의 키를 유지하며 교체한다.</summary>
        public void ReplaceLine(int index, List<string> parts)
        {
            while (LineKeys.Count < Texts.Count) LineKeys.Add("");
            string key = KeyAt(index);
            if (index < Texts.Count) Texts.RemoveAt(index);
            if (index < LineKeys.Count) LineKeys.RemoveAt(index);
            Texts.InsertRange(index, parts);
            for (int i = 0; i < parts.Count; i++) LineKeys.Insert(index + i, i == 0 ? key : "");
        }

        // 원본 줄 번호(1부터). 편집기에서 만든 항목은 0이다.
        public int SourceLine;

        /// <summary>
        /// 설정 값을 꺼낸다.
        /// key를 사용하며, 값 또는 빈 문자열을 반환한다.
        /// </summary>
        public string Get(string key)
        {
            foreach (DialogueSourceSetting s in Settings) if (s.Key == key) return s.Value;
            return "";
        }

        /// <summary>
        /// 설정 값을 바꾼다. 빈 값이면 설정을 지운다.
        /// key와 value를 사용하며, Settings를 바꾼다.
        /// </summary>
        public void Set(string key, string value)
        {
            value = (value ?? "").Trim();
            int i = Settings.FindIndex(s => s.Key == key);
            if (value.Length == 0)
            {
                if (i >= 0) Settings.RemoveAt(i);
                return;
            }
            if (i >= 0) Settings[i].Value = value;
            else Settings.Add(new DialogueSourceSetting { Key = key, Value = value });
        }

        /// <summary>
        /// 첫 본문을 꺼낸다.
        /// 입력값은 없으며, 첫 문단 또는 빈 문자열을 반환한다.
        /// </summary>
        public string Text => Texts.Count > 0 ? Texts[0] : "";

        /// <summary>
        /// 첫 본문을 바꾼다. 빈 값이면 본문을 비운다.
        /// value를 사용하며, Texts를 바꾼다.
        /// </summary>
        public void SetText(string value)
        {
            value = (value ?? "").Trim();
            if (value.Length == 0) { if (Texts.Count > 0) Texts.RemoveAt(0); return; }
            if (Texts.Count == 0) Texts.Add(value);
            else Texts[0] = value;
        }

        /// <summary>
        /// 항목을 복사한다.
        /// 입력값은 없으며, 같은 내용의 새 항목을 반환한다.
        /// </summary>
        public DialogueSourceEntry Clone()
        {
            var copy = new DialogueSourceEntry { Section = Section, Id = Id, SourceLine = SourceLine };
            foreach (DialogueSourceSetting s in Settings) copy.Settings.Add(new DialogueSourceSetting { Key = s.Key, Value = s.Value });
            copy.Texts.AddRange(Texts);
            copy.LineKeys.AddRange(LineKeys);
            return copy;
        }
    }

    /// <summary>설정 블록의 이름과 값 한 쌍</summary>
    public class DialogueSourceSetting
    {
        public string Key = "";
        public string Value = "";
    }

    /// <summary>문서 위치가 붙은 오류 또는 경고 한 건</summary>
    public class DialogueSourceIssue
    {
        // 문서 줄 번호(1부터). 위치가 없으면 0이다.
        public int Line;
        // 관련 항목 위치. 없으면 -1이다.
        public int Entry = -1;
        public string Message = "";

        public override string ToString() => Line > 0 ? $"{Line}줄: {Message}" : Message;
    }
}
