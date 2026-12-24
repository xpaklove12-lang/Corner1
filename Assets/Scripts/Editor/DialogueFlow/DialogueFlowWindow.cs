using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Tables;

using UnityEditor;
using UnityEditor.Localization;

namespace EyeMaze
{
    /// <summary>사건 흐름과 화면별 문구를 확인하고 Game 표에 언어별 수정을 모아 저장한다.</summary>
    public sealed class DialogueFlowWindow : EditorWindow
    {
        private const int UI = 3;
        private const int ALL = 4;
        private const int CHANGES = 5;
        private const int TIMES = 6;
        private static readonly string[] Pages = { "사건 인계", "동료 연락", "출동 분기", "UI 문구", "Game 전체", "수정 내역", "사건 시간" };

        [SerializeField] private DialogueChanges _changes = new DialogueChanges();
        [SerializeField] private DialogueCaseTimes _times = new DialogueCaseTimes();
        [SerializeField] private int _page;
        [SerializeField] private int _day;
        [SerializeField] private int _locale;
        [SerializeField] private int _selected;
        private StringTableCollection _game;
        private StringTable[] _tables;
        private string[] _languages;
        private string[] _dayNames;
        private CaseDay[] _days;
        private IReadOnlyList<DialogueFlow.Row> _rows;
        private DialogueCanvas _canvas;
        private string _error;
        private Vector2 _listScroll;
        private Vector2 _detailsScroll;
        private string _filter = "";
        private bool _list;
        private int _group;
        private string[] _groups;
        private Dictionary<long, List<string>> _screens;

        private DialogueFlow.Row Current => _selected >= 0 && _selected < _rows.Count ? _rows[_selected] : null;
        private StringTable Table => _tables[_locale];
        private int ChangeCount => _changes.Count + _times.Count;

        /// <summary>메뉴에서 Text 편집기를 열고 기존 창이 있으면 앞으로 가져온다.</summary>
        [MenuItem("Text 편집기/편집기 열기")]
        public static void Open() => GetWindow<DialogueFlowWindow>("Text 편집기").Show();

        /// <summary>메뉴에서 UI 문구 목록으로 바로 이동하고 기존 초안을 유지한다.</summary>
        [MenuItem("Text 편집기/UI 문구")]
        private static void OpenUi() => GetWindow<DialogueFlowWindow>("Text 편집기").Navigate(UI);

        /// <summary>선택한 사건과 기존 초안을 유지하고 사건 시간 탭을 연다.</summary>
        [MenuItem("Text 편집기/사건 시간")]
        private static void OpenTimes() => GetWindow<DialogueFlowWindow>("Text 편집기").Navigate(TIMES);

        void OnEnable()
        {
            titleContent = new GUIContent("Text 편집기");
            minSize = new Vector2(880, 500);
            saveChangesMessage = "수정한 사건 일시와 모든 언어의 문구를 저장할까요?";
            Undo.undoRedoPerformed += Repaint;
            Reload();
        }

        void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        void OnFocus() => Repaint();

        /// <summary>지정한 탭으로 이동해 목록과 선택 위치를 초기화한다.</summary>
        private void Navigate(int page)
        {
            _page = page;
            _selected = 0;
            _filter = "";
            _group = 0;
            _list = false;
            _listScroll = _detailsScroll = Vector2.zero;
            Reload();
        }

