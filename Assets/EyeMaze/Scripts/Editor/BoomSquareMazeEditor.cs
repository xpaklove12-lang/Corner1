using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 사각 폭발 미로의 편집 도구. Inspector에서 편집할 미로 에셋과 모드를 고르고, 씬 뷰를 클릭해 벽, 문, 시작 칸, 단서 칸, 안전지대를 고친다.
    /// 편집 대상은 폭발 미로의 시험할 미로, 없으면 지금 손님의 폭발 미로다. 고친 값은 Undo로 되돌릴 수 있고 에셋에 바로 저장된다.
    /// </summary>
    [CustomEditor(typeof(BoomSquareMaze))]
    public class BoomSquareMazeEditor : Editor
    {
        private enum EditMode { View, Wall, Gate, Start, Clue, Safe }

        private const string MAZE_FOLDER = "Assets/EyeMaze/Data/Mazes";
        private static readonly string[] MODE_NAMES = { "보기", "벽", "문", "시작 칸", "단서", "안전지대" };
        private static readonly Color WALL_COLOR = new Color(1f, 1f, 1f, 0.9f);
        private static readonly Color GATE_COLOR = new Color(1f, 0.78f, 0.3f, 1f);
        private static readonly Color START_COLOR = new Color(1f, 0.3f, 0.3f, 1f);
        private static readonly Color CLUE_COLOR = new Color(0.55f, 0.95f, 1f, 1f);
        private static readonly Color SAFE_COLOR = new Color(0.35f, 0.95f, 0.75f, 0.35f);

        private EditMode _mode = EditMode.View;
        private int _clueIndex;
        private int _draftSeed = int.MinValue;
        private string _report = "";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var square = (BoomSquareMaze)target;

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("미로 편집", EditorStyles.boldLabel);
            BoomMazeLayout layout = TargetLayout(square, out string source);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField($"편집 대상 ({source})", layout, typeof(BoomMazeLayout), false);

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Play 중에는 미로를 고칠 수 없다.", MessageType.Info);
                return;
            }
            if (GUILayout.Button("새 미로 에셋 (시험할 미로에 넣는다)")) CreateLayout(square, layout);
            if (layout == null)
            {
                EditorGUILayout.HelpBox("편집할 미로 에셋이 없다. 손님 설정의 폭발 미로나 폭발 미로의 시험할 미로에 넣거나 새로 만든다.", MessageType.Warning);
                return;
            }
            bool shapeOk = layout.Columns == square.Columns && layout.ShapeKey == square.ShapeKey;
            if (!shapeOk) EditorGUILayout.HelpBox("이 미로는 지금 사각 미로 모양(칸 크기, 반지름)과 다르게 만들어졌다. 초안 만들기로 다시 만든다.", MessageType.Warning);

            EditorGUI.BeginChangeCheck();
            using (new EditorGUI.DisabledScope(!shapeOk))
                _mode = (EditMode)GUILayout.Toolbar((int)_mode, MODE_NAMES);
            if (_mode == EditMode.Clue) DrawCluePicker(layout);
            EditorGUILayout.HelpBox(ModeHelp(_mode), MessageType.None);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();

            EditorGUILayout.Space(6f);
            if (_draftSeed == int.MinValue) _draftSeed = square.DraftSeed;
            using (new EditorGUILayout.HorizontalScope())
            {
                _draftSeed = EditorGUILayout.IntField("초안 시드", _draftSeed);
                if (GUILayout.Button("초안 만들기", GUILayout.Width(90f))) BakeDraft(square, layout);
            }
            if (GUILayout.Button("검사")) _report = Check(square, layout);
            if (_report.Length > 0) EditorGUILayout.HelpBox(_report, MessageType.None);
        }

        void OnSceneGUI()
        {
            var square = (BoomSquareMaze)target;
            BoomMazeLayout layout = TargetLayout(square, out _);
            if (layout == null || layout.Columns != square.Columns || layout.ShapeKey != square.ShapeKey) return;
            Transform tr = square.transform;
            if (Event.current.type == EventType.Repaint) DrawLayout(square, layout, tr);
            if (_mode == EditMode.View || Application.isPlaying) return;

            // 편집 모드에서는 씬 뷰 클릭을 미로 편집에 쓴다.
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            Event e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || e.alt) return;
            if (!TryPick(tr, e.mousePosition, out Vector3 local)) return;
            Undo.RecordObject(layout, "폭발 미로 고치기");
            if (Apply(square, layout, local))
            {
                EditorUtility.SetDirty(layout);
                AssetDatabase.SaveAssetIfDirty(layout);
                Repaint();
            }
            e.Use();
        }

        /// <summary>
        /// 편집할 미로 에셋을 찾는다. 같은 오브젝트의 폭발 미로에 시험할 미로가 있으면 그것을, 없으면 디렉터의 지금 손님의 폭발 미로를 쓴다.
        /// square와 폭발 미로, 디렉터의 직렬화 값을 사용하며, 미로 에셋 또는 null을 반환하고 source에 출처 이름을 넣는다.
        /// </summary>
        private static BoomMazeLayout TargetLayout(BoomSquareMaze square, out string source)
        {
            source = "없음";
            var field = square.GetComponent<MazeBoomField>();
            if (field == null) return null;
            var so = new SerializedObject(field);
            var test = so.FindProperty("_testLayout").objectReferenceValue as BoomMazeLayout;
            if (test != null) { source = "시험할 미로"; return test; }
            var director = so.FindProperty("_director").objectReferenceValue as EyeMazeDirector;
            if (director == null || director.ActiveCase == null) return null;
            source = director.ActiveCase.PersonName + " 손님";
            return director.ActiveCase.BoomMaze;
        }

        /// <summary>
        /// 새 미로 에셋을 만들어 폭발 미로의 시험할 미로에 넣는다. 지금 편집 대상이 있으면 그 단서 목록(Flag ID와 층)을 옮겨 적는다.
        /// square, from(단서 목록을 가져올 에셋)을 사용하며, 새 에셋 파일과 폭발 미로의 시험할 미로를 바꾼다.
        /// </summary>
        private void CreateLayout(BoomSquareMaze square, BoomMazeLayout from)
        {
            if (!AssetDatabase.IsValidFolder(MAZE_FOLDER)) AssetDatabase.CreateFolder("Assets/EyeMaze/Data", "Mazes");
            var layout = CreateInstance<BoomMazeLayout>();
            layout.Reset(square.Columns, square.ShapeKey);
            if (from != null) foreach (BoomMazeLayout.ClueEntry c in from.Clues) layout.Clues.Add(new BoomMazeLayout.ClueEntry(c.Flag, c.Layer, c.Cell));
            string path = AssetDatabase.GenerateUniqueAssetPath(MAZE_FOLDER + "/폭발 미로.asset");
            AssetDatabase.CreateAsset(layout, path);
            AssetDatabase.SaveAssets();

            var field = square.GetComponent<MazeBoomField>();
            if (field != null)
            {
                var so = new SerializedObject(field);
                so.FindProperty("_testLayout").objectReferenceValue = layout;
                so.ApplyModifiedProperties();
            }
            EditorGUIUtility.PingObject(layout);
        }

        /// <summary>
        /// 확인을 받은 뒤 시드로 초안을 만들어 미로 에셋의 벽, 문, 시작 칸, 단서 칸, 안전지대를 덮어쓴다. 안전지대는 프리팹의 안전지대 오브젝트 자리에서 가져온다.
        /// square, layout, _draftSeed를 사용하며, layout을 바꾸고 저장한다.
        /// </summary>
        private void BakeDraft(BoomSquareMaze square, BoomMazeLayout layout)
        {
            if (!EditorUtility.DisplayDialog("초안 만들기", $"'{layout.name}'의 벽, 문, 시작 칸, 단서 칸, 안전지대를 시드 {_draftSeed} 초안으로 덮어쓴다.", "덮어쓰기", "취소")) return;
            Undo.RecordObject(layout, "폭발 미로 초안 만들기");
            IEnumerable<Vector2Int> safe = square.GetComponentsInChildren<BoomSafeZone>(true).Select(z => z.Cell);
            square.BakeDraft(layout, _draftSeed, safe);
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssetIfDirty(layout);
            _report = "";
            SceneView.RepaintAll();
        }

        /// <summary>
        /// 단서 모드에서 놓을 단서를 고르는 목록을 그린다.
        /// layout의 단서 목록과 _clueIndex를 사용하며, _clueIndex를 바꾼다.
        /// </summary>
        private void DrawCluePicker(BoomMazeLayout layout)
        {
            if (layout.Clues.Count == 0)
            {
                EditorGUILayout.HelpBox("단서 목록이 비어 있다. 미로 에셋의 Inspector에서 단서(Flag ID와 층)를 적는다.", MessageType.Info);
                return;
            }
            string[] names = layout.Clues.Select(c => $"{c.Flag} (층 {c.Layer})").ToArray();
            _clueIndex = EditorGUILayout.Popup("놓을 단서", Mathf.Clamp(_clueIndex, 0, names.Length - 1), names);
        }

        /// <summary>
        /// 모드마다 씬 뷰에서 무엇을 클릭하는지 알려 주는 글을 만든다.
        /// mode를 사용하며, 안내 글을 반환한다.
        /// </summary>
        private static string ModeHelp(EditMode mode)
        {
            switch (mode)
            {
                case EditMode.Wall: return "같은 층 칸 사이의 경계를 클릭하면 벽이 열리거나 닫힌다.";
                case EditMode.Gate: return "층 경계(또는 내각과 동공 자리 사이)를 클릭하면 그 층의 문이 그 자리로 옮겨진다.";
                case EditMode.Start: return "외각 칸을 클릭하면 시작 칸이 된다.";
                case EditMode.Clue: return "고른 단서를 클릭한 칸에 놓는다.";
                case EditMode.Safe: return "칸을 클릭하면 안전지대가 켜지거나 꺼진다.";
                default: return "씬 뷰에 미로를 보여 준다. 고치려면 모드를 고른다.";
            }
        }

        /// <summary>
        /// 마우스 위치에서 사각 미로 평면 위의 점을 찾는다.
        /// tr(사각 미로), mouse(씬 뷰 좌표)를 사용하며, 찾았으면 local에 사각 미로 기준 좌표를 넣고 true를 반환한다.
        /// </summary>
        private static bool TryPick(Transform tr, Vector2 mouse, out Vector3 local)
        {
            local = Vector3.zero;
            Ray ray = HandleUtility.GUIPointToWorldRay(mouse);
            var plane = new Plane(tr.forward, tr.position);
            if (!plane.Raycast(ray, out float enter)) return false;
            local = tr.InverseTransformPoint(ray.GetPoint(enter));
            return true;
        }

        /// <summary>
        /// 지금 모드대로 클릭한 자리를 고친다. 벽과 문은 가장 가까운 칸 경계를, 나머지는 클릭한 칸을 쓴다.
        /// square, layout, local(사각 미로 기준 좌표), _mode, _clueIndex를 사용하며, layout을 바꾸고 고쳤으면 true를 반환한다.
        /// </summary>
        private bool Apply(BoomSquareMaze square, BoomMazeLayout layout, Vector3 local)
        {
            Vector2Int cell = square.CellAtLocal(local);
            switch (_mode)
            {
                case EditMode.Start:
                    if (square.LayerOf(cell) != 0) return false;
                    layout.StartCell = cell;
                    return true;
                case EditMode.Safe:
                    if (!square.IsMazeCell(cell)) return false;
                    layout.SetSafe(cell, !layout.SafeCells.Contains(cell));
                    return true;
                case EditMode.Clue:
                    if (!square.IsMazeCell(cell) || layout.Clues.Count == 0) return false;
                    layout.Clues[Mathf.Clamp(_clueIndex, 0, layout.Clues.Count - 1)].Cell = cell;
                    return true;
            }

            NearestEdge(square, local, out Vector2Int a, out Vector2Int b);
            int la = square.LayerOf(a);
            int lb = square.LayerOf(b);
            if (_mode == EditMode.Wall)
            {
                // 같은 층의 두 미로 칸 사이만 연다. 층 경계는 문으로만 지나간다.
                if (la < 0 || la != lb) return false;
                bool open = IsOpen(layout, a, b);
                SetOpen(layout, a, b, !open);
                return true;
            }
            // 문: 바깥 층 칸에서 바로 안쪽 층(가장 안쪽 층이면 동공 자리)으로 가는 경계
            Vector2Int outer = a, inner = b;
            int lo = la, li = lb;
            if (lo < 0 || (li >= 0 && li < lo) || (li < 0 && !square.IsHole(inner))) { outer = b; inner = a; lo = lb; li = la; }
            if (lo < 0) return false;
            bool last = lo == square.LayerCount - 1;
            bool inward = last ? square.IsHole(inner) : li == lo + 1;
            if (!inward) return false;
            layout.SetGate(lo, outer, inner - outer);
            return true;
        }

        /// <summary>
        /// 클릭한 자리에서 가장 가까운 칸 경계와 그 양쪽 칸을 찾는다.
        /// square, local을 사용하며, a, b에 경계 양쪽 칸(세로 경계는 왼쪽, 오른쪽, 가로 경계는 아래, 위)을 넣는다.
        /// </summary>
        private static void NearestEdge(BoomSquareMaze square, Vector3 local, out Vector2Int a, out Vector2Int b)
        {
            int half = square.Columns / 2;
            float gx = local.x / square.CellSize + half + 0.5f;
            float gy = local.y / square.CellSize + half + 0.5f;
            float dx = Mathf.Abs(gx - Mathf.Round(gx));
            float dy = Mathf.Abs(gy - Mathf.Round(gy));
            if (dx < dy)
            {
                int x = Mathf.RoundToInt(gx);
                int y = Mathf.FloorToInt(gy);
                a = new Vector2Int(x - 1, y);
                b = new Vector2Int(x, y);
            }
            else
            {
                int x = Mathf.FloorToInt(gx);
                int y = Mathf.RoundToInt(gy);
                a = new Vector2Int(x, y - 1);
                b = new Vector2Int(x, y);
            }
        }

        /// <summary>
        /// 옆에 붙은 두 칸 사이 경계가 열렸는지 판단한다.
        /// layout, a, b를 사용하며, 열렸으면 true를 반환한다.
        /// </summary>
        private static bool IsOpen(BoomMazeLayout layout, Vector2Int a, Vector2Int b)
        {
            Vector2Int lo = Vector2Int.Min(a, b);
            return a.y == b.y ? layout.IsOpenV(lo.x + 1, lo.y) : layout.IsOpenH(lo.x, lo.y + 1);
        }

        /// <summary>
        /// 옆에 붙은 두 칸 사이 경계를 열거나 닫는다.
        /// layout, a, b, open을 사용하며, layout의 경계 열림을 바꾼다.
        /// </summary>
        private static void SetOpen(BoomMazeLayout layout, Vector2Int a, Vector2Int b, bool open)
        {
            Vector2Int lo = Vector2Int.Min(a, b);
            if (a.y == b.y) layout.SetOpenV(lo.x + 1, lo.y, open);
            else layout.SetOpenH(lo.x, lo.y + 1, open);
        }

        /// <summary>
        /// 경계가 층 문 자리인지 찾는다.
        /// layout, a, b를 사용하며, 문 번호 또는 -1을 반환한다.
        /// </summary>
        private static int GateAt(BoomMazeLayout layout, Vector2Int a, Vector2Int b)
        {
            for (int i = 0; i < layout.Gates.Count; i++)
            {
                BoomMazeLayout.GateEntry g = layout.Gates[i];
                Vector2Int c2 = g.Cell + g.Dir;
                if ((g.Cell == a && c2 == b) || (g.Cell == b && c2 == a)) return i;
            }
            return -1;
        }

        /// <summary>
        /// 씬 뷰에 미로 에셋을 그린다. 닫힌 벽은 흰 선, 문은 노란 굵은 선, 안전지대는 청록 칸, 단서는 하늘색 마름모와 이름, 시작 칸은 붉은 원이다.
        /// square, layout, tr을 사용하며, 씬 뷰 그림만 그린다.
        /// </summary>
        private void DrawLayout(BoomSquareMaze square, BoomMazeLayout layout, Transform tr)
        {
            int n = square.Columns;
            float cs = square.CellSize;
            int half = n / 2;
            Vector3 P(float gx, float gy) => tr.TransformPoint(new Vector3((gx - half - 0.5f) * cs, (gy - half - 0.5f) * cs, 0f));

            foreach (Vector2Int c in layout.SafeCells)
            {
                Vector3[] quad = { P(c.x, c.y), P(c.x + 1, c.y), P(c.x + 1, c.y + 1), P(c.x, c.y + 1) };
                Handles.DrawSolidRectangleWithOutline(quad, SAFE_COLOR, Color.clear);
            }

            for (int x = 0; x <= n; x++)
            {
                for (int y = 0; y < n; y++)
                {
                    var a = new Vector2Int(x - 1, y);
                    var b = new Vector2Int(x, y);
                    DrawEdge(square, layout, a, b, P(x, y), P(x, y + 1));
                }
            }
            for (int x = 0; x < n; x++)
            {
                for (int y = 0; y <= n; y++)
                {
                    var a = new Vector2Int(x, y - 1);
                    var b = new Vector2Int(x, y);
                    DrawEdge(square, layout, a, b, P(x, y), P(x + 1, y));
                }
            }

            for (int i = 0; i < layout.Clues.Count; i++)
            {
                BoomMazeLayout.ClueEntry clue = layout.Clues[i];
                Vector3 center = P(clue.Cell.x + 0.5f, clue.Cell.y + 0.5f);
                float r = cs * 0.3f;
                Vector3 right = tr.TransformVector(Vector3.right * r);
                Vector3 up = tr.TransformVector(Vector3.up * r);
                bool selected = _mode == EditMode.Clue && i == _clueIndex;
                Handles.color = selected ? Color.white : CLUE_COLOR;
                Handles.DrawAAConvexPolygon(center + up, center + right, center - up, center - right);
                Handles.Label(center + up * 1.4f, clue.Flag, EditorStyles.miniBoldLabel);
            }

            Vector2Int s = layout.StartCell;
            Handles.color = START_COLOR;
            Handles.DrawWireDisc(P(s.x + 0.5f, s.y + 0.5f), tr.forward, cs * 0.3f, 2f);
        }

        /// <summary>
        /// 경계 하나를 그린다. 미로 칸끼리나 미로 칸과 동공 자리 사이의 닫힌 경계만 그리고, 문은 노란색으로 굵게 그린다. 원 바깥 쪽 경계는 그리지 않는다.
        /// square, layout, a, b(경계 양쪽 칸), p0, p1(선 끝점)을 사용하며, 씬 뷰 선만 그린다.
        /// </summary>
        private static void DrawEdge(BoomSquareMaze square, BoomMazeLayout layout, Vector2Int a, Vector2Int b, Vector3 p0, Vector3 p1)
        {
            bool ma = square.IsMazeCell(a);
            bool mb = square.IsMazeCell(b);
            if (!ma && !mb) return;
            bool inside = (ma || square.IsHole(a)) && (mb || square.IsHole(b));
            if (!inside) return;
            int gate = GateAt(layout, a, b);
            if (gate >= 0)
            {
                Handles.color = GATE_COLOR;
                Handles.DrawLine(p0, p1, 4f);
                return;
            }
            if (ma && mb && IsOpen(layout, a, b)) return;
            Handles.color = WALL_COLOR;
            Handles.DrawLine(p0, p1, 2f);
        }

        /// <summary>
        /// 미로 에셋을 검사한다. 층마다 들어온 자리에서 닿지 못하는 칸, 빠진 문, 맞지 않는 문 자리, 시작 칸, 놓이지 않았거나 층이 다른 단서를 찾는다.
        /// square, layout을 사용하며, 결과 글을 반환한다.
        /// </summary>
        private static string Check(BoomSquareMaze square, BoomMazeLayout layout)
        {
            var sb = new StringBuilder();
            int layers = square.LayerCount;
            if (square.LayerOf(layout.StartCell) != 0) sb.AppendLine($"시작 칸 {layout.StartCell}이 외각 칸이 아니다.");
            if (layout.Gates.Count < layers) sb.AppendLine($"문이 {layout.Gates.Count}개다. 층마다 하나씩 {layers}개가 있어야 한다.");

            Vector2Int entry = layout.StartCell;
            for (int layer = 0; layer < layers; layer++)
            {
                int unreached = CountUnreached(square, layout, layer, entry);
                if (unreached > 0) sb.AppendLine($"{layer}층: 들어온 칸 {entry}에서 닿지 못하는 칸이 {unreached}개다.");
                if (layer >= layout.Gates.Count) break;
                BoomMazeLayout.GateEntry g = layout.Gates[layer];
                Vector2Int inner = g.Cell + g.Dir;
                bool ok = square.LayerOf(g.Cell) == layer && (layer == layers - 1 ? square.IsHole(inner) : square.LayerOf(inner) == layer + 1);
                if (!ok) sb.AppendLine($"{layer}층 문 {g.Cell}이 그 층에서 바로 안쪽으로 가는 경계가 아니다.");
                entry = inner;
            }

            var seen = new HashSet<Vector2Int>();
            foreach (BoomMazeLayout.ClueEntry c in layout.Clues)
            {
                if (!square.IsMazeCell(c.Cell)) sb.AppendLine($"단서 '{c.Flag}'가 미로 칸에 놓이지 않았다.");
                else if (square.LayerOf(c.Cell) != c.Layer) sb.AppendLine($"단서 '{c.Flag}'가 {c.Layer}층이 아니라 {square.LayerOf(c.Cell)}층 칸에 있다.");
                if (!seen.Add(c.Cell)) sb.AppendLine($"단서 '{c.Flag}'가 다른 단서와 같은 칸에 있다.");
            }
            return sb.Length > 0 ? sb.ToString().TrimEnd() : "문제 없음.";
        }

        /// <summary>
        /// 층 안에서 들어온 칸으로부터 열린 경계로 닿지 못하는 칸 수를 센다.
        /// square, layout, layer, entry를 사용하며, 닿지 못하는 칸 수를 반환한다.
        /// </summary>
        private static int CountUnreached(BoomSquareMaze square, BoomMazeLayout layout, int layer, Vector2Int entry)
        {
            Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            var seen = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            if (square.LayerOf(entry) == layer) { seen.Add(entry); queue.Enqueue(entry); }
            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                foreach (Vector2Int d in dirs)
                {
                    Vector2Int c = cur + d;
                    if (square.LayerOf(c) != layer || !IsOpen(layout, cur, c) || !seen.Add(c)) continue;
                    queue.Enqueue(c);
                }
            }
            int total = 0;
            for (int x = 0; x < square.Columns; x++)
                for (int y = 0; y < square.Rows; y++)
                    if (square.LayerOf(new Vector2Int(x, y)) == layer) total++;
            return total - seen.Count;
        }
    }
}
