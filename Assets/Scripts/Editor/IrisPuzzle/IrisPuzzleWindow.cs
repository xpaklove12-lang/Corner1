using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>수사실의 눈 퍼즐을 그림에서 편집하고 풀어 보고 검사하는 창. 저장을 누를 때만 사건 자료를 바꾼다.</summary>
    internal sealed class IrisPuzzleWindow : EditorWindow
    {
        private const float PANEL_WIDTH = 300f;
        private const float TOOL_SIZE = 40f;
        private const float TOOL_GAP = 5f;
        private const float LIST_HEIGHT = 170f;
        private const double SLICE_SECONDS = 0.006;
        private static readonly (IrisPuzzlePiece piece, IrisColor color, bool half, string name)[] Tools =
        {
            (IrisPuzzlePiece.Wall, IrisColor.White, false, "벽"),
            (IrisPuzzlePiece.Emitter, IrisColor.White, false, "발사점"),
            (IrisPuzzlePiece.Goal, IrisColor.White, false, "표적"),
            (IrisPuzzlePiece.Lens, IrisColor.Yellow, false, "노란 구슬"),
            (IrisPuzzlePiece.Lens, IrisColor.Blue, false, "파란 구슬"),
            (IrisPuzzlePiece.Deflector, IrisColor.White, false, "화살표"),
            (IrisPuzzlePiece.Lens, IrisColor.Yellow, true, "반반 구슬")
        };
        private static readonly string[] LensColors = { "노란색", "파란색" };
        private static readonly string[] HalfColors = { "안쪽 노란색", "안쪽 파란색" };
        private static readonly string[] EmitterSides = { "안쪽으로", "바깥쪽으로" };
        private static readonly string[] ExitSides = { "반시계 방향", "시계 방향" };
        private static readonly string[] GoalColors = { "색 없음", "노란색", "파란색" };
        private static readonly Color Good = new Color(0.45f, 0.94f, 0.89f);
        private static readonly Color Warning = new Color(1f, 0.8f, 0.3f);
        private static readonly Color Bad = new Color(1f, 0.42f, 0.38f);

        [SerializeField] private IrisPuzzleDraft _draft;
        [SerializeField] private CaseDay _day;
        [SerializeField] private int _plate;
        [SerializeField] private string _saved = "";
        [SerializeField] private int[] _turns = new int[0];
        [SerializeField] private int _moves;
        [SerializeField] private bool _testing;
        [SerializeField] private int _tool;
        [SerializeField] private int _goal;
        private readonly IrisPuzzleCanvas _canvas = new IrisPuzzleCanvas();
        private CaseDay[] _days;
        private IrisDial _dial;
        private IrisPuzzleSolver _solver;
        private string[] _overlaps;
        private int _ring;
        private IrisPuzzleSpot? _picked;
        private bool _moving;
        private Vector2 _dragOrigin;
        private float _dragSteps;
        private Vector2 _scroll;
        private IrisPuzzleResult[] _results;
        private Vector2 _listScroll;

        private bool IsNew => _plate >= _day.Stages.Length;

        /// <summary>메뉴에서 창을 열고 처음이면 첫 사건의 첫 판을 불러온다.</summary>
        [MenuItem("EyeMaze/눈 퍼즐 편집기")]
        private static void Open() => GetWindow<IrisPuzzleWindow>().Show();

        void OnEnable()
        {
            titleContent = new GUIContent("눈 퍼즐 편집기");
            minSize = new Vector2(760f, 480f);
            wantsMouseMove = true;
            saveChangesMessage = "고친 눈 퍼즐을 저장할까요?";
            Undo.undoRedoPerformed += Rebuild;
            EditorApplication.update += Solve;
            EditorApplication.projectChanged += FindDays;
            FindDays();
            if (_draft != null && _day != null)
            {
                Rebuild();
                return;
            }
            // 편집기를 다시 켜면 창은 되살아나도 저장 전의 판은 남지 않으므로 보던 판을 파일에서 다시 읽는다.
            if (_draft == null)
            {
                _draft = CreateInstance<IrisPuzzleDraft>();
                _draft.hideFlags = HideFlags.HideAndDontSave;
            }
            if (_day == null) Load(_days[0], 0);
            else Load(_day, Mathf.Min(_plate, _day.Stages.Length));
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= Rebuild;
            EditorApplication.update -= Solve;
            EditorApplication.projectChanged -= FindDays;
            _canvas.Release();
        }

        void OnDestroy()
        {
            Undo.ClearUndo(_draft);
            DestroyImmediate(_draft);
        }

        void OnGUI()
        {
            DrawToolbar();
            if (_results != null) DrawResults();
            using (new EditorGUILayout.HorizontalScope())
            {
                Rect board = GUILayoutUtility.GetRect(200f, 10000f, 200f, 10000f);
                float column = TOOL_SIZE + TOOL_GAP * 2f;
                Rect eye = new Rect(board.x + column, board.y, board.width - column, board.height);
                _canvas.Fit(eye);
                HandleKeys();
                HandleBoard(eye);
                if (Event.current.type == EventType.Repaint) DrawBoard(eye);
                DrawTools(new Rect(board.x, board.y, column, board.height));
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(PANEL_WIDTH)))
                {
                    _scroll = EditorGUILayout.BeginScrollView(_scroll);
                    DrawCheck();
                    EditorGUILayout.Space(10f);
                    DrawTest();
                    using (new EditorGUI.DisabledScope(_testing))
                    {
                        DrawPicked();
                        EditorGUILayout.Space(10f);
                        DrawShape();
                    }
                    EditorGUILayout.EndScrollView();
                }
            }
        }

        /// <summary>프로젝트의 사건 자료를 이름 순서로 다시 찾는다.</summary>
        private void FindDays() => _days = AssetDatabase.FindAssets("t:CaseDay")
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, System.StringComparer.Ordinal)
            .Select(AssetDatabase.LoadAssetAtPath<CaseDay>).ToArray();

        /// <summary>사건 day의 plate번 판을 불러오고 되돌리기 기록을 비운다. 판 수와 같은 번호면 새 판을 만든다.</summary>
        private void Load(CaseDay day, int plate)
        {
            _day = day;
            _plate = plate;
            Undo.ClearUndo(_draft);
            _draft.LoadEmpty();
            if (IsNew) _saved = "";
            else
            {
                _saved = JsonUtility.ToJson(day.Stages[plate]);
                _draft.Load(_saved);
            }
            _goal = 0;
            _picked = null;
            _turns = new int[0];
            Rebuild();
        }

        /// <summary>고친 것이 있으면 저장할지 물은 뒤 사건 day의 plate번 판으로 옮긴다. 취소하면 그대로 둔다.</summary>
        private void Switch(CaseDay day, int plate)
        {
            if (hasUnsavedChanges)
            {
                int answer = EditorUtility.DisplayDialogComplex("눈 퍼즐 편집기", saveChangesMessage, "저장", "취소", "저장하지 않음");
                if (answer == 1) return;
                if (answer == 0)
                {
                    SaveChanges();
                    if (hasUnsavedChanges) return;
                }
            }
            Load(day, plate);
        }

        /// <summary>편집 중인 판을 사건 자료에 적고 파일로 저장한다. 그사이 파일의 판이 바뀌었으면 덮어쓸지 묻는다.</summary>
        public override void SaveChanges()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ShowNotification(new GUIContent("재생을 멈춘 뒤 저장해 주세요."));
                return;
            }
            bool changed = !IsNew && JsonUtility.ToJson(_day.Stages[_plate]) != _saved;
            if (changed && !EditorUtility.DisplayDialog("눈 퍼즐 편집기", "창을 연 뒤에 이 판이 다른 곳에서 바뀌었습니다. 덮어쓸까요?", "덮어쓰기", "취소")) return;
            if (IsNew)
            {
                var asset = new SerializedObject(_day);
                asset.FindProperty("_stages").arraySize = _plate + 1;
                asset.ApplyModifiedPropertiesWithoutUndo();
            }
            string json = _draft.ToJson();
            JsonUtility.FromJsonOverwrite(json, _day.Stages[_plate]);
            EditorUtility.SetDirty(_day);
            AssetDatabase.SaveAssetIfDirty(_day);
            _saved = json;
            if (_results != null) CheckAll();
            base.SaveChanges();
        }

        /// <summary>편집 중인 판으로 그림과 검사를 새로 만든다. 테스트 모드에서는 고리 수가 그대로면 돌려 둔 회전을 남긴다.</summary>
        private void Rebuild()
        {
            _draft.Refresh();
            _dial = new IrisDial(_draft.Stage);
            if (!_testing || _turns.Length != _draft.RingCount) ResetTurns();
            else _dial.Place(_turns);
            _ring = Mathf.Min(_ring, _draft.RingCount - 1);
            _goal = Mathf.Min(_goal, _draft.Stage.Goals.Length - 1);
            // 되돌리기나 판 모양 변경으로 고른 장치가 없어졌으면 고르기를 푼다.
            if (_picked.HasValue && (_picked.Value.Ring >= _draft.RingCount || _draft.At(_picked.Value.Ring, _picked.Value.Sector)?.Piece != _picked.Value.Piece)) _picked = null;
            _solver = new IrisPuzzleSolver(_draft.Stage);
            _overlaps = _draft.Overlaps().Distinct().ToArray();
            hasUnsavedChanges = _draft.ToJson() != _saved;
            Repaint();
        }

        /// <summary>남은 검사를 짧게 나눠 이어 가고 화면을 갱신한다.</summary>
        private void Solve()
        {
            if (_solver == null || _solver.Done) return;
            _solver.Run(SLICE_SECONDS);
            Repaint();
        }

        /// <summary>돌려 둔 회전을 지우고 판의 시작 모양으로 돌아간다.</summary>
        private void ResetTurns()
        {
            _turns = Enumerable.Range(0, _draft.RingCount).Select(i => _draft.Stage.Layout.Ring(i).StartTurn).ToArray();
            _moves = 0;
            _dial.Place(_turns);
        }

        /// <summary>고리 ring을 steps칸 돌리고 돌린 칸 수를 더한다. 양수는 오른쪽이다.</summary>
        private void Turn(int ring, int steps)
        {
            _ring = ring;
            _turns[ring] += steps;
            _moves += Mathf.Abs(steps);
            _dial.Place(_turns);
            Repaint();
        }

        /// <summary>위쪽 줄에 사건, 판, 새 판, 복사, 저장을 그린다.</summary>
        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(_day.name + " · " + _day.Number, EditorStyles.toolbarDropDown, GUILayout.Width(190f)))
                    ShowMenu(_days.Select(day => (Label(day), day, 0)), Switch);
                if (GUILayout.Button(PlateName(_day, _plate), EditorStyles.toolbarDropDown, GUILayout.Width(150f)))
                    ShowMenu(Enumerable.Range(0, _day.Stages.Length).Select(i => (PlateName(_day, i), _day, i)), Switch);
                if (GUILayout.Button("새 판", EditorStyles.toolbarButton)) Switch(_day, _day.Stages.Length);
                if (GUILayout.Button("다른 판 복사해 오기", EditorStyles.toolbarDropDown))
                    ShowMenu(_days.SelectMany(day => Enumerable.Range(0, day.Stages.Length).Select(i => (Label(day) + "/" + PlateName(day, i), day, i))), Copy);
                if (GUILayout.Button("모든 판 검사", EditorStyles.toolbarButton)) CheckAll();
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!hasUnsavedChanges || EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("저장", EditorStyles.toolbarButton, GUILayout.Width(60f))) SaveChanges();
            }
        }

        /// <summary>파일에 저장된 모든 사건의 판을 검사해 목록을 채운다.</summary>
        private void CheckAll() => _results = _days.SelectMany(day => IrisPuzzleResult.Check(day, false)).ToArray();

        /// <summary>모든 판의 검사 결과를 목록으로 그리고, 줄을 누르면 그 판을 연다.</summary>
        private void DrawResults()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                int problems = _results.Count(result => result.Problem != null);
                EditorGUILayout.LabelField("저장된 판 " + _results.Length + "개 · " + (problems == 0 ? "문제 없음" : "문제 " + problems + "개"), EditorStyles.boldLabel);
                if (GUILayout.Button("닫기", GUILayout.Width(60f)))
                {
                    _results = null;
                    GUIUtility.ExitGUI();
                }
            }
            IrisPuzzleResult picked = null;
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.Height(LIST_HEIGHT));
            foreach (IrisPuzzleResult result in _results)
            {
                string icon = result.Problem == null ? "TestPassed" : result.Blocked ? "console.erroricon.sml" : "console.warnicon.sml";
                string text = Label(result.Day) + "   " + PlateName(result.Day, result.Plate) + "   " +
                    (result.Problem ?? "최소 조작 " + result.Moves + "칸, 정답 " + result.Solutions + "개");
                if (GUILayout.Button(new GUIContent(" " + text, EditorGUIUtility.IconContent(icon).image), EditorStyles.label, GUILayout.Height(18f))) picked = result;
                EditorGUIUtility.AddCursorRect(GUILayoutUtility.GetLastRect(), MouseCursor.Link);
            }
            EditorGUILayout.EndScrollView();
            if (picked == null) return;
            // 편집 창이 다루지 못하는 판은 Inspector에서 고치게 파일을 고른다.
            if (picked.Readable) Switch(picked.Day, picked.Plate);
            else Selection.activeObject = picked.Day;
            GUIUtility.ExitGUI();
        }

        /// <summary>사건 day의 plate번 판 모양을 편집 중인 판에 복사한다.</summary>
        private void Copy(CaseDay day, int plate)
        {
            _draft.CopyFrom(JsonUtility.ToJson(day.Stages[plate]));
            _turns = new int[0];
            Rebuild();
        }

        /// <summary>이름과 판의 목록 items를 메뉴로 띄우고 고르면 그 판으로 pick을 부른다.</summary>
        private static void ShowMenu(IEnumerable<(string name, CaseDay day, int plate)> items, System.Action<CaseDay, int> pick)
        {
            var menu = new GenericMenu();
            foreach (var (name, day, plate) in items) menu.AddItem(new GUIContent(name), false, () => pick(day, plate));
            menu.ShowAsContext();
        }

        /// <summary>메뉴에 쓸 사건 day의 이름과 번호를 반환한다.</summary>
        private static string Label(CaseDay day) => day.name + " · " + day.Number;

        /// <summary>사건 day의 plate번 판 이름을 게임에서 쓰는지와 함께 반환한다.</summary>
        private static string PlateName(CaseDay day, int plate) =>
            (plate + 1) + "번 판" + (plate >= day.Stages.Length ? " (새 판)" : plate >= day.Plates ? " (쓰지 않는 판)" : "");

        /// <summary>column 자리에 놓을 장치를 고르는 그림 단추를 세로로 그린다. 쓸 수 없는 것은 흐리게 하고 이유를 도움말로 단다.</summary>
        private void DrawTools(Rect column)
        {
            float size = Mathf.Min(TOOL_SIZE, (column.height - TOOL_GAP) / Tools.Length - TOOL_GAP);
            EditorGUI.DrawRect(column, new Color(0.13f, 0.135f, 0.145f));
            for (int i = 0; i < Tools.Length; i++)
            {
                var (piece, color, half, name) = Tools[i];
                var spot = new Rect(column.x + (column.width - size) / 2f, column.y + TOOL_GAP + i * (size + TOOL_GAP), size, size);
                string reason = _testing ? "테스트 모드에서는 고칠 수 없습니다." : null;
                bool chosen = i == _tool && !_testing;
                bool hover = reason == null && spot.Contains(Event.current.mousePosition);
                if (Event.current.type == EventType.Repaint)
                {
                    Color back = chosen ? new Color(0.16f, 0.4f, 0.4f) : hover ? new Color(0.24f, 0.25f, 0.27f) : new Color(0.17f, 0.175f, 0.185f);
                    GUI.DrawTexture(spot, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, back, 0f, 5f);
                    if (chosen) GUI.DrawTexture(spot, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Good, 1.5f, 5f);
                    float inset = size * 0.12f;
                    GUI.DrawTexture(new Rect(spot.x + inset, spot.y + inset, size - inset * 2f, size - inset * 2f), _canvas.Icon(piece, color, half),
                        ScaleMode.ScaleToFit, true, 0f, new Color(1f, 1f, 1f, reason == null ? 1f : 0.22f), 0f, 0f);
                    GUI.Label(new Rect(spot.x + 3f, spot.y, 14f, 13f), (i + 1).ToString(), EditorStyles.miniLabel);
                }
                var label = new GUIContent("", name + " (" + (i + 1) + ")" + (reason == null ? "" : "\n" + reason));
                using (new EditorGUI.DisabledScope(reason != null))
                    if (GUI.Button(spot, label, GUIStyle.none)) _tool = i;
            }
        }

        /// <summary>글자를 입력하는 중이 아니면 숫자 키로 도구를 고른다.</summary>
        private void HandleKeys()
        {
            Event now = Event.current;
            if (now.type != EventType.KeyDown || _testing || EditorGUIUtility.editingTextField || now.control || now.command || now.alt) return;
            int index = now.keyCode >= KeyCode.Keypad1 && now.keyCode <= KeyCode.Keypad9 ? now.keyCode - KeyCode.Keypad1 : now.keyCode - KeyCode.Alpha1;
            if (index < 0 || index >= Tools.Length) return;
            _tool = index;
            Repaint();
            now.Use();
        }

        /// <summary>고른 장치의 이름과 바꿀 수 있는 색이나 방향을 그린다. 고른 것이 없으면 그리지 않는다.</summary>
        private void DrawPicked()
        {
            if (!_picked.HasValue) return;
            IrisPuzzleSpot spot = _picked.Value;
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("고른 장치", EditorStyles.boldLabel);
            string place = spot.Ring == IrisPuzzleSpot.GOALS ? "" : "   ·   " + IrisPuzzleDraft.RingName(spot.Ring, _draft.RingCount) + " 고리";
            EditorGUILayout.LabelField(NameOf(spot) + place);
            if (spot.Piece == IrisPuzzlePiece.Lens)
            {
                EditorGUI.BeginChangeCheck();
                int color = GUILayout.Toolbar((int)_draft.LensColor(spot) - 1, _draft.LensHalf(spot) ? HalfColors : LensColors);
                if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetLensColor(spot, (IrisColor)(color + 1)));
            }
            else if (spot.Piece == IrisPuzzlePiece.Goal)
            {
                int goal = _draft.IndexOf(spot);
                EditorGUI.BeginChangeCheck();
                int color = GUILayout.Toolbar((int)_draft.Stage.GoalColor(goal), GoalColors);
                if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetGoalColor(goal, (IrisColor)color));
            }
            else if (spot.Piece == IrisPuzzlePiece.Emitter && spot.Ring > 0)
            {
                // 가장 바깥 고리에서 바깥으로 쏘면 막을 것이 없어 고르지 않는다.
                EditorGUI.BeginChangeCheck();
                int side = GUILayout.Toolbar(_draft.Stage.ShootsOutward(spot.Ring) ? 1 : 0, EmitterSides);
                if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetOutward(spot.Ring, side == 1));
            }
            else if (spot.Piece == IrisPuzzlePiece.Deflector)
            {
                EditorGUI.BeginChangeCheck();
                int side = GUILayout.Toolbar(_draft.ExitSide > 0 ? 1 : 0, ExitSides);
                if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetExitSide(side == 1 ? 1 : -1));
            }
        }

        /// <summary>놓인 장치 spot을 사람이 읽는 이름으로 반환한다.</summary>
        private string NameOf(IrisPuzzleSpot spot)
        {
            if (spot.Piece == IrisPuzzlePiece.Lens) return _draft.LensHalf(spot) ? "반반 구슬" : LensColors[(int)_draft.LensColor(spot) - 1] + " 구슬";
            if (spot.Piece != IrisPuzzlePiece.Goal) return Tools.First(tool => tool.piece == spot.Piece).name;
            return (_draft.IndexOf(spot) + 1) + "번 표적";
        }

        /// <summary>고리 수와 가운데 렌즈 설정을 그린다.</summary>
        private void DrawShape()
        {
            EditorGUILayout.LabelField("모양", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int rings = EditorGUILayout.IntSlider("고리 수", _draft.RingCount, IrisPuzzleDraft.MIN_RINGS, IrisPuzzleDraft.MAX_RINGS);
            if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetRingCount(rings));
            EditorGUI.BeginChangeCheck();
            bool core = EditorGUILayout.Toggle(new GUIContent("가운데 반반 렌즈", "안쪽 고리와 함께 돕니다. 빛은 나가는 쪽 반의 색으로 물듭니다."), _draft.Stage.HasCore);
            if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetCore(core));
            if (!core) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("렌즈 방향");
                if (GUILayout.Button("왼쪽으로 한 칸")) Edit(() => _draft.TurnCore(-1));
                if (GUILayout.Button("오른쪽으로 한 칸")) Edit(() => _draft.TurnCore(1));
            }
        }

        /// <summary>수정 change를 적용하고 그림과 검사를 새로 만든다.</summary>
        private void Edit(System.Action change)
        {
            change();
            Rebuild();
        }

        /// <summary>테스트 모드를 켜거나 끈다. 어느 쪽이든 판의 시작 모양에서 시작한다.</summary>
        private void SetTesting(bool testing)
        {
            _testing = testing;
            ResetTurns();
        }

        /// <summary>테스트 모드 스위치와, 켜져 있으면 돌린 칸 수, 처음으로, 여기를 시작으로를 그린다.</summary>
        private void DrawTest()
        {
            EditorGUI.BeginChangeCheck();
            bool testing = GUILayout.Toggle(_testing, _testing ? "테스트 모드 켜짐" : "테스트 모드 꺼짐", "Button", GUILayout.Height(28f));
            if (EditorGUI.EndChangeCheck()) SetTesting(testing);
            if (!_testing) return;
            EditorGUILayout.LabelField("돌린 칸 수 " + _moves + (_dial.Complete ? "   ·   풀림" : ""), Tinted(EditorStyles.boldLabel, 13, _dial.Complete ? Good : EditorStyles.label.normal.textColor));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("처음으로")) ResetTurns();
                if (GUILayout.Button("여기를 시작으로"))
                {
                    _draft.SetStart(_turns);
                    ResetTurns();
                    Rebuild();
                }
            }
        }

        /// <summary>최소 조작 수와 정답 수를 크게 보여 주고 최소로 푸는 방법과 경고를 그린다. 제목 색은 문제의 정도를 나타낸다.</summary>
        private void DrawCheck()
        {
            var warnings = new List<string>(_overlaps);
            bool solvable = _solver.Done && _solver.Best != null;
            if (solvable && _solver.Moves == 0) warnings.Add("시작부터 풀려 있습니다. 테스트 모드에서 고리를 돌린 뒤 \"여기를 시작으로\"를 눌러 주세요.");
            if (_plate >= _day.Instructions.Length || _day.Instructions[_plate].IsEmpty)
                warnings.Add("안내 글이 없는 판입니다. 게임에서 쓰려면 사건 자료의 Inspector에서 연결해 주세요.");
            string title = !_solver.Done ? "세는 중 " + (int)(_solver.Progress * 100f) + "%" :
                solvable ? _solver.Moves + "칸 · 정답 " + _solver.Solutions + "개" : "풀 수 없는 판";
            Color color = !_solver.Done ? EditorStyles.label.normal.textColor : !solvable ? Bad : warnings.Count > 0 ? Warning : Good;
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField(title, Tinted(EditorStyles.boldLabel, 22, color), GUILayout.Height(32f));
            if (solvable)
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(Answer(), EditorStyles.wordWrappedMiniLabel);
                    if (GUILayout.Button("정답 보기", GUILayout.Width(76f))) ShowAnswer();
                }
            foreach (string warning in warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }

        /// <summary>글꼴 모양 style을 크기 size와 색 color로 바꾼 사본을 반환한다.</summary>
        private static GUIStyle Tinted(GUIStyle style, int size, Color color)
        {
            var tinted = new GUIStyle(style) { fontSize = size };
            tinted.normal.textColor = tinted.hover.textColor = color;
            return tinted;
        }

        /// <summary>최소로 푸는 고리별 방향과 칸 수를 글로 반환한다.</summary>
        private string Answer()
        {
            string[] parts = _solver.Best.Select((steps, i) => (steps, i)).Where(part => part.steps != 0)
                .Select(part => IrisPuzzleDraft.RingName(part.i, _solver.Best.Length) + (part.steps > 0 ? " 오른쪽 " : " 왼쪽 ") + Mathf.Abs(part.steps)).ToArray();
            return parts.Length == 0 ? "돌리지 않아도 풀립니다." : string.Join(", ", parts);
        }

        /// <summary>판은 그대로 두고 테스트 모드에서 고리를 최소 정답의 자리로 돌려 보여 준다.</summary>
        private void ShowAnswer()
        {
            SetTesting(true);
            for (int i = 0; i < _solver.Best.Length; i++) Turn(i, _solver.Best[i]);
        }

        /// <summary>눈 그림을 board에 그리고, 편집 중이면 고른 장치와 놓일 자리의 미리 보기, 놓을 수 없는 이유를 얹는다.</summary>
        private void DrawBoard(Rect board)
        {
            Vector2 mouse = Event.current.mousePosition;
            string refusal = null;
            _canvas.Draw(_dial, _testing ? _ring : -1, !_testing, () =>
            {
                if (_testing) return;
                if (_picked.HasValue) Outline(_picked.Value);
                else if (Tools[_tool].piece == IrisPuzzlePiece.Goal) Outline(new IrisPuzzleSpot(IrisPuzzlePiece.Goal, IrisPuzzleSpot.GOALS, _draft.Stage.Goals[_goal]));
                if (board.Contains(mouse)) refusal = DrawPreview(_canvas.ToBoard(mouse));
            });
            string hint = _testing ? "끌기, 휠  고리 돌리기" : "클릭  놓기, 고르기     끌기  옮기기     우클릭  지우기";
            GUI.Label(new Rect(board.x + 8f, board.yMax - 20f, board.width - 16f, 18f), hint, EditorStyles.miniLabel);
            if (refusal == null) return;
            var text = new GUIContent(refusal);
            Vector2 size = EditorStyles.helpBox.CalcSize(text) + new Vector2(6f, 4f);
            var spot = new Rect(Mathf.Min(mouse.x + 16f, board.xMax - size.x), Mathf.Min(mouse.y + 16f, board.yMax - size.y), size.x, size.y);
            EditorGUI.DrawRect(spot, new Color(0.24f, 0.08f, 0.08f, 0.96f));
            GUI.Label(spot, text, EditorStyles.helpBox);
        }

        /// <summary>눈 좌표 point의 칸에 놓이거나 옮겨질 장치를 반투명하게 그린다. 놓을 수 없으면 칸을 빨갛게 칠하고 이유를 반환한다.</summary>
        private string DrawPreview(Vector2 point)
        {
            var (piece, color, half, _) = Tools[_tool];
            if (_moving)
            {
                piece = _picked.Value.Piece;
                half = piece == IrisPuzzlePiece.Lens && _draft.LensHalf(_picked.Value);
                if (piece == IrisPuzzlePiece.Lens) color = _draft.LensColor(_picked.Value);
            }
            if (!Locate(point, piece, out int ring, out int sector)) return null;
            // 이미 놓인 장치 위에서는 놓기가 아니라 고르기가 되므로 미리 보지 않는다.
            if (_moving ? _picked.Value.IsAt(ring, sector) : _draft.At(ring, sector).HasValue) return null;
            float radius = RadiusOf(ring);
            float shown = sector + TurnOf(ring);
            string refusal = _draft.Refusal(piece, half, ring, sector, _moving ? _picked : null);
            if (refusal != null)
            {
                _canvas.Refuse(_dial, radius, shown);
                return refusal;
            }
            Vector2 center = _draft.Stage.Direction(shown) * radius;
            Vector2 exit = _draft.Stage.Direction(shown + _draft.ExitSide) * IrisDial.GOAL;
            if (piece == IrisPuzzlePiece.Emitter) exit = _draft.Stage.ShootsOutward(ring) ? center * 2f : Vector2.zero;
            _canvas.Ghost(_dial, piece, color, half, radius, shown, IrisPainter.GoalHue(_draft.Stage, _goal, true), (exit - center).normalized);
            return null;
        }

        /// <summary>놓인 장치 spot의 자리를 테두리로 표시한다.</summary>
        private void Outline(IrisPuzzleSpot spot) => _canvas.Select(_dial, spot.Piece, RadiusOf(spot.Ring), spot.Sector + TurnOf(spot.Ring));

        /// <summary>고리 ring의 반지름을 반환한다. -1이면 표적이 놓이는 테두리다.</summary>
        private float RadiusOf(int ring) => ring == IrisPuzzleSpot.GOALS ? IrisDial.GOAL : _dial.RingMidRadius(ring);

        /// <summary>고리 ring이 돌아간 칸 수를 반환한다. 표적은 돌지 않아 0이다.</summary>
        private int TurnOf(int ring) => ring == IrisPuzzleSpot.GOALS ? 0 : _turns[ring];

        /// <summary>눈 좌표 point에서 종류 piece가 놓일 고리 ring과 칸 sector를 찾는다. 놓을 수 있는 띠 밖이면 거짓을 반환한다.</summary>
        private bool Locate(Vector2 point, IrisPuzzlePiece piece, out int ring, out int sector)
        {
            bool goal = piece == IrisPuzzlePiece.Goal;
            ring = goal ? IrisPuzzleSpot.GOALS : _dial.RingAt(point.magnitude);
            sector = IrisPuzzleCanvas.SectorAt(point, _draft.Sectors);
            if (goal) return OnGoals(point);
            if (ring < 0) return false;
            // 화면의 칸을 돌아간 고리 기준의 칸으로 바꾼다.
            sector = _draft.Stage.Layout.Wrap(sector - _turns[ring]);
            return true;
        }

        /// <summary>눈 좌표 point에 놓인 장치를 반환한다. 없으면 null이다.</summary>
        private IrisPuzzleSpot? SpotAt(Vector2 point) =>
            Locate(point, OnGoals(point) ? IrisPuzzlePiece.Goal : IrisPuzzlePiece.Wall, out int ring, out int sector) ? _draft.At(ring, sector) : null;

        /// <summary>눈 좌표 point가 표적이 놓이는 테두리 위인지 반환한다.</summary>
        private static bool OnGoals(Vector2 point) => Mathf.Abs(point.magnitude - IrisDial.GOAL) < IrisDial.EMITTER_RADIUS * 1.5f;

        /// <summary>board 위의 입력을 테스트 모드에서는 돌리기로, 아니면 놓기, 고르기, 옮기기, 지우기로 바꾼다.</summary>
        private void HandleBoard(Rect board)
        {
            Event now = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Vector2 point = _canvas.ToBoard(now.mousePosition);
            if (GUIUtility.hotControl == id)
            {
                if (now.type == EventType.MouseDrag)
                {
                    if (_testing) Drag(point);
                    else Repaint();
                }
                else if (now.rawType == EventType.MouseUp)
                {
                    GUIUtility.hotControl = 0;
                    if (_moving) Drop(point);
                }
                else return;
                now.Use();
                return;
            }
            // 끄는 동안 창이 초점을 잃으면 옮기기를 그만둔다.
            _moving = false;
            if (!board.Contains(now.mousePosition)) return;
            int ring = _dial.RingAt(point.magnitude);
            if (now.type == EventType.MouseMove) Repaint();
            else if (now.type == EventType.ScrollWheel && _testing && ring >= 0 && now.delta.y != 0f)
            {
                Turn(ring, now.delta.y > 0f ? -1 : 1);
                now.Use();
            }
            else if (now.type == EventType.MouseDown && now.button == 0)
            {
                GUIUtility.keyboardControl = 0;
                if (!_testing) Click(point, id);
                else if (ring >= 0)
                {
                    GUIUtility.hotControl = id;
                    _ring = ring;
                    _dragOrigin = point;
                    _dragSteps = 0f;
                }
                now.Use();
            }
            else if (now.type == EventType.MouseDown && now.button == 1 && !_testing)
            {
                Erase(point);
                now.Use();
            }
        }

        /// <summary>고른 고리를 직전 위치에서 point까지의 각도만큼 돌린다. 반 칸을 넘을 때마다 한 칸 돈다.</summary>
        private void Drag(Vector2 point)
        {
            _dragSteps -= Vector2.SignedAngle(_dragOrigin, point) / _dial.Step;
            int steps = Mathf.RoundToInt(_dragSteps);
            if (steps != 0) Turn(_ring, steps);
            _dragSteps -= steps;
            _dragOrigin = point;
        }

        /// <summary>눈 좌표 point에 장치가 있으면 고르고 입력 번호 id로 끌기를 시작한다. 비었으면 고른 도구의 장치를 놓는다.</summary>
        private void Click(Vector2 point, int id)
        {
            _picked = SpotAt(point);
            if (_picked.HasValue)
            {
                if (_picked.Value.Piece == IrisPuzzlePiece.Goal) _goal = _draft.IndexOf(_picked.Value);
                GUIUtility.hotControl = id;
                _moving = true;
                Repaint();
                return;
            }
            var (piece, color, half, _) = Tools[_tool];
            if (!Locate(point, piece, out int ring, out int sector))
            {
                Repaint();
                return;
            }
            string refusal = _draft.Refusal(piece, half, ring, sector, null);
            if (refusal != null)
            {
                ShowNotification(new GUIContent(refusal), 1.5);
                return;
            }
            _draft.Place(piece, ring, sector, _goal, color, half);
            _picked = new IrisPuzzleSpot(piece, ring, sector);
            Rebuild();
        }

        /// <summary>끌던 장치를 눈 좌표 point의 칸에 놓는다. 놓을 수 없으면 원래 자리에 두고 이유를 띄운다.</summary>
        private void Drop(Vector2 point)
        {
            _moving = false;
            Repaint();
            IrisPuzzleSpot spot = _picked.Value;
            if (!Locate(point, spot.Piece, out int ring, out int sector) || spot.IsAt(ring, sector)) return;
            bool half = spot.Piece == IrisPuzzlePiece.Lens && _draft.LensHalf(spot);
            string refusal = _draft.Refusal(spot.Piece, half, ring, sector, spot);
            if (refusal != null)
            {
                ShowNotification(new GUIContent(refusal), 1.5);
                return;
            }
            _draft.Move(spot, ring, sector);
            _picked = new IrisPuzzleSpot(spot.Piece, ring, sector);
            Rebuild();
        }

        /// <summary>눈 좌표 point의 장치를 지운다. 지울 수 없는 장치면 이유를 띄운다.</summary>
        private void Erase(Vector2 point)
        {
            IrisPuzzleSpot? spot = SpotAt(point);
            if (!spot.HasValue) return;
            string refusal = _draft.Remove(spot.Value);
            if (refusal != null) ShowNotification(new GUIContent(refusal), 1.5);
            else Rebuild();
        }
    }
}
