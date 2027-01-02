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
    /// <summary>사건 흐름과 화면별 문구를 확인하고 번역 표에 언어별 수정을 모아 저장한다.</summary>
    public sealed class DialogueFlowWindow : EditorWindow
    {
        private const int UI = 3;
        private const int ALL = 4;
        private const int CHANGES = 5;
        private const int TIMES = 6;
        private const double TYPING_PAUSE = 1;
        private static readonly string[] Pages = { "사건 인계", "동료 연락", "출동 분기", "UI 문구", "표 전체", "수정 내역", "사건 시간" };

        [SerializeField] private DialogueChanges _changes = new DialogueChanges();
        [SerializeField] private DialogueCaseTimes _times = new DialogueCaseTimes();
        [SerializeField] private int _page;
        [SerializeField] private int _day;
        [SerializeField] private int _dayFilter;
        [SerializeField] private int _useFilter;
        [SerializeField] private CaseStage _previewStage;
        [SerializeField] private int _locale;
        [SerializeField] private int _selected;
        private DialogueTables _game;
        private StringTable[] _tables;
        private string[] _languages;
        private string[] _dayNames;
        private string[] _dayFilters;
        private string[] _useNames;
        private int[] _useValues;
        private DialogueTextGroups _textGroups;
        private CaseDay[] _days;
        private IReadOnlyList<DialogueFlow.Row> _rows;
        private DialogueCanvas _canvas;
        private CaseDay _clockListDay;
        private IReadOnlyList<CaseClockNode> _clockListNodes;
        private readonly List<(int page, DialogueFlow.Row row, string title)> _clockList = new();
        private string _error;
        private Vector2 _listScroll;
        private Vector2 _detailsScroll;
        private string _filter = "";
        private bool _list;
        private int _group;
        private string[] _groups;
        private Dictionary<long, List<string>> _screens;
        private int _undoGroup;
        private int _typingControl;
        private double _typingTime = double.MinValue;
        private bool _endTyping;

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
            Undo.undoRedoPerformed += ApplyUndo;
            Reload();
        }

        void OnDisable() => Undo.undoRedoPerformed -= ApplyUndo;

        void OnDestroy() => Undo.ClearUndo(this);

        void OnFocus() => Repaint();

        /// <summary>
        /// 초안을 바꾸는 동작 change를 실행하고 되돌리기 이름 title로 기록한다.
        /// 같은 입력 칸에서 TYPING_PAUSE초 안에 이어진 수정은 앞의 _undoGroup에 합쳐 한 번에 되돌린다.
        /// </summary>
        private void RecordEdit(string title, Action change)
        {
            double now = EditorApplication.timeSinceStartup;
            if (_typingControl != GUIUtility.keyboardControl || now - _typingTime > TYPING_PAUSE)
            {
                Undo.IncrementCurrentGroup();
                _undoGroup = Undo.GetCurrentGroup();
            }
            _typingControl = GUIUtility.keyboardControl;
            _typingTime = now;
            Undo.RecordObject(this, title);
            change();
            // 탭 이동처럼 뒤에 이어지는 변화가 섞이지 않게 바로 기록을 끝낸다.
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(_undoGroup);
        }

        /// <summary>다음 수정이 앞의 입력과 따로 되돌아가도록 이어 치던 상태를 _typingTime에서 지운다.</summary>
        private void BreakTyping() => _typingTime = double.MinValue;

        /// <summary>되돌리기나 다시 실행 뒤 표와 초안을 다시 읽고, 노드가 늘거나 줄어도 보던 문구를 _selected로 유지한다.</summary>
        private void ApplyUndo()
        {
            var row = _error == null ? Current : null;
            BreakTyping();
            _endTyping = true;
            Reload();
            if (row == null || _error != null || (_page == CHANGES && !_changes.Changed(row.Id))) return;
            int index = Array.FindIndex(_rows.ToArray(), r => r.Id == row.Id && r.Cue == row.Cue && r.Stage == row.Stage && r.IsTime == row.IsTime && r.Title == row.Title);
            // 추가한 시간 노드가 사라지면 연결돼 있던 대사를 고른다.
            if (index < 0 && row.Cue != null) index = Array.FindIndex(_rows.ToArray(), r => r.Cue == row.Cue);
            if (index >= 0) _selected = index;
        }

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
            if (_page == ALL && _error == null) SelectFirstShown();
        }

        /// <summary>번역 표, 사건 달력과 선택한 탭의 문구 참조를 다시 읽고 초안을 유지한다.</summary>
        private void Reload()
        {
            _clockListDay = null;
            Repaint();
            _error = null;
            hasUnsavedChanges = ChangeCount > 0;
            try
            {
                _game = new DialogueTables();
                _changes.Tables = _game;
                _changes.Record = RecordEdit;
                _times.Record = RecordEdit;
                _tables = LocalizationEditorSettings.GetStringTableCollection("Game").StringTables.OrderByDescending(t => t.LocaleIdentifier.Code == "ko").ToArray();
                _languages = _tables.Select(t => t.LocaleIdentifier.Code.ToUpperInvariant()).ToArray();
                _locale = Mathf.Clamp(_locale, 0, _tables.Length - 1);
                _days = DialogueFlow.Days();
                _dayNames = _days.Select((day, i) => $"{i + 1}일차  ·  {day.Number}").ToArray();
                _day = Mathf.Clamp(_day, 0, _days.Length - 1);
                _dayFilters = new[] { "전체", "공용" }.Concat(_days.Select((_, i) => $"{i + 1}일차")).ToArray();
                _dayFilter = Mathf.Clamp(_dayFilter, 0, _dayFilters.Length - 1);
                if (_page == TIMES)
                {
                    _rows = Array.Empty<DialogueFlow.Row>();
                    _canvas = null;
                    return;
                }
                if (_page < UI)
                {
                    _rows = new DialogueFlow(_game, _days[_day], _page, _times.Nodes(_days[_day])).Rows;
                    _canvas = new DialogueCanvas(_rows, _locale != 0);
                }
                else
                {
                    if (_page == UI) ReadScreens();
                    else _textGroups = new DialogueTextGroups(_game, _days);
                    _rows = _game.Entries
                        .Where(e => _page != UI || _screens.ContainsKey(e.Id))
                        .Select(e => new DialogueFlow.Row(-1, e.Key, "", e.Id)).ToArray();
                    if (_page == ALL) ApplyDay();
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

        /// <summary>저장된 씬과 UI 프리팹에서 번역 참조를 찾아 화면별로 묶고 도표의 대사는 제외한다.</summary>
        private void ReadScreens()
        {
            _screens = new Dictionary<long, List<string>>();
            var spoken = new HashSet<long>();
            foreach (var day in DialogueFlow.Days())
                for (int i = 0; i < UI; i++)
                    foreach (var row in new DialogueFlow(_game, day, i).Rows)
                        if (!string.IsNullOrEmpty(row.Method) && row.Method != "CaseMessenger.CompleteTransfer" &&
                            row.Method != "CaseMessenger.Receive" && row.Method != "CaseMessenger.Reject") spoken.Add(row.Id);
            var reference = new Regex(@"m_TableCollectionName:\s*(?:GUID:[0-9a-fA-F]{32}|[\w]+)\s+m_TableEntryReference:\s+m_KeyId:\s*(\d+)\s+m_Key:[ \t]*([^\r\n]*)");
            var files = Directory.EnumerateFiles("Assets/Scenes/CoreLoop", "*.unity")
                .Concat(Directory.EnumerateFiles("Assets/Prefabs/UI", "*.prefab", SearchOption.AllDirectories));
            foreach (string file in files)
            {
                string screen = Path.GetFileNameWithoutExtension(file);
                foreach (Match match in reference.Matches(File.ReadAllText(file)))
                {
                    long id = long.Parse(match.Groups[1].Value);
                    if (id == 0) id = _game.GetId(match.Groups[2].Value.Trim());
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

        /// <summary>표 전체에서 문구 row가 고른 일차 _dayFilter에 들어가는지 반환한다. 맨 앞의 전체는 모두 포함한다.</summary>
        private bool InDay(DialogueFlow.Row row) => _dayFilter == 0 || _textGroups.Belongs(row.Id, _dayFilter - 1);

        /// <summary>표 전체에서 문구 row가 고른 일차와 용도 _useFilter에 모두 들어가는지 반환한다.</summary>
        private bool InList(DialogueFlow.Row row) => InDay(row) && (_useFilter == 0 || _textGroups.UseOf(row.Id) == _useFilter - 1);

        /// <summary>
        /// 고른 일차 _dayFilter에 맞춰 목록의 차례와 용도 선택지를 정한다.
        /// _rows는 그 일차의 글을 함께 쓰는 다른 일차의 글보다 앞에 두고, 글이 있는 용도만 글 수와 함께 _useNames와 _useValues에 넣는다. 고른 용도에 글이 없으면 전체로 돌린다.
        /// </summary>
        private void ApplyDay()
        {
            _rows = _rows
                .OrderBy(row => _dayFilter > 0 && _textGroups.DayOf(row.Id) != _dayFilter - 1)
                .ThenBy(row => _textGroups.Of(row.Id).Order).ToArray();
            var uses = _rows.Where(InDay).GroupBy(row => _textGroups.UseOf(row.Id)).OrderBy(g => g.Key).ToArray();
            _useNames = uses.Select(g => $"{DialogueTextGroups.Uses[g.Key]} ({g.Count()})").Prepend("모든 용도").ToArray();
            _useValues = uses.Select(g => g.Key + 1).Prepend(0).ToArray();
            if (!_useValues.Contains(_useFilter)) _useFilter = 0;
        }

        /// <summary>고른 일차와 용도의 첫 문구를 선택하고 목록을 맨 위로 올린다.</summary>
        private void SelectFirstShown()
        {
            _listScroll = Vector2.zero;
            Select(Array.FindIndex(_rows.ToArray(), InList));
        }

        /// <summary>선택한 사건을 유지하고 단계 stage의 시간 노드가 있는 탭으로 이동해 노드와 연결 동작을 보여 준다.</summary>
        private void FocusTimeNode(CaseStage stage)
        {
            int page = stage == CaseStage.Start ? 0 : stage == CaseStage.FirstReading ? 1 : 2;
            if (_page != page) Navigate(page);
            if (_error != null) return;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (!_rows[i].IsTime || _rows[i].Cue != null || _rows[i].Stage != stage) continue;
                _list = false;
                Select(i);
                _canvas.Focus(i);
                return;
            }
        }

        /// <summary>현재 사건의 진행 시각과 수정 여부를 표시하고 누른 단계의 시간 노드로 이동한다.</summary>
        private void DrawTimeLinks()
        {
            CaseDay day = _days[_day];
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                for (CaseStage stage = CaseStage.Start; stage <= CaseStage.AutopsyReceived; stage++)
                {
                    string name = DialogueCaseTimes.StageNames[(int)stage];
                    string mark = _times.ClockChanged(day, stage) ? "*" : "";
                    DateTime value = _times.Value(day, stage);
                    string label = $"{name}  {value:HH:mm}{mark}";
                    string tooltip = $"{name}  {value:yyyy-MM-dd HH:mm}  ·  시간 노드로 이동";
                    bool active = Current != null && Current.IsTime && Current.Cue == null && Current.Stage == stage;
                    if (GUILayout.Toggle(active, new GUIContent(label, tooltip), EditorStyles.toolbarButton) == active)
                        continue;
                    FocusTimeNode(stage);
                    GUIUtility.ExitGUI();
                }
            }
        }

        /// <summary>모든 초안을 검사해 문제가 있는 항목을 열거나 번역 표와 사건 일시를 한 번에 되돌릴 수 있게 일괄 저장한다.</summary>
        public override void SaveChanges()
        {
            if (ChangeCount == 0) return;
            int count = ChangeCount;
            string error = _times.Validate(_game);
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
            BreakTyping();
            RecordEdit("Text 편집기 전체 저장", () =>
            {
                if (_changes.Count > 0) _changes.Save();
                _times.Save();
            });
            BreakTyping();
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
            if (_endTyping)
            {
                // 치던 칸이 되돌리기 전 글자를 계속 들고 있지 않게 입력을 끝낸다.
                _endTyping = false;
                GUIUtility.keyboardControl = 0;
                EditorGUIUtility.editingTextField = false;
            }
            if (Event.current.type == EventType.MouseDown) BreakTyping();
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
                _day = _times.Draw(_days, _day, _tables, _changes, DrawAddedClocks);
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
                    if (_canvas != null) DrawTimeLinks();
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
                        GUILayout.Label("휠 확대 · 카드 드래그 · 두 번 클릭 집중 · 청록색 시간 수정 · 보라색 우회", EditorStyles.centeredGreyMiniLabel);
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
                if (_page == ALL)
                {
                    int filter = EditorGUILayout.Popup(_dayFilter, _dayFilters, EditorStyles.toolbarPopup, GUILayout.Width(80));
                    int use = EditorGUILayout.IntPopup(_useFilter, _useNames, _useValues, EditorStyles.toolbarPopup, GUILayout.Width(130));
                    if (filter != _dayFilter || use != _useFilter)
                    {
                        _dayFilter = filter;
                        _useFilter = use;
                        ApplyDay();
                        SelectFirstShown();
                        GUIUtility.ExitGUI();
                    }
                }
                if (_canvas != null)
                {
                    int day = EditorGUILayout.Popup(_day, _dayNames, EditorStyles.toolbarPopup, GUILayout.Width(140));
                    if (day != _day)
                    {
                        _day = day;
                        Navigate(_page);
                        GUIUtility.ExitGUI();
                    }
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
            var row = _rows[index];
            if (row.IsTime)
            {
                CaseDay day = _days[_day];
                string mark = _times.ClockChanged(day, row.Stage, row.Cue) ? " *" : "";
                string current = $"{_times.Value(day, row.Stage, row.Cue):yyyy-MM-dd HH:mm}{mark}";
                if (row.Cue == null && row.Stage == CaseStage.Start) return new[] { current };
                DateTime before = row.Cue != null ? _times.Value(day, row.Stage, _rows[row.Parent].PreviousCue) :
                    _times.Value(day, row.Stage - 1);
                return new[] { $"{before:yyyy-MM-dd HH:mm}", "→ " + current };
            }
            long id = _rows[index].Id;
            if (id == 0) return Array.Empty<string>();
            string ko = (_changes.Changed(id) ? "* " : "") + "KO    " + Preview(_tables[0], _rows[index], _changes.Text(_tables[0], id));
            if (_locale == 0) return new[] { ko };
            string other = _changes.Text(Table, id);
            return new[] { ko, _languages[_locale] + "    " + (other == "" ? "미번역" : Preview(Table, _rows[index], other)) };
        }

        /// <summary>문구 text에 날짜나 시각 표식이 있는지 반환한다.</summary>
        private static bool HasTime(string text) => text.Contains(CaseTime.DATE_TOKEN) || text.Contains(CaseTime.TIME_TOKEN);

        /// <summary>목록에서 문구 id의 날짜를 어느 사건으로 보여 줄지 _days의 번호로 반환한다. 고른 일차, 글의 원래 일차, 1일차 순으로 정한다.</summary>
        private int PreviewDay(long id)
        {
            int day = _page == ALL && _dayFilter > 1 ? _dayFilter - 1 : _textGroups.DayOf(id);
            return Mathf.Max(0, day - 1);
        }

        /// <summary>목록에서 고른 문구 id에 날짜나 시각이 있으면 미리보기의 사건 단계 _previewStage를 고르게 한다.</summary>
        private void DrawPreviewStage(long id)
        {
            if (!_tables.Any(table => HasTime(_changes.Text(table, id)))) return;
            GUILayout.Space(8);
            _previewStage = (CaseStage)EditorGUILayout.Popup($"시각 미리보기  ·  {PreviewDay(id) + 1}일차", (int)_previewStage, DialogueCaseTimes.StageNames);
        }

        /// <summary>문구 row에 연결된 사건과 단계, 언어 table에 맞춰 text의 날짜 및 시각 표식을 바꾼 문구를 반환한다.</summary>
        private string Preview(StringTable table, DialogueFlow.Row row, string text)
        {
            if (!HasTime(text)) return text;
            bool list = _page == ALL || _page == CHANGES;
            CaseDay day = _days[list ? PreviewDay(row.Id) : _day];
            string cue = null;
            if (!list && row.Cue != null)
                cue = _times.Nodes(day).Any(node => node.Point == row.Cue) ? row.Cue : row.PreviousCue;
            return _times.Preview(day, table, _changes, list ? _previewStage : row.Stage, cue).Expand(text);
        }

        /// <summary>대사 지점 cue로 도표를 열고 selectClock에 따라 시간 노드나 원본 대사를 선택한다.</summary>
        private void FocusCue(int page, string cue, bool selectClock)
        {
            Navigate(page);
            if (_error != null) return;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Cue != cue || _rows[i].IsTime != selectClock) continue;
                Select(i);
                _canvas.Focus(i);
                return;
            }
        }

        /// <summary>사건 day의 추가 노드를 대사 순서로 표시하고 누른 지점의 도표와 시각 편집창을 연다.</summary>
        private void DrawAddedClocks(CaseDay day)
        {
            var nodes = _times.Nodes(day);
            if (nodes.Count == 0) return;
            if (_clockListDay != day || _clockListNodes != nodes)
            {
                _clockList.Clear();
                for (int page = 0; page < UI; page++)
                {
                    var rows = new DialogueFlow(_game, day, page, nodes).Rows;
                    foreach (var row in rows)
                    {
                        if (!row.IsTime || row.Cue == null) continue;
                        string title = rows[row.Parent].Title;
                        if (page == 1) title = (row.Cue.StartsWith("case.field.") ? "현장팀" : "감식반") + "  ·  " + title;
                        _clockList.Add((page, row, title));
                    }
                }
                _clockListDay = day;
                _clockListNodes = nodes;
            }
            GUILayout.Space(10);
            GUILayout.Label("추가한 시간 노드  ·  누르면 해당 대사로 이동", EditorStyles.boldLabel);
            foreach (var item in _clockList)
            {
                var row = item.row;
                string mark = _times.ClockChanged(day, row.Stage, row.Cue) ? " *" : "";
                if (!GUILayout.Button($"{_times.Value(day, row.Stage, row.Cue):yyyy-MM-dd HH:mm}{mark}    {Pages[item.page]}   /   {item.title}")) continue;
                _day = Array.IndexOf(_days, day);
                FocusCue(item.page, row.Cue, true);
                GUIUtility.ExitGUI();
            }
        }

        /// <summary>선택된 대사 row에서 시각 연결을 열거나 이전 시각을 초기값으로 새 노드를 붙인다.</summary>
        private void DrawCueButton(DialogueFlow.Row row)
        {
            CaseDay day = _days[_day];
            bool exists = _times.Nodes(day).Any(node => node.Point == row.Cue);
            string label = exists ? $"연결한 시간 노드 열기   {_times.Value(day, row.Stage, row.Cue):yyyy-MM-dd HH:mm}" : "+ 시간 노드 추가";
            if (!GUILayout.Button(label, GUILayout.Height(26))) return;
            if (!exists) _times.SetNode(day, row.Cue, _times.Value(day, row.Stage, row.PreviousCue));
            FocusCue(_page, row.Cue, true);
            GUIUtility.ExitGUI();
        }

        /// <summary>문구 row가 지금 탭의 필터에 들어가고 검색어 words를 키, 제목, 메모, 번역 가운데 모두 포함하는지 반환한다.</summary>
        private bool Shows(DialogueFlow.Row row, string[] words)
        {
            if (_page == CHANGES && !_changes.Changed(row.Id)) return false;
            if (_page == UI && _group != 0 && !_screens[row.Id].Contains(_groups[_group])) return false;
            if (_page == ALL && !InList(row)) return false;
            if (words.Length == 0) return true;
            var entry = row.Id == 0 ? null : _game.GetEntry(row.Id);
            string note = entry?.Metadata.GetMetadata<Comment>()?.CommentText;
            string content = row.Id == 0 ? "" : string.Join(" ", _tables.Select(t => _changes.Text(t, row.Id)));
            string searchText = string.Join(" ", entry?.Key, row.Title, row.Method, note, content);
            return words.All(word => searchText.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// 묶음 제목 title과 글 수 count를 진한 띠로 그리고, 누르면 접은 상태를 로컬에 저장한다.
        /// 검색 중(searching)에는 늘 펼친다. 묶음이 펼쳐져 있는지 반환한다.
        /// </summary>
        private static bool DrawGroupHeader(string title, int count, bool searching)
        {
            string pref = "EyeMaze.TextEditor." + title;
            bool open = searching || EditorPrefs.GetBool(pref, true);
            Rect rect = EditorGUILayout.GetControlRect(false, 26);
            bool dark = EditorGUIUtility.isProSkin;
            EditorGUI.DrawRect(rect, dark ? new Color(0.13f, 0.13f, 0.13f) : new Color(0.62f, 0.62f, 0.62f));
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1), dark ? new Color(0.45f, 0.45f, 0.45f) : new Color(0.35f, 0.35f, 0.35f));
            var style = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };
            bool next = EditorGUI.Foldout(new Rect(rect.x + 4, rect.y + 4, rect.width - 60, 18), open, title, true, style);
            var number = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight };
            GUI.Label(new Rect(rect.xMax - 54, rect.y, 46, rect.height), count.ToString(), number);
            if (open != next && !searching) EditorPrefs.SetBool(pref, next);
            return open;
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
            int[] shown = Enumerable.Range(0, _rows.Count).Where(i => Shows(_rows[i], words)).ToArray();
            var counts = _page == ALL ? shown.GroupBy(i => _textGroups.Of(_rows[i].Id).Order).ToDictionary(g => g.Key, g => g.Count()) : null;
            int groupOrder = -1;
            bool folded = false;
            bool shared = false;
            for (int n = 0; n < shown.Length; n++)
            {
                int i = shown[n];
                var row = _rows[i];
                if (_page == ALL)
                {
                    var group = _textGroups.Of(row.Id);
                    if (groupOrder != group.Order)
                    {
                        if (n > 0) GUILayout.Space(8);
                        if (!shared && _dayFilter > 1 && _textGroups.DayOf(row.Id) != _dayFilter - 1)
                        {
                            shared = true;
                            GUILayout.Space(8);
                            GUILayout.Label("다른 일차와 함께 쓰는 글  ·  고치면 그 일차에도 반영됩니다", EditorStyles.centeredGreyMiniLabel);
                        }
                        groupOrder = group.Order;
                        folded = !DrawGroupHeader(group.Title, counts[groupOrder], words.Length > 0);
                    }
                }
                if (folded) continue;
                string[] lines = CardText(i);
                Rect rect = EditorGUILayout.GetControlRect(false, 27 + 21 * lines.Length);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    Select(i);
                    GUIUtility.ExitGUI();
                }
                if (i == _selected || n % 2 == 1)
                    EditorGUI.DrawRect(rect, new Color(0.25f, 0.55f, 0.88f, i == _selected ? 0.35f : 0.07f));
                float indent = _page == ALL ? 24 : 8;
                var label = new Rect(rect.x + indent, rect.y + 3, rect.width - indent - 8, 20);
                EditorGUI.LabelField(label, row.Title, EditorStyles.boldLabel);
                foreach (string line in lines)
                {
                    label.y += 21;
                    EditorGUI.LabelField(label, line.Replace('\n', ' '));
                }
            }
            EditorGUILayout.EndScrollView();
            GUILayout.Label($"{shown.Length}개 항목", EditorStyles.centeredGreyMiniLabel);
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
            if (row.IsTime)
            {
                _times.DrawTimeNode(_days[_day], _rows[row.Parent], _tables, _changes);
                hasUnsavedChanges = ChangeCount > 0;
                if (GUI.changed) Repaint();
                if (GUILayout.Button("연결된 동작  ·  " + _rows[row.Parent].Title))
                {
                    _list = false;
                    Select(row.Parent);
                    _canvas.Focus(row.Parent);
                    GUIUtility.ExitGUI();
                }
                if (GUILayout.Button("사건별 시간표 열기"))
                {
                    Navigate(TIMES);
                    GUIUtility.ExitGUI();
                }
                if (row.Cue != null && GUILayout.Button("이 시간 노드 삭제"))
                {
                    _times.SetNode(_days[_day], row.Cue, null);
                    FocusCue(_page, row.Cue, false);
                    GUIUtility.ExitGUI();
                }
                EditorGUILayout.EndScrollView();
                return;
            }
            if (row.Cue != null) DrawCueButton(row);
            if (_page < UI && GUILayout.Button($"기본 시간 수정  ·  {DialogueCaseTimes.StageNames[(int)row.Stage]}   {_times.Value(_days[_day], row.Stage):yyyy-MM-dd HH:mm}"))
            {
                FocusTimeNode(row.Stage);
                GUIUtility.ExitGUI();
            }
            if (!string.IsNullOrEmpty(row.Method) && GUILayout.Button(row.Method + "()   ↗", GUILayout.Height(24))) OpenMethod(row.Method);
            if (row.Id != 0)
            {
                if (_page < UI) EditorGUILayout.SelectableLabel(_game.GetEntry(row.Id)?.Key, EditorStyles.miniLabel, GUILayout.Height(18));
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
                        if (GUILayout.Button("표 위치", EditorStyles.miniButton)) EditorGUIUtility.PingObject(_game.Resolve(table, row.Id));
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
                    // 최소 높이를 정하면 긴 글의 칸이 그 높이로 줄어 아래가 잘린다. 글 전체에 빈 줄 네 개를 더한 높이를 잡는다.
                    Rect area = GUILayoutUtility.GetRect(new GUIContent(text + "\n\n\n\n"), style);
                    string value = EditorGUI.TextArea(area, text, style);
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
                    string preview = Preview(table, row, value);
                    if (preview != value) EditorGUILayout.HelpBox(preview, MessageType.None);
                }
                if (_page == ALL || _page == CHANGES) DrawPreviewStage(row.Id);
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
