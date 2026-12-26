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
        private const float HEADER_HEIGHT = 44f;
        private const float RAIL_WIDTH = 74f;
        private const float TOOL_SIZE = 62f;
        private const float TOOL_GAP = 4f;
        private const float LIST_HEIGHT = 190f;
        private const float LIST_ROW = 24f;
        private const float HINT_HEIGHT = 34f;
        private const float PICKED_HEIGHT = 196f;
        private const float ANSWER_ROW = 20f;
        private const double SLICE_SECONDS = 0.006;
        private static readonly (IrisPuzzlePiece piece, IrisColor color, IrisColor outer, string name)[] Tools =
        {
            (IrisPuzzlePiece.Wall, IrisColor.White, IrisColor.White, "벽"),
            (IrisPuzzlePiece.Emitter, IrisColor.White, IrisColor.White, "발사점"),
            (IrisPuzzlePiece.Goal, IrisColor.White, IrisColor.White, "표적"),
            (IrisPuzzlePiece.Lens, IrisColor.Yellow, IrisColor.White, "노란 구슬"),
            (IrisPuzzlePiece.Lens, IrisColor.Blue, IrisColor.White, "파란 구슬"),
            (IrisPuzzlePiece.Deflector, IrisColor.White, IrisColor.White, "화살표"),
            (IrisPuzzlePiece.Lens, IrisColor.Yellow, IrisColor.Blue, "반반 구슬"),
            (IrisPuzzlePiece.Lens, IrisColor.Red, IrisColor.White, "빨간 구슬")
        };
        private static readonly string[] Modes = { "편집", "테스트" };
        private static readonly string[] RingCounts = Enumerable.Range(IrisPuzzleDraft.MIN_RINGS, IrisPuzzleDraft.MAX_RINGS - IrisPuzzleDraft.MIN_RINGS + 1).Select(count => count + "개").ToArray();
        private static readonly string[] LensColors = { "노란색", "파란색", "빨간색" };
        private static readonly Color[] LensDots = { IrisHue.Of(IrisColor.Yellow), IrisHue.Of(IrisColor.Blue), IrisHue.Of(IrisColor.Red) };
        private static readonly Color[] GoalDots = { IrisPuzzleSkin.Bright, LensDots[0], LensDots[1], LensDots[2] };
        private static readonly string[] CoreKinds = { "없음", "노랑", "파랑", "빨강", "반반" };
        private static readonly string[] HalfColors = { "노랑", "파랑", "빨강" };
        private static readonly Color[] CoreDots = { Color.clear, LensDots[0], LensDots[1], LensDots[2], Color.clear };
        private static readonly string[] EmitterSides = { "안쪽으로", "바깥쪽으로" };
        private static readonly string[] ExitSides = { "반시계 방향", "시계 방향" };
        private static readonly string[] GoalColors = { "색 없음", "노란색", "파란색", "빨간색" };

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
        private bool _corePicked;
        private bool _moving;
        private Vector2 _dragOrigin;
        private float _dragSteps;
        private Vector2 _scroll;
        private IrisPuzzleResult[] _results;
        private Vector2 _listScroll;

        private bool IsNew => _plate >= _day.Stages.Length;
        /// <summary>표적 도구가 놓을 표적 번호. 더 놓을 수 있으면 새 번호이고, 아니면 자리를 옮길 표적이다.</summary>
        private int NextGoal => _draft.HasGoalRoom ? _draft.Stage.Goals.Length : _goal;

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
            // 단추에 마우스가 올라온 모습을 바로 바꾼다.
            if (Event.current.type == EventType.MouseMove) Repaint();
            float top = HEADER_HEIGHT;
            DrawHeader(new Rect(0f, 0f, position.width, top));
            if (_results != null)
            {
                DrawResults(new Rect(0f, top, position.width, LIST_HEIGHT));
                top += LIST_HEIGHT;
            }
            float height = position.height - top;
            var rail = new Rect(0f, top, RAIL_WIDTH, height);
            var panel = new Rect(position.width - PANEL_WIDTH, top, PANEL_WIDTH, height);
            var eye = new Rect(rail.xMax, top, panel.x - rail.xMax, height);
            _canvas.Fit(eye, HINT_HEIGHT);
            HandleKeys();
            HandleBoard(eye);
            if (Event.current.type == EventType.Repaint) DrawBoard(eye);
            DrawTools(rail);
            DrawPanel(panel);
        }

        /// <summary>오른쪽 칸 panel에 편집과 테스트 전환, 검사 결과, 고른 장치, 판의 모양을 차례로 그린다.</summary>
        private void DrawPanel(Rect panel)
        {
            EditorGUI.DrawRect(panel, IrisPuzzleSkin.Panel);
            EditorGUI.DrawRect(new Rect(panel.x, panel.y, 1f, panel.height), IrisPuzzleSkin.Line);
            var modes = new Rect(panel.x + 12f, panel.y + 12f, panel.width - 24f, 32f);
            int mode = IrisPuzzleSkin.Segments(modes, _testing ? 1 : 0, Modes);
            if (mode == 1 != _testing) SetTesting(mode == 1);
            GUILayout.BeginArea(new Rect(panel.x, modes.yMax + 10f, panel.width, panel.yMax - modes.yMax - 10f));
            _scroll = EditorGUILayout.BeginScrollView(_scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none);
            IrisPuzzleSkin.Stack(() =>
            {
                // 편집하는 동안 칸이 밀리지 않게 순서와 높이를 바꾸지 않는다.
                IrisPuzzleSkin.Card("검사", DrawCheck);
                if (_testing)
                {
                    IrisPuzzleSkin.Card("테스트", DrawTest);
                    return;
                }
                IrisPuzzleSkin.Card("판 모양", DrawShape);
                IrisPuzzleSkin.Card("고른 장치", DrawPicked, PICKED_HEIGHT);
            });
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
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
            _corePicked = false;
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
            if (_draft.Stage.CoreColor == IrisColor.White) _corePicked = false;
            _solver = new IrisPuzzleSolver(_draft.Stage);
            // 8칸 판은 여기서 다 세어져, 고칠 때마다 결과 칸이 줄었다 늘지 않는다.
            _solver.Run(SLICE_SECONDS);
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

        /// <summary>위쪽 줄 bar에 사건, 판 번호, 새 판, 복사, 모든 판 검사, 저장을 그린다. 고친 판의 번호에는 점을 찍는다.</summary>
        private void DrawHeader(Rect bar)
        {
            EditorGUI.DrawRect(bar, IrisPuzzleSkin.Header);
            EditorGUI.DrawRect(new Rect(bar.x, bar.yMax - 1f, bar.width, 1f), IrisPuzzleSkin.Line);
            float y = (bar.height - IrisPuzzleSkin.ROW) / 2f;
            const float GAP = 6f;
            var spot = new Rect(12f, y, 190f, IrisPuzzleSkin.ROW);
            if (IrisPuzzleSkin.Dropdown(spot, Label(_day))) ShowMenu(_days.Select(day => (Label(day), day, 0)), Switch);

            int count = _day.Stages.Length + (IsNew ? 1 : 0);
            spot = new Rect(spot.xMax + 12f, y, IrisPuzzleSkin.ROW, IrisPuzzleSkin.ROW);
            for (int i = 0; i < count; i++)
            {
                bool open = i == _plate;
                IrisPuzzleSkin.Tile(spot, open);
                Color color = open || i < _day.Plates ? IrisPuzzleSkin.Bright : IrisPuzzleSkin.Dim;
                GUI.Label(spot, (i + 1).ToString(), IrisPuzzleSkin.Text(12, color, open, TextAnchor.MiddleCenter));
                if (open && hasUnsavedChanges) IrisPuzzleSkin.Fill(new Rect(spot.xMax - 8f, spot.y + 3f, 5f, 5f), IrisPuzzleSkin.Warning, 2.5f);
                if (IrisPuzzleSkin.Press(spot, PlateName(_day, i)) && !open) Switch(_day, i);
                spot.x += spot.width + 2f;
            }
            using (new EditorGUI.DisabledScope(IsNew))
                if (IrisPuzzleSkin.Button(spot, new GUIContent("+", "새 판을 맨 뒤에 만듭니다."))) Switch(_day, _day.Stages.Length);

            spot = new Rect(bar.xMax - 12f - 76f, y, 76f, IrisPuzzleSkin.ROW);
            using (new EditorGUI.DisabledScope(!hasUnsavedChanges || EditorApplication.isPlayingOrWillChangePlaymode))
                if (IrisPuzzleSkin.Button(spot, new GUIContent(hasUnsavedChanges ? "저장" : "저장됨"), true)) SaveChanges();
            spot = new Rect(spot.x - GAP - 98f, y, 98f, IrisPuzzleSkin.ROW);
            if (IrisPuzzleSkin.Button(spot, new GUIContent("모든 판 검사", "저장된 모든 사건의 판을 검사합니다."))) CheckAll();
            spot = new Rect(spot.x - GAP - 98f, y, 98f, IrisPuzzleSkin.ROW);
            if (IrisPuzzleSkin.Button(spot, new GUIContent("판 복사해 오기", "다른 판의 모양을 지금 판에 복사합니다.")))
                ShowMenu(_days.SelectMany(day => Enumerable.Range(0, day.Stages.Length).Select(i => (Label(day) + "/" + PlateName(day, i), day, i))), Copy);
        }

        /// <summary>파일에 저장된 모든 사건의 판을 검사해 목록을 채운다.</summary>
        private void CheckAll() => _results = _days.SelectMany(day => IrisPuzzleResult.Check(day, false)).ToArray();

        /// <summary>자리 area에 모든 판의 검사 결과를 표로 그리고, 줄을 누르면 그 판을 연다. 문제가 있는 줄은 색으로 나타낸다.</summary>
        private void DrawResults(Rect area)
        {
            EditorGUI.DrawRect(area, IrisPuzzleSkin.Panel);
            EditorGUI.DrawRect(new Rect(area.x, area.yMax - 1f, area.width, 1f), IrisPuzzleSkin.Line);
            int problems = _results.Count(result => result.Problem != null);
            string summary = "저장된 판 " + _results.Length + "개   ·   " + (problems == 0 ? "문제 없음" : "문제 " + problems + "개");
            GUI.Label(new Rect(area.x + 16f, area.y + 6f, 400f, IrisPuzzleSkin.ROW), summary, IrisPuzzleSkin.Text(12, problems == 0 ? IrisPuzzleSkin.Good : IrisPuzzleSkin.Warning));
            if (IrisPuzzleSkin.Button(new Rect(area.xMax - 72f, area.y + 8f, 60f, 24f), new GUIContent("닫기")))
            {
                _results = null;
                GUIUtility.ExitGUI();
            }
            IrisPuzzleResult picked = null;
            var view = new Rect(area.x, area.y + 38f, area.width, area.height - 44f);
            var content = new Rect(0f, 0f, view.width - 16f, _results.Length * LIST_ROW);
            _listScroll = GUI.BeginScrollView(view, _listScroll, content, GUIStyle.none, GUI.skin.verticalScrollbar);
            for (int i = 0; i < _results.Length; i++)
            {
                IrisPuzzleResult result = _results[i];
                var row = new Rect(8f, i * LIST_ROW, content.width - 8f, LIST_ROW);
                Color state = result.Problem == null ? IrisPuzzleSkin.Good : result.Blocked ? IrisPuzzleSkin.Bad : IrisPuzzleSkin.Warning;
                IrisPuzzleSkin.Tile(row, result.Day == _day && result.Plate == _plate);
                IrisPuzzleSkin.Fill(new Rect(row.x + 10f, row.center.y - 3.5f, 7f, 7f), state, 3.5f);
                GUI.Label(new Rect(row.x + 28f, row.y, 220f, row.height), Label(result.Day), IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Bright));
                GUI.Label(new Rect(row.x + 252f, row.y, 150f, row.height), PlateName(result.Day, result.Plate), IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Dim));
                GUI.Label(new Rect(row.x + 406f, row.y, row.width - 410f, row.height), result.Problem ?? "최소 " + result.Moves + "칸   ·   정답 " + result.Solutions + "개",
                    IrisPuzzleSkin.Text(12, result.Problem == null ? IrisPuzzleSkin.Bright : state));
                if (IrisPuzzleSkin.Press(row, "")) picked = result;
            }
            GUI.EndScrollView();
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

        /// <summary>column 자리에 놓을 장치를 고르는 단추를 그림과 이름으로 세로로 그린다. 창이 낮으면 이름을 뺀다. 쓸 수 없으면 흐리게 하고 이유를 도움말로 단다.</summary>
        private void DrawTools(Rect column)
        {
            EditorGUI.DrawRect(column, IrisPuzzleSkin.Panel);
            EditorGUI.DrawRect(new Rect(column.xMax - 1f, column.y, 1f, column.height), IrisPuzzleSkin.Line);
            float height = Mathf.Min(TOOL_SIZE, (column.height - TOOL_GAP * 3f) / Tools.Length - TOOL_GAP);
            bool named = height >= 48f;
            for (int i = 0; i < Tools.Length; i++)
            {
                var (piece, color, outer, name) = Tools[i];
                var spot = new Rect(column.x + 6f, column.y + TOOL_GAP * 2f + i * (height + TOOL_GAP), column.width - 13f, height);
                string reason = _testing ? "테스트 모드에서는 고칠 수 없습니다." : null;
                bool chosen = i == _tool && !_testing;
                using (new EditorGUI.DisabledScope(reason != null))
                {
                    IrisPuzzleSkin.Tile(spot, chosen);
                    float size = Mathf.Min(34f, height - (named ? 20f : 4f));
                    var icon = new Rect(spot.center.x - size / 2f, named ? spot.y + 4f : spot.center.y - size / 2f, size, size);
                    if (Event.current.type == EventType.Repaint)
                        GUI.DrawTexture(icon, _canvas.Icon(piece, color, outer), ScaleMode.ScaleToFit, true, 0f, new Color(1f, 1f, 1f, reason == null ? 1f : 0.22f), 0f, 0f);
                    GUI.Label(new Rect(spot.x + 5f, spot.y + 3f, 12f, 12f), (i + 1).ToString(), IrisPuzzleSkin.Text(9, IrisPuzzleSkin.Dim));
                    if (named)
                        GUI.Label(new Rect(spot.x, spot.yMax - 19f, spot.width, 15f), name, IrisPuzzleSkin.Text(10, chosen ? IrisPuzzleSkin.Bright : IrisPuzzleSkin.Dim, false, TextAnchor.MiddleCenter));
                    if (IrisPuzzleSkin.Press(spot, name + " (" + (i + 1) + ")" + (reason == null ? "" : "\n" + reason))) _tool = i;
                }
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

        /// <summary>고른 장치의 그림과 이름, 바꿀 수 있는 색이나 방향을 그린다. 고른 것이 없으면 고르는 방법을 쓴다.</summary>
        private void DrawPicked()
        {
            if (_corePicked)
            {
                DrawPickedCore();
                return;
            }
            if (!_picked.HasValue)
            {
                GUI.Label(IrisPuzzleSkin.Row(32f), "눈에서 장치를 누르면 여기에 나옵니다.", IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Dim));
                return;
            }
            IrisPuzzleSpot spot = _picked.Value;
            bool lens = spot.Piece == IrisPuzzlePiece.Lens;
            IrisColor tint = lens ? _draft.LensColor(spot) : spot.Piece == IrisPuzzlePiece.Goal ? _draft.Stage.GoalColor(_draft.IndexOf(spot)) : IrisColor.White;
            string place = spot.Ring == IrisPuzzleSpot.GOALS ? "" : IrisPuzzleDraft.RingName(spot.Ring, _draft.RingCount) + " 고리";
            DrawTitle(_canvas.Icon(spot.Piece, tint, lens ? _draft.LensOuter(spot) : IrisColor.White), NameOf(spot), place);
            if (lens && _draft.LensOuter(spot) != IrisColor.White)
                ChooseHalves("안쪽", "바깥쪽", _draft.LensColor(spot), _draft.LensOuter(spot), (inner, outer) => _draft.SetLensColor(spot, inner, outer));
            else if (lens)
                Choose((int)_draft.LensColor(spot) - 1, LensColors, LensDots, color => _draft.SetLensColor(spot, (IrisColor)(color + 1), IrisColor.White));
            else if (spot.Piece == IrisPuzzlePiece.Goal)
            {
                int goal = _draft.IndexOf(spot);
                Choose((int)_draft.Stage.GoalColor(goal), GoalColors, GoalDots, color => _draft.SetGoalColor(goal, (IrisColor)color));
            }
            // 가장 바깥 고리에서 바깥으로 쏘면 막을 것이 없어 고르지 않는다.
            else if (spot.Piece == IrisPuzzlePiece.Emitter && spot.Ring > 0)
                Choose(_draft.Stage.ShootsOutward(spot.Ring) ? 1 : 0, EmitterSides, null, side => SetOutward(spot, side == 1));
            else if (spot.Piece == IrisPuzzlePiece.Deflector)
                Choose(_draft.ExitSide > 0 ? 1 : 0, ExitSides, null, side => _draft.SetExitSide(side == 1 ? 1 : -1));
        }

        /// <summary>지금 값 chosen을 표시한 선택 줄을 그리고, 다른 것을 고르면 그 번호로 change를 적용한다. labels와 dots는 글과 색 점이다.</summary>
        private void Choose(int chosen, string[] labels, Color[] dots, System.Action<int> change)
        {
            GUILayout.Space(10f);
            int next = IrisPuzzleSkin.Segments(IrisPuzzleSkin.Row(30f), chosen, labels, dots);
            if (next != chosen) Edit(() => change(next));
        }

        /// <summary>발사점 spot이 쏘는 쪽을 바깥 outward로 바꾼다. 안쪽으로 돌려 구슬과 마주 보게 되면 바꾸지 않고 이유를 띄운다.</summary>
        private void SetOutward(IrisPuzzleSpot spot, bool outward)
        {
            if (!outward && _draft.FacesLens(spot.Ring, spot.Sector)) ShowNotification(new GUIContent(IrisPuzzleDraft.FACING), 1.5);
            else _draft.SetOutward(spot.Ring, outward);
        }

        /// <summary>고른 가운데 구슬의 색과, 반반이면 방향을 돌리는 단추를 그린다.</summary>
        private void DrawPickedCore()
        {
            IrisColor color = _draft.Stage.CoreColor;
            IrisColor other = _draft.Stage.CoreOther;
            bool half = other != IrisColor.White;
            DrawTitle(_canvas.Icon(IrisPuzzlePiece.Lens, color, other), half ? "반반 구슬" : LensColors[(int)color - 1] + " 구슬", "눈 가운데");
            if (!half)
            {
                Choose((int)color - 1, LensColors, LensDots, next => _draft.SetCore((IrisColor)(next + 1), IrisColor.White));
                return;
            }
            ChooseHalves("한쪽", "반대쪽", color, other, (first, second) => _draft.SetCore(first, second));
            GUILayout.Space(8f);
            Rect row = IrisPuzzleSkin.Row(IrisPuzzleSkin.ROW);
            float width = (row.width - 6f) / 2f;
            if (IrisPuzzleSkin.Button(new Rect(row.x, row.y, width, row.height), new GUIContent("왼쪽으로 한 칸", "구슬의 방향을 돌립니다."))) Edit(() => _draft.TurnCore(-1));
            if (IrisPuzzleSkin.Button(new Rect(row.xMax - width, row.y, width, row.height), new GUIContent("오른쪽으로 한 칸", "구슬의 방향을 돌립니다."))) Edit(() => _draft.TurnCore(1));
        }

        /// <summary>고른 장치의 그림 icon과 이름 name, 오른쪽 끝에 자리 place를 한 줄로 그린다.</summary>
        private static void DrawTitle(Texture icon, string name, string place)
        {
            Rect title = IrisPuzzleSkin.Row(32f);
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(title.x, title.y, 32f, 32f), icon, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(title.x + 42f, title.y, title.width - 42f, title.height), name, IrisPuzzleSkin.Text(14, IrisPuzzleSkin.Bright));
            GUI.Label(title, place, IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Dim, false, TextAnchor.MiddleRight));
        }

        /// <summary>반반 구슬의 두 색 first와 second를 이름 firstName, secondName의 줄에서 고르게 하고 고르면 change를 적용한다. 다른 반과 같은 색을 고르면 두 색을 맞바꾼다.</summary>
        private void ChooseHalves(string firstName, string secondName, IrisColor first, IrisColor second, System.Action<IrisColor, IrisColor> change)
        {
            GUILayout.Space(10f);
            IrisColor newFirst = ChooseHalf(firstName, first);
            GUILayout.Space(6f);
            IrisColor newSecond = ChooseHalf(secondName, second);
            if (newFirst != first) Edit(() => change(newFirst, newFirst == second ? first : second));
            else if (newSecond != second) Edit(() => change(newSecond == first ? second : first, newSecond));
        }

        /// <summary>이름 name과 색을 고르는 단추를 한 줄에 그리고 고른 색을 반환한다. color는 지금 색이다.</summary>
        private static IrisColor ChooseHalf(string name, IrisColor color)
        {
            const float NAME = 52f;
            Rect row = IrisPuzzleSkin.Row(30f);
            GUI.Label(row, name, IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Dim));
            return (IrisColor)(IrisPuzzleSkin.Segments(new Rect(row.x + NAME, row.y, row.width - NAME, row.height), (int)color - 1, HalfColors, LensDots) + 1);
        }

        /// <summary>놓인 장치 spot을 사람이 읽는 이름으로 반환한다.</summary>
        private string NameOf(IrisPuzzleSpot spot)
        {
            if (spot.Piece == IrisPuzzlePiece.Lens) return _draft.LensOuter(spot) != IrisColor.White ? "반반 구슬" : LensColors[(int)_draft.LensColor(spot) - 1] + " 구슬";
            if (spot.Piece != IrisPuzzlePiece.Goal) return Tools.First(tool => tool.piece == spot.Piece).name;
            return (_draft.IndexOf(spot) + 1) + "번 표적";
        }

        /// <summary>고리 수와 가운데 구슬의 종류를 그린다. 구슬을 놓으면 골라서 색과 방향을 바로 바꾸게 한다.</summary>
        private void DrawShape()
        {
            Rect row = IrisPuzzleSkin.Row(30f);
            GUI.Label(row, "고리", IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Bright));
            int chosen = _draft.RingCount - IrisPuzzleDraft.MIN_RINGS;
            int next = IrisPuzzleSkin.Segments(new Rect(row.xMax - 120f, row.y, 120f, row.height), chosen, RingCounts);
            if (next != chosen) Edit(() => _draft.SetRingCount(next + IrisPuzzleDraft.MIN_RINGS));
            GUILayout.Space(10f);
            GUI.Label(IrisPuzzleSkin.Row(20f), "가운데 구슬", IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Bright));
            GUILayout.Space(4f);
            IrisColor color = _draft.Stage.CoreColor;
            IrisColor other = _draft.Stage.CoreOther;
            int half = CoreKinds.Length - 1;
            int now = other != IrisColor.White ? half : (int)color;
            int kind = IrisPuzzleSkin.Segments(IrisPuzzleSkin.Row(30f), now, CoreKinds, CoreDots);
            if (kind == now) return;
            // 반반으로 바꿀 때 있던 색은 한쪽 반에 남긴다.
            IrisColor kept = color == IrisColor.White ? IrisColor.Yellow : color;
            if (kind == half) PlaceCore(kept, kept == IrisColor.Blue ? IrisColor.Yellow : IrisColor.Blue);
            else PlaceCore((IrisColor)kind, IrisColor.White);
        }

        /// <summary>눈 가운데에 색 color와 나머지 반의 색 other로 구슬을 놓고 고른다. color가 White면 치운다.</summary>
        private void PlaceCore(IrisColor color, IrisColor other)
        {
            _picked = null;
            _corePicked = true;
            Edit(() => _draft.SetCore(color, other));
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

        /// <summary>돌린 칸 수와 풀렸는지, 처음으로와 여기를 시작으로 단추를 그린다. 테스트 모드에서만 부른다.</summary>
        private void DrawTest()
        {
            Rect row = IrisPuzzleSkin.Row(34f);
            DrawCount(row, _moves.ToString(), "칸 돌림", _dial.Complete ? IrisPuzzleSkin.Good : IrisPuzzleSkin.Bright);
            if (_dial.Complete) GUI.Label(row, "풀림", IrisPuzzleSkin.Text(14, IrisPuzzleSkin.Good, false, TextAnchor.MiddleRight));
            GUILayout.Space(10f);
            row = IrisPuzzleSkin.Row(IrisPuzzleSkin.ROW);
            float width = (row.width - 6f) / 2f;
            if (IrisPuzzleSkin.Button(new Rect(row.x, row.y, width, row.height), new GUIContent("처음으로"))) ResetTurns();
            if (IrisPuzzleSkin.Button(new Rect(row.xMax - width, row.y, width, row.height), new GUIContent("여기를 시작으로", "지금 돌려 둔 모양을 판의 시작으로 정합니다.")))
            {
                _draft.SetStart(_turns);
                ResetTurns();
                Rebuild();
            }
        }

        /// <summary>자리 row에 큰 숫자 number와 작은 단위 unit을 색 color로 이어 쓴다.</summary>
        private static void DrawCount(Rect row, string number, string unit, Color color)
        {
            GUIStyle big = IrisPuzzleSkin.Text(28, color, true);
            float width = big.CalcSize(new GUIContent(number)).x;
            GUI.Label(row, number, big);
            GUI.Label(new Rect(row.x + width + 5f, row.y + 4f, row.width - width - 5f, row.height - 4f), unit, IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Dim));
        }

        /// <summary>최소 조작 수와 정답 수를 크게 보여 주고 그 아래에 푸는 방법이나 풀 수 없는 까닭을 쓴다. 결과가 달라져도 높이는 같다.</summary>
        private void DrawCheck()
        {
            bool solvable = _solver.Done && _solver.Best != null;
            bool solved = solvable && _solver.Moves == 0;
            Color color = !_solver.Done ? IrisPuzzleSkin.Dim : !solvable ? IrisPuzzleSkin.Bad : solved || _overlaps.Length > 0 ? IrisPuzzleSkin.Warning : IrisPuzzleSkin.Good;
            Rect row = IrisPuzzleSkin.Row(34f);
            DrawCount(new Rect(row.x, row.y, row.width / 2f, row.height), solvable ? _solver.Moves.ToString() : "–", "칸", color);
            DrawCount(new Rect(row.center.x, row.y, row.width / 2f, row.height), _solver.Done ? _solver.Solutions.ToString() : "–", "개", color);
            row = IrisPuzzleSkin.Row(14f);
            GUI.Label(row, "최소 조작", IrisPuzzleSkin.Text(11, IrisPuzzleSkin.Dim));
            GUI.Label(new Rect(row.center.x, row.y, row.width / 2f, row.height), "정답", IrisPuzzleSkin.Text(11, IrisPuzzleSkin.Dim));
            GUILayout.Space(12f);
            row = IrisPuzzleSkin.Row(ANSWER_ROW * IrisPuzzleDraft.MAX_RINGS);
            string message = !_solver.Done ? "세는 중 " + (int)(_solver.Progress * 100f) + "%" : !solvable ? "풀 수 없는 판입니다."
                : solved ? "시작부터 풀려 있습니다. 테스트에서 고리를 돌린 뒤 \"여기를 시작으로\"를 눌러 주세요." : null;
            if (message == null) DrawAnswer(row);
            else GUI.Label(row, message, IrisPuzzleSkin.Text(12, color, false, TextAnchor.UpperLeft, true));
            GUILayout.Space(10f);
            using (new EditorGUI.DisabledScope(!solvable))
                if (IrisPuzzleSkin.Button(IrisPuzzleSkin.Row(IrisPuzzleSkin.ROW), new GUIContent("정답 보기", "테스트 모드에서 최소 정답으로 돌려 보여 줍니다."))) ShowAnswer();
        }

        /// <summary>최소로 푸는 고리별 방향과 칸 수를 자리 area의 위에서부터 한 줄씩 쓴다.</summary>
        private void DrawAnswer(Rect area)
        {
            for (int i = 0; i < _solver.Best.Length; i++)
            {
                int steps = _solver.Best[i];
                var row = new Rect(area.x, area.y + ANSWER_ROW * i, area.width, ANSWER_ROW);
                string turn = steps == 0 ? "그대로" : (steps > 0 ? "오른쪽 " : "왼쪽 ") + Mathf.Abs(steps) + "칸";
                GUI.Label(row, IrisPuzzleDraft.RingName(i, _solver.Best.Length) + " 고리", IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Dim));
                GUI.Label(row, turn, IrisPuzzleSkin.Text(12, steps == 0 ? IrisPuzzleSkin.Dim : IrisPuzzleSkin.Bright, false, TextAnchor.MiddleRight));
            }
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
                if (_corePicked) _canvas.SelectCore();
                else if (_picked.HasValue) Outline(_picked.Value);
                else if (Tools[_tool].piece == IrisPuzzlePiece.Goal && !_draft.HasGoalRoom) Outline(new IrisPuzzleSpot(IrisPuzzlePiece.Goal, IrisPuzzleSpot.GOALS, _draft.Stage.Goals[_goal]));
                if (board.Contains(mouse)) refusal = DrawPreview(_canvas.ToBoard(mouse));
            });
            if (_testing) IrisPuzzleSkin.Frame(board, _dial.Complete ? IrisPuzzleSkin.Good : IrisPuzzleSkin.Line, 2f, 0f);
            var bottom = new Rect(board.x, board.yMax - HINT_HEIGHT + 6f, board.width, 18f);
            if (_testing) IrisPuzzleSkin.Hints(bottom, ("끌기 · 휠", "고리 돌리기"));
            else IrisPuzzleSkin.Hints(bottom, ("클릭", "놓기, 고르기"), ("끌기", "옮기기"), ("우클릭", "지우기"));
            DrawNotices(board);
            if (refusal == null) return;
            GUIStyle style = IrisPuzzleSkin.Text(12, IrisPuzzleSkin.Bright, false, TextAnchor.MiddleCenter);
            Vector2 size = style.CalcSize(new GUIContent(refusal)) + new Vector2(20f, 12f);
            var spot = new Rect(Mathf.Min(mouse.x + 16f, board.xMax - size.x), Mathf.Min(mouse.y + 16f, board.yMax - size.y), size.x, size.y);
            IrisPuzzleSkin.Fill(spot, new Color(0.3f, 0.09f, 0.09f, 0.97f), 5f);
            GUI.Label(spot, refusal, style);
        }

        /// <summary>겹치거나 마주 보는 장치와 빠진 안내 글을 눈 그림 board의 왼쪽 위 구석에 알린다. 오른쪽 칸은 밀지 않는다.</summary>
        private void DrawNotices(Rect board)
        {
            var spot = new Rect(board.x + 10f, board.y + 10f, 0f, 24f);
            foreach (string overlap in _overlaps)
            {
                IrisPuzzleSkin.Notice(spot, overlap, IrisPuzzleSkin.Warning);
                spot.y += spot.height + 4f;
            }
            if (_plate >= _day.Instructions.Length || _day.Instructions[_plate].IsEmpty)
                IrisPuzzleSkin.Notice(spot, "안내 글 없음", IrisPuzzleSkin.Warning, "게임에서 쓰려면 사건 자료의 Inspector에서 안내 글을 연결해 주세요.");
        }

        /// <summary>눈 좌표 point의 칸에 놓이거나 옮겨질 장치를 반투명하게 그린다. 놓을 수 없으면 칸을 빨갛게 칠하고 이유를 반환한다.</summary>
        private string DrawPreview(Vector2 point)
        {
            var (piece, color, outer, _) = Tools[_tool];
            if (!_moving && _canvas.OnCore(point))
            {
                if (piece == IrisPuzzlePiece.Lens && _draft.Stage.CoreColor == IrisColor.White) _canvas.GhostCore(_dial, color, outer);
                return null;
            }
            if (_moving)
            {
                piece = _picked.Value.Piece;
                outer = piece == IrisPuzzlePiece.Lens ? _draft.LensOuter(_picked.Value) : IrisColor.White;
                if (piece == IrisPuzzlePiece.Lens) color = _draft.LensColor(_picked.Value);
            }
            if (!Locate(point, piece, out int ring, out int sector)) return null;
            // 이미 놓인 장치 위에서는 놓기가 아니라 고르기가 되므로 미리 보지 않는다.
            if (_moving ? _picked.Value.IsAt(ring, sector) : _draft.At(ring, sector).HasValue) return null;
            float radius = RadiusOf(ring);
            float shown = sector + TurnOf(ring);
            string refusal = _draft.Refusal(piece, outer != IrisColor.White, ring, sector, _moving ? _picked : null);
            if (refusal != null)
            {
                _canvas.Refuse(_dial, radius, shown);
                return refusal;
            }
            Vector2 center = _draft.Stage.Direction(shown) * radius;
            Vector2 exit = _draft.Stage.Direction(shown + _draft.ExitSide) * IrisDial.GOAL;
            if (piece == IrisPuzzlePiece.Emitter) exit = _draft.WillShootOutward(ring, _moving ? _picked : null) ? center * 2f : Vector2.zero;
            _canvas.Ghost(_dial, piece, color, outer, radius, shown, IrisPainter.GoalHue(_draft.Stage, _moving ? _goal : NextGoal, true), (exit - center).normalized);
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
            if (now.type == EventType.ScrollWheel && _testing && ring >= 0 && now.delta.y != 0f)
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

        /// <summary>눈 좌표 point에 장치가 있으면 고르고 입력 번호 id로 끌기를 시작한다. 비었으면 고른 도구의 장치를 놓는다. 눈 가운데도 같지만 구슬만 놓이고 끌 수 없다.</summary>
        private void Click(Vector2 point, int id)
        {
            _corePicked = false;
            if (_canvas.OnCore(point))
            {
                _picked = null;
                if (_draft.Stage.CoreColor != IrisColor.White) _corePicked = true;
                else if (Tools[_tool].piece == IrisPuzzlePiece.Lens) PlaceCore(Tools[_tool].color, Tools[_tool].outer);
                Repaint();
                return;
            }
            _picked = SpotAt(point);
            if (_picked.HasValue)
            {
                if (_picked.Value.Piece == IrisPuzzlePiece.Goal) _goal = _draft.IndexOf(_picked.Value);
                GUIUtility.hotControl = id;
                _moving = true;
                Repaint();
                return;
            }
            var (piece, color, outer, _) = Tools[_tool];
            if (!Locate(point, piece, out int ring, out int sector))
            {
                Repaint();
                return;
            }
            string refusal = _draft.Refusal(piece, outer != IrisColor.White, ring, sector, null);
            if (refusal != null)
            {
                ShowNotification(new GUIContent(refusal), 1.5);
                return;
            }
            if (piece == IrisPuzzlePiece.Goal) _goal = NextGoal;
            _draft.Place(piece, ring, sector, _goal, color, outer);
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
            bool half = spot.Piece == IrisPuzzlePiece.Lens && _draft.LensOuter(spot) != IrisColor.White;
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

        /// <summary>눈 좌표 point의 장치나 가운데 구슬을 지운다. 하나뿐인 발사점이나 표적이면 이유를 띄운다.</summary>
        private void Erase(Vector2 point)
        {
            if (_canvas.OnCore(point) && _draft.Stage.CoreColor != IrisColor.White)
            {
                Edit(() => _draft.SetCore(IrisColor.White, IrisColor.White));
                return;
            }
            IrisPuzzleSpot? spot = SpotAt(point);
            if (!spot.HasValue) return;
            string refusal = _draft.Remove(spot.Value);
            if (refusal != null) ShowNotification(new GUIContent(refusal), 1.5);
            else Rebuild();
        }
    }
}