        /// <summary>Game 표, 사건 달력과 선택한 탭의 문구 참조를 다시 읽고 초안을 유지한다.</summary>
        private void Reload()
        {
            _error = null;
            hasUnsavedChanges = ChangeCount > 0;
            try
            {
                _game = LocalizationEditorSettings.GetStringTableCollection("Game");
                _tables = _game.StringTables.OrderByDescending(t => t.LocaleIdentifier.Code == "ko").ToArray();
                _languages = _tables.Select(t => t.LocaleIdentifier.Code.ToUpperInvariant()).ToArray();
                _locale = Mathf.Clamp(_locale, 0, _tables.Length - 1);
                _days = DialogueFlow.Days();
                _dayNames = _days.Select((day, i) => $"{i + 1}일차  ·  {day.Number}").ToArray();
                _day = Mathf.Clamp(_day, 0, _days.Length - 1);
                if (_page == TIMES)
                {
                    _rows = Array.Empty<DialogueFlow.Row>();
                    _canvas = null;
                    return;
                }
                if (_page < UI)
                {
                    _rows = new DialogueFlow(_game, _days[_day], _page).Rows;
                    _canvas = new DialogueCanvas(_rows, _locale != 0);
                }
                else
                {
                    if (_page == UI) ReadScreens();
                    else _times.ReadOwners(_days);
                    _rows = _game.SharedData.Entries
                        .Where(e => _page != UI || _screens.ContainsKey(e.Id))
                        .Select(e => new DialogueFlow.Row(-1, e.Key, "", e.Id)).ToArray();
                    if (_page == ALL)
                        _rows = _rows.OrderBy(row => DialogueTextGroups.Of(row.Title).Order).ToArray();
                    _canvas = null;
                }
                _selected = Mathf.Clamp(_selected, 0, _rows.Count - 1);
                if (_page == CHANGES) _selected = Array.FindIndex(_rows.ToArray(), r => _changes.Changed(r.Id));
            }
            catch (Exception ex)
            {
                _error = ex.Message;
            }
        }

        /// <summary>저장된 씬과 UI 프리팹에서 Game 참조를 찾아 화면별로 묶고 도표의 대사는 제외한다.</summary>
        private void ReadScreens()
        {
            _screens = new Dictionary<long, List<string>>();
            var spoken = new HashSet<long>();
            foreach (var day in DialogueFlow.Days())
                for (int i = 0; i < UI; i++)
                    foreach (var row in new DialogueFlow(_game, day, i).Rows)
                        if (!string.IsNullOrEmpty(row.Method) && row.Method != "CaseMessenger.CompleteTransfer" &&
                            row.Method != "CaseMessenger.Receive" && row.Method != "CaseMessenger.Reject") spoken.Add(row.Id);
            string guid = _game.SharedData.TableCollectionNameGuid.ToString("N");
            var reference = new Regex(@"m_TableCollectionName:\s*(?:GUID:" + guid + @"|Game)\s+m_TableEntryReference:\s+m_KeyId:\s*(\d+)\s+m_Key:[ \t]*([^\r\n]*)");
            var files = Directory.EnumerateFiles("Assets/Scenes/CoreLoop", "*.unity")
                .Concat(Directory.EnumerateFiles("Assets/Prefabs/UI", "*.prefab", SearchOption.AllDirectories));
            foreach (string file in files)
            {
                string screen = Path.GetFileNameWithoutExtension(file);
                foreach (Match match in reference.Matches(File.ReadAllText(file)))
                {
                    long id = long.Parse(match.Groups[1].Value);
                    if (id == 0) id = _game.SharedData.GetId(match.Groups[2].Value.Trim());
                    if (id == 0 || spoken.Contains(id)) continue;
                    if (!_screens.TryGetValue(id, out var names)) _screens[id] = names = new List<string>();
                    if (!names.Contains(screen)) names.Add(screen);
                }
            }
            _groups = new[] { "모든 화면" }.Concat(_screens.Values.SelectMany(list => list).Distinct().OrderBy(s => s)).ToArray();
            _group = Mathf.Clamp(_group, 0, _groups.Length - 1);
        }

        /// <summary>선택한 행의 상세 보기를 열고 이전 텍스트 입력 상태를 해제한다.</summary>
        private void Select(int index)
        {
            GUIUtility.keyboardControl = 0;
            _selected = index;
            _detailsScroll = Vector2.zero;
            Repaint();
        }

        /// <summary>모든 초안을 검사해 문제가 있는 항목을 열거나 언어별 Game 표를 일괄 저장한다.</summary>
        public override void SaveChanges()
        {
            if (ChangeCount == 0) return;
            int count = ChangeCount;
            string error = _times.Validate();
            if (error != null)
            {
                Navigate(TIMES);
                EditorUtility.DisplayDialog("저장할 수 없습니다", error, "확인");
                return;
            }
            error = _changes.Validate(_tables[0], out long id);
            if (error != null)
            {
                Navigate(CHANGES);
                Select(Array.FindIndex(_rows.ToArray(), r => r.Id == id));
                EditorUtility.DisplayDialog("저장할 수 없습니다", error, "확인");
                return;
            }
            if (_changes.Count > 0) _changes.Save();
            _times.Save();
            base.SaveChanges();
            if (_page == CHANGES) _selected = -1;
            ShowNotification(new GUIContent($"{count}개 변경 저장 완료"));
        }

