using System;
using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대사 편집기 가운데의 화면 글 목록. 흐름이 없는 문서(UI, Flags)의 글을 한 줄에 하나씩 보여 주고 검색한다.
    /// 고칠 때는 Edit를 불러 창이 되돌리기 기록을 남기게 한다.
    /// </summary>
    public class DialogueTextList
    {
        private const float SEARCH_HEIGHT = 26f;
        private const float COUNT_WIDTH = 120f;
        private const float ROW_HEIGHT = 20f;
        private const float INDENT = 14f;
        private const float SCROLLBAR_WIDTH = 16f;
        private const float NAME_RATIO = 0.4f;
        private const float MIN_NAME_WIDTH = 120f;
        private const float MAX_NAME_WIDTH = 320f;
        // 한 줄에 들어가지 않는 뒷부분은 그리지 않는다.
        private const int CONTENT_LENGTH = 200;

        // 대화 순서가 없어 목록으로 보는 문서
        private static readonly string[] DOCUMENTS = { "UI", "Flags" };

        private static readonly Color BACKGROUND = new Color(0.15f, 0.15f, 0.16f);
        private static readonly Color BIG_HEADER = new Color(0.27f, 0.3f, 0.23f);
        private static readonly Color SMALL_HEADER = new Color(0.21f, 0.22f, 0.21f);
        private static readonly Color SELECTED = new Color(0.17f, 0.36f, 0.53f);
        private static readonly Color ERROR = new Color(0.55f, 0.16f, 0.14f);

        // 이름과 본문 말고도 검색하는 설정
        private static readonly string[] SEARCH_KEYS = { "title", "voice", "description", "memo", "note", "context" };

        private readonly SearchField _search = new SearchField();
        private readonly List<Row> _rows = new List<Row>();
        private DialogueSourceDocument _doc;
        private string _query = "";
        private string[] _words = new string[0];
        private int _found;
        private bool _stale = true;
        private int _reveal = -1;
        private int _control;
        private Vector2 _scroll;
        private GUIStyle _name;
        private GUIStyle _content;
        private GUIStyle _header;

        /// <summary>목록의 한 줄. Entry가 -1이면 묶음 제목이다.</summary>
        private struct Row
        {
            public int Entry;
            public string Name;
            public string Content;
            // 접은 상태를 저장하는 묶음 이름
            public string Group;
            public bool Big;
            public bool Closed;
        }

        public int Selected { get; set; } = -1;
        public Action<string, Action<DialogueSourceDocument>> Edit { get; set; }
        public Action<int> DeleteRequested { get; set; }
        public Action<int> SelectRequested { get; set; }

        /// <summary>목록이 키보드 입력을 받는지. 이때는 입력 중인 글 칸이 없다</summary>
        public bool HasFocus => _control != 0 && GUIUtility.keyboardControl == _control;

        /// <summary>
        /// 흐름 화면 대신 목록으로 보는 문서인지 본다.
        /// path(문서 경로)를 사용하며, UI나 Flags 문서면 true를 반환한다.
        /// </summary>
        public static bool Handles(string path) => Array.IndexOf(DOCUMENTS, Path.GetFileNameWithoutExtension(path)) >= 0;

        /// <summary>
        /// 다른 문서를 열 때 검색과 스크롤을 처음으로 되돌린다.
        /// 입력값은 없으며, 검색어와 스크롤, 보여 줄 글을 비운다.
        /// </summary>
        public void Reset()
        {
            SetQuery("");
            _scroll = Vector2.zero;
            _reveal = -1;
        }

        /// <summary>
        /// 문서의 글이 바뀌었음을 알린다.
        /// 입력값은 없으며, 다음에 그릴 때 줄을 다시 만들게 한다.
        /// </summary>
        public void Invalidate() => _stale = true;

        /// <summary>
        /// 글이 보이게 한다. 검색이나 접힌 묶음에 가려 있으면 검색을 지우고 묶음을 편다.
        /// entry(글의 위치)를 사용하며, 다음에 그릴 때 그 줄로 스크롤한다.
        /// </summary>
        public void Reveal(int entry) => _reveal = entry;

        /// <summary>
        /// 검색칸과 목록을 그리고 입력을 처리한다.
        /// rect, doc, errors(오류가 있는 글의 위치), editable을 사용하며, Selected와 스크롤, 접은 상태를 바꾼다.
        /// </summary>
        public void Draw(Rect rect, DialogueSourceDocument doc, HashSet<int> errors, bool editable)
        {
            EnsureStyles();
            if (_doc != doc) _stale = true;
            _doc = doc;
            _control = GUIUtility.GetControlID(FocusType.Keyboard);
            EditorGUI.DrawRect(rect, BACKGROUND);
            DrawSearch(new Rect(rect.x, rect.y, rect.width, SEARCH_HEIGHT));
            var view = new Rect(rect.x, rect.y + SEARCH_HEIGHT, rect.width, rect.height - SEARCH_HEIGHT);
            if (_reveal >= 0) ApplyReveal(view.height);
            if (_stale) Build();
            HandleInput(Event.current, view, editable);
            // 묶음을 접은 입력이 줄을 바꿨으면 바뀐 줄로 그린다.
            if (_stale) Build();
            DrawRows(view, errors);
        }

        /// <summary>
        /// 글을 같은 묶음에서 지금 보이는 앞이나 뒤 글을 넘어가게 옮긴다.
        /// entry와 direction(위는 -1, 아래는 1)을 사용하며, 옮길 곳이 있으면 Edit와 SelectRequested를 부른다.
        /// </summary>
        public void Move(int entry, int direction)
        {
            int target = NeighborOf(entry, direction);
            if (target < 0) return;
            Edit?.Invoke(direction < 0 ? "위로" : "아래로", d =>
            {
                for (int at = entry; at != target;) at = DialogueSourceEdits.MoveTop(d, at, direction);
            });
            SelectRequested?.Invoke(target);
            Reveal(target);
        }

        // ---------------------------------------------------------------- 줄 만들기

        /// <summary>
        /// 검색에 맞는 글을 묶음별로 모아 줄을 만든다. 묶음 안에서는 문서 순서를 따른다.
        /// 문서와 검색어, 접은 상태를 사용하며, _rows와 찾은 수를 바꾼다.
        /// </summary>
        private void Build()
        {
            _stale = false;
            _rows.Clear();
            var groups = new SortedDictionary<int, List<int>>();
            var bigCounts = new Dictionary<string, int>();
            _found = 0;
            for (int i = 0; i < _doc.Entries.Count; i++)
            {
                if (!Matches(i)) continue;
                _found++;
                if (!_doc.IsUiDocument) { _rows.Add(EntryRow(i)); continue; }
                var group = DialogueTextGroups.Of(_doc.Entries[i].Id);
                if (!groups.TryGetValue(group.Order, out List<int> list)) groups.Add(group.Order, list = new List<int>());
                list.Add(i);
                bigCounts.TryGetValue(group.Big, out int count);
                bigCounts[group.Big] = count + 1;
            }

            string lastBig = null;
            bool bigClosed = false;
            foreach (List<int> list in groups.Values)
            {
                var group = DialogueTextGroups.Of(_doc.Entries[list[0]].Id);
                if (group.Big != lastBig)
                {
                    lastBig = group.Big;
                    bigClosed = IsClosed(group.Big);
                    _rows.Add(new Row { Entry = -1, Big = true, Group = group.Big, Closed = bigClosed, Name = $"{group.Big} ({bigCounts[group.Big]})" });
                }
                if (bigClosed) continue;
                string key = SmallKey(group.Big, group.Small);
                bool closed = IsClosed(key);
                _rows.Add(new Row { Entry = -1, Group = key, Closed = closed, Name = $"{group.Small} ({list.Count})" });
                if (closed) continue;
                foreach (int i in list) _rows.Add(EntryRow(i));
            }
        }

        /// <summary>
        /// 글 하나의 줄을 만든다. 플래그는 제목을 본문 앞에 붙이고, 줄바꿈은 " / "로 바꾼다.
        /// entry를 사용하며, 줄을 반환한다.
        /// </summary>
        private Row EntryRow(int entry)
        {
            DialogueSourceEntry e = _doc.Entries[entry];
            string text = OneLine(string.Join("\n", e.Texts));
            string title = e.Get("title");
            if (title.Length > 0) text = text.Length > 0 ? title + " · " + text : title;
            if (text.Length > CONTENT_LENGTH) text = text.Substring(0, CONTENT_LENGTH);
            return new Row { Entry = entry, Name = e.Id, Content = text };
        }

        /// <summary>
        /// 여러 줄 글을 한 줄로 바꾼다.
        /// text를 사용하며, 줄바꿈과 줄바꿈 표기를 " / "로 바꾼 글을 반환한다.
        /// </summary>
        private static string OneLine(string text) => text.Replace("\\n", "\n").Replace("\n", " / ");

        /// <summary>
        /// 글이 검색에 맞는지 본다. 띄어 쓴 말이 이름, 본문, 메모 가운데에 모두 있어야 한다.
        /// entry와 검색어를 사용하며, 맞거나 검색어가 없으면 true를 반환한다.
        /// </summary>
        private bool Matches(int entry)
        {
            if (_words.Length == 0) return true;
            DialogueSourceEntry e = _doc.Entries[entry];
            string all = e.Id + "\n" + OneLine(string.Join("\n", e.Texts));
            foreach (string key in SEARCH_KEYS) all += "\n" + e.Get(key);
            foreach (string word in _words) if (all.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        /// <summary>
        /// 검색어를 바꾼다.
        /// query를 사용하며, 검색어와 띄어 쓴 말의 목록을 바꾸고 줄을 다시 만들게 한다.
        /// </summary>
        private void SetQuery(string query)
        {
            _query = query ?? "";
            _words = _query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            _stale = true;
        }

        /// <summary>
        /// 작은 묶음의 접은 상태를 저장할 이름을 만든다.
        /// big과 small을 사용하며, 두 이름을 이은 글을 반환한다.
        /// </summary>
        private static string SmallKey(string big, string small) => big + "/" + small;

        /// <summary>
        /// 묶음이 접혀 있는지 본다. 검색 중에는 찾은 글이 가려지지 않게 모두 편다.
        /// group을 사용하며, 접혀 있으면 true를 반환한다.
        /// </summary>
        private bool IsClosed(string group) => _words.Length == 0 && DialogueEditorPrefs.Instance.IsGroupClosed(group);

        /// <summary>
        /// 같은 묶음에서 검색에 맞는 앞이나 뒤 글을 찾는다.
        /// entry와 direction을 사용하며, 글의 위치(없으면 -1)를 반환한다.
        /// </summary>
        private int NeighborOf(int entry, int direction)
        {
            int order = OrderOf(entry);
            for (int i = entry + direction; i >= 0 && i < _doc.Entries.Count; i += direction)
                if (OrderOf(i) == order && Matches(i)) return i;
            return -1;
        }

        /// <summary>
        /// 글이 속한 묶음의 차례를 구한다.
        /// entry를 사용하며, 묶음 차례를 반환한다. 묶음이 없는 문서는 모두 0이다.
        /// </summary>
        private int OrderOf(int entry) => _doc.IsUiDocument ? DialogueTextGroups.Of(_doc.Entries[entry].Id).Order : 0;

        // ---------------------------------------------------------------- 그리기

        /// <summary>
        /// 글자 모양을 한 번 만든다.
        /// 입력값은 없으며, 이름, 내용, 묶음 제목의 모양을 바꾼다.
        /// </summary>
        private void EnsureStyles()
        {
            if (_name != null) return;
            _content = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, wordWrap = false, richText = false };
            _content.normal.textColor = new Color(0.86f, 0.86f, 0.86f);
            _name = new GUIStyle(_content);
            _name.normal.textColor = new Color(0.62f, 0.72f, 0.8f);
            _header = new GUIStyle(_content) { fontStyle = FontStyle.Bold };
        }

        /// <summary>
        /// 검색칸과 찾은 수를 그린다. 검색칸에서 위아래 방향키를 누르면 목록으로 넘어간다.
        /// rect를 사용하며, 검색어를 바꾼다.
        /// </summary>
        private void DrawSearch(Rect rect)
        {
            Event e = Event.current;
            if (_search.HasFocus() && e.type == EventType.KeyDown && (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow)) Focus();
            string query = _search.OnGUI(new Rect(rect.x + 6f, rect.y + 5f, rect.width - COUNT_WIDTH - 12f, 18f), _query);
            if (query != _query)
            {
                SetQuery(query);
                _scroll = Vector2.zero;
            }
            if (_stale) Build();
            string count = _words.Length > 0 ? $"{_found} / {_doc.Entries.Count}개" : $"{_doc.Entries.Count}개";
            GUI.Label(new Rect(rect.xMax - COUNT_WIDTH, rect.y + 3f, COUNT_WIDTH - 6f, ROW_HEIGHT), count, _content);
        }

        /// <summary>
        /// 화면에 보이는 줄만 그린다.
        /// view와 errors를 사용하며, 스크롤 위치를 바꾼다.
        /// </summary>
        private void DrawRows(Rect view, HashSet<int> errors)
        {
            float width = view.width - SCROLLBAR_WIDTH;
            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0f, 0f, width, _rows.Count * ROW_HEIGHT));
            if (Event.current.type == EventType.Repaint)
            {
                int first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / ROW_HEIGHT));
                int last = Mathf.Min(_rows.Count - 1, Mathf.FloorToInt((_scroll.y + view.height) / ROW_HEIGHT));
                for (int k = first; k <= last; k++) DrawRow(new Rect(0f, k * ROW_HEIGHT, width, ROW_HEIGHT), _rows[k], errors);
            }
            GUI.EndScrollView();
        }

        /// <summary>
        /// 줄 하나를 그린다. 오류가 있는 글은 붉게, 고른 글은 푸르게 칠한다.
        /// rect, row, errors를 사용한다.
        /// </summary>
        private void DrawRow(Rect rect, Row row, HashSet<int> errors)
        {
            var fill = new Rect(rect.x, rect.y, rect.width, rect.height - 1f);
            if (row.Entry < 0)
            {
                EditorGUI.DrawRect(fill, row.Big ? BIG_HEADER : SMALL_HEADER);
                float x = row.Big ? 6f : 6f + INDENT;
                GUI.Label(new Rect(x, rect.y, rect.width - x, rect.height), (row.Closed ? "▶ " : "▼ ") + row.Name, _header);
                return;
            }

            bool error = errors.Contains(row.Entry);
            if (error) EditorGUI.DrawRect(fill, ERROR);
            if (row.Entry == Selected) EditorGUI.DrawRect(error ? new Rect(fill.x, fill.y, 5f, fill.height) : fill, SELECTED);
            float left = _doc.IsUiDocument ? 6f + INDENT * 2f : 8f;
            float nameWidth = Mathf.Clamp(rect.width * NAME_RATIO, MIN_NAME_WIDTH, MAX_NAME_WIDTH);
            GUI.Label(new Rect(left, rect.y, nameWidth - 8f, rect.height), row.Name, _name);
            GUI.Label(new Rect(left + nameWidth, rect.y, rect.width - left - nameWidth, rect.height), row.Content, _content);
        }

        // ---------------------------------------------------------------- 입력

        /// <summary>
        /// 줄 누르기, 묶음 접기, 우클릭 메뉴, 위아래 방향키를 처리한다.
        /// e, view, editable을 사용하며, Selected와 접은 상태, 스크롤을 바꾼다.
        /// </summary>
        private void HandleInput(Event e, Rect view, bool editable)
        {
            if (e.type == EventType.KeyDown && HasFocus && (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow))
            {
                Step(e.keyCode == KeyCode.UpArrow ? -1 : 1, view.height);
                e.Use();
                return;
            }
            var area = new Rect(view.x, view.y, view.width - SCROLLBAR_WIDTH, view.height);
            if (e.type != EventType.MouseDown || !area.Contains(e.mousePosition)) return;
            Focus();
            int k = Mathf.FloorToInt((e.mousePosition.y - view.y + _scroll.y) / ROW_HEIGHT);
            if (k < _rows.Count && _rows[k].Entry >= 0)
            {
                Selected = _rows[k].Entry;
                if (e.button == 1) ShowMenu(Selected, editable);
            }
            else if (k < _rows.Count)
            {
                if (e.button == 0 && _words.Length == 0)
                {
                    DialogueEditorPrefs.Instance.SetGroupClosed(_rows[k].Group, !_rows[k].Closed);
                    _stale = true;
                }
            }
            else if (e.button == 1) ShowMenu(-1, editable);
            e.Use();
        }

        /// <summary>
        /// 목록이 키보드 입력을 받게 하고 글 칸의 입력을 끝낸다.
        /// 입력값은 없으며, 키보드 입력을 받는 칸을 바꾼다.
        /// </summary>
        private void Focus()
        {
            GUIUtility.keyboardControl = _control;
            EditorGUIUtility.editingTextField = false;
        }

        /// <summary>
        /// 보이는 글 가운데 앞이나 뒤 글을 고른다. 고른 글이 보이지 않으면 첫 글을 고른다.
        /// direction과 height(목록 높이)를 사용하며, Selected와 스크롤을 바꾼다.
        /// </summary>
        private void Step(int direction, float height)
        {
            int k = _rows.FindIndex(row => row.Entry >= 0 && row.Entry == Selected);
            if (k < 0)
            {
                k = 0;
                direction = 1;
            }
            else k += direction;
            while (k >= 0 && k < _rows.Count && _rows[k].Entry < 0) k += direction;
            if (k < 0 || k >= _rows.Count) return;
            Selected = _rows[k].Entry;
            ScrollTo(k, height);
        }

        /// <summary>
        /// 보여 달라고 한 글이 가려 있으면 검색을 지우고 묶음을 편 뒤 그 줄로 스크롤한다.
        /// height(목록 높이)와 _reveal을 사용하며, 검색어, 접은 상태, 스크롤을 바꾼다.
        /// </summary>
        private void ApplyReveal(float height)
        {
            int entry = _reveal;
            _reveal = -1;
            if (entry >= _doc.Entries.Count) return;
            if (!Matches(entry))
            {
                // 검색칸에 입력이 남아 있으면 지운 검색어가 되살아난다.
                if (_search.HasFocus()) DialogueEntryInspector.StopTyping();
                SetQuery("");
            }
            if (_doc.IsUiDocument && _words.Length == 0)
            {
                var group = DialogueTextGroups.Of(_doc.Entries[entry].Id);
                DialogueEditorPrefs.Instance.SetGroupClosed(group.Big, false);
                DialogueEditorPrefs.Instance.SetGroupClosed(SmallKey(group.Big, group.Small), false);
            }
            Build();
            ScrollTo(_rows.FindIndex(row => row.Entry == entry), height);
        }

        /// <summary>
        /// 줄이 화면 안에 들어올 만큼만 스크롤한다.
        /// row(줄 번호)와 height(목록 높이)를 사용하며, 스크롤 위치를 바꾼다.
        /// </summary>
        private void ScrollTo(int row, float height)
        {
            float top = row * ROW_HEIGHT;
            _scroll.y = Mathf.Clamp(_scroll.y, Mathf.Max(0f, top + ROW_HEIGHT - height), top);
        }

        /// <summary>
        /// 글의 추가, 위로, 아래로, 삭제 메뉴를 띄운다. 빈 곳이면 추가만 띄운다.
        /// entry(빈 곳이면 -1)와 editable을 사용하며, 고른 동작은 Edit나 DeleteRequested로 넘긴다.
        /// </summary>
        private void ShowMenu(int entry, bool editable)
        {
            var menu = new GenericMenu();
            AddItem(menu, "추가", editable, () => Add(entry));
            if (entry >= 0)
            {
                AddItem(menu, "위로", editable && NeighborOf(entry, -1) >= 0, () => Move(entry, -1));
                AddItem(menu, "아래로", editable && NeighborOf(entry, 1) >= 0, () => Move(entry, 1));
                menu.AddSeparator("");
                AddItem(menu, "삭제", editable, () => DeleteRequested?.Invoke(entry));
            }
            menu.ShowAsContext();
        }

        /// <summary>
        /// 메뉴 줄을 더한다. 쓸 수 없으면 흐리게 둔다.
        /// menu, label, enabled, action을 사용한다.
        /// </summary>
        private static void AddItem(GenericMenu menu, string label, bool enabled, GenericMenu.MenuFunction action)
        {
            if (enabled) menu.AddItem(new GUIContent(label), false, action);
            else menu.AddDisabledItem(new GUIContent(label));
        }

        /// <summary>
        /// 고른 글 바로 아래에 새 글을 만든다. 같은 묶음에 들어가도록 고른 글의 이름에 번호를 붙인다.
        /// after(고른 글의 위치, 없으면 -1)를 사용하며, Edit와 SelectRequested를 부른다.
        /// </summary>
        private void Add(int after)
        {
            string section = _doc.IsFlagDocument ? DialogueSourceDocument.SECTION_FLAG : DialogueSourceDocument.SECTION_UI;
            int created = -1;
            Edit?.Invoke("추가", d =>
            {
                string id = after >= 0 ? DialogueSourceEdits.UniqueId(d, section, d.Entries[after].Id) : null;
                created = DialogueSourceEdits.AddTop(d, section, after);
                if (id != null) d.Entries[created].Id = id;
            });
            if (created < 0) return;
            SelectRequested?.Invoke(created);
            Reveal(created);
        }
    }
}
