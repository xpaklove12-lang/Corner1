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
        private const float LIST_HEIGHT = 170f;
        private const double SLICE_SECONDS = 0.006;
        private static readonly string[] Tools = { "벽", "발사점", "표적", "프리즘", "화살표", "렌즈" };
        private static readonly string[] Colors = { "하늘색", "민트색", "보라색" };
        private static readonly string[] LensColors = { "노란색", "파란색" };
        private static readonly string[] GoalColors = { "흰색", "노란색", "파란색" };
        private static readonly int[] SectorCounts = { 8, 12, 24 };

        [SerializeField] private IrisPuzzleDraft _draft;
        [SerializeField] private CaseDay _day;
        [SerializeField] private int _plate;
        [SerializeField] private string _saved = "";
        [SerializeField] private int[] _turns = new int[0];
        [SerializeField] private int _moves;
        [SerializeField] private bool _testing;
        [SerializeField] private int _tool;
        [SerializeField] private int _goal;
        [SerializeField] private IrisColor _lensColor = IrisColor.Yellow;
        private readonly IrisPuzzleCanvas _canvas = new IrisPuzzleCanvas();
        private CaseDay[] _days;
        private IrisDial _dial;
        private IrisPuzzleSolver _solver;
        private string[] _overlaps;
        private int _ring;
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
                _canvas.Fit(board);
                HandleBoard(board);
                if (Event.current.type == EventType.Repaint) DrawBoard(board);
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(PANEL_WIDTH)))
                {
                    _scroll = EditorGUILayout.BeginScrollView(_scroll);
                    DrawTest();
                    EditorGUILayout.Space(8f);
                    using (new EditorGUI.DisabledScope(_testing)) DrawShape();
                    EditorGUILayout.Space(8f);
                    DrawCheck();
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

        /// <summary>놓을 것과 고리 수, 칸 수, 프리즘, 화살표 설정을 그린다.</summary>
        private void DrawShape()
        {
            EditorGUILayout.LabelField("놓기", EditorStyles.boldLabel);
            _tool = GUILayout.SelectionGrid(_tool, Tools, 3, GUILayout.Height(48f));
            if (_tool == (int)IrisPuzzlePiece.Lens)
                _lensColor = (IrisColor)(GUILayout.Toolbar((int)_lensColor - 1, LensColors) + 1);
            if (_tool == (int)IrisPuzzlePiece.Goal)
            {
                _goal = GUILayout.Toolbar(_goal, Enumerable.Range(0, _draft.Stage.Goals.Length).Select(i => _draft.Stage.HasPrism ? Colors[i] : (i + 1) + "번").ToArray());
                if (!_draft.Stage.HasPrism)
                {
                    EditorGUI.BeginChangeCheck();
                    int color = EditorGUILayout.Popup("표적 색", (int)_draft.Stage.GoalColor(_goal), GoalColors);
                    if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetGoalColor(_goal, (IrisColor)color));
                }
            }
            EditorGUILayout.LabelField(Hint(), EditorStyles.wordWrappedMiniLabel);

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("모양", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int rings = EditorGUILayout.IntSlider("고리 수", _draft.RingCount, IrisPuzzleDraft.MIN_RINGS, IrisPuzzleDraft.MAX_RINGS);
            if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetRingCount(rings));
            EditorGUI.BeginChangeCheck();
            int sectors = EditorGUILayout.IntPopup("칸 수", _draft.Sectors, SectorCounts.Select(n => n + "칸").ToArray(), SectorCounts);
            if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetSectors(sectors));

            EditorGUI.BeginChangeCheck();
            bool prism;
            using (new EditorGUI.DisabledScope(_draft.Stage.UsesColor)) prism = EditorGUILayout.Toggle("프리즘", _draft.PrismSpread > 0);
            if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetPrismSpread(prism ? _draft.Sectors / 6 : 0));
            if (_draft.PrismSpread > 0)
            {
                EditorGUI.BeginChangeCheck();
                int spread = EditorGUILayout.IntSlider("빛이 벌어지는 폭", _draft.PrismSpread, 1, _draft.Sectors / 2 - 1);
                if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetPrismSpread(spread));
            }

            EditorGUI.BeginChangeCheck();
            bool deflector = EditorGUILayout.Toggle("화살표", _draft.ExitOffset != 0);
            if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetExitOffset(deflector ? _draft.Sectors / 6 : 0));
            if (_draft.ExitOffset != 0)
            {
                EditorGUI.BeginChangeCheck();
                int offset = EditorGUILayout.IntSlider("꺾는 방향", _draft.ExitOffset, -_draft.Sectors / 2, _draft.Sectors / 2);
                // 0은 화살표가 없다는 뜻이라 건너뛰고 반대 방향 한 칸으로 넘긴다.
                if (offset == 0) offset = _draft.ExitOffset > 0 ? -1 : 1;
                if (EditorGUI.EndChangeCheck()) Edit(() => _draft.SetExitOffset(offset));
            }
        }

        /// <summary>고른 도구의 사용법을 한 줄로 반환한다.</summary>
        private string Hint() => _tool switch
        {
            (int)IrisPuzzlePiece.Wall => "고리의 칸을 누르면 벽이 놓이고, 다시 누르면 지워집니다.",
            (int)IrisPuzzlePiece.Goal => "가장 바깥의 칸을 누르면 고른 표적이 옮겨집니다.",
            (int)IrisPuzzlePiece.Lens => "고리의 칸을 누르면 렌즈가 놓이고, 같은 색으로 다시 누르면 지워집니다. 렌즈나 색 표적이 있으면 프리즘은 쓸 수 없습니다.",
            _ => "고리의 칸을 누르면 그 자리로 옮겨집니다."
        };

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
            EditorGUILayout.LabelField(_testing ? "고리를 끌어 돌립니다. 끄면 시작 모양으로 돌아가 편집합니다." : "켜면 고리를 끌어 돌리며 풀어 볼 수 있습니다.", EditorStyles.wordWrappedMiniLabel);
            if (!_testing) return;
            EditorGUILayout.LabelField("돌린 칸 수 " + _moves + (_dial.Complete ? "   ·   풀림" : ""), _dial.Complete ? EditorStyles.boldLabel : EditorStyles.label);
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

        /// <summary>최소 조작 수, 정답 수, 최소로 푸는 방법과 경고를 그린다.</summary>
        private void DrawCheck()
        {
            EditorGUILayout.LabelField("검사", EditorStyles.boldLabel);
            if (!_solver.Done) EditorGUILayout.LabelField("세는 중 " + (int)(_solver.Progress * 100f) + "%");
            else if (_solver.Best == null) EditorGUILayout.HelpBox("풀 수 없는 판입니다.", MessageType.Error);
            else
            {
                EditorGUILayout.LabelField("최소 조작 " + _solver.Moves + "칸   ·   정답 " + _solver.Solutions + "개");
                EditorGUILayout.LabelField(Answer(), EditorStyles.wordWrappedLabel);
                if (GUILayout.Button("정답 보기")) ShowAnswer();
                if (_solver.Moves == 0) EditorGUILayout.HelpBox("시작부터 풀려 있습니다. 테스트 모드에서 고리를 돌린 뒤 \"여기를 시작으로\"를 눌러 주세요.", MessageType.Warning);
            }
            foreach (string overlap in _overlaps) EditorGUILayout.HelpBox(overlap, MessageType.Warning);
            if (_plate >= _day.Instructions.Length || _day.Instructions[_plate].IsEmpty)
                EditorGUILayout.HelpBox("안내 글이 없는 판입니다. 게임에서 쓰려면 사건 자료의 Inspector에서 연결해 주세요.", MessageType.Warning);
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

        /// <summary>눈 그림과 마우스가 놓인 칸을 board에 그린다.</summary>
        private void DrawBoard(Rect board)
        {
            _canvas.Draw(board, _dial, _ring, !_testing && _tool == (int)IrisPuzzlePiece.Goal ? _goal : -1);
            if (!board.Contains(Event.current.mousePosition) || _testing) return;
            Vector2 point = _canvas.ToBoard(Event.current.mousePosition);
            bool goal = _tool == (int)IrisPuzzlePiece.Goal;
            int ring = _dial.RingAt(point.magnitude);
            if (goal ? OnGoals(point) : ring >= 0)
                _canvas.DrawHover(_dial, goal ? IrisDial.GOAL : _dial.RingMidRadius(ring), IrisPuzzleCanvas.SectorAt(point, _draft.Sectors));
        }

        /// <summary>눈 좌표 point가 표적이 놓이는 테두리 위인지 반환한다.</summary>
        private static bool OnGoals(Vector2 point) => Mathf.Abs(point.magnitude - IrisDial.GOAL) < IrisDial.EMITTER_RADIUS * 1.5f;

        /// <summary>board 위의 입력을 테스트 모드에서는 끌기와 휠로 돌리기, 아니면 클릭으로 놓기로 바꾼다.</summary>
        private void HandleBoard(Rect board)
        {
            Event now = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Vector2 point = _canvas.ToBoard(now.mousePosition);
            int ring = _dial.RingAt(point.magnitude);
            if (GUIUtility.hotControl == id)
            {
                if (now.type == EventType.MouseDrag) Drag(point);
                else if (now.rawType == EventType.MouseUp) GUIUtility.hotControl = 0;
                else return;
                now.Use();
                return;
            }
            if (!board.Contains(now.mousePosition)) return;
            if (now.type == EventType.MouseMove) Repaint();
            else if (now.type == EventType.ScrollWheel && _testing && ring >= 0 && now.delta.y != 0f)
            {
                Turn(ring, now.delta.y > 0f ? -1 : 1);
                now.Use();
            }
            else if (now.type == EventType.MouseDown && now.button == 0)
            {
                if (_testing && ring >= 0)
                {
                    GUIUtility.hotControl = id;
                    _ring = ring;
                    _dragOrigin = point;
                    _dragSteps = 0f;
                }
                else if (!_testing) Click(point, ring);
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

        /// <summary>눈 좌표 point와 고리 ring의 칸에 고른 것을 놓는다. 놓을 수 없으면 이유를 띄운다.</summary>
        private void Click(Vector2 point, int ring)
        {
            var piece = (IrisPuzzlePiece)_tool;
            int sector = IrisPuzzleCanvas.SectorAt(point, _draft.Sectors);
            if (piece == IrisPuzzlePiece.Goal)
            {
                if (!OnGoals(point)) return;
            }
            else
            {
                if (ring < 0) return;
                _ring = ring;
                // 화면에서 누른 칸을 돌아간 고리 기준의 칸으로 바꾼다.
                sector = _draft.Stage.Layout.Wrap(sector - _turns[ring]);
            }
            string refusal = _draft.Place(piece, ring, sector, _goal, _lensColor);
            if (refusal != null) ShowNotification(new GUIContent(refusal), 1.5);
            else Rebuild();
        }
    }
}