        /// <summary>창 닫기에서 버리기를 선택하면 모든 초안을 폐기한다.</summary>
        public override void DiscardChanges()
        {
            _changes.Clear();
            _times.Clear();
            base.DiscardChanges();
        }

        void OnGUI()
        {
            if (_game == null && _error == null) Reload();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int page = GUILayout.Toolbar(_page, Pages, EditorStyles.toolbarButton, GUILayout.Width(570));
                if (page != _page)
                {
                    GUIUtility.keyboardControl = 0;
                    Navigate(page);
                    GUIUtility.ExitGUI();
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("새로고침", EditorStyles.toolbarButton, GUILayout.Width(80)))
                {
                    GUIUtility.keyboardControl = 0;
                    Reload();
                    GUIUtility.ExitGUI();
                }
                using (new EditorGUI.DisabledScope(ChangeCount == 0 || _error != null))
                {
                    if (GUILayout.Button($"전체 저장  ({ChangeCount})   Ctrl+S", EditorStyles.toolbarButton, GUILayout.Width(165)))
                    {
                        SaveChanges();
                        GUIUtility.ExitGUI();
                    }
                }
            }
            if (_error != null)
            {
                EditorGUILayout.HelpBox(_error, MessageType.Error);
                return;
            }
            if (Event.current.type == EventType.KeyDown && Event.current.control && Event.current.keyCode == KeyCode.S)
            {
                SaveChanges();
                Event.current.Use();
                GUIUtility.ExitGUI();
            }
            if (_page == TIMES)
            {
                _day = _times.Draw(_days, _day, _tables, _changes);
                hasUnsavedChanges = ChangeCount > 0;
                return;
            }
            if (_page == CHANGES && _times.Count > 0 && GUILayout.Button($"사건 일시 {_times.Count}건 변경  ·  사건 시간에서 확인"))
            {
                Navigate(TIMES);
                GUIUtility.ExitGUI();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(position.width - Mathf.Clamp(position.width * 0.31f, 330, 480))))
                {
                    DrawTools();
                    if (_canvas == null || _list) DrawList();
                    else
                    {
                        Rect area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                        int clicked = _canvas.Draw(area, _selected, CardText);
                        if (clicked >= 0)
                        {
                            Select(clicked);
                            GUIUtility.ExitGUI();
                        }
                        if (Event.current.type == EventType.Used) Repaint();
                        GUILayout.Label("휠 확대 · 빈 곳 이동 · 카드 드래그 배치 · 두 번 클릭 집중 · 보라색 우회 경로", EditorStyles.centeredGreyMiniLabel);
                    }
                }
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    DrawDetails();
            }
        }

        /// <summary>일차, 화면, 비교 언어와 도표 보기 도구를 표시하고 선택을 적용한다.</summary>
        private void DrawTools()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (_canvas != null || _page == ALL || _page == CHANGES)
                {
                    if (_canvas == null) GUILayout.Label("공용 문구 미리보기", EditorStyles.miniLabel);
                    int day = EditorGUILayout.Popup(_day, _dayNames, EditorStyles.toolbarPopup, GUILayout.Width(140));
                    if (day != _day)
                    {
                        _day = day;
                        if (_canvas != null) Navigate(_page);
                        GUIUtility.ExitGUI();
                    }
                }
                if (_canvas != null)
                {
                    if (GUILayout.Button(_list ? "도표" : "목록", EditorStyles.toolbarButton))
                    {
                        _list = !_list;
                        if (!_list) _canvas.Focus(_selected);
                        GUIUtility.ExitGUI();
                    }
                    if (!_list)
                    {
                        if (GUILayout.Button("모두 보기", EditorStyles.toolbarButton)) _canvas.Fit();
                        if (GUILayout.Button("선택 보기", EditorStyles.toolbarButton)) _canvas.Focus(_selected);
                    }
                }
                if (_page == UI)
                {
                    int group = EditorGUILayout.Popup(_group, _groups, EditorStyles.toolbarPopup, GUILayout.Width(155));
                    if (group != _group)
                    {
                        _group = group;
                        _listScroll = Vector2.zero;
                        Select(Array.FindIndex(_rows.ToArray(), r => _group == 0 || _screens[r.Id].Contains(_groups[_group])));
                    }
                }
                GUILayout.FlexibleSpace();
                int language = GUILayout.Toolbar(_locale, _languages, EditorStyles.toolbarButton, GUILayout.Width(132));
                if (language != _locale)
                {
                    bool resize = _locale == 0 || language == 0;
                    _locale = language;
                    if (_canvas != null && resize)
                    {
                        _canvas = new DialogueCanvas(_rows, _locale != 0);
                        _canvas.Focus(_selected);
                    }
                    GUIUtility.ExitGUI();
                }
            }
        }

        /// <summary>주어진 행의 한국어 초안과 선택한 비교 언어의 초안을 카드용으로 반환한다.</summary>
        private string[] CardText(int index)
        {
            long id = _rows[index].Id;
            if (id == 0) return Array.Empty<string>();
            string ko = (_changes.Changed(id) ? "* " : "") + "KO    " + Preview(_tables[0], id, _changes.Text(_tables[0], id));
            if (_locale == 0) return new[] { ko };
            string other = _changes.Text(Table, id);
            return new[] { ko, _languages[_locale] + "    " + (other == "" ? "미번역" : Preview(Table, id, other)) };
        }

        /// <summary>문구 id에 연결된 사건과 언어 table에 맞춰 text의 날짜 및 시각 표식을 바꾼 문구를 반환한다.</summary>
        private string Preview(StringTable table, long id, string text)
        {
            if (!text.Contains(CaseTime.DATE_TOKEN) && !text.Contains(CaseTime.TIME_TOKEN)) return text;
            CaseDay day = _page == ALL || _page == CHANGES ? _times.Owner(id, _days[_day]) : _days[_day];
            return _times.Preview(day, table, _changes).Expand(text);
        }

        /// <summary>검색과 화면 필터를 적용해 키와 언어별 문구를 선택할 수 있는 목록을 그린다.</summary>
        private void DrawList()
        {
            string search = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField);
            if (search != _filter)
            {
                _filter = search;
                _listScroll = Vector2.zero;
            }
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
            string[] words = _filter.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            int groupOrder = -1;
            bool folded = false;
            int shown = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (_page == CHANGES && !_changes.Changed(row.Id)) continue;
                if (_page == UI && _group != 0 && !_screens[row.Id].Contains(_groups[_group])) continue;
                string key = row.Id == 0 ? "" : _game.SharedData.GetEntry(row.Id)?.Key;
                if (words.Length > 0)
                {
                    string note = row.Id == 0 ? "" : _game.SharedData.GetEntry(row.Id)?.Metadata.GetMetadata<Comment>()?.CommentText;
                    string content = row.Id == 0 ? "" : string.Join(" ", _tables.Select(t => _changes.Text(t, row.Id)));
                    string searchText = string.Join(" ", key, row.Title, row.Method, note, content);
                    if (words.Any(word => searchText.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                }
                if (_page == ALL)
                {
                    var group = DialogueTextGroups.Of(row.Title);
                    if (groupOrder != group.Order)
                    {
                        groupOrder = group.Order;
                        string title = group.Big + "  /  " + group.Small;
                        string pref = "EyeMaze.TextEditor." + title;
                        bool open = words.Length > 0 || EditorPrefs.GetBool(pref, true);
                        bool next = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
                        if (open != next && words.Length == 0) EditorPrefs.SetBool(pref, next);
                        folded = !open;
                    }
                }
                shown++;
                if (folded) continue;
                string[] lines = CardText(i);
                Rect rect = EditorGUILayout.GetControlRect(false, 27 + 21 * lines.Length);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    Select(i);
                    GUIUtility.ExitGUI();
                }
                if (i == _selected || shown % 2 == 0)
                    EditorGUI.DrawRect(rect, new Color(0.25f, 0.55f, 0.88f, i == _selected ? 0.35f : 0.07f));
                var label = new Rect(rect.x + 8, rect.y + 3, rect.width - 16, 20);
                EditorGUI.LabelField(label, row.Title, EditorStyles.boldLabel);
                foreach (string line in lines)
                {
                    label.y += 21;
                    EditorGUI.LabelField(label, line.Replace('\n', ' '));
                }
            }
            EditorGUILayout.EndScrollView();
            GUILayout.Label($"{shown}개 항목", EditorStyles.centeredGreyMiniLabel);
        }

        /// <summary>선택한 문구를 언어별로 함께 표시하고 수정값과 개별 되돌리기를 초안에 반영한다.</summary>
        private void DrawDetails()
        {
            var row = Current;
            if (row == null)
            {
                GUILayout.Label("선택한 문구가 없습니다.", EditorStyles.centeredGreyMiniLabel);
                return;
            }
            _detailsScroll = EditorGUILayout.BeginScrollView(_detailsScroll);
            GUILayout.Space(6);
            GUILayout.Label(row.Title, EditorStyles.boldLabel);
            if (_page < UI && GUILayout.Button($"사건 시간  ·  {_days[_day].Number}   {_times.Value(_days[_day]):yyyy-MM-dd HH:mm}"))
            {
                Navigate(TIMES);
                GUIUtility.ExitGUI();
            }
            if (!string.IsNullOrEmpty(row.Method) && GUILayout.Button(row.Method + "()   ↗", GUILayout.Height(24))) OpenMethod(row.Method);
            if (row.Id != 0)
            {
                if (_page < UI) EditorGUILayout.SelectableLabel(_game.SharedData.GetEntry(row.Id)?.Key, EditorStyles.miniLabel, GUILayout.Height(18));
                if (_page == UI) GUILayout.Label(string.Join("  /  ", _screens[row.Id]), EditorStyles.wordWrappedMiniLabel);
                var style = new GUIStyle(EditorStyles.textArea) { wordWrap = true, padding = new RectOffset(7, 7, 7, 7) };
                for (int i = 0; i < _tables.Length; i++)
                {
                    StringTable table = _tables[i];
                    string text = _changes.Text(table, row.Id);
                    bool changed = _changes.Changed(row.Id, table);
                    GUILayout.Space(8);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(_languages[i] + (i == 0 ? "   원문" : text == "" ? "   미번역 · 한국어 대체" : "   번역") + (changed ? "   *" : ""), EditorStyles.boldLabel);
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button("표 위치", EditorStyles.miniButton)) EditorGUIUtility.PingObject(table);
                        using (new EditorGUI.DisabledScope(!changed))
                        {
                            if (GUILayout.Button("되돌리기", EditorStyles.miniButton))
                            {
                                GUIUtility.keyboardControl = 0;
                                _changes.Revert(table, row.Id);
                                hasUnsavedChanges = ChangeCount > 0;
                                GUIUtility.ExitGUI();
                            }
                        }
                    }
                    string value = EditorGUILayout.TextArea(text, style, GUILayout.MinHeight(86));
                    if (row.UsesCaseTime)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            if (GUILayout.Button("날짜 추가  [date]", EditorStyles.miniButton)) value += CaseTime.DATE_TOKEN;
                            if (GUILayout.Button("시각 추가  [time]", EditorStyles.miniButton)) value += CaseTime.TIME_TOKEN;
                        }
                    }
                    if (value != text)
                    {
                        _changes.Set(table, row.Id, value);
                        hasUnsavedChanges = ChangeCount > 0;
                    }
                    string preview = Preview(table, row.Id, value);
                    if (preview != value) EditorGUILayout.HelpBox(preview, MessageType.None);
                }
                EditorGUILayout.HelpBox("같은 키를 쓰는 모든 화면에 반영됩니다. 수정 내역에서 검토한 뒤 전체 저장하세요.", MessageType.Info);
            }
            else if (row.Branch) EditorGUILayout.HelpBox("이 조건에서 이어지는 대사와 이벤트는 화살표를 따라 확인하세요.", MessageType.Info);
            EditorGUILayout.EndScrollView();
        }

        /// <summary>처리 클래스와 메서드 이름으로 수사 스크립트를 찾아 선언 위치를 연다.</summary>
        private static void OpenMethod(string method)
        {
            string[] parts = method.Split('.');
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/Runtime/Investigation/" + parts[0] + ".cs");
            if (!script) return;
            string[] lines = script.text.Split('\n');
            int index = Array.FindIndex(lines, line => Regex.IsMatch(line, @"\bvoid\s+" + parts[1] + @"\s*\("));
            AssetDatabase.OpenAsset(script, Math.Max(1, index + 1));
        }
    }
}
