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
        private const float TOOL_BAR_HEIGHT = 32f;
        private const float LEFT_WIDTH = 250f;
        private const float PANEL_WIDTH = 320f;
        private const float PUPIL_RATIO = 0.12f;
        private const int ARC_STEPS = 6;
        private const int AUTO_CHECK_STATES = 400000;
        private const int FULL_CHECK_STATES = 4000000;

        private RingMazeStage _stage;
        private SerializedObject _so;
        private int _selRing = -1;
        private int _selScreen = -1;
        private int _hoverRing = -1;
        private int _hoverScreen = -1;
        private bool _hoverRight;
        private RingMaze _maze;
        private RingMaze _syncedMaze;
        private RingMazeStage _syncedStage;
        private RingMazeTool _tool;
        private readonly RingMazeToolApplier _applier = new RingMazeToolApplier();
        private string _status = "";
        private string _newName = "RingMazeStageNew";
        private int _newRings = 4;
        private int _newSectors = 8;
        private Vector2 _leftScroll;
        private string _reportKey = "";
        private RingMazeReport _report;
        private string _mixedText = "";
        private Vector2 _scroll;
        private static readonly string[] TOOL_LABELS = { "선택", "벽", "안쪽 길", "회전 노드", "고정 노드", "워프홀", "방향", "지우기" };
        private static readonly string[] TOOL_HINTS =
        {
            "칸을 눌러 고른다.",
            "칸의 왼쪽 절반은 왼쪽 벽, 오른쪽 절반은 오른쪽 벽을 켜고 끈다.",
            "누른 칸의 안쪽 길을 켜고 끈다.",
            "누른 칸에 회전 노드를 놓는다.",
            "누른 칸에 고정 노드를 놓는다.",
            "칸 두 곳을 차례로 눌러 워프홀 한 쌍을 놓는다.",
            "노드를 누를 때마다 날아갈 방향이 돈다. 동공 쪽, 바깥쪽, 시계, 반시계 순이다.",
            "누른 칸의 노드나 워프홀을 지운다."
        };
        private GUIStyle _labelStyle;
        private GUIStyle _warpLabelStyle;

        /// <summary>링 미로 에디터 창을 연다. 프로젝트에서 스테이지 에셋을 골라 둔 상태면 그 에셋을 불러온다.</summary>
        [MenuItem("EyeMaze/링 미로 에디터")]
        public static void Open()
        {
            RingMazeEditorWindow w = GetWindow<RingMazeEditorWindow>("링 미로 에디터");
            w.minSize = new Vector2(1000f, 560f);
            if (Selection.activeObject is RingMazeStage stage) w.SetStage(stage);
        }

        void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndoRedo;
            SceneView.duringSceneGui += OnSceneGUI;
            wantsMouseMove = true;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            SceneView.duringSceneGui -= OnSceneGUI;
        }

        void OnGUI()
        {
            DrawTopBar();
            DrawToolBar();
            if (_maze == null) _maze = RingMazeSceneLink.FindMaze();
            // 씬을 다른 방법으로 열었거나 고치는 스테이지가 바뀌었으면 확인 씬과 다시 잇는다.
            if (Event.current.type == EventType.Layout && (_maze != _syncedMaze || _stage != _syncedStage))
            {
                _syncedMaze = _maze;
                _syncedStage = _stage;
                SyncPreview();
            }

            Rect body = new Rect(0f, TOP_BAR_HEIGHT + TOOL_BAR_HEIGHT, position.width, position.height - TOP_BAR_HEIGHT - TOOL_BAR_HEIGHT);
            DrawLeft(new Rect(body.x, body.y, LEFT_WIDTH, body.height));
            Rect rest = new Rect(body.x + LEFT_WIDTH, body.y, body.width - LEFT_WIDTH, body.height);

            if (_stage == null)
            {
                GUILayout.BeginArea(new Rect(rest.x + 8f, rest.y + 8f, rest.width - 16f, 60f));
                EditorGUILayout.HelpBox("위에서 고칠 스테이지 에셋을 고르거나, 왼쪽에서 새로 만든다.", MessageType.Info);
                GUILayout.EndArea();
                return;
            }
            // 도메인이 다시 불러와지면 스테이지만 남고 편집 객체는 사라지므로 다시 만든다.
            if (_so == null) _so = new SerializedObject(_stage);
            _so.Update();
            RingMazeLayout layout = _stage.Layout;
            if (layout.RingCount == 0)
            {
                GUILayout.BeginArea(new Rect(rest.x + 8f, rest.y + 8f, rest.width - 16f, 60f));
                EditorGUILayout.HelpBox("층이 없는 스테이지라 고칠 수 없다.", MessageType.Warning);
                GUILayout.EndArea();
                return;
            }
            if (_selRing >= layout.RingCount || _selScreen >= layout.Sectors) ClearSelection();
            RefreshReport(layout, false);

            float side = Mathf.Max(100f, Mathf.Min(rest.width - PANEL_WIDTH, rest.height));
            Rect canvas = new Rect(rest.x, rest.y, side, side);
            Rect panel = new Rect(canvas.xMax + 8f, rest.y + 4f, position.width - canvas.xMax - 16f, rest.height - 8f);

            Geo geo = new Geo(canvas, layout);
            HandleClick(geo, layout);
            if (Event.current.type == EventType.Repaint) DrawMaze(geo, layout);

            GUILayout.BeginArea(panel);
            _scroll = GUILayout.BeginScrollView(_scroll);
            DrawPanel(layout);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            // 패널 버튼으로 고친 값도 같은 갱신 안에서 확인 씬과 검사 결과에 반영한다.
            RefreshReport(layout, false);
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
            SyncPreview();
            Repaint();
        }

        /// <summary>선택한 칸과 워프홀 짝 고르기 상태를 비운다.</summary>
        private void ClearSelection()
        {
            _selRing = -1;
            _selScreen = -1;
            _applier.CancelWarp();
        }

        /// <summary>되돌리기나 다시 하기가 일어났을 때 창을 에셋 값에 맞춰 다시 그린다.</summary>
        private void OnUndoRedo()
        {
            if (_so != null) _so.Update();
            _applier.CancelWarp();
            // 창이 보이지 않아도 확인 씬 그림이 되돌린 값을 따라가게 한다.
            if (_maze != null) _maze.RequestPreviewRefresh();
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
                if (GUILayout.Button("확인 씬 열기", EditorStyles.toolbarButton, GUILayout.Width(90f))) OpenPreview();
                if (GUILayout.Button("되돌리기", EditorStyles.toolbarButton, GUILayout.Width(70f))) Undo.PerformUndo();
                if (GUILayout.Button("다시 하기", EditorStyles.toolbarButton, GUILayout.Width(70f))) Undo.PerformRedo();
                if (GUILayout.Button("저장", EditorStyles.toolbarButton, GUILayout.Width(50f))) AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// 격자 위 클릭을 처리한다. 클릭한 칸을 선택하고, 선택 도구가 아니면 고른 도구를 그 칸에 적용한다.
        /// geo, layout을 사용하며, 선택 상태와 알림 글을 바꾸고 에셋을 고칠 수 있다.
        /// </summary>
        private void HandleClick(Geo geo, RingMazeLayout layout)
        {
            Event e = Event.current;
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDown || e.type == EventType.MouseDrag) UpdateHover(geo, e.mousePosition);
            if (e.type != EventType.MouseDown || e.button != 0 || !geo.Canvas.Contains(e.mousePosition)) return;
            if (geo.HitTest(e.mousePosition, out int ring, out int screen, out float fraction))
            {
                ApplyAtCell(layout, ring, screen, fraction >= 0.5f);
            }
            else
            {
                _selRing = -1;
                _selScreen = -1;
                _status = "";
            }
            e.Use();
            Repaint();
        }

        /// <summary>
        /// 고른 칸을 선택하고 고른 도구를 그 칸에 적용한 뒤 검사와 확인 씬 그림을 새로 맞춘다. 창의 격자와 씬 화면이 함께 쓴다.
        /// layout, 층, 화면 칸, 칸의 오른쪽 절반인지를 사용하며, 선택 상태, 알림 글, 스테이지 에셋을 바꾼다.
        /// </summary>
        private void ApplyAtCell(RingMazeLayout layout, int ring, int screen, bool rightHalf)
        {
            _selRing = ring;
            _selScreen = screen;
            _status = _applier.Apply(_so, layout, _tool, ring, screen, rightHalf);
            RefreshReport(layout, false);
            Repaint();
        }

        /// <summary>
        /// 씬 화면 입력을 처리한다. 확인 씬이고 고치는 스테이지가 있을 때 마우스를 올린 칸을 밝히고, 클릭하면 고른 도구를 적용한다. 씬 화면 위에 도구 줄도 그린다.
        /// view를 사용하며, 올린 칸 값과 스테이지 에셋을 바꾼다.
        /// </summary>
        private void OnSceneGUI(SceneView view)
        {
            if (_stage == null || _so == null || !RingMazeSceneLink.IsPreviewScene(_maze)) return;
            RingMazeLayout layout = _stage.Layout;
            if (layout.RingCount == 0) return;
            Event e = Event.current;
            Rect bar = DrawSceneToolbar();
            bool overBar = bar.Contains(e.mousePosition);

            bool hit = false;
            int ring = -1;
            int screen = -1;
            float fraction = 0f;
            if (!overBar && !e.alt) hit = RingMazeSceneGeometry.HitTest(_maze, layout, HandleUtility.GUIPointToWorldRay(e.mousePosition), out ring, out screen, out fraction);

            if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
            {
                SetHover(hit ? ring : -1, hit ? screen : -1, fraction >= 0.5f);
                view.Repaint();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && hit)
            {
                SetHover(ring, screen, fraction >= 0.5f);
                ApplyAtCell(layout, ring, screen, fraction >= 0.5f);
                e.Use();
                view.Repaint();
            }
            if (e.type == EventType.Repaint) DrawSceneHighlights(layout);
        }

        /// <summary>
        /// 올린 칸 값을 정한다. 바뀌면 창도 다시 그린다.
        /// 층, 화면 칸, 오른쪽 절반인지를 사용하며, 올린 칸 값을 바꾼다.
        /// </summary>
        private void SetHover(int ring, int screen, bool right)
        {
            if (ring == _hoverRing && screen == _hoverScreen && right == _hoverRight) return;
            _hoverRing = ring;
            _hoverScreen = screen;
            _hoverRight = right;
            Repaint();
        }

        /// <summary>
        /// 씬 화면 위쪽에 도구 줄과 놓을 방향 버튼, 알림 글을 그린다.
        /// _tool과 _applier의 놓을 방향을 바꾸며, 줄이 차지한 영역을 반환한다.
        /// </summary>
        private Rect DrawSceneToolbar()
        {
            Rect area = new Rect(60f, 8f, 640f, 64f);
            Handles.BeginGUI();
            GUILayout.BeginArea(area);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                _tool = (RingMazeTool)GUILayout.Toolbar((int)_tool, TOOL_LABELS, GUILayout.Height(26f), GUILayout.Width(480f));
                if (EditorGUI.EndChangeCheck())
                {
                    _applier.CancelWarp();
                    _status = TOOL_HINTS[(int)_tool];
                    Repaint();
                }
                DrawDirectionButtons(22f, 40f);
            }
            if (_status.Length > 0) GUILayout.Label(_status, EditorStyles.helpBox);
            GUILayout.EndArea();
            Handles.EndGUI();
            return area;
        }

        /// <summary>
        /// 확인 씬의 씬 화면에 마우스를 올린 칸, 눌렀을 때 바뀔 벽 자리나 안쪽 경계, 고른 칸, 워프홀 첫 구멍을 덧그린다.
        /// layout을 사용하며, 씬 화면에 그린다.
        /// </summary>
        private void DrawSceneHighlights(RingMazeLayout layout)
        {
            if (_selRing >= 0) RingMazeSceneGeometry.FillCell(_maze, layout, _selRing, _selScreen, new Color(1f, 0.8f, 0.2f, 0.22f));
            if (_applier.WarpPending) RingMazeSceneGeometry.FillCell(_maze, layout, _applier.WarpRing, _applier.WarpScreen, new Color(0.9f, 0.3f, 0.9f, 0.35f));
            if (_hoverRing < 0) return;
            if (_tool != RingMazeTool.Select) RingMazeSceneGeometry.FillCell(_maze, layout, _hoverRing, _hoverScreen, new Color(1f, 1f, 1f, 0.16f));
            Color accent = new Color(0.3f, 1f, 1f, 0.95f);
            if (_tool == RingMazeTool.Wall) RingMazeSceneGeometry.DrawWallSpot(_maze, layout, _hoverRing, _hoverRight ? _hoverScreen + 1 : _hoverScreen, accent, 8f);
            else if (_tool == RingMazeTool.Gap) RingMazeSceneGeometry.DrawInnerArc(_maze, layout, _hoverRing, _hoverScreen, accent, 6f);
        }

        /// <summary>
        /// 마우스가 올라간 칸과 칸의 어느 쪽 절반인지 기록한다. 바뀌면 다시 그린다.
        /// geo, 마우스 위치 mouse를 사용하며, 올린 칸 값을 바꾼다.
        /// </summary>
        private void UpdateHover(Geo geo, Vector2 mouse)
        {
            int ring = -1;
            int screen = -1;
            bool right = false;
            if (geo.Canvas.Contains(mouse) && geo.HitTest(mouse, out ring, out screen, out float fraction)) right = fraction >= 0.5f;
            else { ring = -1; screen = -1; }
            if (ring == _hoverRing && screen == _hoverScreen && right == _hoverRight) return;
            _hoverRing = ring;
            _hoverScreen = screen;
            _hoverRight = right;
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
                    else if (_applier.WarpPending && r == _applier.WarpRing && k == _applier.WarpScreen) fill = new Color(0.6f, 0.2f, 0.6f, 1f);
                    else if (_tool != RingMazeTool.Select && r == _hoverRing && k == _hoverScreen) fill = new Color(0.32f, 0.36f, 0.46f, 1f);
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
                    if (!ring.HasGap(gapSector))
                    {
                        Handles.color = new Color(0.62f, 0.64f, 0.7f, 0.75f);
                        geo.DrawArc(geo.InnerRadius(r), k, k + 1f, 2f);
                    }
                }
                Handles.color = new Color(1f, 0.93f, 0.5f, 1f);
                foreach (int wall in ring.Walls)
                {
                    int k = RingMazeEditRules.ScreenSector(layout, r, wall);
                    geo.DrawRadial(geo.InnerRadius(r), geo.OuterRadius(r), k + 1f, 8f);
                }
            }
            DrawHoverTarget(geo, layout);

            for (int i = 0; i < layout.NodeCount; i++)
            {
                RingNode n = layout.Node(i);
                if (n.Ring >= layout.RingCount) continue;
                Vector2 p = geo.CellCenter(n.Ring, RingMazeEditRules.NodeScreenSector(layout, n));
                Handles.color = n.Kind == RingNodeKind.Fixed ? new Color(0.45f, 0.95f, 0.5f) : new Color(0.45f, 0.85f, 1f);
                Handles.DrawSolidDisc(p, Vector3.forward, geo.NodeRadius);
                float theta = (RingMazeEditRules.NodeScreenSector(layout, n) + 0.5f) / layout.Sectors * Mathf.PI * 2f;
                Handles.color = Color.black;
                DrawArrow(p, theta, n.Direction, geo.NodeRadius * 0.75f, 2.5f);
                string mark = (i == layout.StartNode ? "S" : "") + (n.OneShot ? "*" : "");
                if (mark.Length > 0) GUI.Label(new Rect(p.x - 20f, p.y + geo.NodeRadius, 40f, 14f), mark, _warpLabelStyle);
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
        /// 벽 도구나 안쪽 길 도구일 때 마우스를 올린 칸에서 눌렀을 때 바뀔 자리를 밝게 덧그린다.
        /// geo, layout을 사용하며, 화면에 그린다.
        /// </summary>
        private void DrawHoverTarget(Geo geo, RingMazeLayout layout)
        {
            if (_hoverRing < 0 || (_tool != RingMazeTool.Wall && _tool != RingMazeTool.Gap)) return;
            Handles.color = new Color(0.3f, 1f, 1f, 0.95f);
            if (_tool == RingMazeTool.Wall)
            {
                float boundary = _hoverRight ? _hoverScreen + 1f : _hoverScreen;
                geo.DrawRadial(geo.InnerRadius(_hoverRing), geo.OuterRadius(_hoverRing), boundary, 8f);
            }
            else
            {
                geo.DrawArc(geo.InnerRadius(_hoverRing), _hoverScreen, _hoverScreen + 1f, 6f);
            }
        }

        /// <summary>
        /// 노드 방향을 가리키는 화살표를 그린다. 화면 각도 theta에서 동공 쪽은 중심으로, 바깥쪽은 바깥으로, 시계와 반시계는 칸을 따라 가리킨다.
        /// 중심 center, 각도 theta, 방향 direction, 반 길이 half, 선 굵기 width를 사용하며, 현재 Handles 색으로 그린다.
        /// </summary>
        private static void DrawArrow(Vector2 center, float theta, RingFlyDirection direction, float half, float width)
        {
            Vector2 outward = new Vector2(Mathf.Sin(theta), -Mathf.Cos(theta));
            Vector2 clockwise = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
            Vector2 d;
            switch (direction)
            {
                case RingFlyDirection.Inward: d = -outward; break;
                case RingFlyDirection.Outward: d = outward; break;
                case RingFlyDirection.Clockwise: d = clockwise; break;
                default: d = -clockwise; break;
            }
            Vector2 side = new Vector2(-d.y, d.x);
            Vector2 tail = center - d * half;
            Vector2 tip = center + d * half;
            Vector2 headBack = tip - d * half * 0.8f;
            Handles.DrawAAPolyLine(width, tail, tip);
            Handles.DrawAAPolyLine(width, headBack + side * half * 0.6f, tip, headBack - side * half * 0.6f);
        }

        /// <summary>
        /// 놓을 방향 버튼 네 개를 그린다. 글자 없이 화살표 그림이며 고른 방향은 눌린 모양이다.
        /// _applier를 사용하며, 누르면 새 노드의 방향을 바꾼다.
        /// </summary>
        private void DrawDirectionPicker()
        {
            bool onNode = SelectedNodeIndex() >= 0;
            EditorGUILayout.LabelField(onNode ? "고른 노드의 방향" : "놓을 방향", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawDirectionButtons(30f, 54f);
            }
        }

        /// <summary>
        /// 방향 버튼이 눌렸을 때 방향을 적용한다. 노드를 고른 상태면 그 노드의 방향을 바꾸고 확인 씬 그림을 다시 맞추며, 아니면 새 노드의 처음 방향을 정한다.
        /// direction을 사용하며, 고른 노드의 방향이나 _applier의 놓을 방향을 바꾼다.
        /// </summary>
        private void ChooseDirection(RingFlyDirection direction)
        {
            int node = SelectedNodeIndex();
            if (node < 0)
            {
                _applier.PlaceDirection = direction;
                return;
            }
            RingMazeEditOps.SetDirection(_so, node, direction);
            RefreshReport(_stage.Layout, false);
            Repaint();
        }

        /// <summary>
        /// 고른 칸에 있는 노드의 번호를 찾는다.
        /// _stage, _selRing, _selScreen을 사용하며, 노드 번호를 반환한다. 고른 칸이 없거나 노드가 없으면 -1이다.
        /// </summary>
        private int SelectedNodeIndex()
        {
            if (_stage == null || _selRing < 0) return -1;
            return RingMazeEditRules.FindNode(_stage.Layout, _selRing, _selScreen);
        }

        /// <summary>
        /// 놓을 방향 버튼 네 개를 한 줄로 그린다. 노드를 고른 상태면 그 노드의 방향을 바꾸고, 아니면 새 노드의 처음 방향을 정한다.
        /// 버튼 높이 height와 너비 width를 사용하며, 고른 노드의 방향이나 _applier의 놓을 방향을 바꾼다.
        /// </summary>
        private void DrawDirectionButtons(float height, float width)
        {
            int node = SelectedNodeIndex();
            RingFlyDirection shown = node >= 0 ? _stage.Layout.Node(node).Direction : _applier.PlaceDirection;
            foreach (RingFlyDirection d in RingMazeToolApplier.DIRECTION_ORDER)
            {
                bool on = shown == d;
                if (GUILayout.Toggle(on, GUIContent.none, GUI.skin.button, GUILayout.Width(width), GUILayout.Height(height)) && !on) ChooseDirection(d);
                Rect r = GUILayoutUtility.GetLastRect();
                if (Event.current.type != EventType.Repaint) continue;
                Handles.color = Color.white;
                // 칸의 맨 위에서 본 모양이라 위쪽이 바깥, 가운데 점이 동공 쪽이다.
                DrawArrow(r.center, 0f, d, height * 0.3f, 2.5f);
            }
        }

        /// <summary>
        /// 오른쪽 패널을 그린다. 검사 결과, 고른 칸의 벽과 길, 놓기, 노드 설정이 있다.
        /// layout을 사용하며, 버튼을 누르면 에셋을 고친다.
        /// </summary>
        private void DrawPanel(RingMazeLayout layout)
        {
            DrawPreviewLink();
            DrawReport(layout);
            if (_status.Length > 0) EditorGUILayout.HelpBox(_status, MessageType.None);
            DrawDirectionPicker();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("노드 " + layout.NodeCount + "/" + RingMazeEditRules.MAX_NODES + "  워프홀 " + layout.WarpCount + "쌍");
            EditorGUILayout.HelpBox("시작 회전을 적용한 시작 상태 모습이다. 파랑은 회전 노드, 초록은 고정 노드, 보라는 워프홀이고, 화살표는 날아갈 방향이다. 노란 선이 벽이다. *는 한 번 떠나면 사라지는 노드, S는 시작 노드다.", MessageType.None);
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
            DrawPlaceSection(layout);
            DrawNodeSection(layout);
            DrawWarpSection(layout);
        }

        /// <summary>
        /// 확인 씬과 이어졌는지 알려 준다. 이어지지 않았으면 이유와 확인 씬 열기 버튼을 보여 준다.
        /// _maze, _stage를 사용하며, 버튼을 누르면 확인 씬을 연다.
        /// </summary>
        private void DrawPreviewLink()
        {
            if (RingMazeSceneLink.IsPreviewScene(_maze))
            {
                int index = RingMazeSceneLink.IndexOf(_maze, _stage);
                EditorGUILayout.HelpBox("확인 씬과 이어짐 (목록 " + index + "번). 고치면 씬 그림이 바로 바뀐다.", MessageType.None);
                return;
            }
            EditorGUILayout.HelpBox("확인 씬이 열려 있지 않아 씬 그림은 바뀌지 않는다.", MessageType.Warning);
            if (GUILayout.Button("확인 씬 열기")) OpenPreview();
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
            if (_maze != null) _maze.RequestPreviewRefresh();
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
        /// layout을 사용하며, 눌리면 노드를 놓거나 워프홀 구멍을 정한다.
        /// </summary>
        private void DrawPlaceSection(RingMazeLayout layout)
        {
            EditorGUILayout.LabelField("이 칸에 놓기", EditorStyles.boldLabel);
            if (_applier.WarpPending)
            {
                EditorGUILayout.HelpBox("워프홀 첫 구멍: " + _applier.WarpRing + "층 / 화면 " + _applier.WarpScreen + "칸. 짝 구멍 칸을 고른다.", MessageType.Info);
                bool same = _selRing == _applier.WarpRing && _selScreen == _applier.WarpScreen;
                bool can = RingMazeEditRules.CanPlaceWarp(layout, _selRing, _selScreen, out string reason) && !same;
                DrawPlaceButton("여기에 짝 구멍 놓기", can, same ? "첫 구멍과 같은 칸이다." : reason, () => PlaceWith(layout, RingMazeTool.Warp));
                if (GUILayout.Button("워프홀 놓기 취소")) _applier.CancelWarp();
                return;
            }
            DrawPlaceButton("회전 노드", RingMazeEditRules.CanPlaceRotating(layout, _selRing, _selScreen, out string r1), r1, () => PlaceWith(layout, RingMazeTool.RotatingNode));
            DrawPlaceButton("고정 노드", RingMazeEditRules.CanPlaceFixed(layout, _selRing, _selScreen, out string r2), r2, () => PlaceWith(layout, RingMazeTool.FixedNode));
            DrawPlaceButton("워프홀 (첫 구멍)", RingMazeEditRules.CanPlaceWarp(layout, _selRing, _selScreen, out string r3), r3, () => PlaceWith(layout, RingMazeTool.Warp));
        }

        /// <summary>
        /// 패널 버튼으로 고른 칸에 도구를 적용한다.
        /// layout, tool을 사용하며, 에셋을 고치고 알림 글을 바꾼다.
        /// </summary>
        private void PlaceWith(RingMazeLayout layout, RingMazeTool tool)
        {
            _status = _applier.Apply(_so, layout, tool, _selRing, _selScreen, true);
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
        /// 고른 칸에 워프홀 구멍이 있으면 쌍 지우기 버튼을 그린다.
        /// layout을 사용하며, 누르면 그 워프홀 쌍을 지운다.
        /// </summary>
        private void DrawWarpSection(RingMazeLayout layout)
        {
            if (_applier.WarpPending) return;
            int warp = RingMazeEditRules.FindWarp(layout, _selRing, _selScreen, out _);
            if (warp < 0) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("워프홀 " + warp, EditorStyles.boldLabel);
            if (GUILayout.Button("워프홀 쌍 지우기")) RingMazeEditOps.RemoveWarp(_so, warp);
        }

        /// <summary>
        /// 도구 줄을 그린다. 선택, 벽, 안쪽 길, 회전 노드, 고정 노드, 워프홀, 지우기 버튼 중 하나를 고른다.
        /// _tool을 바꾸며, 도구를 바꾸면 워프홀 첫 구멍 상태를 취소한다.
        /// </summary>
        private void DrawToolBar()
        {
            GUILayout.BeginArea(new Rect(4f, TOP_BAR_HEIGHT + 2f, position.width - 8f, TOOL_BAR_HEIGHT - 2f));
            EditorGUI.BeginChangeCheck();
            _tool = (RingMazeTool)GUILayout.Toolbar((int)_tool, TOOL_LABELS, GUILayout.Height(26f));
            if (EditorGUI.EndChangeCheck())
            {
                _applier.CancelWarp();
                _status = TOOL_HINTS[(int)_tool];
            }
            GUILayout.EndArea();
        }

        /// <summary>
        /// 왼쪽 칸을 그린다. 씬의 스테이지 목록(고르기, 순서, 빼기, 더하기)과 새 스테이지 만들기가 있다.
        /// rect를 사용하며, 목록을 고치거나 새 스테이지를 만든다.
        /// </summary>
        private void DrawLeft(Rect rect)
        {
            GUILayout.BeginArea(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f));
            _leftScroll = GUILayout.BeginScrollView(_leftScroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            EditorGUIUtility.labelWidth = 50f;
            EditorGUILayout.LabelField("씬 스테이지 목록", EditorStyles.boldLabel);
            if (_maze == null)
            {
                EditorGUILayout.HelpBox("열린 씬에 링 미로가 없다. 위의 '확인 씬 열기'를 누른다.", MessageType.None);
            }
            else
            {
                EditorGUILayout.LabelField(_maze.gameObject.scene.name, EditorStyles.miniLabel);
                DrawStageList();
            }

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("새 스테이지", EditorStyles.boldLabel);
            _newName = EditorGUILayout.TextField(_newName);
            _newRings = EditorGUILayout.IntSlider("층 수", _newRings, 1, 8);
            _newSectors = EditorGUILayout.IntSlider("칸 수", _newSectors, 4, 24);
            if (GUILayout.Button("빈 스테이지 만들기")) CreateStage();
            EditorGUILayout.LabelField("만든 뒤에는 층과 칸 수를 바꾸지 않는다.", EditorStyles.wordWrappedMiniLabel);
            EditorGUIUtility.labelWidth = 0f;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>
        /// 링 미로의 스테이지 목록을 줄마다 그린다. 이름 버튼으로 고치는 스테이지를 고르고, 위, 아래, 빼기 버튼이 있다.
        /// _maze를 사용하며, 씬의 목록을 바꾸거나 고치는 스테이지를 바꾼다.
        /// </summary>
        private void DrawStageList()
        {
            RingMazeStage[] stages = RingMazeSceneLink.GetStages(_maze);
            for (int i = 0; i < stages.Length; i++)
            {
                RingMazeStage item = stages[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(item == null))
                    {
                        bool current = item != null && item == _stage;
                        string label = i + " " + (item != null ? item.name : "(비어 있음)");
                        if (GUILayout.Toggle(current, label, GUI.skin.button) && !current) SetStage(item);
                    }
                    if (GUILayout.Button("▲", GUILayout.Width(22f))) { RingMazeSceneLink.MoveStage(_maze, i, -1); GUIUtility.ExitGUI(); }
                    if (GUILayout.Button("▼", GUILayout.Width(22f))) { RingMazeSceneLink.MoveStage(_maze, i, 1); GUIUtility.ExitGUI(); }
                    if (GUILayout.Button("✕", GUILayout.Width(22f))) { RingMazeSceneLink.RemoveStage(_maze, i); GUIUtility.ExitGUI(); }
                }
            }
            bool listed = _stage != null && System.Array.IndexOf(stages, _stage) >= 0;
            using (new EditorGUI.DisabledScope(_stage == null || listed))
            {
                if (GUILayout.Button("+ 지금 스테이지 추가")) RingMazeSceneLink.AddStage(_maze, _stage);
            }
        }

        /// <summary>
        /// 확인 씬에서 고치는 스테이지를 미리보기로 보여 준다. 목록에 없으면 목록 끝에 넣고 그 번호를 시작 스테이지로 맞춘다.
        /// _maze, _stage를 사용하며, 확인 씬일 때만 씬의 목록과 시작 스테이지를 바꾼다.
        /// </summary>
        private void SyncPreview()
        {
            if (_maze == null || _stage == null || !RingMazeSceneLink.IsPreviewScene(_maze)) return;
            int index = RingMazeSceneLink.IndexOf(_maze, _stage);
            if (index < 0) index = RingMazeSceneLink.AddStage(_maze, _stage);
            RingMazeSceneLink.ShowStage(_maze, index);
        }

        /// <summary>
        /// 확인 씬을 연다. 고치는 스테이지가 없으면 씬 목록의 첫 스테이지를 고치는 스테이지로 삼는다.
        /// 씬이 없거나 저장 확인을 취소하면 알림 글만 남긴다.
        /// </summary>
        private void OpenPreview()
        {
            RingMaze maze = RingMazeSceneLink.OpenPreviewScene();
            if (maze == null)
            {
                _status = "확인 씬을 열지 못했다: " + RingMazeSceneLink.PREVIEW_SCENE_PATH;
                return;
            }
            _maze = maze;
            if (_stage == null)
            {
                RingMazeStage[] stages = RingMazeSceneLink.GetStages(maze);
                if (stages.Length > 0) SetStage(stages[0]);
            }
            else
            {
                SyncPreview();
            }
            GUIUtility.ExitGUI();
        }

        /// <summary>
        /// 새 빈 스테이지를 만들어 고치는 스테이지로 연다.
        /// _newName, _newRings, _newSectors를 사용하며, 에셋 파일을 만든다. 확인 씬이면 씬 목록에도 넣는다.
        /// </summary>
        private void CreateStage()
        {
            string name = string.IsNullOrWhiteSpace(_newName) ? "RingMazeStageNew" : _newName.Trim();
            RingMazeStage stage = RingMazeStageFactory.Create(name, _newRings, _newSectors);
            SetStage(stage);
            _status = "새 스테이지를 만들었다: " + stage.name;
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
            /// 찾으면 true와 층, 화면 칸, 칸 안 위치 fraction(0은 왼쪽 끝, 1은 오른쪽 끝)을 반환한다. 동공이나 바깥이면 false다.
            /// </summary>
            public bool HitTest(Vector2 mouse, out int ring, out int screen, out float fraction)
            {
                ring = -1;
                screen = -1;
                fraction = 0f;
                Vector2 d = mouse - Center;
                float rho = d.magnitude;
                if (rho > _outer || rho < _pupil) return false;
                ring = Mathf.Clamp(Mathf.FloorToInt((_outer - rho) / _thick), 0, _rings - 1);
                float angle = Mathf.Atan2(d.x, -d.y);
                if (angle < 0f) angle += Mathf.PI * 2f;
                float pos = angle / (Mathf.PI * 2f) * _sectors;
                screen = Mathf.Clamp(Mathf.FloorToInt(pos), 0, _sectors - 1);
                fraction = pos - screen;
                return true;
            }
        }
    }
}
