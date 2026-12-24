using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// EyeMaze/대사 편집기 창. 왼쪽은 Markdown 대사 문서 목록, 가운데는 노드 화면(화면 글과 플래그 문서는 글 목록), 오른쪽은 속성 칸이다.
    /// 저장은 Markdown만 쓰고, "게임에 반영"을 눌러야 검사 뒤 대사 자산이 바뀐다.
    /// Obsidian 등 다른 곳에서 Markdown이 바뀌면, 저장하지 않은 수정이 없을 때 다시 읽고 있으면 어느 쪽을 쓸지 묻는다.
    /// </summary>
    public class DialogueEditorWindow : EditorWindow
    {
        private const float LIST_WIDTH = 190f;
        private const float MIN_INSPECTOR_WIDTH = 280f;
        private const float MIN_GRAPH_WIDTH = 200f;
        // 속성 칸의 왼쪽 경계를 잡을 수 있는 너비
        private const float SPLITTER_WIDTH = 8f;
        private const float ISSUES_HEIGHT = 120f;
        private const float BANNER_SPACE = 32f;
        private const double POLL_INTERVAL = 0.5;
        private const double UNDO_MERGE_SECONDS = 1.5;
        private const int UNDO_LIMIT = 200;

        private const string STASH_PATH = "EyeMaze.DialogueEditor.Path";
        private const string STASH_TEXT = "EyeMaze.DialogueEditor.Unsaved";

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private string _path = "";
        private DialogueSourceDocument _doc;
        // 마지막으로 읽거나 쓴 Markdown 파일 글과 수정 시각
        private string _diskText = "";
        private DateTime _diskTime;
        // 다른 곳에서 바뀐 글 중 내 수정을 두기로 한 글. 저장할 때 다시 묻지 않는다.
        private string _keptOver;
        private bool _editable;
        private bool _dirty;
        private int _selected = -1;
        private string _status = "";
        private readonly List<DialogueSourceIssue> _issues = new List<DialogueSourceIssue>();
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _undo = new List<string>();
        private readonly List<string> _redo = new List<string>();
        private string _undoLabel = "";
        private int _undoEntry = -1;
        private double _undoTime;
        private double _nextPoll;
        private Vector2 _listScroll;
        private Vector2 _issueScroll;
        private DialogueGraphView _graph;
        private DialogueTextList _list;
        private DialogueEntryInspector _inspector;

        [MenuItem("EyeMaze/대사 편집기")]
        private static void Open() => GetWindow<DialogueEditorWindow>("대사 편집기");

        void OnEnable()
        {
            wantsMouseMove = true;
            saveChangesMessage = "대사 Markdown에 저장하지 않은 수정이 있다. 저장할까?";
            _graph = new DialogueGraphView { Edit = EditFromGraph, DeleteRequested = Delete };
            _list = new DialogueTextList { Edit = EditFromGraph, DeleteRequested = Delete, SelectRequested = Select };
            _inspector = new DialogueEntryInspector { Edit = Edit, DeleteRequested = Delete, SelectRequested = Select, MoveRequested = MoveInList, Notify = Notify };
            AssemblyReloadEvents.beforeAssemblyReload += Stash;
            if (_doc != null) return;
            if (Restore()) return;
            string last = DialogueEditorPrefs.Instance.LastDoc;
            List<string> docs = Documents();
            if (docs.Contains(last)) Load(last);
            else if (docs.Count > 0) Load(docs[0]);
        }

        void OnDisable()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= Stash;
        }

        void OnFocus() => PollDisk();

        void OnLostFocus() => _graph?.ReleaseKeys();

        void Update()
        {
            if (EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + POLL_INTERVAL;
            PollScenario();
            PollDisk();
        }

        void OnGUI()
        {
            HandleShortcuts(Event.current);
            DrawToolbar();
            float top = EditorStyles.toolbar.fixedHeight;
            float issues = _issues.Count + _warnings.Count > 0 ? ISSUES_HEIGHT : 0f;
            float side = InspectorWidth();
            // 노드 화면이 누른 것을 먼저 가져가지 않게 경계부터 처리한다.
            HandleSplitter(new Rect(position.width - side - SPLITTER_WIDTH * 0.5f, top, SPLITTER_WIDTH, position.height - top));
            var list = new Rect(0f, top, LIST_WIDTH, position.height - top);
            var graph = new Rect(LIST_WIDTH, top, position.width - LIST_WIDTH - side, position.height - top - issues);
            var inspector = new Rect(position.width - side + 4f, top + 4f, side - 8f, position.height - top - 8f);

            DrawList(list);
            if (_doc != null)
            {
                if (DialogueTextList.Handles(_path)) DrawTextList(graph);
                else
                {
                    _graph.Selected = _selected;
                    _graph.Draw(graph, _doc, DialogueEditorPrefs.Instance.DocOf(_path), _editable);
                    if (_graph.Selected != _selected) Select(_graph.Selected);
                }
                if (!_editable) DrawBanner(graph, "Markdown 문법 오류로 읽기 전용이다. Obsidian에서 고쳐 저장하면 다시 읽는다.");
                if (issues > 0) DrawIssues(new Rect(graph.x, graph.yMax, graph.width, issues));
                _inspector.Draw(inspector, _doc, _selected, _editable);
                bool unsaved = _dirty || _inspector.HasDraft;
                if (hasUnsavedChanges != unsaved) hasUnsavedChanges = unsaved;
            }
            else
            {
                EditorGUI.DrawRect(graph, new Color(0.15f, 0.15f, 0.16f));
                GUI.Label(new Rect(graph.x + 12f, graph.y + 12f, graph.width - 24f, 40f), $"{DialogueSourcePublisher.SOURCE_FOLDER}에 Markdown 대사 문서가 없다. 왼쪽에서 자산으로 만든다.", EditorStyles.whiteLabel);
            }
            EditorGUI.DrawRect(new Rect(position.width - side, top, 1f, position.height - top), new Color(0f, 0f, 0f, 0.4f));
        }

        public override void SaveChanges()
        {
            if (Save()) base.SaveChanges();
        }

        /// <summary>
        /// 스크립트를 다시 컴파일하기 전에 저장하지 않은 수정을 세션에 맡긴다.
        /// 입력값은 없으며, SessionState에 문서 경로와 Markdown 글을 쓴다.
        /// </summary>
        private void Stash()
        {
            _inspector?.CommitDraft();
            if (_doc == null || !_dirty) return;
            SessionState.SetString(STASH_PATH, _path);
            SessionState.SetString(STASH_TEXT, DialogueMarkdown.Write(_doc, null));
        }

        /// <summary>
        /// 다시 컴파일한 뒤 세션에 맡긴 수정을 되살린다.
        /// 입력값은 없으며, 되살렸으면 true를 반환하고 문서를 저장하지 않은 상태로 연다.
        /// </summary>
        private bool Restore()
        {
            string path = SessionState.GetString(STASH_PATH, "");
            string text = SessionState.GetString(STASH_TEXT, "");
            SessionState.EraseString(STASH_PATH);
            SessionState.EraseString(STASH_TEXT);
            if (path.Length == 0 || text.Length == 0 || !File.Exists(path)) return false;
            Load(path);
            if (!_editable) return true;
            _doc = DialogueMarkdown.Parse(text, null);
            _dirty = true;
            hasUnsavedChanges = true;
            _status = "다시 컴파일하기 전의 저장하지 않은 수정을 되살렸다.";
            return true;
        }

        // ---------------------------------------------------------------- 그리기

        /// <summary>
        /// 속성 칸의 너비를 구한다. 창이 좁으면 노드 화면이 남을 만큼 줄인다.
        /// 저장한 너비와 창 너비를 사용하며, 너비를 반환한다.
        /// </summary>
        private float InspectorWidth() =>
            Mathf.Clamp(DialogueEditorPrefs.Instance.InspectorWidth, MIN_INSPECTOR_WIDTH, Mathf.Max(MIN_INSPECTOR_WIDTH, position.width - LIST_WIDTH - MIN_GRAPH_WIDTH));

        /// <summary>
        /// 노드 화면과 속성 칸 사이의 경계를 좌우로 끌어 속성 칸의 너비를 바꾼다. 놓으면 개인 설정에 저장한다.
        /// rect(경계를 잡는 자리)와 마우스 입력을 사용하며, 저장한 너비를 바꾼다.
        /// </summary>
        private void HandleSplitter(Rect rect)
        {
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !rect.Contains(e.mousePosition)) return;
                    GUIUtility.hotControl = id;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id) return;
                    DialogueEditorPrefs.Instance.InspectorWidth = position.width - e.mousePosition.x;
                    // 창 밖까지 끌어도 보이는 너비만 기억한다.
                    DialogueEditorPrefs.Instance.InspectorWidth = InspectorWidth();
                    e.Use();
                    Repaint();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) return;
                    GUIUtility.hotControl = 0;
                    DialogueEditorPrefs.Instance.Save();
                    e.Use();
                    break;
            }
        }

        /// <summary>
        /// 위쪽 도구 막대를 그린다. 저장, 게임에 반영, 다시 읽기, 모두 보기, 폴더 열기와 상태 글이 있다.
        /// 입력값은 없다.
        /// </summary>
        private void DrawToolbar()
        {
            Action deferred = null;
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label(_doc != null ? Path.GetFileName(_path) + (_dirty ? " *" : "") : "문서 없음", EditorStyles.boldLabel, GUILayout.Width(LIST_WIDTH - 8f));
            using (new EditorGUI.DisabledScope(_doc == null))
            {
                using (new EditorGUI.DisabledScope(!_editable || !(_dirty || _inspector.HasDraft)))
                    if (GUILayout.Button("저장 (Ctrl+S)", EditorStyles.toolbarButton)) deferred = () => Save();
                using (new EditorGUI.DisabledScope(!_editable))
                    if (GUILayout.Button("게임에 반영", EditorStyles.toolbarButton)) deferred = Publish;
                if (GUILayout.Button("모두 게임에 반영", EditorStyles.toolbarButton)) deferred = PublishAll;
                if (GUILayout.Button("다시 읽기", EditorStyles.toolbarButton)) deferred = Reload;
                using (new EditorGUI.DisabledScope(DialogueTextList.Handles(_path)))
                    if (GUILayout.Button("모두 보기", EditorStyles.toolbarButton)) _graph.FrameAll();
                string snapshot = _doc != null ? ScenarioSync.SnapshotOf(Path.GetFileNameWithoutExtension(_path)) : null;
                if (snapshot != null)
                {
                    GUILayout.Space(8f);
                    using (new EditorGUI.DisabledScope(!_editable))
                        if (GUILayout.Button(new GUIContent("시나리오에 적용", $"이 문서를 Obsidian 시나리오 {Path.GetFileName(snapshot)}에 되돌려 쓴다"), EditorStyles.toolbarButton)) deferred = () => ApplyScenario(snapshot);
                    if (ScenarioSync.HasPendingImport(snapshot) && GUILayout.Button("시나리오 가져오기", EditorStyles.toolbarButton)) deferred = () => ImportScenario(snapshot);
                }
            }
            if (GUILayout.Button("폴더 열기", EditorStyles.toolbarButton)) EditorUtility.RevealInFinder(DialogueSourcePublisher.SOURCE_FOLDER);
            GUILayout.Space(8f);
            GUILayout.Label(_status, EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            // 모달 대화상자를 띄울 수 있는 동작은 레이아웃 그룹을 닫은 뒤 실행해 IMGUI 스택 깨짐을 막는다.
            if (deferred != null)
            {
                _inspector.CommitDraft();
                deferred();
                GUIUtility.ExitGUI();
            }
        }

        /// <summary>
        /// 왼쪽 문서 목록을 그린다. Markdown이 없는 대사 자산은 아래에 두고, 누르면 그 자산으로 Markdown을 만든다.
        /// rect를 사용한다.
        /// </summary>
        private void DrawList(Rect rect)
        {
            string openDoc = null;
            string createCsv = null;
            GUILayout.BeginArea(rect);
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
            EditorGUILayout.LabelField("대사 문서", EditorStyles.boldLabel);
            foreach (string doc in Documents())
            {
                bool current = doc == _path;
                GUIStyle style = current ? EditorStyles.toolbarButton : EditorStyles.label;
                if (GUILayout.Button(Path.GetFileNameWithoutExtension(doc) + (current && _dirty ? " *" : ""), style) && !current) openDoc = doc;
            }

            List<string> missing = CsvWithoutSource();
            if (missing.Count > 0)
            {
                EditorGUILayout.Space(8f);
                EditorGUILayout.LabelField("Markdown 없는 자산", EditorStyles.boldLabel);
                foreach (string csv in missing)
                    if (GUILayout.Button("만들기: " + DialogueSourcePublisher.DialogueName(csv), EditorStyles.miniButton)) createCsv = csv;
            }
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();

            if (openDoc != null)
            {
                // 노드에서 고치던 글이 새로 연 문서에 들어가지 않게 먼저 확정한다.
                _graph.CommitInlineEdit();
                if (ConfirmLeave()) Load(openDoc);
                GUIUtility.ExitGUI();
            }
            else if (createCsv != null)
            {
                if (ConfirmLeave()) CreateFromCsv(createCsv);
                GUIUtility.ExitGUI();
            }
        }

        /// <summary>
        /// 가운데에 화면 글 목록을 그린다. 읽기 전용이면 알림 띠가 검색칸을 가리지 않게 내려 그린다.
        /// rect를 사용하며, 목록에서 고른 글로 고른 항목을 바꾼다.
        /// </summary>
        private void DrawTextList(Rect rect)
        {
            if (!_editable) rect.yMin += BANNER_SPACE;
            _list.Selected = _selected;
            _list.Draw(rect, _doc, _graph.ErrorEntries, _editable);
            if (_list.Selected != _selected) Select(_list.Selected);
        }

        /// <summary>
        /// 노드 화면 위에 알림 띠를 그린다.
        /// rect와 text를 사용한다.
        /// </summary>
        private static void DrawBanner(Rect rect, string text)
        {
            var r = new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 20f);
            EditorGUI.DrawRect(r, new Color(0.45f, 0.18f, 0.15f, 0.92f));
            GUI.Label(new Rect(r.x + 6f, r.y + 2f, r.width - 12f, r.height), text, EditorStyles.whiteMiniLabel);
        }

        /// <summary>
        /// 노드 화면 아래에 오류와 경고 목록을 그린다. 오류 줄을 누르면 그 노드를 고르고 보여 준다.
        /// rect를 사용한다.
        /// </summary>
        private void DrawIssues(Rect rect)
        {
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.13f));
            GUILayout.BeginArea(rect);
            _issueScroll = EditorGUILayout.BeginScrollView(_issueScroll);
            foreach (DialogueSourceIssue issue in _issues)
            {
                string where = issue.Entry >= 0 && issue.Entry < _doc.Entries.Count ? $" [{Describe(issue.Entry)}]" : "";
                if (GUILayout.Button("오류 · " + issue + where, EditorStyles.wordWrappedMiniLabel) && issue.Entry >= 0 && issue.Entry < _doc.Entries.Count)
                {
                    Select(issue.Entry);
                    Reveal(issue.Entry);
                }
            }
            foreach (string w in _warnings) GUILayout.Label("경고 · " + w, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ---------------------------------------------------------------- 문서

        /// <summary>
        /// Markdown 대사 문서 경로를 모은다.
        /// 입력값은 없으며, 이름순 애셋 경로 목록을 반환한다.
        /// </summary>
        private static List<string> Documents()
        {
            var list = new List<string>();
            if (!Directory.Exists(DialogueSourcePublisher.SOURCE_FOLDER)) return list;
            foreach (string f in Directory.GetFiles(DialogueSourcePublisher.SOURCE_FOLDER, "*.md")) list.Add(f.Replace('\\', '/'));
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        /// <summary>
        /// 같은 이름의 Markdown이 없는 대사 자산을 모은다.
        /// 입력값은 없으며, 자산 애셋 경로 목록을 반환한다.
        /// </summary>
        private static List<string> CsvWithoutSource()
        {
            var list = new List<string>();
            if (!Directory.Exists(DialogueSourcePublisher.DATA_FOLDER)) return list;
            foreach (string f in Directory.GetFiles(DialogueSourcePublisher.DATA_FOLDER, "Dialogue_*.asset"))
            {
                string name = DialogueSourcePublisher.DialogueName(f);
                if (!File.Exists($"{DialogueSourcePublisher.SOURCE_FOLDER}/{name}.md")) list.Add(f.Replace('\\', '/'));
            }
            return list;
        }

        /// <summary>
        /// Markdown 문서를 읽는다. 문법 오류가 있으면 읽기 전용으로 연다.
        /// path를 사용하며, 문서, 파일 상태, 오류, 되돌리기 기록을 바꾼다. keepSelection이 true면 고른 항목을 둔다.
        /// </summary>
        private void Load(string path, bool keepSelection = false)
        {
            _inspector.DropDraft();
            StopTyping();
            if (path != _path) _list.Reset();
            _path = path;
            _diskText = File.ReadAllText(path, Utf8);
            _diskTime = File.GetLastWriteTimeUtc(path);
            _keptOver = null;
            _issues.Clear();
            _warnings.Clear();
            _doc = DialogueMarkdown.Parse(_diskText, _issues);
            _editable = _issues.Count == 0;
            _dirty = false;
            hasUnsavedChanges = false;
            _undo.Clear();
            _redo.Clear();
            if (!keepSelection || _selected >= _doc.Entries.Count) _selected = -1;
            _graph.ErrorEntries.Clear();
            foreach (DialogueSourceIssue i in _issues) if (i.Entry >= 0) _graph.ErrorEntries.Add(i.Entry);
            _status = _editable ? "" : $"문법 오류 {_issues.Count}건";
            DialogueEditorPrefs.Instance.LastDoc = path;
            Repaint();
        }

        /// <summary>
        /// 지금 문서를 디스크에서 다시 읽는다. 저장하지 않은 수정이 있으면 버릴지 묻는다.
        /// 입력값은 없다.
        /// </summary>
        private void Reload()
        {
            if (_dirty && !EditorUtility.DisplayDialog("다시 읽기", "저장하지 않은 수정을 버리고 파일을 다시 읽는다.", "다시 읽기", "취소")) return;
            Load(_path, true);
            _status = "다시 읽었다.";
        }

        /// <summary>
        /// 대사 자산으로 같은 이름의 Markdown 문서를 만들고 연다. 자산은 바꾸지 않는다.
        /// csvPath를 사용하며, Markdown 파일을 만든다. 옮길 수 없는 줄이 있으면 만들지 않고 오류를 보여 준다.
        /// </summary>
        private void CreateFromCsv(string csvPath)
        {
            var errors = new List<string>();
            var source = DialogueSourcePublisher.ReadDialogue(csvPath, out var columns);
            List<Csv.Row> rows = DialogueSourceCsv.Read(DialogueSourceCsv.Write(columns, source), errors, out _);
            var issues = new List<DialogueSourceIssue>();
            DialogueSourceDocument doc = DialogueSourceCsv.FromCsv(rows, columns, issues);
            string text = DialogueMarkdown.Write(doc, issues);
            foreach (string e in errors) issues.Add(new DialogueSourceIssue { Message = "자산 " + e });
            if (issues.Count > 0)
            {
                _issues.Clear();
                _issues.AddRange(issues);
                _status = $"{Path.GetFileName(csvPath)}를 옮기지 못했다.";
                return;
            }
            Directory.CreateDirectory(DialogueSourcePublisher.SOURCE_FOLDER);
            string path = $"{DialogueSourcePublisher.SOURCE_FOLDER}/{DialogueSourcePublisher.DialogueName(csvPath)}.md";
            File.WriteAllText(path, text, Utf8);
            AssetDatabase.ImportAsset(path);
            Load(path);
            _status = $"{Path.GetFileName(csvPath)}로 Markdown을 만들었다.";
        }

        /// <summary>
        /// 문서를 Markdown 파일에 저장한다. 파일이 다른 곳에서 바뀌었으면 덮어쓸지 묻는다. 자산은 바꾸지 않는다.
        /// 입력값은 없으며, 저장했으면 true를 반환하고 파일 상태와 항목의 줄 번호를 바꾼다.
        /// </summary>
        private bool Save()
        {
            if (_doc == null || !_editable) return false;
            _graph.CommitInlineEdit();
            _inspector.CommitDraft();
            StopTyping();
            DialogueSourceEntry selectedEntry = _selected >= 0 && _selected < _doc.Entries.Count ? _doc.Entries[_selected] : null;
            DialogueSourceEdits.OrderByFlow(_doc);
            if (selectedEntry != null) _selected = _doc.Entries.IndexOf(selectedEntry);
            var issues = new List<DialogueSourceIssue>();
            string text = DialogueMarkdown.Write(_doc, issues);
            if (issues.Count > 0)
            {
                ShowIssues(issues, $"Markdown으로 쓸 수 없는 대사 {issues.Count}건으로 저장하지 않았다.");
                return false;
            }

            string disk = File.Exists(_path) ? File.ReadAllText(_path, Utf8) : "";
            if (disk != _diskText && disk != _keptOver)
            {
                int answer = EditorUtility.DisplayDialogComplex("Markdown이 다른 곳에서 바뀌었다",
                    $"{Path.GetFileName(_path)}이(가) 이 편집기 밖에서 바뀌었다.", "내 수정으로 덮어쓰기", "취소", "버리고 다시 읽기");
                if (answer == 1) return false;
                if (answer == 2) { Load(_path, true); return false; }
            }

            File.WriteAllText(_path, text, Utf8);
            AssetDatabase.ImportAsset(_path);
            _diskText = text;
            _diskTime = File.GetLastWriteTimeUtc(_path);
            _keptOver = null;
            _dirty = false;
            hasUnsavedChanges = false;
            // 줄 번호를 저장한 파일 기준으로 맞춘다. 구조는 같으므로 고른 항목 위치는 그대로다.
            _doc = DialogueMarkdown.Parse(text, null);
            _status = "Markdown을 저장했다. 게임 자산은 그대로다.";
            Repaint();
            return true;
        }

        /// <summary>
        /// Obsidian에서 적용한 시나리오 사본이 바뀌었으면 가져온다. 가져온 대사 문서는 PollDisk가 다시 읽는다.
        /// 입력값은 없으며, 상태 글과 오류 목록을 바꿀 수 있다.
        /// </summary>
        private void PollScenario()
        {
            var issues = new List<DialogueSourceIssue>();
            string message = ScenarioSync.Poll(issues);
            if (message == null) return;
            if (issues.Count > 0) ShowIssues(issues, message);
            else _status = message;
            Repaint();
        }

        /// <summary>
        /// 시나리오 사본을 지금 가져온다. 미뤄 둔 가져오기를 다시 할 때 쓴다.
        /// snapshot을 사용하며, 상태 글과 오류 목록을 바꾼다.
        /// </summary>
        private void ImportScenario(string snapshot)
        {
            if (!ConfirmLeave()) return;
            var issues = new List<DialogueSourceIssue>();
            string message = ScenarioSync.Import(snapshot, issues);
            ShowIssues(issues, message);
            if (_doc != null) Load(_path, true);
            _status = message;
        }

        /// <summary>
        /// 지금 문서들을 Obsidian 시나리오에 되돌려 쓴다. 고치던 글을 확정하고 저장한 뒤 적용한다.
        /// snapshot을 사용하며, 시나리오 노트와 사본, 상태 글을 바꾼다.
        /// </summary>
        private void ApplyScenario(string snapshot)
        {
            _graph.CommitInlineEdit();
            if (_dirty && !Save()) return;
            var issues = new List<DialogueSourceIssue>();
            string message = ScenarioSync.ApplyToScenario(snapshot, issues);
            ShowIssues(issues, message);
        }

        /// <summary>
        /// Markdown을 저장하고 검사한 뒤 대사 자산으로 반영한다. 오류가 있으면 자산을 두고 오류 노드를 보여 준다.
        /// 입력값은 없으며, 자산과 오류 목록, 상태 글을 바꾼다.
        /// </summary>
        private void Publish()
        {
            _graph.CommitInlineEdit();
            if (_dirty && !Save()) return;
            DialogueSourcePublisher.Check check = DialogueSourcePublisher.Publish(_path, _doc, out string message);
            ShowIssues(check.Errors, message);
            _warnings.AddRange(check.Warnings);
            if (check.Errors.Count > 0 && check.Errors[0].Entry >= 0)
            {
                Select(check.Errors[0].Entry);
                Reveal(check.Errors[0].Entry);
            }
        }

        /// <summary>
        /// DialogueSource 폴더의 모든 Markdown 문서를 검사해 각 짝인 자산으로 한꺼번에 반영한다.
        /// 현재 열려 있는 문서에 저장하지 않은 수정이 있으면 먼저 저장하고, 오류가 있는 문서는 건너뛰며 결과를 오류 목록과 상태 글에 남긴다.
        /// </summary>
        private void PublishAll()
        {
            _graph.CommitInlineEdit();
            if (_doc != null && _dirty && !Save()) return;

            List<string> files = Documents();
            if (files.Count == 0)
            {
                ShowIssues(new List<DialogueSourceIssue>(), "반영할 Markdown 문서가 없다.");
                return;
            }

            var allErrors = new List<DialogueSourceIssue>();
            var allWarnings = new List<string>();
            int updated = 0, unchanged = 0, canceled = 0, failed = 0;

            foreach (string path in files)
            {
                string fileName = Path.GetFileName(path);
                DialogueSourceDocument doc;
                if (path == _path && _doc != null && _editable)
                {
                    doc = _doc;
                }
                else
                {
                    var parseIssues = new List<DialogueSourceIssue>();
                    string raw = File.ReadAllText(path, Utf8);
                    doc = DialogueMarkdown.Parse(raw, parseIssues);
                    if (parseIssues.Count > 0)
                    {
                        failed++;
                        foreach (DialogueSourceIssue issue in parseIssues)
                        {
                            allErrors.Add(new DialogueSourceIssue
                            {
                                Line = issue.Line,
                                Entry = path == _path ? issue.Entry : -1,
                                Message = $"[{fileName}] {issue.Message}",
                            });
                        }
                        continue;
                    }
                }

                DialogueSourcePublisher.Check check = DialogueSourcePublisher.Publish(path, doc, out string message);
                foreach (string w in check.Warnings) allWarnings.Add($"[{fileName}] {w}");
                if (check.Errors.Count > 0)
                {
                    failed++;
                    foreach (DialogueSourceIssue err in check.Errors)
                    {
                        allErrors.Add(new DialogueSourceIssue
                        {
                            Line = err.Line,
                            Entry = path == _path ? err.Entry : -1,
                            Message = $"[{fileName}] {err.Message}",
                        });
                    }
                }
                else if (message.Contains("이미 같은 내용")) unchanged++;
                else if (message.Contains("취소")) canceled++;
                else updated++;
            }

            var summary = new List<string>();
            if (updated > 0) summary.Add($"{updated}개 반영");
            if (unchanged > 0) summary.Add($"{unchanged}개 변경 없음");
            if (canceled > 0) summary.Add($"{canceled}개 취소");
            if (failed > 0) summary.Add($"{failed}개 오류");
            ShowIssues(allErrors, "모두 게임에 반영: " + string.Join(", ", summary));
            _warnings.AddRange(allWarnings);
            if (allErrors.Count > 0 && allErrors[0].Entry >= 0)
            {
                Select(allErrors[0].Entry);
                Reveal(allErrors[0].Entry);
            }
        }

        /// <summary>
        /// 오류 목록과 상태 글을 바꾸고 오류 노드를 표시한다.
        /// issues와 status를 사용하며, 오류 목록과 노드 표시를 바꾼다.
        /// </summary>
        private void ShowIssues(List<DialogueSourceIssue> issues, string status)
        {
            _issues.Clear();
            _issues.AddRange(issues);
            _warnings.Clear();
            _graph.ErrorEntries.Clear();
            foreach (DialogueSourceIssue i in issues) if (i.Entry >= 0) _graph.ErrorEntries.Add(i.Entry);
            _status = status;
            Repaint();
        }

        /// <summary>
        /// Markdown 파일이 다른 곳에서 바뀌었는지 본다. 저장하지 않은 수정이 없으면 다시 읽고, 있으면 다시 읽을지 내 수정을 둘지 묻는다.
        /// 입력값은 없으며, 문서와 파일 상태를 바꿀 수 있다.
        /// </summary>
        private void PollDisk()
        {
            if (_doc == null || string.IsNullOrEmpty(_path)) return;
            if (!File.Exists(_path)) { _status = "Markdown 파일이 없어졌다."; return; }
            DateTime time = File.GetLastWriteTimeUtc(_path);
            if (time == _diskTime) return;
            _diskTime = time;
            string text = File.ReadAllText(_path, Utf8);
            if (text == _diskText || text == _keptOver) return;
            _inspector.CommitDraft();
            if (!_dirty)
            {
                Load(_path, true);
                if (_editable) _status = "다른 곳에서 바뀐 Markdown을 다시 읽었다.";
                return;
            }
            bool reload = EditorUtility.DisplayDialog("Markdown이 다른 곳에서 바뀌었다",
                $"{Path.GetFileName(_path)}이(가) Obsidian 등 이 편집기 밖에서 바뀌었다. 편집기에는 저장하지 않은 수정이 있다.",
                "다시 읽기 (내 수정 버림)", "내 수정 유지");
            if (reload) Load(_path, true);
            else
            {
                _keptOver = text;
                _status = "밖에서 바뀐 내용 대신 내 수정을 두었다. 저장하면 덮어쓴다.";
            }
        }

        /// <summary>
        /// 다른 문서로 가기 전에 저장하지 않은 수정을 어떻게 할지 묻는다.
        /// 입력값은 없으며, 넘어가도 되면 true를 반환한다.
        /// </summary>
        private bool ConfirmLeave()
        {
            _inspector.CommitDraft();
            if (!_dirty) return true;
            int answer = EditorUtility.DisplayDialogComplex("저장하지 않은 수정", $"{Path.GetFileName(_path)}에 저장하지 않은 수정이 있다.", "저장", "취소", "버리기");
            if (answer == 0) return Save();
            return answer == 2;
        }

        // ---------------------------------------------------------------- 수정

        /// <summary>
        /// 속성 칸과 노드의 글 칸 입력을 끝낸다. 노드 화면이나 글 목록이 입력을 받고 있으면 단축키를 이어 쓰게 그대로 둔다.
        /// 입력값은 없으며, 키보드 입력을 받는 칸을 비운다.
        /// </summary>
        private void StopTyping()
        {
            if (!_graph.HasFocus && !_list.HasFocus) DialogueEntryInspector.StopTyping();
        }

        /// <summary>
        /// 노드 화면이나 글 목록에서 문서를 고친다. 속성 칸에 쓰던 글이 자리가 바뀐 다른 줄에 들어가지 않게 먼저 넣고 입력을 끝낸다.
        /// label과 action을 사용하며, 쓰던 값을 넣고 Edit를 부른다.
        /// </summary>
        private void EditFromGraph(string label, Action<DialogueSourceDocument> action)
        {
            _inspector.CommitDraft();
            StopTyping();
            Edit(label, action);
        }

        /// <summary>
        /// 문서를 고친다. 고치기 전 글을 되돌리기 기록에 남기고, 같은 항목을 잇달아 같은 방식으로 고치면 한 번으로 묶는다.
        /// label과 action을 사용하며, 문서와 되돌리기 기록, 저장 상태를 바꾼다.
        /// </summary>
        private void Edit(string label, Action<DialogueSourceDocument> action)
        {
            if (_doc == null || !_editable) return;
            double now = EditorApplication.timeSinceStartup;
            bool merge = label == _undoLabel && _selected == _undoEntry && now - _undoTime < UNDO_MERGE_SECONDS;
            if (!merge)
            {
                _undo.Add(DialogueMarkdown.Write(_doc, null));
                if (_undo.Count > UNDO_LIMIT) _undo.RemoveAt(0);
                _redo.Clear();
            }
            _undoLabel = label;
            _undoEntry = _selected;
            _undoTime = now;
            action(_doc);
            MarkEdited();
        }

        /// <summary>
        /// 수정 뒤 상태를 맞춘다. 고른 항목이 없어졌으면 고르기를 풀고, 지난 검사 결과는 지운다.
        /// 입력값은 없으며, 저장 상태와 오류 표시를 바꾼다.
        /// </summary>
        private void MarkEdited()
        {
            _dirty = true;
            hasUnsavedChanges = true;
            _list.Invalidate();
            if (_selected >= _doc.Entries.Count) _selected = _doc.Entries.Count - 1;
            if (_issues.Count > 0 || _warnings.Count > 0)
            {
                _issues.Clear();
                _warnings.Clear();
                _graph.ErrorEntries.Clear();
            }
            Repaint();
        }

        /// <summary>
        /// 되돌리기나 다시 하기를 한 번 한다.
        /// redo를 사용하며, 기록에서 문서를 꺼내 바꾼다.
        /// </summary>
        private void Step(bool redo)
        {
            List<string> from = redo ? _redo : _undo, to = redo ? _undo : _redo;
            if (!_editable || from.Count == 0) return;
            to.Add(DialogueMarkdown.Write(_doc, null));
            string text = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            _inspector.DropDraft();
            StopTyping();
            _doc = DialogueMarkdown.Parse(text, null);
            _undoLabel = "";
            MarkEdited();
            _dirty = text != _diskText;
            hasUnsavedChanges = _dirty;
            _status = redo ? "다시 했다." : "되돌렸다.";
        }

        /// <summary>
        /// 항목을 지운다. 다른 선택지가 가리키는 장면이나 결말이면 끊길 연결을 보여 주고 확인한 뒤 연결을 비우고 지운다.
        /// index를 사용하며, 확인하면 Edit를 부른다.
        /// </summary>
        private void Delete(int index)
        {
            if (_doc == null || !_editable || index < 0 || index >= _doc.Entries.Count) return;
            _inspector.CommitDraft();
            StopTyping();
            DialogueSourceEntry e = _doc.Entries[index];
            List<int> refs = DialogueSourceEdits.ReferencesTo(_doc, index);
            if (refs.Count > 0)
            {
                var lines = new StringBuilder();
                foreach (int c in refs) lines.Append("· ").Append(Describe(c)).Append('\n');
                string key = e.Section == DialogueSourceDocument.SECTION_SCENE || e.Section == DialogueSourceDocument.SECTION_LINE ? "goto" : "ending";
                if (!EditorUtility.DisplayDialog($"{e.Section} {e.Id} 삭제",
                    $"이 {e.Section}을(를) 가리키는 선택지 {refs.Count}개의 {key}를 비우고 지운다.\n\n{lines}", "연결을 비우고 삭제", "취소")) return;
            }
            string section = e.Section;
            Edit($"삭제 {index}", d =>
            {
                DialogueSourceEdits.ClearReferences(d, refs, section);
                DialogueSourceEdits.Remove(d, index);
            });
            _selected = Mathf.Min(index, _doc.Entries.Count - 1);
            if (_selected >= 0 && !DialogueSourceDocument.IsTopSection(section)) _selected = Mathf.Max(0, index - 1);
            _status = $"{section}을(를) 지웠다. Ctrl+Z로 되돌린다.";
        }

        /// <summary>
        /// 항목을 고른다.
        /// index를 사용하며, 고른 항목을 바꾼다.
        /// </summary>
        private void Select(int index)
        {
            if (index != _selected)
            {
                // 쓰던 값을 앞 항목에 넣고 입력을 끝낸 뒤에 옮긴다.
                _inspector.CommitDraft();
                StopTyping();
            }
            _selected = index;
            Repaint();
        }

        /// <summary>
        /// 항목이 가운데 화면에 보이게 한다.
        /// index를 사용하며, 노드 화면이나 글 목록의 보는 자리를 바꾼다.
        /// </summary>
        private void Reveal(int index)
        {
            if (DialogueTextList.Handles(_path)) _list.Reveal(index);
            else _graph.Reveal(index);
        }

        /// <summary>
        /// 속성 칸에서 순서를 바꿀 때, 글 목록을 보고 있으면 보이는 순서대로 옮긴다.
        /// index와 direction을 사용하며, 글 목록에서 처리했으면 true를 반환한다.
        /// </summary>
        private bool MoveInList(int index, int direction)
        {
            if (!DialogueTextList.Handles(_path)) return false;
            _list.Move(index, direction);
            return true;
        }

        /// <summary>
        /// 상태 글로 알린다.
        /// message를 사용하며, 상태 글을 바꾼다.
        /// </summary>
        private void Notify(string message)
        {
            _status = message;
            Repaint();
        }

        /// <summary>
        /// 저장, 되돌리기, 다시 하기 단축키를 처리한다. 글 칸을 고치는 중에는 되돌리기를 글 칸에 맡긴다.
        /// e를 사용한다.
        /// </summary>
        private void HandleShortcuts(Event e)
        {
            if (e.type != EventType.KeyDown || !(e.control || e.command)) return;
            if (e.keyCode == KeyCode.S) { Save(); e.Use(); return; }
            if (EditorGUIUtility.editingTextField) return;
            if (e.keyCode == KeyCode.Z && !e.shift) { Step(false); e.Use(); }
            else if (e.keyCode == KeyCode.Y || (e.keyCode == KeyCode.Z && e.shift)) { Step(true); e.Use(); }
        }

        /// <summary>
        /// 항목을 사람이 읽을 이름으로 쓴다.
        /// index를 사용하며, "장면 id / 선택지 글" 형식의 글을 반환한다.
        /// </summary>
        private string Describe(int index)
        {
            DialogueSourceEntry e = _doc.Entries[index];
            if (DialogueSourceDocument.IsTopSection(e.Section)) return $"{e.Section} {e.Id}";
            int owner = _doc.OwnerOf(index);
            string text = e.Text.Length > 24 ? e.Text.Substring(0, 24) + "…" : e.Text;
            return owner >= 0 ? $"{_doc.Entries[owner].Section} {_doc.Entries[owner].Id} / {e.Section} \"{text}\"" : $"{e.Section} \"{text}\"";
        }
    }
}
