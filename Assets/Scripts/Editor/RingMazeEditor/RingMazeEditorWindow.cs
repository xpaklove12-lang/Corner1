using System;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 링 미로 스테이지를 둥근 격자로 보며 고치는 에디터 창.
    /// 칸을 골라 벽, 안쪽 길, 노드, 워프홀을 정하고, 풀 수 있는지 바로 검사한다.
    /// </summary>
    public class RingMazeEditorWindow : EditorWindow
    {
        private const float TOP_BAR_HEIGHT = 26f;
        private const float PANEL_WIDTH = 320f;
        private const float PUPIL_RATIO = 0.12f;
        private const int ARC_STEPS = 6;
        private const int AUTO_CHECK_STATES = 400000;
        private const int FULL_CHECK_STATES = 4000000;

        private RingMazeStage _stage;
        private SerializedObject _so;
        private int _selRing = -1;
        private int _selScreen = -1;
        private bool _warpPending;
        private int _warpRing;
        private int _warpScreen;
        private string _reportKey = "";
        private RingMazeReport _report;
        private string _mixedText = "";
        private Vector2 _scroll;
        private GUIStyle _labelStyle;
        private GUIStyle _warpLabelStyle;

        /// <summary>링 미로 에디터 창을 연다. 프로젝트에서 스테이지 에셋을 골라 둔 상태면 그 에셋을 불러온다.</summary>
        [MenuItem("EyeMaze/링 미로 에디터")]
        public static void Open()
        {
            RingMazeEditorWindow w = GetWindow<RingMazeEditorWindow>("링 미로 에디터");
            w.minSize = new Vector2(760f, 480f);
            if (Selection.activeObject is RingMazeStage stage) w.SetStage(stage);
        }

        void OnEnable() => Undo.undoRedoPerformed += OnUndoRedo;

        void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

        void OnGUI()
        {
            DrawTopBar();
            if (_stage == null)
            {
                EditorGUILayout.HelpBox("위에서 고칠 링 미로 스테이지 에셋을 고른다. (Assets/Data/RingMaze)", MessageType.Info);
                return;
            }
            _so.Update();
            RingMazeLayout layout = _stage.Layout;
            if (layout.RingCount == 0)
            {
                EditorGUILayout.HelpBox("층이 없는 스테이지라 고칠 수 없다.", MessageType.Warning);
                return;
            }
            if (_selRing >= layout.RingCount || _selScreen >= layout.Sectors) ClearSelection();
            RefreshReport(layout, false);

            Rect body = new Rect(0f, TOP_BAR_HEIGHT, position.width, position.height - TOP_BAR_HEIGHT);
            float side = Mathf.Max(100f, Mathf.Min(body.width - PANEL_WIDTH, body.height));
            Rect canvas = new Rect(body.x, body.y, side, side);
            Rect panel = new Rect(canvas.xMax + 8f, body.y + 4f, position.width - canvas.xMax - 16f, body.height - 8f);

            Geo geo = new Geo(canvas, layout);
            HandleClick(geo, layout);
            if (Event.current.type == EventType.Repaint) DrawMaze(geo, layout);

            GUILayout.BeginArea(panel);
            _scroll = GUILayout.BeginScrollView(_scroll);
            DrawPanel(layout);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>
        /// 고칠 스테이지를 정하고 선택과 검사 결과를 비운다.
        /// stage를 사용하며, _stage와 _so를 바꾼다.
        /// </summary>
        private void SetStage(RingMazeStage stage)
        {
            _stage = stage;
            _so = stage != null ? new SerializedObject(stage) : null;
            ClearSelection();
            _reportKey = "";
            Repaint();
        }

        /// <summary>선택한 칸과 워프홀 짝 고르기 상태를 비운다.</summary>
        private void ClearSelection()
        {
            _selRing = -1;
            _selScreen = -1;
            _warpPending = false;
        }

        /// <summary>되돌리기나 다시 하기가 일어났을 때 창을 에셋 값에 맞춰 다시 그린다.</summary>
        private void OnUndoRedo()
        {
            if (_so != null) _so.Update();
            _warpPending = false;
            Repaint();
        }

        /// <summary>
        /// 위쪽 줄을 그린다. 스테이지 고르기, 되돌리기, 다시 하기, 저장 버튼이 있다.
        /// 고른 스테이지를 바꾸거나 Undo, 저장을 실행한다.
        /// </summary>
        private void DrawTopBar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                RingMazeStage picked = (RingMazeStage)EditorGUILayout.ObjectField(_stage, typeof(RingMazeStage), false, GUILayout.Width(260f));
                if (EditorGUI.EndChangeCheck()) SetStage(picked);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("되돌리기", EditorStyles.toolbarButton, GUILayout.Width(70f))) Undo.PerformUndo();
                if (GUILayout.Button("다시 하기", EditorStyles.toolbarButton, GUILayout.Width(70f))) Undo.PerformRedo();
                if (GUILayout.Button("저장", EditorStyles.toolbarButton, GUILayout.Width(50f))) AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// 격자 위 클릭을 처리한다.
        /// geo, layout을 사용하며, 클릭한 칸을 선택 상태로 저장한다.
        /// </summary>
        private void HandleClick(Geo geo, RingMazeLayout layout)
        {
            Event e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !geo.Canvas.Contains(e.mousePosition)) return;
            if (geo.HitTest(e.mousePosition, out int ring, out int screen))
            {
                _selRing = ring;
                _selScreen = screen;
            }
            else
            {
                _selRing = -1;
                _selScreen = -1;
            }
            e.Use();
            Repaint();
        }

        /// <summary>
        /// 층과 칸, 벽, 안쪽 길, 노드, 워프홀을 그린다. 시작 회전을 적용한 시작 상태 모습이다.
        /// geo, layout을 사용하며, 화면에 그린다.
        /// </summary>
        private void DrawMaze(Geo geo, RingMazeLayout layout)
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter };
                _labelStyle.normal.textColor = Color.black;
                _warpLabelStyle = new GUIStyle(_labelStyle);
                _warpLabelStyle.normal.textColor = Color.white;
            }
            int sectors = layout.Sectors;
            int last = layout.RingCount - 1;

            for (int r = 0; r < layout.RingCount; r++)
            {
                for (int k = 0; k < sectors; k++)
                {
                    float shade = ((r + k) % 2 == 0) ? 0.2f : 0.25f;
                    Color fill = new Color(shade, shade, shade + 0.03f, 1f);
                    if (r == _selRing && k == _selScreen) fill = new Color(0.75f, 0.6f, 0.15f, 1f);
                    else if (_warpPending && r == _warpRing && k == _warpScreen) fill = new Color(0.6f, 0.2f, 0.6f, 1f);
                    geo.FillCell(r, k, fill);
                }
            }
            geo.FillDisc(new Color(0.55f, 0.28f, 0.1f, 1f));

            Handles.color = new Color(1f, 1f, 1f, 0.9f);
            geo.DrawCircle(geo.OuterRadius(0), 3f);
            for (int r = 0; r < layout.RingCount; r++)
            {
                RingLayer ring = layout.Ring(r);
                for (int k = 0; k < sectors; k++)
                {
                    int gapSector = r == last ? k : RingMazeEditRules.LocalSector(layout, r, k);
                    if (!ring.HasGap(gapSector)) geo.DrawArc(geo.InnerRadius(r), k, k + 1f, 3f);
                }
                foreach (int wall in ring.Walls)
                {
                    int k = RingMazeEditRules.ScreenSector(layout, r, wall);
                    geo.DrawRadial(geo.InnerRadius(r), geo.OuterRadius(r), k + 1f, 5f);
                }
            }

            for (int i = 0; i < layout.NodeCount; i++)
            {
                RingNode n = layout.Node(i);
                if (n.Ring >= layout.RingCount) continue;
                Vector2 p = geo.CellCenter(n.Ring, RingMazeEditRules.NodeScreenSector(layout, n));
                Handles.color = n.Kind == RingNodeKind.Fixed ? new Color(0.45f, 0.95f, 0.5f) : new Color(0.45f, 0.85f, 1f);
                Handles.DrawSolidDisc(p, Vector3.forward, geo.NodeRadius);
                string text = DirectionText(n.Direction) + (n.OneShot ? "*" : "") + (i == layout.StartNode ? "\nS" : "");
                GUI.Label(new Rect(p.x - 20f, p.y - 14f, 40f, 28f), text, _labelStyle);
            }
            for (int i = 0; i < layout.WarpCount; i++)
            {
                RingWarp w = layout.Warp(i);
                DrawWarpEnd(geo, layout, w.RingA, w.SectorA, "W" + i + "a");
                DrawWarpEnd(geo, layout, w.RingB, w.SectorB, "W" + i + "b");
            }
            GUI.Label(new Rect(geo.Center.x - 20f, geo.Center.y - 8f, 40f, 16f), "동공", EditorStyles.centeredGreyMiniLabel);
        }

        /// <summary>
        /// 워프홀 구멍 하나를 그린다.
        /// geo, layout, 층, 층 기준 칸, 글자를 사용하며, 화면에 그린다.
        /// </summary>
        private void DrawWarpEnd(Geo geo, RingMazeLayout layout, int ring, int local, string text)
        {
            if (ring >= layout.RingCount) return;
            Vector2 p = geo.CellCenter(ring, RingMazeEditRules.ScreenSector(layout, ring, local));
            Handles.color = new Color(1f, 0.45f, 1f);
            Handles.DrawSolidDisc(p, Vector3.forward, geo.NodeRadius);
            Handles.color = new Color(0.2f, 0f, 0.2f);
            Handles.DrawSolidDisc(p, Vector3.forward, geo.NodeRadius * 0.55f);
            GUI.Label(new Rect(p.x - 20f, p.y - 8f, 40f, 16f), text, _warpLabelStyle);
        }

        /// <summary>
        /// 방향을 한 글자로 바꾼다.
        /// direction을 사용하며, 격자에 쓸 글자를 반환한다.
        /// </summary>
        private static string DirectionText(RingFlyDirection direction)
        {
            switch (direction)
            {
                case RingFlyDirection.Inward: return "안";
                case RingFlyDirection.Outward: return "밖";
                case RingFlyDirection.Clockwise: return "시";
                default: return "반";
            }
        }

        /// <summary>
        /// 오른쪽 패널을 그린다. 검사 결과, 고른 칸의 벽과 길, 놓기, 노드 설정이 있다.
        /// layout을 사용하며, 버튼을 누르면 에셋을 고친다.
        /// </summary>
        private void DrawPanel(RingMazeLayout layout)
        {
            DrawReport(layout);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("노드 " + layout.NodeCount + "/" + RingMazeEditRules.MAX_NODES + "  워프홀 " + layout.WarpCount + "쌍");
            EditorGUILayout.HelpBox("시작 회전을 적용한 시작 상태 모습이다. 파랑은 회전 노드, 초록은 고정 노드, 보라는 워프홀이고, 글자는 날아갈 방향(안, 밖, 시, 반)이다. *는 한 번 떠나면 사라지는 노드, S는 시작 노드다.", MessageType.None);
            EditorGUILayout.Space();

            if (_selRing < 0)
            {
                EditorGUILayout.HelpBox("격자에서 칸을 클릭해 고른다.", MessageType.Info);
                return;
            }
            int local = RingMazeEditRules.LocalSector(layout, _selRing, _selScreen);
            EditorGUILayout.LabelField("고른 칸: " + _selRing + "층 / 화면 " + _selScreen + "칸 (층 기준 " + local + ")", EditorStyles.boldLabel);
            DrawWallToggles(layout, local);
            EditorGUILayout.Space();
            DrawPlaceSection(layout, local);
            DrawNodeSection(layout);
            DrawWarpSection(layout);
        }

        /// <summary>
        /// 검사 결과를 그린다. 풀 수 있는지, 최소 수, 갇히는 상태, 섞인 층을 보여 주고 전체 검사 버튼이 있다.
        /// layout을 사용하며, 버튼을 누르면 검사 결과를 새로 계산한다.
        /// </summary>
        private void DrawReport(RingMazeLayout layout)
        {
            if (_mixedText.Length > 0) EditorGUILayout.HelpBox(_mixedText, MessageType.Warning);
            if (!_report.Checked) EditorGUILayout.HelpBox("자동 검사를 하지 않았다. 상태가 많거나 노드가 없다.", MessageType.None);
            else if (_report.MinMoves < 0) EditorGUILayout.HelpBox("풀 수 없다. 동공에 닿는 길이 없다.", MessageType.Error);
            else if (_report.DeadStates > 0) EditorGUILayout.HelpBox("풀 수 있다. 최소 " + _report.MinMoves + "수. 갇히는 상태 " + _report.DeadStates + "/" + _report.ReachableStates, MessageType.Warning);
            else EditorGUILayout.HelpBox("풀 수 있다. 최소 " + _report.MinMoves + "수. 갇히는 상태 없음 (" + _report.ReachableStates + "개 상태 검사)", MessageType.Info);
            if (GUILayout.Button("전체 검사")) RefreshReport(layout, true);
        }

        /// <summary>
        /// 검사 결과를 새로 계산한다. 배치가 바뀌지 않았고 force가 아니면 다시 계산하지 않는다.
        /// layout, force를 사용하며, _report와 _mixedText를 바꾼다.
        /// </summary>
        private void RefreshReport(RingMazeLayout layout, bool force)
        {
            string key = JsonUtility.ToJson(layout);
            if (!force && key == _reportKey) return;
            _reportKey = key;
            _report = RingMazeRules.Analyze(layout, force ? FULL_CHECK_STATES : AUTO_CHECK_STATES);
            System.Collections.Generic.List<int> mixed = RingMazeRules.FindMixedRings(layout);
            _mixedText = mixed.Count == 0 ? "" : "고정 노드와 도는 것이 한 층에 섞였다: " + string.Join(", ", mixed) + "층";
        }

        /// <summary>
        /// 고른 칸의 왼쪽 벽, 오른쪽 벽, 안쪽 길 토글을 그린다.
        /// layout, 고른 칸의 층 기준 번호 local을 사용하며, 눌리면 에셋의 벽과 뚫린 칸을 바꾼다.
        /// </summary>
        private void DrawWallToggles(RingMazeLayout layout, int local)
        {
            RingLayer ring = layout.Ring(_selRing);
            int leftWall = layout.Wrap(local - 1);
            int gapSector = _selRing == layout.RingCount - 1 ? _selScreen : local;
            if (GUILayout.Toggle(ring.HasWall(leftWall), "왼쪽 벽", GUI.skin.button) != ring.HasWall(leftWall)) RingMazeEditOps.ToggleWall(_so, _selRing, leftWall);
            if (GUILayout.Toggle(ring.HasWall(local), "오른쪽 벽", GUI.skin.button) != ring.HasWall(local)) RingMazeEditOps.ToggleWall(_so, _selRing, local);
            if (GUILayout.Toggle(ring.HasGap(gapSector), "안쪽 길 (뚫림)", GUI.skin.button) != ring.HasGap(gapSector)) RingMazeEditOps.ToggleGap(_so, _selRing, gapSector);
        }

        /// <summary>
        /// 고른 칸에 놓을 수 있는 것을 보여 준다. 못 놓는 것은 비활성으로 두고 이유를 적는다.
        /// layout, local을 사용하며, 눌리면 노드나 워프홀 첫 구멍을 놓는다.
        /// </summary>
        private void DrawPlaceSection(RingMazeLayout layout, int local)
        {
            EditorGUILayout.LabelField("이 칸에 놓기", EditorStyles.boldLabel);
            if (_warpPending) return;
            DrawPlaceButton("회전 노드", RingMazeEditRules.CanPlaceRotating(layout, _selRing, _selScreen, out string r1), r1,
                () => RingMazeEditOps.AddNode(_so, RingNodeKind.Rotating, _selRing, local));
            DrawPlaceButton("고정 노드", RingMazeEditRules.CanPlaceFixed(layout, _selRing, _selScreen, out string r2), r2,
                () => RingMazeEditOps.AddNode(_so, RingNodeKind.Fixed, _selRing, _selScreen));
            DrawPlaceButton("워프홀 (첫 구멍)", RingMazeEditRules.CanPlaceWarp(layout, _selRing, _selScreen, out string r3), r3, () =>
            {
                _warpPending = true;
                _warpRing = _selRing;
                _warpScreen = _selScreen;
            });
        }

        /// <summary>
        /// 놓기 버튼 하나를 그린다. 놓을 수 없으면 버튼을 끄고 이유를 보여 준다.
        /// 이름, 가능 여부, 이유, 눌렀을 때 할 일을 사용한다.
        /// </summary>
        private static void DrawPlaceButton(string label, bool can, string reason, Action onClick)
        {
            using (new EditorGUI.DisabledScope(!can))
            {
                if (GUILayout.Button(label)) onClick();
            }
            if (!can) EditorGUILayout.LabelField(reason, EditorStyles.wordWrappedMiniLabel);
        }

        /// <summary>
        /// 고른 칸에 노드가 있으면 설정을 그린다. 날아갈 방향, 한 번 떠나면 사라지는지, 시작 노드 지정, 지우기가 있다.
        /// layout을 사용하며, 노드 값을 바꾼다.
        /// </summary>
        private void DrawNodeSection(RingMazeLayout layout)
        {
            int index = RingMazeEditRules.FindNode(layout, _selRing, _selScreen);
            if (index < 0) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("노드 " + index + (index == layout.StartNode ? " (시작)" : ""), EditorStyles.boldLabel);
            SerializedProperty node = _so.FindProperty("_layout._nodes.Array.data[" + index + "]");
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(node.FindPropertyRelative("_direction"), new GUIContent("날아갈 방향"));
            EditorGUILayout.PropertyField(node.FindPropertyRelative("_oneShot"), new GUIContent("한 번 떠나면 사라짐"));
            if (EditorGUI.EndChangeCheck()) _so.ApplyModifiedProperties();
            using (new EditorGUI.DisabledScope(index == layout.StartNode))
            {
                if (GUILayout.Button("시작 노드로 정하기")) RingMazeEditOps.SetStartNode(_so, index);
            }
            if (GUILayout.Button("노드 지우기")) RingMazeEditOps.RemoveNode(_so, index);
        }

        /// <summary>
        /// 워프홀 짝 고르기 상태와 고른 칸의 워프홀 구멍 지우기를 그린다.
        /// layout을 사용하며, 짝 구멍을 놓거나 워프홀 쌍을 지운다.
        /// </summary>
        private void DrawWarpSection(RingMazeLayout layout)
        {
            if (_warpPending)
            {
                EditorGUILayout.HelpBox("워프홀 첫 구멍: " + _warpRing + "층 / 화면 " + _warpScreen + "칸. 짝 구멍 칸을 고른다.", MessageType.Info);
                bool same = _selRing == _warpRing && _selScreen == _warpScreen;
                bool can = RingMazeEditRules.CanPlaceWarp(layout, _selRing, _selScreen, out string reason) && !same;
                DrawPlaceButton("여기에 짝 구멍 놓기", can, same ? "첫 구멍과 같은 칸이다." : reason, () =>
                {
                    RingMazeEditOps.AddWarp(_so, _warpRing, RingMazeEditRules.LocalSector(layout, _warpRing, _warpScreen),
                        _selRing, RingMazeEditRules.LocalSector(layout, _selRing, _selScreen));
                    _warpPending = false;
                });
                if (GUILayout.Button("워프홀 놓기 취소")) _warpPending = false;
                return;
            }
            int warp = RingMazeEditRules.FindWarp(layout, _selRing, _selScreen, out _);
            if (warp < 0) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("워프홀 " + warp, EditorStyles.boldLabel);
            if (GUILayout.Button("워프홀 쌍 지우기")) RingMazeEditOps.RemoveWarp(_so, warp);
        }

        /// <summary>격자 그림의 크기와 각도, 좌표 계산을 맡는 도우미. 칸은 맨 위에서 시작해 시계 방향으로 센다.</summary>
        private readonly struct Geo
        {
            public readonly Rect Canvas;
            public readonly Vector2 Center;
            private readonly float _outer;
            private readonly float _pupil;
            private readonly float _thick;
            private readonly int _rings;
            private readonly int _sectors;

            public float NodeRadius => Mathf.Max(5f, Mathf.Min(_thick * 0.3f, _outer * Mathf.PI / _sectors * 0.3f));

            /// <summary>그림 영역과 배치로 크기를 계산한다. canvas, layout을 사용한다.</summary>
            public Geo(Rect canvas, RingMazeLayout layout)
            {
                Canvas = canvas;
                Center = canvas.center;
                _outer = canvas.width * 0.5f - 8f;
                _pupil = _outer * PUPIL_RATIO;
                _rings = layout.RingCount;
                _sectors = layout.Sectors;
                _thick = (_outer - _pupil) / _rings;
            }

            /// <summary>층의 바깥 반지름을 반환한다.</summary>
            public float OuterRadius(int ring) => _outer - ring * _thick;

            /// <summary>층의 안쪽 반지름을 반환한다.</summary>
            public float InnerRadius(int ring) => _outer - (ring + 1) * _thick;

            /// <summary>칸 단위 각도(맨 위가 0, 시계 방향)와 반지름을 화면 좌표로 바꾼다.</summary>
            private Vector3 Point(float radius, float sectorPos)
            {
                float a = sectorPos / _sectors * Mathf.PI * 2f;
                return new Vector3(Center.x + radius * Mathf.Sin(a), Center.y - radius * Mathf.Cos(a), 0f);
            }

            /// <summary>층과 화면 칸의 가운데 좌표를 반환한다.</summary>
            public Vector2 CellCenter(int ring, int screen)
            {
                return Point((OuterRadius(ring) + InnerRadius(ring)) * 0.5f, screen + 0.5f);
            }

            /// <summary>칸 하나를 색으로 채운다.</summary>
            public void FillCell(int ring, int screen, Color color)
            {
                Handles.color = color;
                float inner = InnerRadius(ring);
                float outer = OuterRadius(ring);
                for (int s = 0; s < ARC_STEPS; s++)
                {
                    float a0 = screen + s / (float)ARC_STEPS;
                    float a1 = screen + (s + 1) / (float)ARC_STEPS;
                    Handles.DrawAAConvexPolygon(Point(inner, a0), Point(outer, a0), Point(outer, a1), Point(inner, a1));
                }
            }

            /// <summary>가운데 동공 원을 색으로 채운다.</summary>
            public void FillDisc(Color color)
            {
                Handles.color = color;
                Handles.DrawSolidDisc(Center, Vector3.forward, _pupil);
            }

            /// <summary>반지름 radius의 원 전체를 선으로 그린다.</summary>
            public void DrawCircle(float radius, float width) => DrawArc(radius, 0f, _sectors, width);

            /// <summary>반지름 radius에서 칸 위치 from부터 to까지 호를 선으로 그린다.</summary>
            public void DrawArc(float radius, float from, float to, float width)
            {
                int steps = Mathf.Max(2, Mathf.CeilToInt((to - from) * ARC_STEPS));
                Vector3[] pts = new Vector3[steps + 1];
                for (int i = 0; i <= steps; i++) pts[i] = Point(radius, Mathf.Lerp(from, to, i / (float)steps));
                Handles.DrawAAPolyLine(width, pts);
            }

            /// <summary>칸 위치 sectorPos에서 안쪽 반지름부터 바깥 반지름까지 방사 선을 그린다.</summary>
            public void DrawRadial(float inner, float outer, float sectorPos, float width)
            {
                Handles.DrawAAPolyLine(width, Point(inner, sectorPos), Point(outer, sectorPos));
            }

            /// <summary>
            /// 화면 좌표가 어느 층 어느 칸인지 찾는다.
            /// 찾으면 true와 층, 화면 칸을 반환한다. 동공이나 바깥이면 false다.
            /// </summary>
            public bool HitTest(Vector2 mouse, out int ring, out int screen)
            {
                ring = -1;
                screen = -1;
                Vector2 d = mouse - Center;
                float rho = d.magnitude;
                if (rho > _outer || rho < _pupil) return false;
                ring = Mathf.Clamp(Mathf.FloorToInt((_outer - rho) / _thick), 0, _rings - 1);
                float angle = Mathf.Atan2(d.x, -d.y);
                if (angle < 0f) angle += Mathf.PI * 2f;
                screen = Mathf.Clamp(Mathf.FloorToInt(angle / (Mathf.PI * 2f) * _sectors), 0, _sectors - 1);
                return true;
            }
        }
    }
}
