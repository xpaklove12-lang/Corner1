using System.Collections.Generic;
using System.IO;
using System.Text;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기 창. 왼쪽에서 대사 줄을 고르고, 오른쪽에서 그 줄의 효과 상자를 쌓고 다듬은 뒤 적용한다.
    /// 효과 추가는 갈래별 토글로 접어 두고, 미리보기는 Play 중인 화면에서 바로 재생한다. 적용 전 효과는 숨은 사본에만 있다.
    /// </summary>
    public class FxEditorWindow : EditorWindow
    {
        private const float LIST_WIDTH = 340f;
        private const float LOOP_GAP_SECONDS = 0.4f;
        private const string PREF_SCENE = "EyeMaze.Fx.Scene.";
        private const string EYE_ON_ICON = "animationvisibilitytoggleon";
        private const string EYE_OFF_ICON = "animationvisibilitytoggleoff";
        // 스크립트를 다시 읽는 동안 적용하지 않은 편집 사본과 그 줄의 자리를 남겨 둘 SessionState 키 추가
        private const string KEPT_DRAFT = "EyeMaze.Fx.KeptDraft";
        private const string KEPT_PLACE = "EyeMaze.Fx.KeptPlace.";
        // 대사 파일에 없는 줄의 연출에 비슷한 줄로 내놓을 가장 낮은 글자 일치 비율 추가
        private const float SIMILAR_RATIO = 0.5f;

        private static readonly Dictionary<string, string> LEVEL_TIPS = new Dictionary<string, string>();
        private const string CLIPBOARD_NAME = "FxEditorClipboard";

        private static FxDraft _clipboard;

        [Header("목록")]
        private List<FxLineSource.LineFile> _files = new List<FxLineSource.LineFile>();
        // 줄 목록을 읽을 때의 대사 CSV 번호 추가. 대사 CSV가 바뀌면 줄 목록을 저절로 다시 읽는 데 쓴다.
        private int _filesVersion = -1;
        private readonly HashSet<string> _openFolds = new HashSet<string>();
        private string _search = "";
        private Vector2 _listScroll;
        private bool _follow = true;
        // Play 중 마지막으로 일어난 게임 순간의 열쇠. 줄 목록 위에 보여 바로 고르게 한다.
        private string _lastMoment = "";
        // 대사 파일에 없는 줄의 연출 목록을 펼쳤는지, 대사 파일의 줄 글 모음과 그 모음을 만든 목록, 줄마다 찾아 둔 비슷한 줄 추가
        private bool _lostOpen = true;
        private readonly HashSet<string> _knownLines = new HashSet<string>();
        private List<FxLineSource.LineFile> _knownFor;
        private readonly Dictionary<string, string> _similarLines = new Dictionary<string, string>();
        // 같은 정도로 비슷한 줄이 여럿이라 하나로 정하지 못한 줄과 그 후보들을 이은 글 추가
        private readonly Dictionary<string, string> _similarTies = new Dictionary<string, string>();

        [Header("고른 줄")]
        private string _selectedLine;
        private string _selectedFile;
        private string _selectedNode;
        private string _selectedChoice;
        private FxDraft _draft;
        private SerializedObject _draftObject;
        private bool _dirty;
        // 고른 줄의 연출 표 저장값을 마지막으로 읽거나 저장했을 때의 비교용 글 추가. 실행 취소가 저장값을 바꿨는지 보는 데 쓴다.
        private string _storedSnapshot = "";
        private readonly HashSet<int> _lostCueGroups = new HashSet<int>();
        private bool _dialogShown;
        private Vector2 _boxScroll;

        [Header("효과 추가")]
        private readonly HashSet<FxCategory> _openCategories = new HashSet<FxCategory>();
        private bool _presetsOpen;
        private List<FxPreset> _presets = new List<FxPreset>();
        private string _presetName = "";
        private string _effectSearch = "";

        [Header("준비")]
        private FxCueTable _table;
        private int _missingRenderers;

        [Header("미리보기")]
        private bool _loop = true;
        private bool _previewing;
        // 미리보기를 시작한 씬. 게임이 씬을 바꾸면 앞 씬의 줄 효과를 새 씬에 다시 걸지 않게 멈춘다.
        private int _previewScene = -1;
        // 고른 줄의 연출 표에 남은, 코드에서 사라진 효과 수
        private int _missingEffects;
        private double _restartAt = -1.0;
        private double _previewStartedAt;
        // 미리보기를 시작할 때 게임 화면에 떠 있던 줄
        private string _previewGameLine = "";
        private int _dragBar = -1;
        private float _dragOffset;
        private float _dragSpan;
        private int _dragUndoGroup;
        private string _shownLine = "";
        private string _followPlace = "";

        [Header("화면 판")]
        private readonly FxScreenPicker _picker = new FxScreenPicker();
        private bool _pickerOpen = true;

        [Header("모양")]
        private GUIStyle _lineButton;
        private GUIStyle _selectedText;

        /// <summary>
        /// 연출 편집기 창을 연다.
        /// 입력값은 없으며, 창을 띄운다.
        /// </summary>
        [MenuItem("EyeMaze/연출 편집기")]
        public static void Open()
        {
            GetWindow<FxEditorWindow>("연출 편집기");
        }

        void OnEnable()
        {
            // 스크립트를 다시 읽기 전에 남겨 둔 편집 사본이 있으면 이어 써서 적용하지 않은 수정을 잃지 않게 함
            bool kept = TakeKeptDraft();
            if (!kept)
            {
                _draft = CreateInstance<FxDraft>();
                // 고칠 수 없음 표시(NotEditable)가 들어간 HideAndDontSave를 쓰면 값 칸이 모두 잠겨 저장만 막는다.
                _draft.hideFlags = HideFlags.DontSave;
            }
            _draftObject = new SerializedObject(_draft);
            _picker.UndoTarget = _draft;
            _picker.UsePreview(() => _previewing || GameFx.PreviewHolding, StopPreview);
            RefreshAssets();
            _files = FxLineSource.Load();
            _filesVersion = FxLineSource.Version;
            GameFx.LineShown += OnLineShown;
            GameFx.MomentShown += OnMomentShown;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Undo.undoRedoEvent += OnUndoRedo;
            AssemblyReloadEvents.beforeAssemblyReload += KeepDraftForReload;
            if (!kept && !string.IsNullOrEmpty(_selectedLine)) LoadDraft();
            else if (kept) _storedSnapshot = StoredSnapshot();
        }

        void OnDisable()
        {
            GameFx.LineShown -= OnLineShown;
            GameFx.MomentShown -= OnMomentShown;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Undo.undoRedoEvent -= OnUndoRedo;
            AssemblyReloadEvents.beforeAssemblyReload -= KeepDraftForReload;
            StopPreview();
            _picker.Clear();
            // 스크립트를 다시 읽으려고 남겨 둔 편집 사본은 지우지 않고 다시 켜질 때 이어 씀
            if (_draft != null && SessionState.GetInt(KEPT_DRAFT, 0) != _draft.GetInstanceID()) DestroyImmediate(_draft);
        }

        /// <summary>
        /// 스크립트를 다시 읽기 직전에 적용하지 않은 변경이 있으면 편집 사본과 고른 줄의 자리를 SessionState에 남긴다.
        /// 편집 사본, 고른 줄, 대사 파일, 장면, 선택지를 사용하며, SessionState 값을 바꾼다.
        /// </summary>
        private void KeepDraftForReload()
        {
            if (_draft == null || !HasChanges()) return;
            SessionState.SetInt(KEPT_DRAFT, _draft.GetInstanceID());
            SessionState.SetString(KEPT_PLACE + "Line", _selectedLine ?? "");
            SessionState.SetString(KEPT_PLACE + "File", _selectedFile ?? "");
            SessionState.SetString(KEPT_PLACE + "Node", _selectedNode ?? "");
            SessionState.SetString(KEPT_PLACE + "Choice", _selectedChoice ?? "");
        }

        /// <summary>
        /// 스크립트를 다시 읽기 전에 남겨 둔 편집 사본이 있으면 되찾아 고른 줄의 자리와 함께 이어 쓴다. 남긴 값은 지운다.
        /// SessionState 값을 사용하며, 되찾으면 _draft, 고른 줄, 대사 파일, 장면, 선택지, _dirty를 바꾸고 true를 반환한다.
        /// </summary>
        private bool TakeKeptDraft()
        {
            int id = SessionState.GetInt(KEPT_DRAFT, 0);
            if (id == 0) return false;
            SessionState.EraseInt(KEPT_DRAFT);
            string line = SessionState.GetString(KEPT_PLACE + "Line", "");
            string file = SessionState.GetString(KEPT_PLACE + "File", "");
            string node = SessionState.GetString(KEPT_PLACE + "Node", "");
            string choice = SessionState.GetString(KEPT_PLACE + "Choice", "");
            foreach (string key in new[] { "Line", "File", "Node", "Choice" }) SessionState.EraseString(KEPT_PLACE + key);
            FxDraft kept = EditorUtility.InstanceIDToObject(id) as FxDraft;
            if (kept == null) return false;
            _draft = kept;
            _selectedLine = line;
            _selectedFile = file.Length > 0 ? file : null;
            _selectedNode = node.Length > 0 ? node : null;
            _selectedChoice = choice.Length > 0 ? choice : null;
            _dirty = true;
            return true;
        }

        void OnFocus()
        {
            RefreshAssets();
        }

        void OnGUI()
        {
            EnsureStyles();
            DrawSetup();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            DrawLineList();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            DrawSelected();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 미리보기 반복과 지금 화면의 줄 표시를 맞춘다. 반복이 켜져 있으면 재생이 끝난 뒤 잠깐 쉬었다 다시 재생한다.
        /// 미리보기 상태와 GameFx를 사용하며, 미리보기를 다시 시작하거나 창을 다시 그린다.
        /// </summary>
        private void Tick()
        {
            bool hadShot = _picker.HasShot;
            _picker.Tick(this);
            if (hadShot != _picker.HasShot) Repaint();
            if (_shownLine != GameFx.CurrentLine)
            {
                _shownLine = GameFx.CurrentLine;
                Repaint();
            }
            // 같은 글이 이어서 다른 장면에 뜨면 줄 알림이 오지 않아 대화의 자리가 바뀐 것을 보고 따라간다.
            // 자리는 고치던 것이 있거나 따라가기가 꺼져 있어도 늘 기억해, 나중에 손으로 고른 줄을 덮지 않게 한다.
            if (Application.isPlaying)
            {
                string place = FxSceneJump.CurrentPlaceKey();
                if (place != _followPlace)
                {
                    _followPlace = place;
                    if (_follow && !HasChanges())
                    {
                        FollowLine(GameFx.CurrentLine);
                        Repaint();
                    }
                }
            }
            if (!_previewing) return;
            // 시간 줄의 재생 위치가 움직이도록 미리보기 중에는 계속 다시 그린다.
            Repaint();
            if (!Application.isPlaying)
            {
                _previewing = false;
                Repaint();
                return;
            }
            // 게임이 씬을 바꾸면 앞 씬의 줄 효과를 새 씬에 다시 걸지 않게 미리보기를 멈춘다.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle != _previewScene)
            {
                StopPreview();
                Repaint();
                return;
            }
            // 게임에서 다음 줄로 넘어가거나 대화가 끝나면, 앞 줄 미리보기가 새 줄의 효과와 소리를 가리지 않게 멈춘다.
            if (GameFx.CurrentLine != _previewGameLine)
            {
                StopPreview();
                Repaint();
                return;
            }
            if (GameFx.PreviewRunning) return;
            if (!_loop)
            {
                // 끝 모습을 남기는 효과가 있으면 멈추기를 누를 때까지 그 모습을 둔다.
                if (GameFx.PreviewHolding) return;
                StopPreview();
                Repaint();
                return;
            }
            if (_restartAt < 0.0) _restartAt = EditorApplication.timeSinceStartup + LOOP_GAP_SECONDS;
            else if (EditorApplication.timeSinceStartup >= _restartAt) StartPreview();
        }

        /// <summary>
        /// Play를 나가면 미리보기를 끝낸다. Play를 켤 때 적용하지 않은 변경은 스크립트를 다시 읽는 동안 남겨 두었다가 이어 쓰므로 묻지 않는다.
        /// state를 사용하며, 미리보기 상태를 바꾼다.
        /// </summary>
        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) _previewing = false;
            Repaint();
        }

        /// <summary>
        /// 화면에 새 줄이 뜨면 따라가기가 켜져 있고 고치던 것이 없을 때 그 줄을 고른다.
        /// line을 사용하며, 고른 줄을 바꾼다.
        /// </summary>
        private void OnLineShown(string line)
        {
            if (FxMomentPanel.NotifyShown(line)) ShowNotification(new GUIContent("이 줄에서 멈췄다"));
            FollowLine(line);
            Repaint();
        }

        /// <summary>
        /// 게임 순간이나 대화창 밖 글이 일어나면 멈추기로 정한 것인지 보고, 따라가기가 켜져 있으면 그것을 고른다.
        /// key(순간 열쇠나 글)를 사용하며, _lastMoment, 게임 시간, 고른 줄을 바꾼다.
        /// </summary>
        private void OnMomentShown(string key)
        {
            if (FxMoments.IsMomentKey(key)) _lastMoment = key;
            if (FxMomentPanel.NotifyShown(key)) ShowNotification(new GUIContent("이 순간에서 멈췄다"));
            FollowLine(key);
            Repaint();
        }

        /// <summary>
        /// 따라가기가 켜져 있고 고치던 것이 없으면 게임에 뜬 줄과 그 자리(대사 파일과 장면)를 고른다. 글이 같아도 자리가 바뀌면 다시 고른다.
        /// line과 지금 대화의 자리를 사용하며, 고른 줄과 자리를 바꾼다.
        /// </summary>
        private void FollowLine(string line)
        {
            if (!_follow || HasChanges() || string.IsNullOrEmpty(line)) return;
            FindLineSource(line, out string fileName, out string nodeId, out _);
            if (line != _selectedLine || fileName != _selectedFile || nodeId != _selectedNode) Select(line, false);
        }

        /// <summary>
        /// 연출 표, 묶음, 빠진 렌더러 수를 다시 읽는다.
        /// 입력값은 없으며, _table, _presets, _missingRenderers를 바꾼다.
        /// </summary>
        private void RefreshAssets()
        {
            _table = FxSetup.LoadTable();
            _presets = FxSetup.LoadPresets();
            _missingRenderers = FxSetup.MissingRenderers().Count;
        }

        /// <summary>
        /// 연출 표나 렌더러 등록이 없으면 만드는 버튼을 보인다. 저절로 만들지 않는다.
        /// _table과 _missingRenderers를 사용하며, 누르면 애셋을 만든다.
        /// </summary>
        private void DrawSetup()
        {
            if (_table == null)
            {
                EditorGUILayout.HelpBox("연출 표가 없다. 적용한 연출은 " + FxSetup.TABLE_PATH + "에 저장된다.", MessageType.Warning);
                if (GUILayout.Button("연출 표 만들기")) _table = FxSetup.CreateTable();
            }
            if (_missingRenderers > 0)
            {
                EditorGUILayout.HelpBox("화면 효과(밝기 전환, 블러)를 그릴 연출 패스가 URP 렌더러 " + _missingRenderers + "개에 없다.", MessageType.Warning);
                if (GUILayout.Button("렌더러에 연출 패스 등록"))
                {
                    int added = FxSetup.RegisterRendererFeatures();
                    ShowNotification(new GUIContent(added > 0 ? "렌더러 " + added + "개에 등록했다" : "연출 셰이더를 찾지 못했다"));
                    _missingRenderers = FxSetup.MissingRenderers().Count;
                }
            }
        }

        /// <summary>
        /// 왼쪽 줄 목록을 그린다. Play 중이면 지금 화면의 줄을 맨 위에 보이고, 아래에 대사 파일, 장면, 줄 순서로 접어 보인다.
        /// _files, _search, 연출 표를 사용하며, 누른 줄을 고른다.
        /// </summary>
        private void DrawLineList()
        {
            if (Application.isPlaying)
            {
                EditorGUILayout.LabelField("지금 화면의 줄", EditorStyles.boldLabel);
                string current = GameFx.CurrentLine;
                EditorGUILayout.LabelField(string.IsNullOrEmpty(current) ? "(아직 없음)" : current, EditorStyles.wordWrappedLabel);
                EditorGUILayout.BeginHorizontal();
                _follow = GUILayout.Toggle(_follow, "따라가기", GUILayout.Width(80f));
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(current)))
                {
                    if (GUILayout.Button("이 줄 고르기"))
                    {
                        Select(current, true);
                        ExitIfDialogShown();
                    }
                }
                EditorGUILayout.EndHorizontal();
                // 대화창 없이 일어난 마지막 게임 순간을 보여 따라가기를 끈 채로도 바로 고르게 한다.
                if (_lastMoment.Length > 0)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("마지막 게임 순간: " + FxMoments.DisplayName(_lastMoment), EditorStyles.miniLabel);
                    if (GUILayout.Button("이 순간 고르기", GUILayout.Width(90f)))
                    {
                        Select(_lastMoment, true);
                        ExitIfDialogShown();
                    }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.Space(4f);
            }
            EditorGUILayout.BeginHorizontal();
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            // 대사 CSV가 바뀌었으면 누르지 않아도 다시 읽어, 옛 줄 글에 연출을 적용하는 일을 막음
            if (GUILayout.Button("새로 읽기", GUILayout.Width(70f)) || _filesVersion != FxLineSource.Version) ReloadLines();
            EditorGUILayout.EndHorizontal();
            string query = (_search ?? "").Trim();
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
            // 대사 글이 바뀌어 게임에서 재생되지 않게 된 연출을 목록 맨 위에 보여 옮기거나 지우게 함
            DrawLostCues();
            foreach (FxLineSource.LineFile file in _files)
            {
                string fileKey = "f:" + file.Name;
                bool fileOpen = query.Length > 0 || _openFolds.Contains(fileKey);
                bool fileNowOpen = EditorGUILayout.Foldout(fileOpen, file.Name + CountLabel(FileCount(file)), true);
                if (query.Length == 0) SetFold(fileKey, fileNowOpen);
                if (!fileNowOpen) continue;
                EditorGUI.indentLevel++;
                string playScene = SceneFor(file.Name);
                foreach (FxLineSource.LineGroup group in file.Groups)
                {
                    if (query.Length > 0 && !GroupMatches(group, query)) continue;
                    string groupKey = "g:" + file.Name + "/" + group.Id;
                    bool groupOpen = query.Length > 0 || _openFolds.Contains(groupKey);
                    // Play할 씬이 대화 칸에 띄우지 않는 장면은 흐리게 그리고 이유를 붙여, 장면 가기가 되지 않는 줄임을 미리 알린다.
                    bool shown = file.Kind != FxLineKind.Dialogue || FxSceneJump.CanShow(playScene, file.Name, group.Id);
                    Color oldColor = GUI.color;
                    if (!shown) GUI.color = new Color(1f, 1f, 1f, 0.45f);
                    bool groupNowOpen = EditorGUILayout.Foldout(groupOpen, group.Id + CountLabel(GroupCount(group)) + (shown ? "" : "  (" + Path.GetFileNameWithoutExtension(playScene) + "에 안 나옴)"), true);
                    GUI.color = oldColor;
                    if (query.Length == 0) SetFold(groupKey, groupNowOpen);
                    if (!groupNowOpen) continue;
                    foreach (string line in group.Lines)
                    {
                        if (query.Length > 0 && LineLabel(line).IndexOf(query, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                        // 같은 답이 여러 선택지에 있으면 선택지마다 한 칸씩 보여, 장면 가기가 고른 선택지로 가게 한다.
                        List<string> choices = group.ChoicesFor(line);
                        if (choices.Count <= 1) DrawLineButton(file.Name, group, line, choices.Count == 1 ? choices[0] : null, false, shown);
                        else foreach (string choice in choices) DrawLineButton(file.Name, group, line, choice, true, shown);
                    }
                }
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// 대사 CSV와 연출 애셋을 다시 읽고 고른 줄의 자리를 새 내용에 맞춘다.
        /// 대사 폴더와 FxLineSource.Version을 사용하며, _files, _filesVersion, 고른 줄의 자리, 연출 표와 묶음을 바꾼다.
        /// </summary>
        private void ReloadLines()
        {
            _files = FxLineSource.Load();
            _filesVersion = FxLineSource.Version;
            FxSceneJump.ForgetScenes();
            RefreshSelectedSource();
            RefreshAssets();
        }

        /// <summary>
        /// 연출 표에 효과가 있지만 대사 파일에서 찾지 못한 줄을 접는 칸으로 보인다. 대사 글이 바뀐 줄의 연출은 게임에서 재생되지 않으므로 줄마다 옮기기, 고르기, 복사, 지우기를 둔다.
        /// _files와 연출 표를 사용하며, 누른 단추에 따라 연출 표, 복사 그릇, 고른 줄을 바꾼다.
        /// </summary>
        private void DrawLostCues()
        {
            if (_table == null) return;
            RefreshKnownLines();
            List<FxCue> lost = new List<FxCue>();
            foreach (FxCue cue in _table.Cues)
            {
                if (cue != null && cue.Effects.Count > 0 && !_knownLines.Contains(cue.Line)) lost.Add(cue);
            }
            if (lost.Count == 0) return;
            Color oldColor = GUI.color;
            GUI.color = new Color(1f, 0.8f, 0.35f);
            _lostOpen = EditorGUILayout.Foldout(_lostOpen, new GUIContent("대사 파일에 없는 줄의 연출 (" + lost.Count + ")", "대사 글이 바뀌었거나 대사 파일 밖에서 나오는 줄이다. 대사 글이 바뀐 줄의 연출은 게임에서 재생되지 않으니 바뀐 줄로 옮긴다."), true);
            GUI.color = oldColor;
            if (!_lostOpen) return;
            foreach (FxCue cue in lost) DrawLostCue(cue);
            EditorGUILayout.Space(6f);
        }

        /// <summary>
        /// 대사 파일에 없는 줄 하나를 그린다. 대사 파일에서 가장 비슷한 줄을 함께 보이고, 그 줄이 비어 있으면 통째로 옮길 수 있게 한다.
        /// cue를 사용하며, 누른 단추에 따라 연출 표, 복사 그릇, 고른 줄을 바꾼다.
        /// </summary>
        private void DrawLostCue(FxCue cue)
        {
            string similar = SimilarLine(cue.Line);
            _similarTies.TryGetValue(cue.Line, out string ties);
            EditorGUILayout.LabelField(new GUIContent("효과 " + cue.Effects.Count + "개 · " + cue.Line, cue.Line), EditorStyles.wordWrappedMiniLabel);
            if (similar != null) EditorGUILayout.LabelField(new GUIContent("→ 비슷한 줄: " + similar, similar), EditorStyles.wordWrappedMiniLabel);
            else if (ties != null) EditorGUILayout.LabelField(new GUIContent("→ 같은 정도로 비슷한 줄이 여럿: " + ties, ties), EditorStyles.wordWrappedMiniLabel);
            // 고친 채 적용하지 않은 줄이 옮기는 양쪽 중 하나면 사본을 다시 읽어 그 변경이 사라지므로 막는다.
            bool editing = (_selectedLine == cue.Line || (similar != null && _selectedLine == similar)) && HasChanges();
            string moveTip = ties != null ? "같은 정도로 비슷한 줄이 여럿이라 하나로 정할 수 없다. 복사해서 맞는 줄을 고른 뒤 효과 추가에서 붙여 넣는다"
                : similar == null ? "비슷한 줄을 찾지 못했다. 복사해서 바뀐 줄을 고른 뒤 효과 추가에서 붙여 넣는다"
                : _table.CountFor(similar) > 0 ? "그 줄에 이미 효과가 있다. 복사해서 그 줄을 고른 뒤 효과 추가에서 붙여 넣는다"
                : editing ? "적용하지 않은 변경이 있는 줄이다. 먼저 적용하거나 버린다"
                : "이 줄의 효과를 모두 비슷한 줄로 옮기고 이 줄에서 지운다";
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(similar == null || editing || _table.CountFor(similar) > 0))
            {
                if (GUILayout.Button(new GUIContent("비슷한 줄로 옮기기", moveTip), EditorStyles.miniButton)) MoveLostCue(cue.Line, similar);
            }
            if (GUILayout.Button(new GUIContent("고르기", "이 줄을 골라 효과를 보고 미리보기한다"), EditorStyles.miniButton, GUILayout.Width(44f)))
            {
                Select(cue.Line, true);
                ExitIfDialogShown();
            }
            if (GUILayout.Button(new GUIContent("복사", "이 줄의 상자를 모두 복사한다. 다른 줄을 골라 효과 추가에서 붙여 넣는다"), EditorStyles.miniButton, GUILayout.Width(40f)))
            {
                CopyToClipboard(cue.Effects);
                ShowNotification(new GUIContent("복사했다"));
            }
            using (new EditorGUI.DisabledScope(_selectedLine == cue.Line && HasChanges()))
            {
                if (GUILayout.Button(new GUIContent("지우기", "이 줄의 연출을 연출 표에서 지운다. Ctrl+Z로 되돌린다"), EditorStyles.miniButton, GUILayout.Width(44f))) DeleteLostCue(cue.Line);
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 줄의 연출을 다른 줄로 통째로 옮기고 원래 줄의 연출은 지운다. 효과 목록을 그대로 옮기므로 효과음이 맞출 효과의 이름표도 그대로 맞는다.
        /// from(원래 줄 글)과 to(효과가 없는 옮겨 갈 줄 글)를 사용하며, 연출 표를 바꾸고 고른 줄이 그 둘 중 하나면 편집 사본을 다시 읽는다.
        /// </summary>
        private void MoveLostCue(string from, string to)
        {
            FxCue cue = _table.Find(from);
            if (cue == null) return;
            // 코드에서 사라진 효과는 빈 값으로 읽혀 옮기지 못하고 원래 줄과 함께 지워지므로 먼저 묻는다.
            int missing = 0;
            foreach (FxEffect effect in cue.Effects) if (effect == null) missing++;
            if (missing > 0)
            {
                _dialogShown = true;
                if (!EditorUtility.DisplayDialog("연출 옮기기", "이 줄에 남은, 코드에서 사라진 효과 " + missing + "개는 옮겨지지 않고 지워진다. 옮길까?", "옮기기", "취소"))
                {
                    ExitIfDialogShown();
                    return;
                }
            }
            Undo.RecordObject(_table, "연출 옮기기");
            // 이 묶음을 되돌리면 사본도 다시 읽도록 실행 취소 묶음 번호를 남긴다.
            _lostCueGroups.Add(Undo.GetCurrentGroup());
            _table.SetEffects(to, cue.Effects);
            _table.SetEffects(from, new List<FxEffect>());
            EditorUtility.SetDirty(_table);
            AssetDatabase.SaveAssetIfDirty(_table);
            if (_selectedLine == from || _selectedLine == to) LoadDraft();
            ShowNotification(new GUIContent("옮겼다"));
            _dialogShown = false;
            GUIUtility.ExitGUI();
        }

        /// <summary>
        /// 묻고 나서 줄의 연출을 연출 표에서 지운다.
        /// line(지울 줄 글)을 사용하며, 연출 표를 바꾸고 고른 줄이면 편집 사본을 다시 읽는다.
        /// </summary>
        private void DeleteLostCue(string line)
        {
            FxCue cue = _table.Find(line);
            if (cue == null) return;
            _dialogShown = true;
            if (EditorUtility.DisplayDialog("연출 지우기", "대사 파일에 없는 줄의 효과 " + cue.Effects.Count + "개를 연출 표에서 지운다. Ctrl+Z로 되돌릴 수 있다.", "지우기", "취소"))
            {
                Undo.RecordObject(_table, "연출 지우기");
                // 이 묶음을 되돌리면 사본도 다시 읽도록 실행 취소 묶음 번호를 남긴다.
                _lostCueGroups.Add(Undo.GetCurrentGroup());
                _table.SetEffects(line, new List<FxEffect>());
                EditorUtility.SetDirty(_table);
                AssetDatabase.SaveAssetIfDirty(_table);
                if (_selectedLine == line) LoadDraft();
            }
            ExitIfDialogShown();
        }

        /// <summary>
        /// 대사 파일 목록이 새로 읽혔으면 줄 글 모음을 다시 만들고 찾아 둔 비슷한 줄을 지운다.
        /// _files를 사용하며, _knownLines, _knownFor, _similarLines를 바꾼다.
        /// </summary>
        private void RefreshKnownLines()
        {
            if (_knownFor == _files) return;
            _knownFor = _files;
            _knownLines.Clear();
            _similarLines.Clear();
            _similarTies.Clear();
            foreach (FxLineSource.LineFile file in _files)
            {
                foreach (FxLineSource.LineGroup group in file.Groups)
                {
                    foreach (string line in group.Lines) _knownLines.Add(line.Trim());
                }
            }
        }

        /// <summary>
        /// 대사 파일의 줄 중 주어진 글과 가장 비슷한 줄을 글자 편집 거리로 찾는다. 같은 정도로 비슷한 줄이 여럿이면 하나로 정하지 않는다. 찾은 결과는 대사 파일을 다시 읽을 때까지 남긴다.
        /// line과 _knownLines를 사용하며, 일치 비율이 SIMILAR_RATIO 이상인 가장 비슷한 줄을 반환한다. 없거나 여럿이면 null이고, 여럿이면 후보를 _similarTies에 남긴다.
        /// </summary>
        private string SimilarLine(string line)
        {
            if (_similarLines.TryGetValue(line, out string cached)) return cached;
            List<string> best = new List<string>();
            float bestRatio = SIMILAR_RATIO;
            foreach (string known in _knownLines)
            {
                int longer = Mathf.Max(line.Length, known.Length);
                if (longer == 0) continue;
                // 길이 차이만으로 지금 가장 비슷한 줄에 못 미치는 줄은 거리 계산을 건너뛴다.
                if (1f - (float)Mathf.Abs(line.Length - known.Length) / longer < bestRatio - 0.0001f) continue;
                float ratio = 1f - (float)EditDistance(line, known) / longer;
                if (ratio < bestRatio - 0.0001f) continue;
                if (best.Count > 0 && ratio > bestRatio + 0.0001f) best.Clear();
                best.Add(known);
                bestRatio = Mathf.Max(bestRatio, ratio);
            }
            string found = best.Count == 1 ? best[0] : null;
            if (best.Count > 1) _similarTies[line] = string.Join("  /  ", best);
            _similarLines[line] = found;
            return found;
        }

        /// <summary>
        /// 두 글의 글자 편집 거리(넣기, 빼기, 바꾸기 횟수)를 구한다.
        /// a와 b를 사용하며, 거리를 반환한다.
        /// </summary>
        private static int EditDistance(string a, string b)
        {
            int[] previous = new int[b.Length + 1];
            int[] current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) previous[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    current[j] = Mathf.Min(Mathf.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
                }
                int[] swap = previous;
                previous = current;
                current = swap;
            }
            return previous[b.Length];
        }

        /// <summary>
        /// 줄 하나를 누를 수 있는 칸으로 그린다. 효과가 붙은 줄은 앞에 개수를 보이고, 고른 줄은 눌린 모양이다.
        /// 같은 글이 여러 장면에 있어도 누른 장면의 줄만 고른 것으로 보고, 장면 가기도 그 장면으로 간다.
        /// 같은 답이 여러 선택지에 있으면 선택지마다 따로 그리고 뒤에 그 선택지 글을 붙인다.
        /// Play할 씬에 나오지 않는 줄은 흐리게 그린다. 골라서 효과를 볼 수는 있지만 장면 가기는 되지 않는다.
        /// fileName, group, line, choice(이 칸의 선택지 글), showChoice(선택지 글을 붙일지), shown(Play할 씬에 나오는지)을 사용하며, 누르면 그 줄과 장면, 선택지를 고른다.
        /// </summary>
        private void DrawLineButton(string fileName, FxLineSource.LineGroup group, string line, string choice, bool showChoice, bool shown)
        {
            int count = _table != null ? _table.CountFor(line) : 0;
            string label = (count > 0 ? "● " + count + "  " : "") + LineLabel(line) + (showChoice ? "   ← 선택지 \"" + choice + "\"" : "");
            bool selected = line == _selectedLine && group.Id == _selectedNode && fileName == _selectedFile && (!showChoice || choice == _selectedChoice);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(EditorGUI.indentLevel * 15f);
            Color oldColor = GUI.color;
            if (!shown) GUI.color = new Color(1f, 1f, 1f, 0.45f);
            bool pressed = GUILayout.Toggle(selected, new GUIContent(label, shown ? "" : "Play할 씬의 대화 칸에는 나오지 않는 줄이라 장면 가기가 되지 않는다"), _lineButton);
            GUI.color = oldColor;
            EditorGUILayout.EndHorizontal();
            if (pressed && !selected)
            {
                if (Select(line, true))
                {
                    _selectedFile = fileName;
                    _selectedNode = group.Id;
                    _selectedChoice = choice;
                }
                ExitIfDialogShown();
            }
        }

        /// <summary>
        /// 오른쪽 고른 줄 칸을 그린다. 줄 글, 장면 가기와 멈춤, 효과 상자, 효과 추가, 미리보기와 적용, 묶음 저장 순서다.
        /// 고른 줄과 편집 사본을 사용하며, 누른 버튼에 따라 사본과 연출 표를 바꾼다.
        /// </summary>
        private void DrawSelected()
        {
            if (string.IsNullOrEmpty(_selectedLine))
            {
                EditorGUILayout.HelpBox("왼쪽에서 연출을 붙일 대사 줄을 고른다.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField(LineLabel(_selectedLine), _selectedText);
            FxMoments.Moment moment = FxMoments.IsMomentKey(_selectedLine) ? FxMoments.Find(_selectedLine) : null;
            if (moment != null) EditorGUILayout.LabelField(moment.Description, EditorStyles.wordWrappedMiniLabel);
            if (!string.IsNullOrEmpty(_selectedFile)) EditorGUILayout.LabelField(_selectedFile + " / " + _selectedNode, EditorStyles.miniLabel);
            // 대사 파일에서 찾지 못한 줄은 적용해도 게임에서 재생되지 않을 수 있음을 알림
            else EditorGUILayout.HelpBox("대사 파일에서 이 줄을 찾지 못했다. 대사 글이 바뀌었으면 여기에 적용해도 게임에서 재생되지 않으니 왼쪽 목록에서 바뀐 줄을 고른다. 대사 파일 밖에서 나오는 줄이면 그대로 써도 된다.", MessageType.Warning);
            string shared = SharedPlaces(_selectedLine);
            if (shared.Length > 0) EditorGUILayout.HelpBox("같은 글이 " + shared + "에도 있다. 연출은 글로 저장되므로 적용하면 그곳에도 같이 걸린다.", MessageType.Warning);
            // 게임 순간과 대화창 밖 글은 대사 장면으로 갈 수 없어, 그 순간에서 멈추는 줄을 대신 그린다.
            if (KindOf(_selectedFile) == FxLineKind.Dialogue) DrawGoRow();
            else FxMomentPanel.DrawGoRow(_selectedLine, FxMomentPanel.SceneOf(_selectedLine, _selectedNode));
            EditorGUILayout.Space(6f);
            _boxScroll = EditorGUILayout.BeginScrollView(_boxScroll);
            FxMomentPanel.DrawParts(_selectedLine);
            DrawPicker();
            DrawEffectBoxes();
            EditorGUILayout.Space(8f);
            DrawAddEffect();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.Space(6f);
            DrawPreviewRow();
            DrawPresetSave();
        }

        /// <summary>
        /// Play할 씬 고르기, "그 장면으로", 멈춤과 계속 버튼을 그린다.
        /// 고른 대사 파일과 빌드 씬 목록을 사용하며, 고른 씬을 편집기 설정에 기억하고 누르면 장면으로 가거나 시간을 멈춘다.
        /// </summary>
        private void DrawGoRow()
        {
            EditorGUILayout.BeginHorizontal();
            string scenePath = SceneFor(_selectedFile);
            string[] scenes = SceneChoices(_selectedFile);
            int index = System.Array.IndexOf(scenes, scenePath);
            string[] names = new string[scenes.Length];
            for (int i = 0; i < scenes.Length; i++)
            {
                // 이 대사 파일을 쓰지 않는 씬은 하위 메뉴로 내려, 고르면 장면을 찾지 못한다는 것을 알 수 있게 한다.
                string name = Path.GetFileNameWithoutExtension(scenes[i]);
                names[i] = FxSceneJump.UsesFile(scenes[i], _selectedFile) ? name : "이 대사를 쓰지 않는 씬/" + name;
            }
            int picked = EditorGUILayout.Popup("Play할 씬", index, names);
            if (picked != index && picked >= 0 && !string.IsNullOrEmpty(_selectedFile))
            {
                EditorPrefs.SetString(PREF_SCENE + _selectedFile, scenes[picked]);
                scenePath = scenes[picked];
            }
            bool found = !string.IsNullOrEmpty(_selectedNode);
            // 고른 Play 씬이 대화 칸에 띄우지 않는 줄(링 미로 씬의 조합 장면, 문 질문 등)은 갈 수 없어 누르지 못하게 한다.
            bool showable = !found || FxSceneJump.CanShow(scenePath, _selectedFile, _selectedNode);
            string goTip = !found ? "대사 파일에서 이 줄을 찾지 못했다. 왼쪽 목록에서 줄을 다시 고른다"
                : !showable ? "Play할 씬의 대화 칸에는 나오지 않는 줄이다. 이 줄을 띄우는 씬으로 바꾸면 갈 수 있다" : "";
            // 새로 읽은 대사 파일에서 고른 줄이 없어졌으면 갈 장면을 몰라 누르지 못하게 한다.
            using (new EditorGUI.DisabledScope(!found || !showable))
            if (GUILayout.Button(new GUIContent("그 장면으로", goTip), GUILayout.Width(90f)))
            {
                // Play를 새로 켜도 적용하지 않은 변경은 스크립트를 다시 읽는 동안 남겨 두므로 묻지 않고 바로 간다.
                string message = FxSceneJump.Go(scenePath, _selectedFile, _selectedNode, _selectedLine, _selectedChoice);
                ShowNotification(new GUIContent(message));
            }
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button(FxSceneJump.Paused ? "계속" : "멈춤", GUILayout.Width(60f)))
                {
                    if (FxSceneJump.Paused) FxSceneJump.Resume();
                    else FxSceneJump.Pause();
                }
            }
            EditorGUILayout.EndHorizontal();
            if (!showable)
            {
                string sceneName = Path.GetFileNameWithoutExtension(scenePath);
                string why = !FxSceneJump.UsesFile(scenePath, _selectedFile) ? sceneName + "은 이 대사 파일을 쓰지 않는다."
                    : sceneName + "의 대화 칸에는 이 줄이 나오지 않는다. 조합 장면이나 문 질문처럼 다른 씬에서만 대화 칸에 뜨는 줄이다.";
                EditorGUILayout.HelpBox(why + " Play할 씬을 이 줄을 띄우는 씬으로 바꾸면 갈 수 있다.", MessageType.Info);
            }
            if (!string.IsNullOrEmpty(FxSceneJump.Status)) EditorGUILayout.LabelField(FxSceneJump.Status, EditorStyles.miniLabel);
        }

        /// <summary>
        /// 요소를 쓰거나 위치를 정하는 효과가 있을 때만 화면 판을 접을 수 있게 보인다.
        /// 편집 사본을 사용하며, 화면 판에서 바꾼 요소와 위치를 사본에 넣는다.
        /// </summary>
        private void DrawPicker()
        {
            bool needed = false;
            foreach (FxEffect effect in _draft.Effects)
            {
                if (effect != null && (effect.UsesElement || FxScreenPicker.UsesPoint(effect))) needed = true;
            }
            if (!needed) return;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            _pickerOpen = EditorGUILayout.Foldout(_pickerOpen, "화면 판", true);
            if (_pickerOpen) _picker.Draw(this, _draft.Effects, DraftChangedFromCode);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(6f);
        }

        /// <summary>
        /// 편집 사본의 효과 상자들을 그린다. 머리 줄에 이름, 약·중·강, 켜기, X가 있고 펼치면 값 칸이 보인다.
        /// _draftObject를 사용하며, 바뀐 값을 사본에 넣고 X를 누르면 그 상자를 뺀다.
        /// </summary>
        private void DrawEffectBoxes()
        {
            _draftObject.Update();
            SerializedProperty effects = _draftObject.FindProperty("_effects");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("효과 " + effects.arraySize + "개", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(effects.arraySize == 0))
            {
                if (GUILayout.Button(new GUIContent("전체 복사", "이 줄의 상자를 모두 복사한다. 다른 줄의 효과 추가에서 붙여 넣는다"), EditorStyles.miniButton, GUILayout.Width(64f)))
                {
                    CopyToClipboard(_draft.Effects);
                }
            }
            EditorGUILayout.EndHorizontal();
            if (effects.arraySize == 0) EditorGUILayout.HelpBox("아래 효과 추가에서 갈래를 펼쳐 효과를 누른다.", MessageType.None);
            else DrawTimeline();
            // UI까지 효과는 UI를 다 그린 뒤에만 걸 수 있어, 그보다 아래 상자의 게임 화면만 효과보다 먼저 합성할 수 없음을 알린다.
            if (HasLayerOrderConflict(_draft.Effects)) EditorGUILayout.HelpBox("\"UI까지\" 효과는 UI를 다 그린 뒤에 걸려서, 상자 순서와 상관없이 \"게임 화면만\" 효과 위에 합성된다.", MessageType.Info);
            for (int i = 0; i < effects.arraySize; i++)
            {
                SerializedProperty element = effects.GetArrayElementAtIndex(i);
                FxEffect effect = _draft.Effects[i];
                if (effect == null) continue;
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                // 화면 판의 테두리와 점이 같은 색이라 어느 상자의 표시인지 알 수 있다.
                EditorGUI.DrawRect(GUILayoutUtility.GetRect(4f, 18f, GUILayout.Width(4f)), FxScreenPicker.ColorOf(i));
                element.isExpanded = EditorGUILayout.Foldout(element.isExpanded, (i + 1) + ". " + effect.DisplayName, true, EditorStyles.foldoutHeader);
                SerializedProperty returns = element.FindPropertyRelative("_return");
                bool returnOn = returns.boolValue;
                if (effect.HasReturnOption)
                {
                    returnOn = GUILayout.Toggle(returns.boolValue, new GUIContent("Return",
                        "켜면 정한 시간 뒤나 다음 줄에서 원래대로 돌아온다. 끄면 Reset이 풀 때까지 걸린 모습 그대로 남는다"), EditorStyles.miniButton, GUILayout.Width(56f));
                }
                FxLevel? level = null;
                if (GUILayout.Button(new GUIContent("약", LevelTip(effect, FxLevel.Low)), EditorStyles.miniButtonLeft, GUILayout.Width(28f))) level = FxLevel.Low;
                if (GUILayout.Button(new GUIContent("중", LevelTip(effect, FxLevel.Mid)), EditorStyles.miniButtonMid, GUILayout.Width(28f))) level = FxLevel.Mid;
                if (GUILayout.Button(new GUIContent("강", LevelTip(effect, FxLevel.High)), EditorStyles.miniButtonRight, GUILayout.Width(28f))) level = FxLevel.High;
                SerializedProperty enabled = element.FindPropertyRelative("_enabled");
                GUIContent eye = new GUIContent(EditorGUIUtility.IconContent(enabled.boolValue ? EYE_ON_ICON : EYE_OFF_ICON).image,
                    enabled.boolValue ? "켜짐 (누르면 지우지 않고 잠깐 끈다)" : "꺼짐 (누르면 다시 켠다)");
                bool on = GUILayout.Toggle(enabled.boolValue, eye, EditorStyles.miniButton, GUILayout.Width(28f));
                int move = 0;
                using (new EditorGUI.DisabledScope(i == 0))
                {
                    if (GUILayout.Button(new GUIContent("▲", "위로 옮긴다. 화면 효과는 위 상자부터 차례로 겹쳐 그려진다"), EditorStyles.miniButtonLeft, GUILayout.Width(22f))) move = -1;
                }
                using (new EditorGUI.DisabledScope(i == effects.arraySize - 1))
                {
                    if (GUILayout.Button(new GUIContent("▼", "아래로 옮긴다. 화면 효과는 위 상자부터 차례로 겹쳐 그려진다"), EditorStyles.miniButtonRight, GUILayout.Width(22f))) move = 1;
                }
                if (GUILayout.Button(new GUIContent("복사", "이 상자를 복사한다. 다른 줄의 효과 추가에서 붙여 넣는다"), EditorStyles.miniButton, GUILayout.Width(36f)))
                {
                    CopyToClipboard(new List<FxEffect> { effect });
                }
                bool copy = GUILayout.Button(new GUIContent("복제", "같은 값의 상자를 바로 아래에 하나 더 만든다"), EditorStyles.miniButton, GUILayout.Width(36f));
                bool remove = GUILayout.Button("X", EditorStyles.miniButton, GUILayout.Width(22f));
                EditorGUILayout.EndHorizontal();
                if (on != enabled.boolValue)
                {
                    enabled.boolValue = on;
                    ApplyDraftChange();
                }
                if (returnOn != returns.boolValue)
                {
                    returns.boolValue = returnOn;
                    ApplyDraftChange();
                }
                if (move != 0)
                {
                    RecordDraft("상자 옮기기");
                    _picker.ResetSelection();
                    _draft.Effects.RemoveAt(i);
                    _draft.Effects.Insert(i + move, effect);
                    EditorGUILayout.EndVertical();
                    DraftChangedFromCode();
                    GUIUtility.ExitGUI();
                }
                if (copy)
                {
                    RecordDraft("상자 복제");
                    _picker.ResetSelection();
                    // 복제본은 원래 상자와 다른 상자라 소리 상자가 맞출 효과로 고를 이름표를 물려받지 않는다.
                    FxEffect clone = effect.Clone();
                    clone.ClearKey();
                    _draft.Effects.Insert(i + 1, clone);
                    EditorGUILayout.EndVertical();
                    DraftChangedFromCode();
                    GUIUtility.ExitGUI();
                }
                if (remove)
                {
                    RecordDraft("상자 지우기");
                    _picker.ResetSelection();
                    _draft.Effects.RemoveAt(i);
                    FxSoundBoxDrawer.ForgetMatchesTo(_draft.Effects, effect);
                    EditorGUILayout.EndVertical();
                    DraftChangedFromCode();
                    GUIUtility.ExitGUI();
                }
                if (level.HasValue)
                {
                    RecordDraft("약·중·강");
                    effect.ApplyLevel(level.Value);
                    DraftChangedFromCode();
                }
                DrawTargetRow(effect);
                if (effect.UsesElement) DrawElementRow(i, effect);
                // FMOD 소리 고르기 창은 이 창의 값 바뀜 확인을 거치지 않고 소리를 넣으므로, 고른 소리가 바뀌었는지 따로 보고 사본에 반영한다.
                // 접힌 상자도 같은 이름으로 덮어써 소리 길이가 바뀌었거나 약·중·강으로 바뀌는 시간이 바뀌면 시간 줄 길이를 맞춘다.
                if (effect is FxSoundEffect soundBox && FxSoundBoxDrawer.EventChanged(soundBox))
                {
                    FxSoundBoxDrawer.FitLength(soundBox);
                    DraftChangedFromCode();
                }
                if (element.isExpanded)
                {
                    if (FxSoundBoxDrawer.ShowsGraph(effect)) DrawEnvelopeGraph(effect);
                    DrawEffectFields(element, effect);
                }
                EditorGUILayout.EndVertical();
            }
        }

        /// <summary>
        /// 쌓은 효과들이 언제 시작해 언제 끝나는지 한 줄씩 막대로 보인다. 지속 효과와 다음 줄까지 효과는 오른쪽 끝까지 이어지고, 미리보기 중에는 재생 위치 선이 움직인다.
        /// 편집 사본의 효과와 미리보기 시작 시각을 사용하며, 상자 목록 위에 그린다.
        /// </summary>
        private void DrawTimeline()
        {
            List<FxEffect> effects = _draft.Effects;
            float span = 1f;
            foreach (FxEffect effect in effects)
            {
                if (effect != null && BarSpan(effect, effects, out _, out float barEnd)) span = Mathf.Max(span, barEnd + 0.5f);
                else if (effect != null) span = Mathf.Max(span, EndOf(effect) + 0.5f);
            }
            // 끄는 동안 시간 줄 길이가 바뀌면 같은 자리에 놓아도 시각이 달라지므로, 놓을 때까지 누를 때의 길이로 고정함
            if (_dragBar >= 0) span = _dragSpan;
            const float rowHeight = 9f;
            Rect rect = GUILayoutUtility.GetRect(10f, effects.Count * (rowHeight + 2f) + 16f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.22f));
            Rect bars = new Rect(rect.x + 18f, rect.y + 2f, rect.width - 22f, rect.height - 16f);
            for (int i = 0; i < effects.Count; i++)
            {
                FxEffect effect = effects[i];
                if (effect == null) continue;
                float y = bars.y + i * (rowHeight + 2f);
                GUI.Label(new Rect(rect.x + 2f, y - 3f, 16f, 14f), (i + 1).ToString(), EditorStyles.miniLabel);
                // 효과에 맞춘 효과음은 맞춘 효과가 소리를 내는 때에 막대를 그리고, 시작 시각을 그 효과가 정하므로 끌지 않는다.
                bool linked = BarSpan(effect, effects, out float barStart, out float barStop);
                bool open = !linked && (effect.Persists || effect.UntilNextLine);
                float x0 = bars.x + bars.width * barStart / span;
                float x1 = open ? bars.xMax : Mathf.Min(bars.x + bars.width * barStop / span, bars.xMax);
                Color color = FxScreenPicker.ColorOf(i);
                // 게임 이어가기는 게임이 기다리는 구간을 순간부터 그 시각까지 노란 막대로 보인다.
                if (effect is FxHold)
                {
                    x0 = bars.x;
                    x1 = Mathf.Min(bars.x + bars.width * effect.Start / span, bars.xMax);
                    color = new Color(1f, 0.82f, 0.2f);
                }
                if (!effect.Enabled) color.a = 0.3f;
                EditorGUI.DrawRect(new Rect(x0, y, Mathf.Max(x1 - x0, 2f), rowHeight), color);
                if (!linked && effect.EaseIn > 0f && !open && effect.Duration > 0f)
                {
                    // 들어가는 구간은 옅게 덧칠해 효과가 다 걸리는 때를 보인다.
                    float xi = bars.x + bars.width * effect.ReachedAt / span;
                    EditorGUI.DrawRect(new Rect(x0, y, Mathf.Max(xi - x0, 1f), rowHeight), new Color(1f, 1f, 1f, 0.25f));
                }
                if (open) GUI.Label(new Rect(bars.xMax - 70f, y - 3f, 70f, 14f), effect.Persists ? "지속 →" : "다음 줄 →", EditorStyles.miniLabel);
                if (linked)
                {
                    GUI.Label(new Rect(x0 + 2f, y - 3f, 120f, 14f), "효과에 맞춤", EditorStyles.miniLabel);
                    continue;
                }
                Rect hit = new Rect(x0, y - 1f, Mathf.Max(x1 - x0, 8f), rowHeight + 2f);
                EditorGUIUtility.AddCursorRect(hit, MouseCursor.ResizeHorizontal);
                DragBar(i, effect, hit, bars, span);
            }
            // 맨 아래 줄은 막대가 없는 눈금 줄이라 지속 효과가 끝까지 차도 언제든 눌러 그 순간부터 볼 수 있다.
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 14f, rect.width, 14f), new Color(1f, 1f, 1f, 0.04f));
            for (float tick = 0.5f; tick < span; tick += 0.5f)
            {
                float tx = bars.x + bars.width * tick / span;
                float th = Mathf.Approximately(tick % 1f, 0f) ? 6f : 3f;
                EditorGUI.DrawRect(new Rect(tx, rect.yMax - 14f, 1f, th), new Color(1f, 1f, 1f, 0.35f));
            }
            GUI.Label(new Rect(bars.x, rect.yMax - 15f, 60f, 14f), "0초", EditorStyles.miniLabel);
            string hint = _dragBar >= 0 && _dragBar < effects.Count && effects[_dragBar] != null
                ? (_dragBar + 1) + "번 시작 " + effects[_dragBar].Start.ToString("0.00") + "초"
                : Application.isPlaying ? "막대를 끌면 시작 시각이 옮겨지고, 빈 곳을 누르면 그 순간부터 미리보기한다" : "막대를 좌우로 끌면 시작 시각이 옮겨진다";
            GUI.Label(new Rect(bars.x + 40f, rect.yMax - 15f, bars.width - 90f, 14f), hint, EditorStyles.centeredGreyMiniLabel);
            GUI.Label(new Rect(bars.xMax - 40f, rect.yMax - 15f, 40f, 14f), span.ToString("0.0") + "초", EditorStyles.miniLabel);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition) && Application.isPlaying)
            {
                // 막대 밖 빈 곳을 누르면 그 순간부터 미리보기를 다시 돈다.
                StartPreview(Mathf.Clamp((e.mousePosition.x - bars.x) / bars.width, 0f, 1f) * span);
                e.Use();
            }
            if (_previewing)
            {
                float elapsed = (float)(EditorApplication.timeSinceStartup - _previewStartedAt);
                if (elapsed <= span)
                {
                    float x = bars.x + bars.width * elapsed / span;
                    EditorGUI.DrawRect(new Rect(x, rect.y, 1.5f, rect.height - 14f), Color.white);
                }
            }
        }

        /// <summary>
        /// 시간 줄의 막대를 좌우로 끌어 효과의 시작 시각을 옮긴다. 0.05초 단위로 맞추고, 놓으면 미리보기를 처음부터 다시 돈다.
        /// index, effect, hit(막대를 잡는 칸), bars(막대 영역), span(시간 줄 길이)과 마우스 입력을 사용하며, 효과의 시작 시각을 바꾼다.
        /// </summary>
        private void DragBar(int index, FxEffect effect, Rect hit, Rect bars, float span)
        {
            Event e = Event.current;
            float timeAtMouse = (e.mousePosition.x - bars.x) / bars.width * span;
            switch (e.type)
            {
                case EventType.MouseDown when e.button == 0 && hit.Contains(e.mousePosition):
                    _draftObject.ApplyModifiedProperties();
                    _dragUndoGroup = Undo.GetCurrentGroup();
                    _dragBar = index;
                    _dragOffset = timeAtMouse - effect.Start;
                    _dragSpan = span;
                    e.Use();
                    break;
                case EventType.MouseDrag when _dragBar == index:
                    // 값이 바뀌는 틀마다 기록하고, 놓을 때 한 번의 실행 취소로 묶는다.
                    Undo.RecordObject(_draft, "연출 편집기: 시작 시각 옮기기");
                    // 고정한 시간 줄 안에서만 옮기고, 더 뒤로는 놓은 뒤 늘어난 시간 줄에서 다시 끈다.
                    effect.Start = Mathf.Clamp(Mathf.Round((timeAtMouse - _dragOffset) / 0.05f) * 0.05f, 0f, span);
                    _draftObject.Update();
                    _dirty = true;
                    e.Use();
                    Repaint();
                    break;
                case EventType.MouseUp when _dragBar == index:
                    _dragBar = -1;
                    Undo.CollapseUndoOperations(_dragUndoGroup);
                    e.Use();
                    DraftChangedFromCode();
                    break;
            }
        }

        /// <summary>
        /// 시간 줄에 그릴 막대의 시작과 끝을 구한다. 효과에 맞춘 효과음은 맞춘 효과가 소리를 내는 때를 쓴다.
        /// effect와 effects(같은 줄의 효과들)를 사용하며, start와 end(초)를 내보내고 효과에 맞춘 효과음이면 true를 반환한다.
        /// </summary>
        private static bool BarSpan(FxEffect effect, IReadOnlyList<FxEffect> effects, out float start, out float end)
        {
            FxEffect matched = effect is FxSfx sfx ? sfx.FindMatched(effects) : null;
            if (matched == null)
            {
                start = effect.Start;
                end = EndOf(effect);
                return false;
            }
            FxSfx linked = (FxSfx)effect;
            start = linked.ShownStart(matched);
            end = start + linked.ShownLength(matched);
            return true;
        }

        /// <summary>
        /// 효과가 끝나는 때를 재생 시작 기준으로 구한다. 지속 효과와 다음 줄까지 효과는 끝 모습에 닿는 때를 쓴다.
        /// effect의 시간 값을 사용하며, 초를 반환한다.
        /// </summary>
        private static float EndOf(FxEffect effect)
        {
            if (effect is FxReset) return effect.Start + effect.EaseOut;
            if (effect.Persists || effect.UntilNextLine) return effect.ReachedAt;
            return effect.Start + Mathf.Max(effect.Duration, effect.EaseIn);
        }

        /// <summary>
        /// 약·중·강 버튼에 띄울 설명을 만든다. 그 단계를 누르면 바뀔 값을 지금 값과 함께 보인다.
        /// effect와 level을 사용하며, 효과 사본에 그 단계를 넣어 본 뒤 달라지는 칸을 "이름: 지금 → 바뀔 값"으로 이은 글을 반환한다.
        /// </summary>
        private static string LevelTip(FxEffect effect, FxLevel level)
        {
            string before = JsonUtility.ToJson(effect);
            string key = effect.GetType().Name + (int)level + before;
            if (LEVEL_TIPS.TryGetValue(key, out string cached)) return cached;
            if (LEVEL_TIPS.Count > 256) LEVEL_TIPS.Clear();
            FxEffect trial = effect.Clone();
            trial.ApplyLevel(level);
            string tipText = before == JsonUtility.ToJson(trial) ? "지금 값과 같다" : LevelDiff(effect, trial);
            LEVEL_TIPS[key] = tipText;
            return tipText;
        }

        /// <summary>
        /// 두 효과의 직렬화 필드를 비교해 달라진 칸을 글로 잇는다. 곡선 칸은 단계가 바꾸지 않아 뺀다.
        /// effect(지금 값)와 trial(단계를 넣어 본 값)을 사용하며, 설명 글을 반환한다.
        /// </summary>
        private static string LevelDiff(FxEffect effect, FxEffect trial)
        {
            System.Text.StringBuilder tip = new System.Text.StringBuilder("누르면 바뀌는 값\n");
            foreach (System.Reflection.FieldInfo field in AllFields(effect.GetType()))
            {
                if (field.FieldType == typeof(AnimationCurve)) continue;
                object now = field.GetValue(effect);
                object next = field.GetValue(trial);
                if (Equals(now, next)) continue;
                FxLabelAttribute label = (FxLabelAttribute)System.Attribute.GetCustomAttribute(field, typeof(FxLabelAttribute));
                tip.Append(label != null ? label.Label : field.Name).Append(": ").Append(Format(now)).Append(" → ").Append(Format(next)).Append("\n");
            }
            return tip.ToString().TrimEnd();
        }

        /// <summary>
        /// 효과 타입과 바탕 타입들의 직렬화 필드를 모은다.
        /// type을 사용하며, 바탕 클래스부터 필드 목록을 반환한다.
        /// </summary>
        private static List<System.Reflection.FieldInfo> AllFields(System.Type type)
        {
            List<System.Reflection.FieldInfo> fields = new List<System.Reflection.FieldInfo>();
            for (System.Type t = type; t != null && t != typeof(object); t = t.BaseType)
            {
                foreach (System.Reflection.FieldInfo field in t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (field.IsDefined(typeof(SerializeField), false) || field.IsPublic) fields.Insert(0, field);
                }
            }
            return fields;
        }

        /// <summary>
        /// 설명에 넣을 값을 짧은 글로 바꾼다. 소수는 둘째 자리까지 보인다.
        /// value를 사용하며, 글을 반환한다.
        /// </summary>
        private static string Format(object value)
        {
            switch (value)
            {
                case float f: return f.ToString("0.##");
                case bool b: return b ? "켬" : "끔";
                case Color c: return "#" + ColorUtility.ToHtmlStringRGB(c);
                case Vector2 v: return "(" + v.x.ToString("0.##") + ", " + v.y.ToString("0.##") + ")";
                default: return value != null ? value.ToString() : "";
            }
        }

        /// <summary>
        /// 효과 상자의 대상 칸을 그린다. 누르면 화면 전체와 지금 보이는 요소들이 Hierarchy 모양 그대로 메뉴로 뜬다.
        /// effect를 사용하며, 누르면 대상 메뉴를 띄운다.
        /// </summary>
        private void DrawTargetRow(FxEffect effect)
        {
            if (!effect.SupportsElement) return;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(effect is FxReset ? "풀 대상" : "대상");
            string label;
            if (effect.Target == FxTarget.Screen) label = ScreenTargetName(effect);
            else if (string.IsNullOrEmpty(effect.ElementPath)) label = "요소 (아직 고르지 않음)";
            else
            {
                string path = effect.ElementPath;
                label = path.Substring(path.LastIndexOf('/') + 1) + (FxElement.Find(path) == null ? "  (찾을 수 없음)" : "");
            }
            if (EditorGUILayout.DropdownButton(new GUIContent(label, effect.ElementPath), FocusType.Passive)) ShowTargetMenu(effect);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 대상 메뉴를 띄운다. 맨 위는 화면 전체이고, 아래에 지금 화면에 보이는 그림과 UI를 경로대로 하위 메뉴로 둔다. 자식이 있는 오브젝트는 "(이 묶음 전체)"로 묶음째 고른다.
        /// effect와 지금 씬의 보이는 요소를 사용하며, 고르면 효과의 대상과 요소 경로를 바꾼다.
        /// </summary>
        private void ShowTargetMenu(FxEffect effect)
        {
            GenericMenu menu = new GenericMenu();
            bool screen = effect.Target == FxTarget.Screen;
            menu.AddItem(new GUIContent(ScreenTargetName(effect)), screen, () => SetTarget(effect, FxTarget.Screen, effect.ElementPath));
            menu.AddSeparator("");
            List<Transform> visible = new List<Transform>();
            FxElement.CollectVisible(visible);
            SortedSet<string> paths = new SortedSet<string>(System.StringComparer.Ordinal);
            HashSet<string> groups = new HashSet<string>();
            foreach (Transform t in visible)
            {
                string path = FxElement.PathOf(t);
                paths.Add(path);
                for (int cut = path.IndexOf('/'); cut > 0; cut = path.IndexOf('/', cut + 1))
                {
                    paths.Add(path.Substring(0, cut));
                    groups.Add(path.Substring(0, cut));
                }
            }
            foreach (string path in paths)
            {
                string item = groups.Contains(path) ? path + "/(이 묶음 전체)" : path;
                string chosen = path;
                menu.AddItem(new GUIContent(item), !screen && effect.ElementPath == path, () => SetTarget(effect, FxTarget.Element, chosen));
            }
            if (visible.Count == 0) menu.AddDisabledItem(new GUIContent(Application.isPlaying ? "지금 화면에 보이는 요소가 없다" : "열린 씬에 보이는 요소가 없다"));
            menu.ShowAsContext();
        }

        /// <summary>
        /// 화면 전체 대상의 보이는 이름을 구한다. Reset은 모든 효과를 푼다는 뜻으로 보인다.
        /// effect를 사용하며, 이름을 반환한다.
        /// </summary>
        private static string ScreenTargetName(FxEffect effect)
        {
            return effect is FxReset ? "지속 중인 모든 효과" : "화면 전체";
        }

        /// <summary>
        /// 효과의 대상을 바꾼다. 다른 요소를 고르면 위치를 요소 가운데로 둔다.
        /// effect, target, path를 사용하며, 효과의 대상과 요소 경로, 위치를 바꾼다.
        /// </summary>
        private void SetTarget(FxEffect effect, FxTarget target, string path)
        {
            RecordDraft("대상 바꾸기");
            effect.Target = target;
            if (target == FxTarget.Element && effect.ElementPath != path)
            {
                effect.ElementPath = path;
                effect.ElementPoint = new Vector2(0.5f, 0.5f);
            }
            DraftChangedFromCode();
        }

        /// <summary>
        /// 효과의 세기가 시간에 따라 어떻게 바뀌는지 작은 그래프로 그린다. 다음 줄이나 Reset을 기다리는 효과는 1초 뒤에 그 순간이 왔다고 보고 그린다.
        /// effect의 시간 값과 보간을 사용하며, 상자 안에 그래프를 그린다.
        /// </summary>
        private static void DrawEnvelopeGraph(FxEffect effect)
        {
            Rect rect = EditorGUI.IndentedRect(GUILayoutUtility.GetRect(10f, 54f, GUILayout.ExpandWidth(true)));
            EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.28f));
            const float top = 1.2f;
            const float bottom = -0.12f;
            bool reset = effect is FxReset;
            bool holds = !reset && (effect.Persists || effect.UntilNextLine);
            float release = holds ? effect.ReachedAt + 1f : -1f;
            float end = reset ? Mathf.Max(effect.EaseOut, 0.05f) * 1.25f
                : holds ? release + effect.EaseOut + 0.3f : Mathf.Max(effect.Duration, effect.ReachedAt) + 0.3f;
            Handles.color = new Color(1f, 1f, 1f, 0.15f);
            float zeroY = rect.yMax - (0f - bottom) / (top - bottom) * rect.height;
            float oneY = rect.yMax - (1f - bottom) / (top - bottom) * rect.height;
            Handles.DrawLine(new Vector3(rect.x, zeroY), new Vector3(rect.xMax, zeroY));
            Handles.DrawLine(new Vector3(rect.x, oneY), new Vector3(rect.xMax, oneY));
            Vector3[] points = new Vector3[96];
            for (int k = 0; k < points.Length; k++)
            {
                float t = end * k / (points.Length - 1);
                float v = reset ? 1f - FxEffect.Curve(effect.OutEase, effect.OutCurve, t / Mathf.Max(effect.EaseOut, 0.0001f)) : effect.Envelope(t, release);
                if (!reset && effect is FxScreenEffect screen && t >= effect.Start) v = screen.Amount(v) / Mathf.Max(effect.Intensity, 0.01f);
                float y = rect.yMax - (Mathf.Clamp(v, bottom, top) - bottom) / (top - bottom) * rect.height;
                points[k] = new Vector3(rect.x + rect.width * k / (points.Length - 1), y);
            }
            Handles.color = new Color(0.45f, 0.9f, 1f);
            Handles.DrawAAPolyLine(2f, points);
            if (holds)
            {
                float x = rect.x + rect.width * release / end;
                Handles.color = new Color(1f, 0.8f, 0.3f, 0.8f);
                Handles.DrawLine(new Vector3(x, rect.y), new Vector3(x, rect.yMax));
                GUI.Label(new Rect(x + 3f, rect.y + 1f, 120f, 16f), effect.Persists ? "Reset이 오면" : "다음 줄이 뜨면", EditorStyles.miniLabel);
            }
            string caption = reset ? "지속 효과가 돌아가는 모양" : effect.Persists ? "지속 (Return 꺼짐)" : "";
            if (caption.Length > 0) GUI.Label(new Rect(rect.x + 3f, rect.yMax - 16f, 160f, 16f), caption, EditorStyles.miniLabel);
            GUI.Label(new Rect(rect.xMax - 52f, rect.yMax - 16f, 50f, 16f), end.ToString("0.0") + "초", EditorStyles.miniLabel);
        }

        /// <summary>
        /// 효과 상자의 요소 줄을 그린다. 고른 요소의 경로와 찾음 여부, Hierarchy에서 고른 오브젝트로 넣기, 화면에서 고르기, Hierarchy에서 보기 버튼이 있다.
        /// index와 effect를 사용하며, 누르면 효과의 요소 경로와 위치를 바꾸거나 화면 판의 고르기를 켠다.
        /// </summary>
        private void DrawElementRow(int index, FxEffect effect)
        {
            Transform target = FxElement.Find(effect.ElementPath);
            bool chosen = !string.IsNullOrEmpty(effect.ElementPath);
            string label = !chosen ? "아직 고르지 않았다" : target != null ? effect.ElementPath : effect.ElementPath + "  (찾을 수 없음)";
            // 요소 대상이면 대상 칸에 이름이 보이므로, 당길 곳만 요소에 붙인 화면 줌일 때만 경로 줄을 보인다.
            if (effect.Target == FxTarget.Screen) EditorGUILayout.LabelField("당길 요소", label, chosen && target == null ? EditorStyles.boldLabel : EditorStyles.label);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(EditorGUIUtility.labelWidth);
            Transform selected = Selection.activeTransform;
            using (new EditorGUI.DisabledScope(selected == null))
            {
                if (GUILayout.Button(new GUIContent("선택한 오브젝트로", "Hierarchy나 씬 창에서 고른 오브젝트를 이 효과의 요소로 넣는다"), EditorStyles.miniButtonLeft))
                {
                    RecordDraft("요소 넣기");
                    effect.ElementPath = FxElement.PathOf(selected);
                    effect.ElementPoint = new Vector2(0.5f, 0.5f);
                    DraftChangedFromCode();
                }
            }
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                bool picking = _picker.PickIndex == index;
                bool pick = GUILayout.Toggle(picking, new GUIContent("화면에서 고르기", "화면 판에서 클릭한 자리에 겹친 요소 중에서 고른다"), EditorStyles.miniButtonMid);
                if (pick != picking)
                {
                    // 게임이 돌면 사진과 지금 화면이 어긋나므로, 고르기를 켤 때 게임을 멈춘다. 멈추면 지금 화면이 저절로 찍힌다.
                    // 사진에 미리보기 효과가 찍히지 않게, 고르기를 켜며 게임을 멈출 때도 미리보기를 먼저 멈춘다.
                    if (pick && !FxSceneJump.Paused)
                    {
                        _picker.StopPreviewForShot();
                        FxSceneJump.Pause();
                    }
                    else if (pick && !_picker.HasShot) _picker.Capture(this);
                    _pickerOpen = true;
                    _picker.TogglePicking(index);
                }
            }
            using (new EditorGUI.DisabledScope(target == null))
            {
                if (GUILayout.Button(new GUIContent("보기", "Hierarchy에서 이 요소를 고른다"), EditorStyles.miniButtonRight, GUILayout.Width(40f)))
                {
                    Selection.activeTransform = target;
                    EditorGUIUtility.PingObject(target);
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 효과 상자 하나의 값 칸을 차례로 그린다. 지금 대상에서 쓰지 않는 칸은 숨기고, 다음 줄까지 머무는 효과의 길이 칸은 흐리게 한다.
        /// 소리 상자는 "소리" 칸 아래에 듣기 단추를 두고, 미리보기 중 음량 칸만 바꾸면 처음부터 다시 틀지 않고 울리는 소리 음량을 바로 바꾼다.
        /// element(사본 목록의 효과 하나)와 effect를 사용하며, 값이 바뀌면 사본에 넣는다.
        /// </summary>
        private void DrawEffectFields(SerializedProperty element, FxEffect effect)
        {
            FxSoundEffect sound = effect as FxSoundEffect;
            // 음량 칸 말고 다른 칸이 바뀌었는지. 음량만 바뀐 소리 상자는 미리보기를 다시 틀지 않는다.
            bool otherChanged = false;
            EditorGUI.BeginChangeCheck();
            SerializedProperty field = element.Copy();
            SerializedProperty end = element.GetEndProperty();
            bool enterChildren = true;
            while (field.NextVisible(enterChildren) && !SerializedProperty.EqualContents(field, end))
            {
                enterChildren = false;
                if (IsHiddenField(effect, field.name)) continue;
                using (new EditorGUI.DisabledScope(IsUnusedField(effect, field.name)))
                {
                    EditorGUI.BeginChangeCheck();
                    if (sound != null && field.name == "_event")
                    {
                        EditorGUILayout.PropertyField(field, new GUIContent("소리"), true);
                        FxSoundBoxDrawer.DrawAudition(sound);
                    }
                    else EditorGUILayout.PropertyField(field, true);
                    if (EditorGUI.EndChangeCheck() && (sound == null || field.name != "_volume")) otherChanged = true;
                }
            }
            if (sound != null)
            {
                EditorGUI.BeginChangeCheck();
                string branch = FxSoundHistory.BranchNotice(_files, _table, _selectedFile, _selectedNode, _selectedLine, _draft.Effects);
                string before = sound is FxSfx ? null : FxSoundHistory.BeforeLineNote(_files, _table, _selectedFile, _selectedNode, _selectedLine);
                FxSoundBoxDrawer.DrawExtras(element, sound, _draft.Effects, branch, before);
                if (EditorGUI.EndChangeCheck()) otherChanged = true;
            }
            if (EditorGUI.EndChangeCheck())
            {
                if (sound != null && !otherChanged && _previewing)
                {
                    _draftObject.ApplyModifiedProperties();
                    _draftObject.Update();
                    _dirty = true;
                    FxSoundBoxDrawer.ApplyLiveVolume(sound);
                }
                else
                {
                    // 소리 상자는 고른 소리와 바뀌는 시간에 맞춰 시간 줄 길이를 다시 정한다.
                    if (sound != null)
                    {
                        _draftObject.ApplyModifiedProperties();
                        FxSoundBoxDrawer.FitLength(sound);
                        _draftObject.Update();
                    }
                    ApplyDraftChange();
                }
            }
            if (effect is FxDutchAngle dutch && dutch.FillZoom > 1.0001f)
            {
                EditorGUILayout.LabelField("모서리를 채우려고 " + dutch.FillZoom.ToString("0.00") + "배 당겨진다", EditorStyles.miniLabel);
            }
        }

        /// <summary>
        /// 지금 대상에서 쓰지 않는 값 칸인지 본다. 범위는 요소 대상일 때만, 화면 위치는 요소 안의 자리를 쓰지 않을 때만 쓴다.
        /// effect와 name(값 칸의 필드 이름)을 사용하며, 숨길 칸이면 true를 반환한다.
        /// </summary>
        private static bool IsHiddenField(FxEffect effect, string name)
        {
            if (effect is FxSoundEffect sound) return sound.HidesField(name);
            bool element = effect.Target == FxTarget.Element;
            if (effect is FxReset reset)
            {
                if (name == "_easeOut" || name == "_outEase") return reset.UseOwnTiming;
                if (name == "_outCurve") return reset.UseOwnTiming || effect.OutEase != FxEase.Custom;
                return name != "_start" && name != "_scope" && name != "_useOwnTiming";
            }
            switch (name)
            {
                case "_target":
                    return true;
                case "_untilNextLine":
                    // 늘 다녀오는 효과는 다음 줄을 기다리지 않는다.
                    return !effect.HasReturnOption;
                case "_inCurve":
                    return effect.InEase != FxEase.Custom;
                case "_easeIn":
                case "_easeOut":
                case "_inEase":
                case "_outEase":
                    // Hop은 길이 안에서 움직임을 직접 그리므로 들어가고 나가는 시간과 보간을 쓰지 않는다.
                    return effect is FxHop;
                case "_spreadCurve":
                    return !(effect is FxShockwave shockwave) || shockwave.SpreadEase != FxEase.Custom;
                case "_outCurve":
                    return effect.OutEase != FxEase.Custom;
                case "_area":
                    return !element || (effect is FxScreenEffect alpha && alpha.ElementByAlpha);
                case "_followElement":
                    return element;
                case "_focus":
                case "_center":
                    return FxScreenPicker.PointOnElement(effect);
                case "_focusSize":
                case "_softness":
                    return element && effect is FxDepthOfField;
                case "_color":
                case "_layer":
                    return element && effect is FxScreenEffect fade && fade.ElementByAlpha;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 지금 설정에서 값이 쓰이지 않아 흐리게 보일 칸인지 본다. 지속 효과는 길이와 다음 줄까지, 잦아듦을 쓰지 않고, 다음 줄까지 효과는 길이를 쓰지 않는다.
        /// effect와 name을 사용하며, 흐리게 보일 칸이면 true를 반환한다.
        /// </summary>
        private static bool IsUnusedField(FxEffect effect, string name)
        {
            switch (name)
            {
                case "_duration":
                    return effect.Persists || effect.UntilNextLine;
                case "_untilNextLine":
                case "_decay":
                    return effect.Persists;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 효과 추가 칸을 그린다. 맨 위 묶음과 갈래마다 토글이 있고, 펼친 갈래의 효과만 보인다. 처음에는 모두 접혀 있다.
        /// 묶음 목록과 효과 목록을 사용하며, 누른 효과나 묶음의 효과를 사본에 더한다.
        /// </summary>
        private void DrawAddEffect()
        {
            EditorGUILayout.LabelField("효과 추가", EditorStyles.boldLabel);
            FxDraft clipboard = Clipboard(false);
            if (clipboard != null && clipboard.Effects.Count > 0)
            {
                string names = string.Join(", ", clipboard.Effects.ConvertAll(effect => effect != null ? effect.DisplayName : "?"));
                if (GUILayout.Button(new GUIContent("붙여넣기 (" + names + ")", "복사한 상자를 같은 값으로 이 줄에 더한다")))
                {
                    RecordDraft("상자 붙여넣기");
                    AddCopies(clipboard.Effects);
                    DraftChangedFromCode();
                }
            }
            _presetsOpen = EditorGUILayout.Foldout(_presetsOpen, "묶음 (" + _presets.Count + ")", true);
            if (_presetsOpen)
            {
                EditorGUI.indentLevel++;
                if (_presets.Count == 0) EditorGUILayout.LabelField("저장한 묶음이 없다", EditorStyles.miniLabel);
                foreach (FxPreset preset in _presets)
                {
                    if (preset == null) continue;
                    if (IndentedButton(new GUIContent(preset.name + "  (" + preset.Effects.Count + "개)", PresetTip(preset))))
                    {
                        RecordDraft("묶음 넣기");
                        AddCopies(preset.Effects);
                        DraftChangedFromCode();
                    }
                }
                EditorGUI.indentLevel--;
            }
            _effectSearch = EditorGUILayout.TextField(new GUIContent("찾기", "효과 이름이나 쓰임(예: 충격, 기억, 꿈)으로 찾는다"), _effectSearch);
            if (!string.IsNullOrWhiteSpace(_effectSearch))
            {
                DrawEffectSearchResults(_effectSearch.Trim());
                return;
            }
            foreach (FxCategory category in FxCatalog.Categories)
            {
                bool open = _openCategories.Contains(category);
                bool nowOpen = EditorGUILayout.Foldout(open, FxCatalog.CategoryName(category), true);
                if (nowOpen) _openCategories.Add(category);
                else _openCategories.Remove(category);
                if (!nowOpen) continue;
                EditorGUI.indentLevel++;
                foreach (FxEffect sample in FxCatalog.Samples(category))
                {
                    if (!CanAdd(sample)) continue;
                    if (IndentedButton(new GUIContent(sample.DisplayName, FxCatalog.DescriptionOf(sample.GetType()))))
                    {
                        RecordDraft("효과 추가");
                        _draft.Effects.Add(FxCatalog.Create(sample));
                        DraftChangedFromCode();
                    }
                }
                EditorGUI.indentLevel--;
            }
        }

        /// <summary>
        /// 상자들을 같은 값의 사본으로 복사해 둔다. 저장하지 않는 편집기 전용 사본 그릇에 담아, 다른 씬으로 가며 Play를 다시 켜도 남는다.
        /// effects(복사할 상자들)를 사용하며, 복사 그릇의 효과 목록을 바꾼다.
        /// </summary>
        private static void CopyToClipboard(List<FxEffect> effects)
        {
            FxDraft clipboard = Clipboard(true);
            clipboard.Effects.Clear();
            foreach (FxEffect effect in effects)
            {
                if (effect != null) clipboard.Effects.Add(effect.Clone());
            }
        }

        /// <summary>
        /// 복사 그릇을 이름으로 찾고, 없으면 create가 참일 때만 새로 만든다. 그릇은 씬에 저장되지 않고 스크립트를 다시 불러와도 값이 남는다.
        /// create를 사용하며, 찾았거나 만든 그릇을 돌려준다. 없고 만들지 않으면 null이다.
        /// </summary>
        private static FxDraft Clipboard(bool create)
        {
            if (_clipboard != null) return _clipboard;
            // 스크립트를 다시 불러오면 정적 값은 비지만 그릇은 남아 있으므로 이름으로 다시 찾는다.
            foreach (FxDraft draft in Resources.FindObjectsOfTypeAll<FxDraft>())
            {
                if (draft.name == CLIPBOARD_NAME) return _clipboard = draft;
            }
            if (!create) return null;
            _clipboard = CreateInstance<FxDraft>();
            _clipboard.name = CLIPBOARD_NAME;
            _clipboard.hideFlags = HideFlags.HideAndDontSave;
            return _clipboard;
        }

        /// <summary>
        /// 찾는 말이 이름, 설명, 갈래 이름에 든 효과만 갈래를 열지 않고 버튼으로 늘어놓는다.
        /// query(찾는 말)와 효과 목록을 사용하며, 누르면 편집 사본에 그 효과를 더한다.
        /// </summary>
        private void DrawEffectSearchResults(string query)
        {
            bool any = false;
            EditorGUI.indentLevel++;
            foreach (FxCategory category in FxCatalog.Categories)
            {
                string categoryName = FxCatalog.CategoryName(category);
                foreach (FxEffect sample in FxCatalog.Samples(category))
                {
                    if (!CanAdd(sample)) continue;
                    string description = FxCatalog.DescriptionOf(sample.GetType());
                    bool hit = sample.DisplayName.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0
                        || description.Contains(query) || categoryName.Contains(query);
                    if (!hit) continue;
                    any = true;
                    if (IndentedButton(new GUIContent(sample.DisplayName + "  (" + categoryName + ")", description)))
                    {
                        RecordDraft("효과 추가");
                        _draft.Effects.Add(FxCatalog.Create(sample));
                        DraftChangedFromCode();
                    }
                }
            }
            if (!any) EditorGUILayout.LabelField("맞는 효과가 없다", EditorStyles.miniLabel);
            EditorGUI.indentLevel--;
        }

        /// <summary>
        /// 미리보기, 반복, 적용, 되돌리기 버튼을 그린다. 미리보기는 Play 중에만 된다.
        /// 편집 사본과 미리보기 상태를 사용하며, 누르면 미리보기를 재생하거나 연출 표에 저장한다.
        /// </summary>
        private void DrawPreviewRow()
        {
            if (!Application.isPlaying) EditorGUILayout.HelpBox("미리보기는 Play 중에만 된다. \"그 장면으로\"를 누르면 Play가 시작된다.", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            // 미리보기 중에 효과를 다 지워도 멈추기는 누를 수 있게 한다.
            using (new EditorGUI.DisabledScope(!Application.isPlaying || (!_previewing && _draft.Effects.Count == 0)))
            {
                if (GUILayout.Button(_previewing ? "■ 멈추기" : "▶ 미리보기", GUILayout.Height(24f)))
                {
                    if (_previewing) StopPreview();
                    else StartPreview();
                }
            }
            _loop = GUILayout.Toggle(_loop, "반복", GUILayout.Width(50f));
            bool changed = HasChanges();
            using (new EditorGUI.DisabledScope(!changed))
            {
                if (GUILayout.Button("적용", GUILayout.Height(24f), GUILayout.Width(70f)))
                {
                    ApplyToTable();
                    ExitIfDialogShown();
                }
                if (GUILayout.Button("되돌리기", GUILayout.Height(24f), GUILayout.Width(70f))) LoadDraft();
            }
            EditorGUILayout.EndHorizontal();
            if (changed) EditorGUILayout.LabelField("적용하지 않은 변경이 있다", EditorStyles.miniLabel);
            if (_missingEffects > 0)
            {
                EditorGUILayout.HelpBox("이 줄에는 코드에서 사라진 효과 " + _missingEffects + "개가 남아 있어 목록에 보이지 않는다. 적용하면 그 효과는 지워진다.", MessageType.Warning);
            }
        }

        /// <summary>
        /// 묶음 이름 칸과 저장 버튼을 그린다.
        /// _presetName과 편집 사본을 사용하며, 누르면 묶음 애셋을 만든다.
        /// </summary>
        private void DrawPresetSave()
        {
            EditorGUILayout.BeginHorizontal();
            _presetName = EditorGUILayout.TextField("묶음으로 저장", _presetName);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_presetName) || _draft.Effects.Count == 0))
            {
                if (GUILayout.Button("저장", GUILayout.Width(60f)))
                {
                    _draftObject.ApplyModifiedPropertiesWithoutUndo();
                    string name = _presetName.Trim();
                    FxPreset same = FxSetup.FindPreset(name);
                    // 같은 이름이 여러 폴더에 있으면 바꿔 쓸 파일이 어느 것인지 경로로 보여 준다.
                    int sameCount = FxSetup.LoadPresets().FindAll(item => item.name == name).Count;
                    string where = same == null ? "" : "\n" + AssetDatabase.GetAssetPath(same) + (sameCount > 1 ? "\n(같은 이름의 묶음이 " + sameCount + "개 있다. 바꿔 쓰면 위 파일만 바뀐다)" : "");
                    int answer = same == null ? 1 : EditorUtility.DisplayDialogComplex("연출 편집기",
                        "\"" + name + "\" 묶음이 이미 있다. 지금 효과들로 바꿔 쓸까?" + where, "바꿔 쓰기", "취소", "새 이름으로 따로 저장");
                    if (answer == 1 && FxSetup.PresetExists(name)) GUIUtility.ExitGUI();
                    FxPreset preset = FxSetup.SavePreset(name, _draft.Effects, answer == 0);
                    _presets = FxSetup.LoadPresets();
                    _presetName = "";
                    ShowNotification(new GUIContent("묶음 \"" + preset.name + "\"을 저장했다"));
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 줄을 고른다. 적용하지 않은 변경이 있으면 버릴지 묻는다.
        /// line과 ask(물어볼지)를 사용하며, 고른 줄과 편집 사본을 바꾸고 골랐으면 true를 반환한다.
        /// </summary>
        private bool Select(string line, bool ask)
        {
            if (string.IsNullOrEmpty(line)) return false;
            if (ask && !ConfirmLeave()) return false;
            StopPreview();
            _picker.ResetSelection();
            _selectedLine = line.Trim();
            FindLineSource(_selectedLine, out _selectedFile, out _selectedNode, out _selectedChoice);
            LoadDraft();
            GUI.FocusControl(null);
            return true;
        }

        /// <summary>
        /// 적용하지 않은 변경이 있을 때만 적용할지, 버릴지, 그만둘지 묻는다. 변경이 없으면 묻지 않는다.
        /// 편집 사본과 연출 표를 사용하며, 넘어가도 되면 true를 반환하고 적용을 고르면 연출 표에 저장한다.
        /// </summary>
        private bool ConfirmLeave()
        {
            if (!HasChanges()) return true;
            _dialogShown = true;
            int answer = EditorUtility.DisplayDialogComplex("연출 편집기", "적용하지 않은 변경이 있다.", "적용하고 넘어가기", "취소", "버리고 넘어가기");
            if (answer == 1) return false;
            if (answer == 0) return ApplyToTable();
            // 버리면 편집 사본을 적용된 효과로 되돌려, 뒤에서 다시 묻지 않게 한다.
            LoadDraft();
            return true;
        }

        /// <summary>
        /// 편집 사본이 연출 표에 저장된 효과와 다른지 본다. 값을 바꿨다 되돌린 것처럼 내용이 같으면 변경이 없다고 본다.
        /// 편집 사본, 고른 줄의 저장된 효과, _dirty를 사용하며, 다르면 true를 반환하고 같으면 _dirty를 끈다.
        /// </summary>
        private bool HasChanges()
        {
            if (!_dirty) return false;
            FxCue cue = _table != null ? _table.Find(_selectedLine) : null;
            if (Snapshot(_draft.Effects) == Snapshot(cue != null ? cue.Effects : null)) _dirty = false;
            return _dirty;
        }

        /// <summary>
        /// 고른 줄의 연출 표 저장값을 비교할 글로 만든다. 코드에서 사라진 효과는 값을 읽을 수 없어 그 수만 붙인다.
        /// _selectedLine과 연출 표를 사용하며, 비교용 글을 반환한다. 저장값이 없으면 빈 글이다.
        /// </summary>
        private string StoredSnapshot()
        {
            FxCue cue = StoredCue();
            if (cue == null) return "";
            return Snapshot(cue.Effects) + MissingMark(CountMissing(cue));
        }

        /// <summary>
        /// 고른 줄의 연출 표 항목을 찾는다.
        /// _selectedLine과 연출 표를 사용하며, 항목을 반환한다. 표나 항목이 없으면 null이다.
        /// </summary>
        private FxCue StoredCue()
        {
            return _table != null && !string.IsNullOrEmpty(_selectedLine) ? _table.Find(_selectedLine) : null;
        }

        /// <summary>
        /// 연출 표 항목에서 코드에서 사라져 빈 값으로 읽힌 효과 수를 센다.
        /// cue를 사용하며, 그 수를 반환한다. cue가 null이면 0이다.
        /// </summary>
        private static int CountMissing(FxCue cue)
        {
            int missing = 0;
            if (cue == null) return missing;
            foreach (FxEffect effect in cue.Effects) if (effect == null) missing++;
            return missing;
        }

        /// <summary>
        /// 코드에서 사라진 효과 수를 비교용 글 끝에 붙일 표시로 만든다.
        /// missing을 사용하며, 0이면 빈 글을 반환한다.
        /// </summary>
        private static string MissingMark(int missing)
        {
            return missing > 0 ? "#missing:" + missing : "";
        }

        /// <summary>
        /// 효과 목록을 비교할 글로 만든다. 효과마다 종류 이름과 저장 값을 잇는다.
        /// effects를 사용하며, 비교용 글을 반환한다. 목록이 없으면 빈 글을 반환한다.
        /// </summary>
        private static string Snapshot(IReadOnlyList<FxEffect> effects)
        {
            if (effects == null) return "";
            StringBuilder text = new StringBuilder();
            foreach (FxEffect effect in effects)
            {
                if (effect == null) continue;
                text.Append(effect.GetType().Name).Append(JsonUtility.ToJson(effect)).Append('\n');
            }
            return text.ToString();
        }

        /// <summary>
        /// 확인 창을 띄운 뒤에는 이번 그리기를 끝낸다. 창이 떠 있는 동안 레이아웃이 어긋나는 것을 막는다.
        /// _dialogShown을 사용하며, 창을 띄웠으면 그 값을 끄고 이번 그리기를 멈춘다.
        /// </summary>
        private void ExitIfDialogShown()
        {
            if (!_dialogShown) return;
            _dialogShown = false;
            GUIUtility.ExitGUI();
        }

        /// <summary>
        /// 고른 줄의 적용된 효과를 편집 사본으로 다시 불러온다.
        /// _selectedLine과 연출 표를 사용하며, 편집 사본을 바꾸고 _dirty를 끈다.
        /// </summary>
        private void LoadDraft()
        {
            _draft.Effects.Clear();
            _missingEffects = 0;
            FxCue cue = _table != null ? _table.Find(_selectedLine) : null;
            if (cue != null)
            {
                foreach (FxEffect effect in cue.Effects)
                {
                    // 타입이 사라진 효과는 빈 값으로 읽혀 사본에 넣지 못하므로 수만 세어 알린다.
                    if (effect != null) _draft.Effects.Add(effect.Clone());
                    else _missingEffects++;
                }
            }
            _draftObject.Update();
            // 다른 줄의 편집이 실행 취소로 이 줄에 섞이지 않게 앞 기록을 지운다.
            Undo.ClearUndo(_draft);
            _dirty = false;
            _storedSnapshot = StoredSnapshot();
            if (_previewing) StartPreview();
        }

        /// <summary>
        /// 편집 사본을 연출 표에 저장한다. 연출 표가 없으면 먼저 만든다. 코드에서 사라진 효과가 남은 줄이면 먼저 묻는다.
        /// _selectedLine과 편집 사본을 사용하며, 연출 표 애셋을 바꾸고 저장한 뒤 적용했으면 true를 반환한다.
        /// </summary>
        private bool ApplyToTable()
        {
            // 코드에서 사라진 효과가 남은 줄은 적용하면 그 효과가 지워지므로 먼저 묻는다.
            if (_missingEffects > 0)
            {
                _dialogShown = true;
                if (!EditorUtility.DisplayDialog("연출 적용", "이 줄에 남은, 코드에서 사라진 효과 " + _missingEffects + "개가 지워진다. 적용할까?", "적용", "취소")) return false;
            }
            _draftObject.ApplyModifiedPropertiesWithoutUndo();
            if (_table == null) _table = FxSetup.CreateTable();
            Undo.RecordObject(_table, "연출 적용");
            _table.SetEffects(_selectedLine, _draft.Effects);
            EditorUtility.SetDirty(_table);
            AssetDatabase.SaveAssetIfDirty(_table);
            _dirty = false;
            _storedSnapshot = StoredSnapshot();
            _missingEffects = 0;
            // Play 중 지금 화면의 줄을 적용하면, 그 줄에 걸려 있던 예전 효과와 예약 대신 고친 효과를 처음부터 다시 건다.
            if (Application.isPlaying && FxPlayer.HasInstance && GameFx.CurrentLine == _selectedLine) FxPlayer.Instance.PlayLine(_selectedLine);
            ShowNotification(new GUIContent("적용했다"));
            return true;
        }

        /// <summary>
        /// 값 칸에서 바뀐 값을 사본에 넣고, 미리보기 중이면 바뀐 값으로 다시 재생한다.
        /// _draftObject를 사용하며, 사본과 _dirty를 바꾼다.
        /// </summary>
        private void ApplyDraftChange()
        {
            _draftObject.ApplyModifiedProperties();
            _dirty = true;
            if (_previewing) StartPreview();
        }

        /// <summary>
        /// 코드로 사본 목록을 바꾼 뒤 그리는 쪽을 맞추고, 미리보기 중이면 다시 재생한다.
        /// 편집 사본을 사용하며, _draftObject와 _dirty를 바꾼다.
        /// </summary>
        private void DraftChangedFromCode()
        {
            Undo.FlushUndoRecordObjects();
            _draftObject.Update();
            _dirty = true;
            if (_previewing) StartPreview();
            Repaint();
        }

        /// <summary>
        /// 코드로 편집 사본을 바꾸기 전에 실행 취소 기록을 남긴다. 칸에서 고치던 값을 먼저 사본에 넣는다.
        /// name(실행 취소 메뉴에 보일 이름)을 사용하며, 편집 사본의 실행 취소 기록을 남긴다.
        /// </summary>
        private void RecordDraft(string name)
        {
            _draftObject.ApplyModifiedProperties();
            Undo.RecordObject(_draft, "연출 편집기: " + name);
        }

        /// <summary>
        /// 실행 취소나 다시 실행으로 편집 사본이나 연출 표가 바뀌면 칸과 미리보기를 맞춘다.
        /// info(되돌린 실행 취소 묶음)를 사용하며, 대사 파일에 없는 줄의 옮기기·지우기를 되돌렸으면 사본을 다시 읽고, 사라진 효과 수와 변경 표시, 미리보기, Play 중 지금 줄의 효과를 갱신한다.
        /// </summary>
        private void OnUndoRedo(in UndoRedoInfo info)
        {
            if (_draft == null || _draftObject == null) return;
            string stored = StoredSnapshot();
            if (stored != _storedSnapshot)
            {
                // 사본에는 사라진 효과가 없으므로 읽을 때 센 수를 붙여 저장값과 같은 모양으로 비교한다.
                bool edited = Snapshot(_draft.Effects) + MissingMark(_missingEffects) != _storedSnapshot;
                _storedSnapshot = stored;
                // 사라진 효과 수는 표의 저장값에서 세므로, 적용을 되돌려도 경고와 적용 전 확인이 돌아오게 다시 센다.
                _missingEffects = CountMissing(StoredCue());
                // Play 중 지금 화면의 줄을 되돌리면, 적용할 때처럼 그 줄 효과를 되돌린 표의 값으로 다시 건다.
                if (Application.isPlaying && FxPlayer.HasInstance && GameFx.CurrentLine == _selectedLine) FxPlayer.Instance.PlayLine(_selectedLine);
                // 옮기기·지우기는 사본도 다시 읽었으므로 그 묶음을 되돌릴 때만 사본을 다시 읽는다. 적용을 되돌리면 고친 사본이 남아 다시 적용할 수 있다.
                if (!edited && _lostCueGroups.Contains(info.undoGroup))
                {
                    LoadDraft();
                    Repaint();
                    return;
                }
            }
            _draftObject.Update();
            _picker.ResetSelection();
            _dirty = true;
            if (_previewing) StartPreview();
            Repaint();
        }

        /// <summary>
        /// 편집 사본의 효과로 미리보기를 처음부터 재생한다.
        /// 편집 사본을 사용하며, 미리보기 상태를 켠다.
        /// </summary>
        private void StartPreview()
        {
            StartPreview(0f);
        }

        /// <summary>
        /// 편집 사본의 효과로 미리보기를 정한 시각부터 재생한다. 반복은 다시 처음부터 돈다.
        /// startAt(초)과 편집 사본을 사용하며, 미리보기 상태와 재생 위치 기준 시각을 바꾼다.
        /// </summary>
        private void StartPreview(float startAt)
        {
            if (!Application.isPlaying) return;
            _restartAt = -1.0;
            _previewing = true;
            _previewScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            _previewStartedAt = EditorApplication.timeSinceStartup - startAt;
            _previewGameLine = GameFx.CurrentLine;
            GameFx.Preview(_draft.Effects, startAt, _selectedLine);
        }

        /// <summary>
        /// 미리보기를 멈춘다.
        /// 입력값은 없으며, 미리보기 상태를 끈다.
        /// </summary>
        private void StopPreview()
        {
            _previewing = false;
            _restartAt = -1.0;
            GameFx.StopPreview();
        }

        /// <summary>
        /// 줄 글이 어느 대사 파일의 어느 장면에 있는지 찾는다. 답 줄이면 그 답으로 이어지는 선택지 글도 찾는다.
        /// line과 _files를 사용하며, 찾은 파일 이름, 장면 id, 선택지 글을 넘긴다. 못 찾으면 모두 null이다.
        /// </summary>
        private void FindLineSource(string line, out string fileName, out string nodeId, out string choice)
        {
            // 게임에 지금 뜬 줄이면 같은 글이 여러 곳에 있어도 그 줄을 띄운 대사 파일과 장면을 먼저 고른다. 엔딩 줄은 장면이 달라 그 파일 안에서 찾는다.
            if (line == GameFx.CurrentLine && FxSceneJump.CurrentPlace(out string playingFile, out string playingNode))
            {
                if (FindLineIn(line, playingFile, playingNode, out nodeId, out choice) || FindLineIn(line, playingFile, null, out nodeId, out choice))
                {
                    fileName = playingFile;
                    return;
                }
            }
            foreach (FxLineSource.LineFile file in _files)
            {
                foreach (FxLineSource.LineGroup group in file.Groups)
                {
                    if (!group.Lines.Contains(line)) continue;
                    fileName = file.Name;
                    nodeId = group.Id;
                    choice = ChoiceFor(group, line);
                    return;
                }
            }
            fileName = null;
            nodeId = null;
            choice = null;
        }

        /// <summary>
        /// UI까지 단계에 합성되는 화면 효과가 그보다 아래 상자의 게임 화면 단계 효과보다 위에 있는지 본다. 이때는 상자 순서대로 합성되지 않는다.
        /// 합성 단계는 재생기와 같은 판정을 쓰고, UI 카메라가 없어 한 단계로 그려지거나 요소 투명도로 거는 효과는 따지지 않는다.
        /// effects를 사용하며, 순서가 어긋나면 true를 반환한다.
        /// </summary>
        private static bool HasLayerOrderConflict(IReadOnlyList<FxEffect> effects)
        {
            if (!FxPlayer.HasUiStage()) return false;
            bool sawWithUi = false;
            foreach (FxEffect effect in effects)
            {
                if (!(effect is FxScreenEffect screen) || !screen.Enabled || !FxPlayer.TryGetStage(screen, out bool withUi)) continue;
                if (withUi) sawWithUi = true;
                else if (sawWithUi) return true;
            }
            return false;
        }

        /// <summary>
        /// 답 줄이 나오는 선택지 글을 고른다. 같은 답이 여러 선택지에 있으면 게임에서 지금 고른 선택지를 먼저 고른다.
        /// group, line과 지금 대화의 선택지를 사용하며, 선택지 글을 반환한다. 답 줄이 아니면 null이다.
        /// </summary>
        private static string ChoiceFor(FxLineSource.LineGroup group, string line)
        {
            List<string> choices = group.ChoicesFor(line);
            if (choices.Count == 0) return null;
            string playing = line == GameFx.CurrentLine ? FxSceneJump.CurrentChoice() : "";
            return choices.Contains(playing) ? playing : choices[0];
        }

        /// <summary>
        /// 한 대사 파일 안에서 줄 글이 있는 장면을 찾는다. 장면 id를 주면 그 장면만 본다.
        /// line, fileName, onlyNode(없으면 null)와 _files를 사용하며, 찾으면 true와 함께 장면 id와 답 줄의 선택지 글을 넘긴다.
        /// </summary>
        private bool FindLineIn(string line, string fileName, string onlyNode, out string nodeId, out string choice)
        {
            foreach (FxLineSource.LineFile file in _files)
            {
                if (file.Name != fileName) continue;
                foreach (FxLineSource.LineGroup group in file.Groups)
                {
                    if ((onlyNode != null && group.Id != onlyNode) || !group.Lines.Contains(line)) continue;
                    nodeId = group.Id;
                    choice = ChoiceFor(group, line);
                    return true;
                }
            }
            nodeId = null;
            choice = null;
            return false;
        }

        /// <summary>
        /// 대사 파일을 새로 읽은 뒤 고른 줄의 자리와 답 줄의 선택지 글을 새 내용으로 다시 맞춘다. 같은 파일과 장면에 그 줄이 남아 있으면 그 자리를 유지하고, 없으면 그 글이 있는 첫 자리를 고른다.
        /// _selectedLine과 새로 읽은 _files를 사용하며, _selectedFile, _selectedNode, _selectedChoice를 바꾼다.
        /// </summary>
        private void RefreshSelectedSource()
        {
            if (string.IsNullOrEmpty(_selectedLine)) return;
            foreach (FxLineSource.LineFile file in _files)
            {
                if (file.Name != _selectedFile) continue;
                foreach (FxLineSource.LineGroup group in file.Groups)
                {
                    if (group.Id != _selectedNode || !group.Lines.Contains(_selectedLine)) continue;
                    // 고른 선택지가 새 내용에도 있으면 그대로 두고, 없으면 그 답의 첫 선택지를 고른다.
                    List<string> choices = group.ChoicesFor(_selectedLine);
                    if (!choices.Contains(_selectedChoice)) _selectedChoice = choices.Count > 0 ? choices[0] : null;
                    return;
                }
            }
            FindLineSource(_selectedLine, out _selectedFile, out _selectedNode, out _selectedChoice);
        }

        /// <summary>
        /// 고른 줄과 같은 글이 있는 다른 자리(대사 파일 / 장면)를 모은다. 연출이 글로 저장되어 함께 바뀌는 자리를 알리는 데 쓴다.
        /// line, _files, 고른 파일과 장면을 사용하며, 쉼표로 이은 자리 글을 반환한다. 없으면 빈 글이다.
        /// </summary>
        private string SharedPlaces(string line)
        {
            List<string> places = new List<string>();
            foreach (FxLineSource.LineFile file in _files)
            {
                foreach (FxLineSource.LineGroup group in file.Groups)
                {
                    if (file.Name == _selectedFile && group.Id == _selectedNode)
                    {
                        // 같은 장면에서 같은 답이 다른 선택지에도 있으면 그 칸도 연출을 함께 쓴다고 알린다.
                        foreach (string choice in group.ChoicesFor(line))
                        {
                            if (choice != _selectedChoice) places.Add("같은 장면의 선택지 \"" + choice + "\"");
                        }
                        continue;
                    }
                    if (group.Lines.Contains(line)) places.Add(file.Name + " / " + group.Id);
                }
            }
            return string.Join(", ", places);
        }

        /// <summary>
        /// 대사 파일에 맞는 Play할 씬을 구한다. 그 대사 파일을 쓰는 씬 중에서 고른 적이 있는 씬을, 없으면 빌드 순서가 가장 앞선 씬을 쓴다.
        /// 고른 씬이 그 대사 파일을 쓰지 않으면 무시해, 다른 파일에서 고른 씬이 남아 장면을 못 찾는 일이 없게 한다.
        /// fileName과 편집기 설정을 사용하며, 씬 경로를 반환한다. 그 대사 파일을 쓰는 씬이 없으면 이름이 비슷한 빌드 씬을, 그것도 없으면 빈 글을 반환한다.
        /// </summary>
        private static string SceneFor(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "";
            List<string> users = FxSceneJump.ScenesFor(fileName);
            string saved = EditorPrefs.GetString(PREF_SCENE + fileName, "");
            // 직접 고른 씬이 있으면 그 대사를 쓰지 않는 씬이라도 그대로 둔다.
            if (saved.Length > 0 && System.Array.IndexOf(SceneChoices(fileName), saved) >= 0) return saved;
            if (users.Count > 0) return users[0];
            string key = fileName.Replace("_", "").ToLowerInvariant();
            foreach (string path in BuildScenes())
            {
                if (Path.GetFileNameWithoutExtension(path).ToLowerInvariant() == key) return path;
            }
            return "";
        }

        /// <summary>
        /// "Play할 씬" 목록을 만든다. 대사 파일을 쓰는 씬을 앞에 두고, 나머지 빌드에 켜진 씬을 뒤에 더한다.
        /// fileName과 빌드 설정을 사용하며, 씬 경로 배열을 반환한다.
        /// </summary>
        private static string[] SceneChoices(string fileName)
        {
            List<string> paths = new List<string>(FxSceneJump.ScenesFor(fileName));
            foreach (string path in BuildScenes())
            {
                if (!paths.Contains(path)) paths.Add(path);
            }
            return paths.ToArray();
        }

        /// <summary>
        /// 줄 목록 파일의 종류를 구한다.
        /// fileName과 _files를 사용하며, 파일 종류를 반환한다. 찾지 못하면 대사로 본다.
        /// </summary>
        private FxLineKind KindOf(string fileName)
        {
            foreach (FxLineSource.LineFile file in _files)
            {
                if (file.Name == fileName) return file.Kind;
            }
            return FxLineKind.Dialogue;
        }

        /// <summary>
        /// 줄 목록과 고른 줄 머리에 보일 글을 만든다. 게임 순간은 열쇠 대신 순간 이름을 보인다.
        /// line(줄 글이나 순간 열쇠)을 사용하며, 보일 글을 반환한다.
        /// </summary>
        private static string LineLabel(string line)
        {
            return FxMoments.IsMomentKey(line) ? "◆ " + FxMoments.DisplayName(line) : line;
        }

        /// <summary>
        /// 고른 줄에 그 효과를 더할 수 있는지 본다. 게임 이어가기는 기다릴 수 있는 게임 순간에서만 더한다.
        /// sample과 고른 줄을 사용하며, 더할 수 있으면 true를 반환한다.
        /// </summary>
        private bool CanAdd(FxEffect sample)
        {
            if (!(sample is FxHold)) return true;
            FxMoments.Moment moment = FxMoments.IsMomentKey(_selectedLine) ? FxMoments.Find(_selectedLine) : null;
            return moment != null && moment.CanHold;
        }

        /// <summary>
        /// 빌드 설정에 켜진 씬 경로를 모은다.
        /// 빌드 설정을 사용하며, 씬 경로 배열을 반환한다.
        /// </summary>
        private static string[] BuildScenes()
        {
            List<string> paths = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled) paths.Add(scene.path);
            }
            return paths.ToArray();
        }

        /// <summary>
        /// 대사 파일 안에서 연출이 붙은 줄 수를 센다.
        /// file과 연출 표를 사용하며, 줄 수를 반환한다.
        /// </summary>
        private int FileCount(FxLineSource.LineFile file)
        {
            int count = 0;
            foreach (FxLineSource.LineGroup group in file.Groups) count += GroupCount(group);
            return count;
        }

        /// <summary>
        /// 장면 안에서 연출이 붙은 줄 수를 센다.
        /// group과 연출 표를 사용하며, 줄 수를 반환한다.
        /// </summary>
        private int GroupCount(FxLineSource.LineGroup group)
        {
            if (_table == null) return 0;
            int count = 0;
            foreach (string line in group.Lines)
            {
                if (_table.CountFor(line) > 0) count++;
            }
            return count;
        }

        /// <summary>
        /// 장면에 검색 글이 든 줄이 있는지 본다.
        /// group과 query를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool GroupMatches(FxLineSource.LineGroup group, string query)
        {
            foreach (string line in group.Lines)
            {
                if (line.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        /// <summary>
        /// 접기 상태를 기억한다.
        /// key와 open을 사용하며, _openFolds를 바꾼다.
        /// </summary>
        private void SetFold(string key, bool open)
        {
            if (open) _openFolds.Add(key);
            else _openFolds.Remove(key);
        }

        /// <summary>
        /// 연출이 붙은 줄 수를 목록 이름 뒤에 붙일 글로 만든다.
        /// count를 사용하며, 0이면 빈 글을 반환한다.
        /// </summary>
        private static string CountLabel(int count)
        {
            return count > 0 ? "  ● " + count : "";
        }

        /// <summary>
        /// 들여쓰기 깊이만큼 띄운 버튼을 그린다.
        /// label과 들여쓰기 깊이를 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        private static bool IndentedButton(string label)
        {
            return IndentedButton(new GUIContent(label));
        }

        /// <summary>
        /// 들여쓰기에 맞춘 작은 버튼을 설명과 함께 그린다.
        /// content(버튼 글과 설명)를 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        private static bool IndentedButton(GUIContent content)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(EditorGUI.indentLevel * 15f);
            bool pressed = GUILayout.Button(content, EditorStyles.miniButton);
            EditorGUILayout.EndHorizontal();
            return pressed;
        }

        /// <summary>
        /// 효과들의 사본을 편집 사본 끝에 더한다. 코드에서 사라진 효과는 넣지 못하므로 그 수를 알린다.
        /// 사본은 이름표를 새로 받고, 묶음 안 효과음은 같은 묶음 사본에 맞춘다. 같은 줄에 두 번 넣어도 효과음이 제 묶음의 효과를 따른다.
        /// effects를 사용하며, 편집 사본의 효과 목록을 바꾸고 빠진 효과가 있으면 창에 알림을 띄운다.
        /// </summary>
        private void AddCopies(IReadOnlyList<FxEffect> effects)
        {
            int missing = 0;
            Dictionary<string, string> renamed = new Dictionary<string, string>();
            List<FxEffect> added = new List<FxEffect>();
            foreach (FxEffect effect in effects)
            {
                if (effect == null)
                {
                    missing++;
                    continue;
                }
                FxEffect clone = effect.Clone();
                if (!string.IsNullOrEmpty(clone.Key))
                {
                    string oldKey = clone.Key;
                    clone.ClearKey();
                    renamed[oldKey] = clone.EnsureKey();
                }
                _draft.Effects.Add(clone);
                added.Add(clone);
            }
            // 묶음 밖의 효과에 맞추던 효과음은 그 이름표를 그대로 둔다.
            foreach (FxEffect clone in added)
            {
                if (clone is FxSfx sfx && renamed.TryGetValue(sfx.MatchKey, out string newKey)) sfx.MatchKey = newKey;
            }
            if (missing > 0) ShowNotification(new GUIContent("코드에서 사라진 효과 " + missing + "개는 넣지 않았다"));
        }

        /// <summary>
        /// 묶음 버튼에 띄울 설명을 만든다. 들어 있는 효과의 이름, 시작 시각, 대상을 한 줄씩 보인다.
        /// preset을 사용하며, 설명 글을 반환한다.
        /// </summary>
        private static string PresetTip(FxPreset preset)
        {
            System.Text.StringBuilder tip = new System.Text.StringBuilder();
            // 같은 이름의 묶음을 구별할 수 있게 파일 경로를 먼저 적는다.
            tip.Append(AssetDatabase.GetAssetPath(preset)).Append("\n");
            foreach (FxEffect effect in preset.Effects)
            {
                if (effect == null) continue;
                tip.Append(effect.DisplayName).Append("  ").Append(effect.Start.ToString("0.##")).Append("초");
                tip.Append(effect.Target == FxTarget.Element ? "  대상 " + effect.ElementPath : "  화면 전체");
                if (!effect.Persists && effect.HasReturnOption) tip.Append("  Return");
                tip.Append("\n");
            }
            return tip.ToString().TrimEnd();
        }

        /// <summary>
        /// 줄 칸과 고른 줄 글의 모양을 한 번 만든다.
        /// 입력값은 없으며, _lineButton과 _selectedText를 정한다.
        /// </summary>
        private void EnsureStyles()
        {
            if (_lineButton != null) return;
            _lineButton = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, wordWrap = true, fixedHeight = 0f };
            _selectedText = new GUIStyle(EditorStyles.wordWrappedLabel) { fontStyle = FontStyle.Bold, fontSize = 13 };
        }
    }
}
