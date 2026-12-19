using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대사 편집기 가운데의 노드 화면. 장면(대사) → 선택지(주황) → 반응(대사) → 다음 장면 순서로 위에서 아래로 노드를 펼친다.
    /// 2단계 제목 하나가 노드 하나이고, 선택지와 그 반응 묶음, 오프닝 장소 선택지 하나하나는 따로 노드가 된다.
    /// 연결선은 반응 노드(반응이 없으면 선택지 노드) 아래쪽 연결점에서 나가 다음 노드의 위쪽으로 들어가며, 끌어서 장면, 결말, 미로·다음 씬 노드에 놓으면 이동 대상이 바뀐다.
    /// 노드 위치, 확대, 화면 이동, 접기는 개인 설정(DialogueEditorPrefs)에만 저장하고 문서에는 쓰지 않는다.
    /// </summary>
    public class DialogueGraphView
    {
        private const float NODE_WIDTH = 280f;
        private const float CHOICE_WIDTH = 250f;
        // 위에서 아래로 놓을 때의 간격. 같은 층의 선택지 사이, 장면과 선택지 사이, 선택지와 반응 사이, 장면 묶음 사이, 층 사이다.
        private const float CHOICE_GAP = 30f;
        private const float CHOICE_DROP = 40f;
        private const float REPLY_DROP = 28f;
        private const float BLOCK_GAP = 60f;
        private const float ROW_PADDING = 5f;
        private const float HEADER_HEIGHT = 22f;
        private const float PADDING = 6f;
        private const float LINE_HEIGHT = 15f;
        private const float SUMMARY_HEIGHT = 14f;
        private const float PORT_SIZE = 10f;
        private const float MIN_NODE_WIDTH = 160f;
        private const float MIN_NODE_HEIGHT = 40f;
        private const float RESIZE_HANDLE = 12f;
        // 줄 끌기로 볼 최소 거리와, 노드 밖으로 벗어나도 놓을 수 있는 여유
        private const float LINE_DRAG_START = 6f;
        private const float LINE_DROP_MARGIN = 24f;
        private const float ROW_GAP = 36f;
        private const float MIN_ZOOM = 0.25f;
        private const float MAX_ZOOM = 2f;
        private const string MAZE_KEY = "@maze";
        private const string NEXT_KEY = "@next";

        private static readonly Color BACKGROUND = new Color(0.15f, 0.15f, 0.16f);
        private static readonly Color GRID = new Color(1f, 1f, 1f, 0.04f);
        private static readonly Color NODE_BODY = new Color(0.22f, 0.22f, 0.24f);
        private static readonly Color SCENE_HEADER = new Color(0.22f, 0.36f, 0.58f);
        private static readonly Color TRIGGER_HEADER = new Color(0.16f, 0.46f, 0.46f);
        private static readonly Color LINE_HEADER = new Color(0.36f, 0.36f, 0.4f);
        private static readonly Color WAKE_HEADER = new Color(0.58f, 0.44f, 0.16f);
        private static readonly Color ENDING_HEADER = new Color(0.58f, 0.24f, 0.22f);
        private static readonly Color TALK_HEADER = new Color(0.24f, 0.46f, 0.28f);
        private static readonly Color FUSION_HEADER = new Color(0.36f, 0.3f, 0.54f);
        private static readonly Color FLAG_HEADER = new Color(0.2f, 0.44f, 0.52f);
        private static readonly Color UI_HEADER = new Color(0.38f, 0.42f, 0.3f);
        private static readonly Color TERMINAL_HEADER = new Color(0.42f, 0.28f, 0.58f);
        private static readonly Color CHOICE_HEADER = new Color(0.8f, 0.45f, 0.1f);
        private static readonly Color CHOICE_BODY = new Color(0.3f, 0.23f, 0.16f);
        private static readonly Color REPLY_HEADER = new Color(0.27f, 0.33f, 0.45f);
        private static readonly Color ROW_EVEN = new Color(1f, 1f, 1f, 0.035f);
        private static readonly Color ROW_ODD = new Color(0f, 0f, 0f, 0.12f);
        private static readonly Color ROW_LINE = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color CHOICE_LINK = new Color(1f, 1f, 1f, 0.25f);
        private static readonly Color GOTO_EDGE = new Color(0.55f, 0.75f, 1f);
        private static readonly Color ENDING_EDGE = new Color(1f, 0.45f, 0.5f);
        private static readonly Color COMMAND_EDGE = new Color(0.78f, 0.62f, 1f);
        private static readonly Color GUIDE_EDGE = new Color(1f, 0.85f, 0.45f, 0.8f);
        private static readonly Color SELECTED = new Color(1f, 0.8f, 0.25f);
        private static readonly Color DROP_TARGET = new Color(0.35f, 0.92f, 0.58f);
        private static readonly Color LINE_DRAGGED = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color LINE_GHOST = new Color(0.1f, 0.1f, 0.12f, 0.92f);
        private static readonly Color EDGE_HOVER = new Color(1f, 0.92f, 0.45f);
        private static readonly Color MULTI_SELECTED = new Color(0.45f, 0.8f, 1f);
        private static readonly Color MARQUEE_FILL = new Color(0.45f, 0.8f, 1f, 0.12f);
        private static readonly Color ERROR = new Color(1f, 0.25f, 0.22f);
        private static readonly Color ERROR_HEADER = new Color(0.76f, 0.14f, 0.14f);
        private static readonly Color ERROR_TINT = new Color(1f, 0.18f, 0.18f, 0.16f);
        private static readonly Color REPLY_TEXT = new Color(0.72f, 0.72f, 0.74f);
        private static readonly Color SUMMARY_TEXT = new Color(0.6f, 0.75f, 0.9f);
        private static readonly Color TOKEN_TEXT = new Color(1f, 0.82f, 0.4f);

        private enum ItemKind { Text, Info, Reply }

        private enum NodeKind { Top, Choice, Reply, Option, Terminal }

        private enum PortKind { None, Choice, WakeOption, WakeLine }

        private enum EdgeKind
        {
            ChoiceGoto,
            ChoiceEnding,
            WakeOptionGoto,
            WakeOptionImplicit,
            WakeLineGoto,
            WakeLineImplicit,
            WakeAttach,
            SceneChoice,
        }

        private class EditableEdge
        {
            public EdgeKind Kind;
            public Node FromNode;
            public Node ToNode;
            public Vector2 From;
            public Vector2 To;
            public Color Color;
            public string Label = "";
            public bool IsDashed;
            public bool IsFlow;
        }

        private class Item
        {
            public ItemKind Kind;
            public int Entry = -1;
            public string Text = "";
            public string Summary = "";
            // 노드 안에서의 위치. 노드 왼쪽 위가 원점이다.
            public Rect Local;
            // 이 줄이 보여 주는 항목의 문단 번호. 바로 고칠 수 없는 줄(설정 요약 등)은 -1이다.
            public int TextIndex = -1;
        }

        private class Node
        {
            public string Key = "";
            public int Entry = -1;
            public string Title = "";
            public string Tag = "";
            public Color Header;
            public bool Collapsed;
            // 제작자가 모서리를 끌어 크기를 정했는지. 정하지 않았으면 내용에 맞춘다.
            public bool Sized;
            public Rect Rect;
            public NodeKind Kind = NodeKind.Top;
            // 선택지 노드는 장면 노드의 키, 반응 노드는 선택지 노드의 키다. 그 밖에는 빈 값이다.
            public string Parent = "";
            // 선택지·반응 노드가 나타내는 선택지 위치
            public int Choice = -1;
            // 오프닝 장소 선택 노드가 나타내는 문단 번호
            public int OptionIndex = -1;
            // 이동 연결선이 나가는 포트의 종류
            public PortKind Port = PortKind.None;
            public readonly List<Item> Items = new List<Item>();

            public bool HasPort => Port != PortKind.None;
            public bool Collapsible => Kind == NodeKind.Top || Kind == NodeKind.Reply;
        }

        private readonly List<Node> _nodes = new List<Node>();
        private readonly List<EditableEdge> _edges = new List<EditableEdge>();
        private DialogueSourceDocument _doc;
        private DialogueEditorPrefs.DocState _state;
        private GUIStyle _measure;
        private GUIStyle _text;
        private GUIStyle _small;
        private GUIStyle _title;
        private float _styleZoom = -1f;
        private int _control;

        // 여러 노드를 함께 옮길 때 끌기를 시작한 마우스 위치(노드 좌표)와 각 노드의 처음 위치
        private bool _dragging;
        private Vector2 _dragFrom;
        private readonly Dictionary<string, Vector2> _dragStarts = new Dictionary<string, Vector2>();
        // 순서를 바꾸려고 끄는 대사 줄의 노드 키와 노드 안에서의 순서. 끄는 중이 아니면 키가 빈 값이다.
        private string _lineKey = "";
        private int _lineFrom;
        private bool _lineMoved;
        private Vector2 _lineStartMouse;
        private Vector2 _lineMouse;
        private Node _resizeNode;
        private Vector2 _resizeFrom;
        private Vector2 _resizeStartSize;
        private bool _marquee;
        private bool _marqueeAdd;
        private Vector2 _marqueeFrom;
        private Vector2 _marqueeTo;
        private bool _panning;
        private bool _spaceHeld;
        // 연결 끌기 상태. 포트에서 시작하거나 기존 화살표를 직접 잡아 시작한다.
        private PortKind _linkPort = PortKind.None;
        private int _linkEntry = -1;
        private int _linkOptionIndex = -1;
        private string _linkFromKey = "";
        private EdgeKind? _linkExistingEdge;
        private string _linkOriginalTargetKey = "";
        private Vector2 _linkStartMouse;
        private int _hoveredEdge = -1;
        // 노드 위에서 바로 고치는 중인 항목, 문단 번호, 고치는 글. 고치는 중이 아니면 항목이 -1이다.
        private const string INLINE_CONTROL = "DialogueGraphInline";
        private int _inlineEntry = -1;
        private int _inlineIndex;
        private string _inlineValue = "";
        private bool _inlineFocus;
        private GUIStyle _inlineStyle;
        private Vector2 _linkMouse;
        private Rect _view;

        public int Selected { get; set; } = -1;
        /// <summary>범위 선택이나 Shift 클릭으로 고른 노드 키. 이 노드들은 함께 옮겨진다.</summary>
        public HashSet<string> SelectedNodes { get; } = new HashSet<string>();
        public HashSet<int> ErrorEntries { get; } = new HashSet<int>();

        /// <summary>항목을 고칠 때 부른다. 이름과 문서를 바꾸는 동작을 넘기면 창이 되돌리기 기록을 남기고 실행한다.</summary>
        public Action<string, Action<DialogueSourceDocument>> Edit { get; set; }
        /// <summary>항목을 지우라고 할 때 부른다. 창이 끊길 연결을 확인한다.</summary>
        public Action<int> DeleteRequested { get; set; }

        /// <summary>
        /// 노드 화면을 그리고 입력을 처리한다.
        /// rect, doc, state(개인 화면 상태), editable을 사용하며, 선택과 노드 위치, 확대, 화면 이동을 바꾸고 고칠 때는 Edit를 부른다.
        /// </summary>
        public void Draw(Rect rect, DialogueSourceDocument doc, DialogueEditorPrefs.DocState state, bool editable)
        {
            _doc = doc;
            // 다른 문서로 바뀌면 고른 노드 묶음을 푼다.
            if (_state != state) SelectedNodes.Clear();
            _state = state;
            _view = rect;
            EnsureStyles();
            Build();
            CollectEdges();

            _control = GUIUtility.GetControlID(FocusType.Keyboard);
            Event e = Event.current;
            Vector2 windowMouse = e.mousePosition;
            e.mousePosition = windowMouse - rect.position;
            int entries = doc.Entries.Count;
            HandleInput(e, rect, editable);
            e.mousePosition = windowMouse;
            if (doc.Entries.Count != entries)
            {
                // 방금 지우거나 더한 항목을 앞의 노드로 그리지 않게 다시 만든다.
                Build();
                CollectEdges();
            }
            if (_styleZoom != _state.Zoom) EnsureStyles();

            EditorGUI.DrawRect(rect, BACKGROUND);
            GUI.BeginClip(rect);
            if (_lineKey.Length > 0 && _lineMoved) EditorGUIUtility.AddCursorRect(new Rect(Vector2.zero, rect.size), MouseCursor.ResizeVertical);
            else if (_spaceHeld || _panning) EditorGUIUtility.AddCursorRect(new Rect(Vector2.zero, rect.size), MouseCursor.Pan);
            else if (_hoveredEdge >= 0 || _linkPort != PortKind.None) EditorGUIUtility.AddCursorRect(new Rect(Vector2.zero, rect.size), MouseCursor.Link);
            DrawGrid(rect.size);
            DrawEdges();
            foreach (Node n in _nodes) DrawNode(n);
            if (_linkPort != PortKind.None) DrawLinkDrag();
            if (_lineKey.Length > 0 && _lineMoved) DrawLineDrag();
            if (_marquee) DrawMarquee();
            if (_inlineEntry >= 0) DrawInline();
            GUI.Label(new Rect(rect.width - 64f, rect.height - 20f, 60f, 18f), $"{Mathf.RoundToInt(_state.Zoom * 100f)}%", EditorStyles.miniLabel);
            GUI.EndClip();
        }

        /// <summary>노드 화면이 키보드 입력을 받는지. 이때는 입력 중인 글 칸이 없다</summary>
        public bool HasFocus => GUIUtility.keyboardControl == _control;

        /// <summary>
        /// 누르고 있던 키 상태를 푼다. 창이 포커스를 잃으면 키를 뗀 신호가 오지 않으므로 창이 부른다.
        /// 입력값은 없으며, Space 누름 상태를 끈다.
        /// </summary>
        public void ReleaseKeys() => _spaceHeld = false;

        /// <summary>
        /// 노드 위에서 고치던 글이 있으면 확정한다. 창이 저장이나 반영 전에 부른다.
        /// 입력값은 없으며, 고친 글이 있으면 Edit를 부른다.
        /// </summary>
        public void CommitInlineEdit()
        {
            if (_inlineEntry >= 0 && _doc != null) CommitInline();
        }

        /// <summary>
        /// 모든 노드가 화면에 들어오도록 확대와 화면 이동을 맞춘다.
        /// 입력값은 없으며, 마지막으로 그린 화면 크기를 사용해 개인 화면 상태를 바꾼다.
        /// </summary>
        public void FrameAll()
        {
            if (_nodes.Count == 0 || _state == null) return;
            Rect bounds = _nodes[0].Rect;
            foreach (Node n in _nodes) bounds = Union(bounds, n.Rect);
            float zoom = Mathf.Clamp(Mathf.Min((_view.width - 40f) / bounds.width, (_view.height - 40f) / bounds.height), MIN_ZOOM, 1f);
            _state.Zoom = zoom;
            _state.Pan = new Vector2(20f, 20f) - bounds.position * zoom;
            DialogueEditorPrefs.Instance.Save();
        }

        /// <summary>
        /// 항목이 보이도록 화면을 옮긴다.
        /// entry(항목 위치)를 사용하며, 그 노드가 화면 가운데 오도록 개인 화면 상태를 바꾼다.
        /// </summary>
        public void Reveal(int entry)
        {
            if (_doc == null || _state == null || entry < 0 || entry >= _doc.Entries.Count) return;
            Node n = NodeContaining(entry) ?? NodeOfEntry(_doc.OwnerOf(entry));
            if (n == null) return;
            _state.Pan = _view.size * 0.5f - n.Rect.center * _state.Zoom;
        }

        /// <summary>
        /// 2단계 항목의 노드 키를 만든다. 같은 종류와 ID가 여러 번 나오면 몇 번째인지 붙인다.
        /// doc과 index를 사용하며, 노드 키를 반환한다.
        /// </summary>
        public static string KeyOf(DialogueSourceDocument doc, int index)
        {
            DialogueSourceEntry e = doc.Entries[index];
            int n = 0;
            for (int i = 0; i < index; i++) if (doc.Entries[i].Section == e.Section && doc.Entries[i].Id == e.Id) n++;
            return $"{e.Section}:{e.Id}#{n}";
        }

        /// <summary>
        /// 노드의 저장 위치를 바꾼다. 새로 만든 노드를 마우스 위치에 둘 때 쓴다.
        /// key와 position(노드 좌표)을 사용하며, 개인 설정을 바꾼다.
        /// </summary>
        public void Place(string key, Vector2 position)
        {
            DialogueEditorPrefs.NodeState s = DialogueEditorPrefs.Instance.NodeOf(_state, key, true);
            s.Position = position;
            s.HasPosition = true;
            DialogueEditorPrefs.Instance.Save();
        }

        // ---------------------------------------------------------------- 배치

        /// <summary>
        /// 문서에서 노드와 줄을 만들고 위치를 정한다. 저장한 위치가 없는 노드는 자동 배치한다.
        /// 입력값은 없으며, _nodes를 다시 만든다.
        /// </summary>
        private void Build()
        {
            _nodes.Clear();
            for (int i = 0; i < _doc.Entries.Count; i++)
            {
                string section = _doc.Entries[i].Section;
                if (!DialogueSourceDocument.IsTopSection(section)) continue;
                if (section == DialogueSourceDocument.SECTION_WAKE_CHOICE) { BuildOptionNodes(i); continue; }
                Node node = BuildNode(i);
                _nodes.Add(node);
                if (section != DialogueSourceDocument.SECTION_SCENE) continue;
                List<int> choices = _doc.ChoicesOf(i);
                for (int k = 0; k < choices.Count; k++)
                {
                    Node choice = BuildChoiceNode(node, choices[k], k);
                    _nodes.Add(choice);
                    if (!choice.HasPort) _nodes.Add(BuildReplyNode(choice));
                }
            }
            bool maze = false, next = false;
            foreach (DialogueSourceEntry e in _doc.Entries)
            {
                if (e.Section != DialogueSourceDocument.SECTION_CHOICE) continue;
                maze |= e.Get("goto") == DialogueSourceEdits.MAZE_GOTO;
                next |= e.Get("goto") == DialogueSourceEdits.NEXT_SCENE_GOTO;
            }
            if (maze) _nodes.Add(TerminalNode(MAZE_KEY, "미로로 들어감 (@maze)"));
            if (next) _nodes.Add(TerminalNode(NEXT_KEY, "다음 씬 (@next)"));
            AutoLayout();
        }

        /// <summary>
        /// 새 노드를 만들고 개인 설정의 접기와 크기를 읽는다.
        /// kind, key, entry, title, header, width(기본 너비)를 사용하며, 크기가 정해지지 않은 노드를 반환한다.
        /// </summary>
        private Node NewNode(NodeKind kind, string key, int entry, string title, Color header, float width)
        {
            var n = new Node { Kind = kind, Key = key, Entry = entry, Title = title, Header = header };
            DialogueEditorPrefs.NodeState saved = DialogueEditorPrefs.Instance.NodeOf(_state, key, false);
            n.Collapsed = n.Collapsible && saved != null && saved.Collapsed;
            n.Sized = saved != null && saved.HasSize;
            n.Rect = new Rect(0f, 0f, n.Sized ? Mathf.Max(MIN_NODE_WIDTH, saved.Size.x) : width, 0f);
            return n;
        }

        /// <summary>
        /// 줄을 다 넣은 노드의 높이를 정한다. 크기를 정한 노드는 그 높이를, 아니면 내용 높이를 쓴다. 접은 노드는 언제나 내용 높이다.
        /// n과 y(내용 끝)를 사용하며, n.Rect.height를 바꾼다.
        /// </summary>
        private void FinishHeight(Node n, float y)
        {
            DialogueEditorPrefs.NodeState saved = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, false);
            n.Rect.height = n.Sized && !n.Collapsed ? Mathf.Max(MIN_NODE_HEIGHT, saved.Size.y) : y + PADDING;
        }

        /// <summary>
        /// 2단계 항목 하나로 노드를 만든다. 장면은 상황 글만, 독백·결말·필드 대사는 문단마다 한 줄을 넣는다.
        /// index를 사용하며, 줄과 크기가 정해진 노드를 반환한다.
        /// </summary>
        private Node BuildNode(int index)
        {
            DialogueSourceEntry e = _doc.Entries[index];
            Node n = NewNode(NodeKind.Top, KeyOf(_doc, index), index, $"{e.Section} {e.Id}", HeaderColor(e), NODE_WIDTH);
            if (e.Section == DialogueSourceDocument.SECTION_SCENE)
            {
                string trigger = e.Get("trigger");
                if (trigger.Length > 0) n.Tag = "계기 " + trigger;
                else if (IsRoot(index)) n.Tag = "시작";
            }
            else if (e.Section == DialogueSourceDocument.SECTION_LINE)
            {
                n.Tag = MomentOf(e.Id);
                if (DialogueSourceDocument.IsWakeId(e.Id)) n.Port = PortKind.WakeLine;
            }
            else if (e.Section == DialogueSourceDocument.SECTION_TALK) n.Tag = e.Get("actor").Length > 0 ? "필드 대사 " + e.Get("actor") : "필드 대사";
            else if (e.Section == DialogueSourceDocument.SECTION_FUSION) n.Tag = "조합";
            else if (e.Section == DialogueSourceDocument.SECTION_FLAG) n.Tag = e.Get("title").Length > 0 ? e.Get("title") : e.Get("source");
            else if (e.Section == DialogueSourceDocument.SECTION_UI) n.Tag = "UI";

            float y = HEADER_HEIGHT;
            string settings = SettingsSummary(e);
            if (!n.Collapsed && settings.Length > 0) y = AddItem(n, ItemKind.Info, index, settings, "", y);
            if (e.Section == DialogueSourceDocument.SECTION_SCENE)
            {
                if (n.Collapsed) y = AddItem(n, ItemKind.Info, index, $"{Mathf.Max(1, e.Texts.Count)}줄", "", y);
                else
                {
                    for (int t = 0; t < e.Texts.Count; t++) y = AddItem(n, ItemKind.Text, index, e.Texts[t], "", y, t);
                    if (e.Texts.Count == 0) y = AddItem(n, ItemKind.Text, index, "", "", y, 0);
                }
                if (_doc.ChoicesOf(index).Count == 0) y = AddItem(n, ItemKind.Info, index, e.Get("trigger").Length > 0 ? "선택지 없음: 한마디 장면" : "선택지 없음", "", y);
            }
            else if (n.Collapsed) y = AddItem(n, ItemKind.Info, index, $"{e.Texts.Count}줄", "", y);
            else
            {
                for (int t = 0; t < e.Texts.Count; t++) y = AddItem(n, ItemKind.Text, index, e.Texts[t], "", y, t);
                if (e.Texts.Count == 0)
                {
                    string empty = e.Section == DialogueSourceDocument.SECTION_FUSION ? "(심정 없음)"
                        : e.Section == DialogueSourceDocument.SECTION_FLAG ? "(설명 없음)"
                        : "(대사 없음)";
                    y = AddItem(n, ItemKind.Info, index, empty, "", y);
                }
            }
            FinishHeight(n, y);
            return n;
        }

        /// <summary>
        /// 선택지 하나로 주황 노드를 만든다. 머리에는 번호와 열리는 조건, 본문에는 선택지 글과 이동 대상·수치 요약이 들어간다.
        /// scene(장면 노드), choice(선택지 위치), k(장면 안 순서)를 사용하며, 줄과 크기가 정해진 노드를 반환한다.
        /// </summary>
        private Node BuildChoiceNode(Node scene, int choice, int k)
        {
            DialogueSourceEntry c = _doc.Entries[choice];
            Node n = NewNode(NodeKind.Choice, scene.Key + "/choice" + k, choice, $"선택지 {k + 1}", CHOICE_HEADER, CHOICE_WIDTH);
            n.Parent = scene.Key;
            n.Choice = choice;
            n.Port = _doc.RepliesOf(choice).Count == 0 ? PortKind.Choice : PortKind.None;
            string need = c.Get("need");
            n.Tag = need.Length > 0 ? "조건 " + need : "";
            float y = AddItem(n, ItemKind.Text, choice, c.Text, ChoiceSummary(c), HEADER_HEIGHT, 0);
            FinishHeight(n, y);
            return n;
        }

        /// <summary>
        /// 선택지를 고른 뒤의 반응 줄 묶음으로 대사 노드를 만든다. 이동 연결선은 이 노드에서 나간다.
        /// choice(선택지 노드)를 사용하며, 줄과 크기가 정해진 노드를 반환한다.
        /// </summary>
        private Node BuildReplyNode(Node choice)
        {
            List<int> replies = _doc.RepliesOf(choice.Choice);
            Node n = NewNode(NodeKind.Reply, choice.Key + "/reply", replies[0], "반응", REPLY_HEADER, NODE_WIDTH);
            n.Parent = choice.Key;
            n.Choice = choice.Choice;
            n.Port = PortKind.Choice;
            float y = HEADER_HEIGHT;
            if (n.Collapsed) y = AddItem(n, ItemKind.Info, replies[0], $"반응 {replies.Count}줄", "", y);
            else
                foreach (int r in replies)
                {
                    DialogueSourceEntry reply = _doc.Entries[r];
                    string prefix = reply.Get("speaker") == DialogueScript.PlayerSpeaker ? "(생각) " : "";
                    y = AddItem(n, ItemKind.Reply, r, prefix + reply.Text, "", y, 0);
                }
            FinishHeight(n, y);
            return n;
        }

        /// <summary>
        /// 오프닝 장소 선택(wake_choice)의 선택지마다 주황 노드를 만든다.
        /// 연속된 wake_choice 항목은 번호를 이어 붙인다.
        /// index(wake_choice 항목 위치)를 사용하며, 만든 노드를 _nodes에 더한다.
        /// </summary>
        private void BuildOptionNodes(int index)
        {
            DialogueSourceEntry e = _doc.Entries[index];
            string key = KeyOf(_doc, index);
            int numberBase = 0;
            for (int p = index - 1; p >= 0; p--)
            {
                DialogueSourceEntry prev = _doc.Entries[p];
                if (prev.Section != DialogueSourceDocument.SECTION_WAKE_CHOICE || prev.Id != e.Id) break;
                numberBase += prev.Texts.Count;
            }
            string go = e.Get("goto");
            for (int t = 0; t < e.Texts.Count; t++)
            {
                Node n = NewNode(NodeKind.Option, key + "/option" + t, index, $"장소 선택 {numberBase + t + 1}", CHOICE_HEADER, CHOICE_WIDTH);
                n.OptionIndex = t;
                n.Port = PortKind.WakeOption;
                string summary = t == 0 && go.Length > 0 ? (go == DialogueSourceEdits.END_GOTO ? "→ 끊김" : "→ " + go) : "";
                float y = AddItem(n, ItemKind.Text, index, e.Texts[t], summary, HEADER_HEIGHT, t);
                FinishHeight(n, y);
                _nodes.Add(n);
            }
        }

        /// <summary>
        /// 미로나 다음 씬처럼 문서 항목이 아닌 이동 대상 노드를 만든다.
        /// key와 title을 사용하며, 새 노드를 반환한다.
        /// </summary>
        private Node TerminalNode(string key, string title)
        {
            var n = new Node { Kind = NodeKind.Terminal, Key = key, Title = title, Header = TERMINAL_HEADER };
            n.Rect = new Rect(0f, 0f, NODE_WIDTH * 0.7f, HEADER_HEIGHT + PADDING);
            return n;
        }

        /// <summary>
        /// 노드에 줄 하나를 더한다. 줄 높이는 노드 너비로 줄바꿈해 잰 글 높이에 위아래 여백을 더한 값이다.
        /// n, kind, entry, text, summary, y, textIndex(바로 고칠 문단 번호, 고칠 수 없으면 -1)를 사용하며, 다음 줄이 시작할 y를 반환한다.
        /// </summary>
        private float AddItem(Node n, ItemKind kind, int entry, string text, string summary, float y, int textIndex = -1)
        {
            float width = n.Rect.width;
            // 확대한 글꼴은 줄바꿈 자리가 조금 달라질 수 있어 조금 좁은 너비로 잰다.
            float h = Mathf.Max(_measure.CalcHeight(new GUIContent(text), width - PADDING * 2f - 4f), LINE_HEIGHT) + ROW_PADDING * 2f;
            if (summary.Length > 0) h += SUMMARY_HEIGHT;
            n.Items.Add(new Item { Kind = kind, Entry = entry, Text = text, Summary = summary, TextIndex = textIndex, Local = new Rect(0f, y, width, h) });
            return y + h;
        }

        /// <summary>
        /// 저장한 위치가 없는 노드를 게임에서 나오는 순서(PlayOrder)대로 위에서 아래로, 가운데 맞춰 한 줄로 배치한다.
        /// 장소 선택지는 한 줄에 가로로 펼치고, 장면 아래에는 선택지를 가로로, 선택지 아래에는 반응을 놓는다.
        /// 선택지와 반응은 앞 노드의 실제 위치에 맞추므로, 장면을 옮기면 위치를 정하지 않은 노드가 따라간다.
        /// 입력값은 없으며, 노드의 Rect 위치를 정한다.
        /// </summary>
        private void AutoLayout()
        {
            List<Node> order = PlayOrder();
            float y = 0f;
            for (int k = 0; k < order.Count; k++)
            {
                Node n = order[k];
                if (n.Kind == NodeKind.Option)
                {
                    // 연속된 같은 장소 선택 묶음의 선택지는 한 줄에 가로로 놓는다.
                    int end = k;
                    float width = 0f, height = 0f;
                    string optionId = _doc.Entries[n.Entry].Id;
                    while (end < order.Count && order[end].Kind == NodeKind.Option && _doc.Entries[order[end].Entry].Id == optionId)
                    {
                        width += order[end].Rect.width + CHOICE_GAP;
                        height = Mathf.Max(height, order[end].Rect.height);
                        end++;
                    }
                    float x = -(width - CHOICE_GAP) * 0.5f;
                    for (int j = k; j < end; j++)
                    {
                        order[j].Rect.position = SavedOr(order[j], new Vector2(x, y));
                        x += order[j].Rect.width + CHOICE_GAP;
                    }
                    y += height + ROW_GAP;
                    k = end - 1;
                    continue;
                }
                n.Rect.position = SavedOr(n, new Vector2(-n.Rect.width * 0.5f, y));
                bool scene = n.Kind == NodeKind.Top && _doc.Entries[n.Entry].Section == DialogueSourceDocument.SECTION_SCENE;
                y += (scene ? BlockHeight(n) + BLOCK_GAP : n.Rect.height + ROW_GAP);
            }

            // 미로·다음 씬 노드는 맨 아래에 가로로 놓는다.
            float tx = 0f;
            foreach (Node n in _nodes)
            {
                if (n.Kind != NodeKind.Terminal) continue;
                n.Rect.position = SavedOr(n, new Vector2(tx - n.Rect.width * 0.5f, y));
                tx += n.Rect.width + CHOICE_GAP;
            }

            // 선택지는 장면 아래에 가운데 맞춰 가로로, 반응은 선택지 바로 아래에 놓는다.
            foreach (Node scene in _nodes)
            {
                if (scene.Kind != NodeKind.Top) continue;
                float x = scene.Rect.center.x - ChoiceRowWidth(scene) * 0.5f;
                foreach (Node choice in _nodes)
                {
                    if (choice.Kind != NodeKind.Choice || choice.Parent != scene.Key) continue;
                    Node reply = ChildOf(choice);
                    float width = Mathf.Max(choice.Rect.width, reply != null ? reply.Rect.width : 0f);
                    choice.Rect.position = SavedOr(choice, new Vector2(x + (width - choice.Rect.width) * 0.5f, scene.Rect.yMax + CHOICE_DROP));
                    if (reply != null) reply.Rect.position = SavedOr(reply, new Vector2(choice.Rect.center.x - reply.Rect.width * 0.5f, choice.Rect.yMax + REPLY_DROP));
                    x += width + CHOICE_GAP;
                }
            }
        }

        /// <summary>
        /// 흐름에 놓는 노드(독백·문구, 필드 대사, 장소 선택지, 장면, 결말)를 게임에서 나오는 순서로 모은다.
        /// 같은 단계 안에서는 문서 순서를 따른다. 단계는 StageOf가 정한다.
        /// 입력값은 없으며, 노드 목록을 반환한다.
        /// </summary>
        private List<Node> PlayOrder()
        {
            var list = new List<Node>();
            foreach (Node n in _nodes) if (n.Kind == NodeKind.Top || n.Kind == NodeKind.Option) list.Add(n);
            // List.Sort는 안정 정렬이 아니므로 문서 위치로 순서를 고정한다.
            list.Sort((a, b) =>
            {
                int stage = StageOf(a.Entry).CompareTo(StageOf(b.Entry));
                return stage != 0 ? stage : _nodes.IndexOf(a).CompareTo(_nodes.IndexOf(b));
            });
            return list;
        }

        /// <summary>
        /// 항목이 게임에서 몇 번째 단계에 나오는지 정한다.
        /// 오프닝 독백과 장소 선택, 필드 대사, 만남 문구(@call, @greet, @intro, @gaze, @idle), 장면, 심연 문구(@abyss), 결말, 혼자 남은 독백(@alone) 순서다.
        /// entry를 사용하며, 단계 번호를 반환한다.
        /// </summary>
        private int StageOf(int entry)
        {
            DialogueSourceEntry e = _doc.Entries[entry];
            switch (e.Section)
            {
                case DialogueSourceDocument.SECTION_WAKE_CHOICE: return 0;
                case DialogueSourceDocument.SECTION_TALK: return 1;
                case DialogueSourceDocument.SECTION_SCENE: return 3;
                case DialogueSourceDocument.SECTION_FUSION: return 3;
                case DialogueSourceDocument.SECTION_FLAG: return 2;
                case DialogueSourceDocument.SECTION_UI: return 2;
                case DialogueSourceDocument.SECTION_ENDING: return 5;
            }
            if (DialogueSourceDocument.IsWakeId(e.Id)) return 0;
            switch (e.Id)
            {
                case EndingScript.Wake: return 0;
                case EndingScript.Abyss: return 4;
                case EndingScript.Panic: return 5;
                case EndingScript.Alone: return 6;
                default: return 2;
            }
        }

        /// <summary>
        /// line 문구 ID가 게임에서 나오는 순간을 사람이 읽는 말로 바꾼다.
        /// id를 사용하며, 순간 설명(모르는 ID면 빈 값)을 반환한다.
        /// </summary>
        private static string MomentOf(string id)
        {
            if (DialogueSourceDocument.IsWakeMainId(id)) return "오프닝 독백";
            if (DialogueSourceDocument.IsWakeBranchId(id)) return "독백";
            switch (id)
            {
                case EndingScript.Wake: return "오프닝 독백";
                case EndingScript.Call: return "호출";
                case EndingScript.Greet: return "마주 앉을 때";
                case EndingScript.Intro: return "눈 속에 들어왔을 때";
                case EndingScript.Gaze: return "미로를 처음 볼 때";
                case EndingScript.Idle: return "기다릴 때";
                case EndingScript.Abyss: return "심연에 들어왔을 때";
                case EndingScript.Alone: return "혼자 남았을 때";
                case EndingScript.Panic: return "동요할 때";
                default: return "";
            }
        }

        /// <summary>
        /// 장면 아래에 가로로 놓일 선택지 줄의 전체 너비를 구한다. 선택지마다 선택지와 반응 중 넓은 쪽을 쓴다.
        /// scene을 사용하며, 너비(선택지가 없으면 0)를 반환한다.
        /// </summary>
        private float ChoiceRowWidth(Node scene)
        {
            float w = 0f;
            foreach (Node n in _nodes)
            {
                if (n.Kind != NodeKind.Choice || n.Parent != scene.Key) continue;
                Node reply = ChildOf(n);
                w += Mathf.Max(n.Rect.width, reply != null ? reply.Rect.width : 0f) + CHOICE_GAP;
            }
            return Mathf.Max(0f, w - CHOICE_GAP);
        }

        /// <summary>
        /// 장면 묶음(장면, 선택지 줄, 반응 줄)의 전체 높이를 구한다.
        /// scene을 사용하며, 높이를 반환한다.
        /// </summary>
        private float BlockHeight(Node scene)
        {
            float below = 0f;
            foreach (Node n in _nodes)
            {
                if (n.Kind != NodeKind.Choice || n.Parent != scene.Key) continue;
                Node reply = ChildOf(n);
                below = Mathf.Max(below, CHOICE_DROP + n.Rect.height + (reply != null ? REPLY_DROP + reply.Rect.height : 0f));
            }
            return scene.Rect.height + below;
        }

        /// <summary>
        /// 노드 바로 뒤에 붙는 자식 노드(선택지의 반응 노드)를 찾는다.
        /// n을 사용하며, 자식 노드 또는 null을 반환한다.
        /// </summary>
        private Node ChildOf(Node n)
        {
            foreach (Node m in _nodes) if (m.Parent == n.Key) return m;
            return null;
        }

        /// <summary>
        /// 노드의 저장 위치가 있으면 그 위치를, 없으면 자동 위치를 고른다.
        /// n과 auto를 사용하며, 노드 좌표 위치를 반환한다.
        /// </summary>
        private Vector2 SavedOr(Node n, Vector2 auto)
        {
            DialogueEditorPrefs.NodeState saved = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, false);
            return saved != null && saved.HasPosition ? saved.Position : auto;
        }

        /// <summary>
        /// 장면이 대화의 시작 장면인지 본다. 계기가 없는 첫 장면이 시작 장면이다.
        /// index를 사용하며, 시작 장면이면 true를 반환한다.
        /// </summary>
        private bool IsRoot(int index)
        {
            for (int i = 0; i < _doc.Entries.Count; i++)
            {
                DialogueSourceEntry e = _doc.Entries[i];
                if (e.Section == DialogueSourceDocument.SECTION_SCENE && e.Get("trigger").Length == 0) return i == index;
            }
            return false;
        }

        /// <summary>
        /// 노드 머리 색을 고른다.
        /// e를 사용하며, 종류별 색을 반환한다.
        /// </summary>
        private static Color HeaderColor(DialogueSourceEntry e)
        {
            switch (e.Section)
            {
                case DialogueSourceDocument.SECTION_SCENE: return e.Get("trigger").Length > 0 ? TRIGGER_HEADER : SCENE_HEADER;
                case DialogueSourceDocument.SECTION_WAKE_CHOICE: return WAKE_HEADER;
                case DialogueSourceDocument.SECTION_ENDING: return ENDING_HEADER;
                case DialogueSourceDocument.SECTION_TALK: return TALK_HEADER;
                case DialogueSourceDocument.SECTION_FUSION: return FUSION_HEADER;
                case DialogueSourceDocument.SECTION_FLAG: return FLAG_HEADER;
                case DialogueSourceDocument.SECTION_UI: return UI_HEADER;
                default: return LINE_HEADER;
            }
        }

        /// <summary>
        /// 노드 머리 아래에 보일 설정 요약을 만든다. 메모와 장면의 계기는 빼고 보여 준다.
        /// e를 사용하며, 이름=값을 이은 글을 반환한다.
        /// </summary>
        private static string SettingsSummary(DialogueSourceEntry e)
        {
            var parts = new List<string>();
            foreach (DialogueSourceSetting s in e.Settings)
            {
                if (s.Key == "memo" || s.Key == "trigger") continue;
                parts.Add($"{s.Key}={s.Value}");
            }
            return string.Join("  ", parts);
        }

        /// <summary>
        /// 선택지 글 아래에 보일 이동 대상과 수치 요약을 만든다. 열리는 조건(need)은 노드 머리에 따로 보인다.
        /// c를 사용하며, 요약 글을 반환한다.
        /// </summary>
        private static string ChoiceSummary(DialogueSourceEntry c)
        {
            var parts = new List<string>();
            string go = c.Get("goto"), ending = c.Get("ending");
            if (ending.Length > 0) parts.Add(c.Get("ending_need").Length > 0 ? $"→ 결말 {ending} (조건 {c.Get("ending_need")})" : $"→ 결말 {ending}");
            if (go == DialogueSourceEdits.MAZE_GOTO) parts.Add("→ 미로");
            else if (go == DialogueSourceEdits.NEXT_SCENE_GOTO) parts.Add("→ 다음 씬");
            else if (go.Length > 0) parts.Add("→ " + go);
            if (go.Length == 0 && ending.Length == 0) parts.Add("→ 이 장면에 머묾");
            foreach (string key in new[] { "set", "dilation", "emotion" })
                if (c.Get(key).Length > 0) parts.Add($"{key} {c.Get(key)}");
            return string.Join("  ", parts);
        }

        // ---------------------------------------------------------------- 그리기

        /// <summary>
        /// 확대율에 맞춘 글 모양을 만든다.
        /// 입력값은 없으며, 글 모양 필드를 바꾼다.
        /// </summary>
        private void EnsureStyles()
        {
            float zoom = _state != null ? _state.Zoom : 1f;
            if (_measure == null)
            {
                _measure = new GUIStyle(EditorStyles.label) { wordWrap = true, fontSize = 11, richText = false };
            }
            _styleZoom = zoom;
            int size = Mathf.Max(1, Mathf.RoundToInt(11f * zoom));
            _text = new GUIStyle(_measure) { fontSize = size, clipping = TextClipping.Clip };
            _text.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
            _small = new GUIStyle(_text) { wordWrap = false, fontSize = Mathf.Max(1, Mathf.RoundToInt(10f * zoom)) };
            _small.normal.textColor = SUMMARY_TEXT;
            _title = new GUIStyle(_text) { wordWrap = false, fontStyle = FontStyle.Bold, fontSize = Mathf.Max(1, Mathf.RoundToInt(11f * zoom)) };
            _title.normal.textColor = Color.white;
        }

        /// <summary>
        /// 노드 좌표를 화면 좌표로 바꾼다.
        /// p를 사용하며, 확대와 화면 이동을 적용한 위치를 반환한다.
        /// </summary>
        private Vector2 ToView(Vector2 p) => _state.Pan + p * _state.Zoom;

        /// <summary>
        /// 노드 좌표의 사각형을 화면 좌표로 바꾼다.
        /// r을 사용하며, 화면 사각형을 반환한다.
        /// </summary>
        private Rect ToView(Rect r) => new Rect(ToView(r.position), r.size * _state.Zoom);

        /// <summary>
        /// 화면 좌표를 노드 좌표로 바꾼다.
        /// p를 사용하며, 노드 좌표 위치를 반환한다.
        /// </summary>
        private Vector2 ToGraph(Vector2 p) => (p - _state.Pan) / _state.Zoom;

        /// <summary>
        /// 배경 격자를 그린다.
        /// size(화면 크기)를 사용한다.
        /// </summary>
        private void DrawGrid(Vector2 size)
        {
            float step = 40f * _state.Zoom;
            if (step < 8f) return;
            float ox = _state.Pan.x % step, oy = _state.Pan.y % step;
            for (float x = ox; x < size.x; x += step) EditorGUI.DrawRect(new Rect(x, 0f, 1f, size.y), GRID);
            for (float y = oy; y < size.y; y += step) EditorGUI.DrawRect(new Rect(0f, y, size.x, 1f), GRID);
        }

        /// <summary>
        /// 노드 하나를 그린다. 줄은 노드 안으로 잘라 그리고, 선택한 항목과 오류가 있는 항목은 테두리로 표시한다.
        /// n을 사용한다.
        /// </summary>
        private void DrawNode(Node n)
        {
            Rect r = ToView(n.Rect);
            if (!new Rect(Vector2.zero, _view.size).Overlaps(r)) return;
            Rect body = BodyRect(n);
            bool hasError = HasError(n);
            EditorGUI.DrawRect(r, n.Kind == NodeKind.Choice || n.Kind == NodeKind.Option ? CHOICE_BODY : NODE_BODY);
            if (hasError) EditorGUI.DrawRect(body, ERROR_TINT);
            var header = new Rect(r.x, r.y, r.width, HEADER_HEIGHT * _state.Zoom);
            EditorGUI.DrawRect(header, hasError ? ERROR_HEADER : n.Header);
            float toggle = (n.Collapsible ? 16f : 0f) * _state.Zoom;
            string tag = n.Tag.Length > 0 ? "   [" + n.Tag + "]" : "";
            if (hasError) tag += "   [오류]";
            GUI.Label(new Rect(header.x + 4f, header.y + 2f * _state.Zoom, header.width - 8f - toggle, header.height), n.Title + tag, _title);
            if (n.Collapsible) GUI.Label(CollapseRect(n), n.Collapsed ? "▸" : "▾", _title);

            for (int k = 0; k < n.Items.Count; k++)
            {
                Item item = n.Items[k];
                Rect ir = ToView(new Rect(n.Rect.position + item.Local.position, item.Local.size));
                if (ir.y >= body.yMax) break;
                // 엑셀 표처럼 줄마다 배경을 번갈아 칠하고 아래에 구분선을 긋는다.
                Rect row = Intersect(ir, body);
                EditorGUI.DrawRect(row, k % 2 == 0 ? ROW_EVEN : ROW_ODD);
                if (ir.yMax <= body.yMax) EditorGUI.DrawRect(new Rect(ir.x, ir.yMax - 1f, ir.width, 1f), ROW_LINE);
                float pad = ROW_PADDING * _state.Zoom, inset = PADDING * _state.Zoom;
                ir = new Rect(ir.x + inset, ir.y + pad, ir.width - inset * 2f, ir.height - pad * 2f);
                if (item.Entry == Selected && item.Entry != n.Entry) EditorGUI.DrawRect(Intersect(ir, body), new Color(1f, 0.8f, 0.25f, 0.18f));
                if (ErrorEntries.Contains(item.Entry) && item.Entry != n.Entry) Outline(Intersect(ir, body), ERROR);
                float summaryHeight = item.Summary.Length > 0 ? SUMMARY_HEIGHT * _state.Zoom : 0f;
                var textRect = new Rect(ir.x, ir.y, ir.width, ir.height - summaryHeight);
                GUIStyle style = item.Kind == ItemKind.Info ? _small : _text;
                Color old = style.normal.textColor;
                if (item.Kind == ItemKind.Reply) style.normal.textColor = REPLY_TEXT;
                else if (item.Text.Contains("[choice]")) style.normal.textColor = TOKEN_TEXT;
                ClippedLabel(textRect, body, item.Text, style);
                style.normal.textColor = old;
                if (summaryHeight > 0f) ClippedLabel(new Rect(ir.x + 10f * _state.Zoom, ir.yMax - summaryHeight, ir.width - 10f * _state.Zoom, summaryHeight), body, item.Summary, _small);
            }

            if (n.HasPort) EditorGUI.DrawRect(ToView(PortRect(n)), _linkPort != PortKind.None && n.Key == _linkFromKey ? SELECTED : hasError ? ERROR : GOTO_EDGE);
            if (n.Kind != NodeKind.Terminal) DrawResizeHandle(n);
            bool dropHighlight = _linkPort != PortKind.None && CanDropOn(n) && ToView(n.Rect).Contains(_linkMouse);
            bool selected = n.Entry >= 0 && n.Entry == Selected;
            if (dropHighlight) Outline(r, DROP_TARGET);
            else if (hasError)
            {
                Outline(r, ERROR, 3f);
                if (selected) Outline(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), SELECTED, 1.5f);
            }
            else if (selected) Outline(r, SELECTED);
            else if (SelectedNodes.Contains(n.Key)) Outline(r, MULTI_SELECTED);
        }

        /// <summary>
        /// 노드에 오류가 걸린 항목이 있는지 본다. 반응 노드는 연결된 선택지의 오류도 함께 표시한다.
        /// n을 사용하며, 오류가 있으면 true를 반환한다.
        /// </summary>
        private bool HasError(Node n)
        {
            if (n == null || ErrorEntries.Count == 0) return false;
            if (n.Entry >= 0 && ErrorEntries.Contains(n.Entry)) return true;
            if (n.Choice >= 0 && ErrorEntries.Contains(n.Choice)) return true;
            foreach (Item item in n.Items)
                if (item.Entry >= 0 && ErrorEntries.Contains(item.Entry)) return true;
            return false;
        }

        /// <summary>
        /// 노드에서 머리를 뺀 본문 자리를 구한다. 줄은 이 안에서만 그린다.
        /// n을 사용하며, 화면 사각형을 반환한다.
        /// </summary>
        private Rect BodyRect(Node n)
        {
            Rect r = ToView(n.Rect);
            float header = HEADER_HEIGHT * _state.Zoom;
            return new Rect(r.x, r.y + header, r.width, Mathf.Max(0f, r.height - header));
        }

        /// <summary>
        /// 글을 clip 사각형 안으로 잘라 그린다. 노드 크기를 줄였을 때 글이 노드 밖이나 다음 줄로 넘치지 않게 한다.
        /// r(글 자리), clip, text, style을 사용한다.
        /// </summary>
        private static void ClippedLabel(Rect r, Rect clip, string text, GUIStyle style)
        {
            Rect visible = Intersect(r, clip);
            if (visible.width <= 0f || visible.height <= 0f) return;
            GUI.BeginClip(visible);
            GUI.Label(new Rect(r.x - visible.x, r.y - visible.y, r.width, r.height), text, style);
            GUI.EndClip();
        }

        /// <summary>
        /// 두 사각형이 겹치는 부분을 구한다.
        /// a와 b를 사용하며, 겹친 사각형(없으면 크기 0)을 반환한다.
        /// </summary>
        private static Rect Intersect(Rect a, Rect b)
        {
            float x = Mathf.Max(a.xMin, b.xMin), y = Mathf.Max(a.yMin, b.yMin);
            return new Rect(x, y, Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - x), Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - y));
        }

        /// <summary>
        /// 노드 오른쪽 아래의 크기 조절 손잡이 자리를 구한다.
        /// n을 사용하며, 화면 사각형을 반환한다.
        /// </summary>
        private Rect ResizeRect(Node n)
        {
            Rect r = ToView(n.Rect);
            float s = RESIZE_HANDLE * Mathf.Max(0.75f, _state.Zoom);
            return new Rect(r.xMax - s, r.yMax - s, s, s);
        }

        /// <summary>
        /// 크기 조절 손잡이를 빗금 세모로 그리고 마우스 모양을 바꾼다.
        /// n을 사용한다.
        /// </summary>
        private void DrawResizeHandle(Node n)
        {
            Rect h = ResizeRect(n);
            EditorGUIUtility.AddCursorRect(h, MouseCursor.ResizeUpLeft);
            Color old = Handles.color;
            Handles.color = n.Sized ? SELECTED : new Color(1f, 1f, 1f, 0.35f);
            Handles.DrawAAConvexPolygon(new Vector3(h.xMax, h.y), new Vector3(h.xMax, h.yMax), new Vector3(h.x, h.yMax));
            Handles.color = old;
        }

        /// <summary>
        /// 노드 머리의 접기 단추 자리를 구한다.
        /// n을 사용하며, 화면 사각형을 반환한다.
        /// </summary>
        private Rect CollapseRect(Node n)
        {
            Rect r = ToView(n.Rect);
            float s = 16f * _state.Zoom;
            return new Rect(r.xMax - s - 2f, r.y + 2f * _state.Zoom, s, HEADER_HEIGHT * _state.Zoom);
        }

        /// <summary>
        /// 이동 연결선이 나가는 노드의 연결점 자리를 구한다. 노드 아래쪽 가운데다.
        /// n을 사용하며, 노드 좌표 사각형을 반환한다.
        /// </summary>
        private static Rect PortRect(Node n) => new Rect(n.Rect.center.x - PORT_SIZE, n.Rect.yMax - PORT_SIZE - 1f, PORT_SIZE * 2f, PORT_SIZE);

        /// <summary>
        /// 사각형 테두리를 그린다.
        /// r, color, thickness(두께)를 사용한다.
        /// </summary>
        private static void Outline(Rect r, Color color, float thickness = 2f)
        {
            EditorGUI.DrawRect(new Rect(r.x - thickness, r.y - thickness, r.width + thickness * 2f, thickness), color);
            EditorGUI.DrawRect(new Rect(r.x - thickness, r.yMax, r.width + thickness * 2f, thickness), color);
            EditorGUI.DrawRect(new Rect(r.x - thickness, r.y, thickness, r.height), color);
            EditorGUI.DrawRect(new Rect(r.xMax, r.y, thickness, r.height), color);
        }

        /// <summary>
        /// 편집 가능한 모든 연결선(실선 화살표, 점선 흐름, 독백→장소 선택, 장면→선택지)을 모은다.
        /// 입력 처리보다 먼저 불러야 마우스 호버와 연결선 직접 잡기가 정확히 맞는다.
        /// 입력값은 없으며, _edges를 다시 채운다.
        /// </summary>
        private void CollectEdges()
        {
            _edges.Clear();
            foreach (Node n in _nodes)
            {
                if (n.Kind == NodeKind.Choice && n.Parent.Length > 0)
                {
                    Node scene = NodeOfKey(n.Parent);
                    if (scene != null)
                        _edges.Add(new EditableEdge { Kind = EdgeKind.SceneChoice, FromNode = scene, ToNode = n, From = OutPoint(scene), To = InPoint(n), Color = CHOICE_LINK, IsFlow = true });
                }

                if (!n.HasPort) continue;
                Vector2 from = ToView(PortRect(n).center);
                if (n.Port == PortKind.Choice)
                {
                    DialogueSourceEntry c = _doc.Entries[n.Choice];
                    string go = c.Get("goto"), ending = c.Get("ending");
                    Node target = go == DialogueSourceEdits.MAZE_GOTO ? NodeOfKey(MAZE_KEY)
                        : go == DialogueSourceEdits.NEXT_SCENE_GOTO ? NodeOfKey(NEXT_KEY)
                        : NodeOfEntry(_doc.FindScene(go));
                    if (target != null)
                        _edges.Add(new EditableEdge { Kind = EdgeKind.ChoiceGoto, FromNode = n, ToNode = target, From = from, To = InPoint(target), Color = go.StartsWith("@") ? COMMAND_EDGE : GOTO_EDGE });
                    Node end = NodeOfEntry(_doc.FindTop(DialogueSourceDocument.SECTION_ENDING, ending));
                    if (end != null)
                        _edges.Add(new EditableEdge { Kind = EdgeKind.ChoiceEnding, FromNode = n, ToNode = end, From = from, To = InPoint(end), Color = ENDING_EDGE, Label = c.Get("ending_need").Length > 0 ? "조건 " + c.Get("ending_need") : "" });
                }
                else if (n.Port == PortKind.WakeOption)
                {
                    if (n.OptionIndex != 0) continue;
                    string go = _doc.Entries[n.Entry].Get("goto");
                    if (go.Length > 0 && go != DialogueSourceEdits.END_GOTO)
                    {
                        Node target = FindWakeOrSceneTarget(go);
                        if (target != null)
                            _edges.Add(new EditableEdge { Kind = EdgeKind.WakeOptionGoto, FromNode = n, ToNode = target, From = from, To = InPoint(target), Color = GOTO_EDGE });
                    }
                }
                else if (n.Port == PortKind.WakeLine)
                {
                    string go = _doc.Entries[n.Entry].Get("goto");
                    if (go.Length > 0 && go != DialogueSourceEdits.END_GOTO)
                    {
                        Node target = FindWakeOrSceneTarget(go);
                        if (target != null)
                            _edges.Add(new EditableEdge { Kind = EdgeKind.WakeLineGoto, FromNode = n, ToNode = target, From = from, To = InPoint(target), Color = GOTO_EDGE });
                    }
                }
            }

            // 오프닝 장소 선택지의 앞 독백 연결선과 기본 [choice] 치환 점선을 편집 가능한 선으로 모은다.
            for (int i = 0; i < _doc.Entries.Count; i++)
            {
                DialogueSourceEntry entry = _doc.Entries[i];
                if (entry.Section != DialogueSourceDocument.SECTION_WAKE_CHOICE) continue;
                bool linked = entry.Id != EndingScript.UnlinkedWake;
                int groupStart = i;
                while (linked && groupStart > 0 && _doc.Entries[groupStart - 1].Section == DialogueSourceDocument.SECTION_WAKE_CHOICE && _doc.Entries[groupStart - 1].Id == entry.Id)
                    groupStart--;
                int groupEnd = _doc.BlockEnd(i);
                while (linked && groupEnd < _doc.Entries.Count && _doc.Entries[groupEnd].Section == DialogueSourceDocument.SECTION_WAKE_CHOICE && _doc.Entries[groupEnd].Id == entry.Id)
                    groupEnd = _doc.BlockEnd(groupEnd);

                var branchTargets = new HashSet<string>();
                for (int k = groupStart; k < groupEnd; k++)
                {
                    string go = _doc.Entries[k].Get("goto");
                    if (go.Length > 0 && go != DialogueSourceEdits.END_GOTO) branchTargets.Add(go);
                }

                Node before = null;
                if (linked)
                {
                    for (int p = groupStart - 1; p >= 0; p--)
                    {
                        DialogueSourceEntry prev = _doc.Entries[p];
                        if (prev.Section == DialogueSourceDocument.SECTION_LINE && prev.Id == entry.Id) { before = NodeOfEntry(p); break; }
                    }
                }
                Node after = null;
                if (linked)
                {
                    for (int j = groupEnd; j < _doc.Entries.Count && after == null; j = _doc.BlockEnd(j))
                    {
                        DialogueSourceEntry cand = _doc.Entries[j];
                        if (cand.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeMainId(cand.Id) && !branchTargets.Contains(cand.Id))
                            after = NodeOfEntry(j);
                    }
                }

                bool labeled = false;
                foreach (Node option in _nodes)
                {
                    if (option.Kind != NodeKind.Option || option.Entry != i) continue;
                    if (before != null)
                        _edges.Add(new EditableEdge { Kind = EdgeKind.WakeAttach, FromNode = before, ToNode = option, From = OutPoint(before), To = InPoint(option), Color = CHOICE_LINK, IsFlow = true });
                    string go = option.OptionIndex == 0 ? entry.Get("goto") : "";
                    if (after == null || go.Length > 0) continue;
                    _edges.Add(new EditableEdge { Kind = EdgeKind.WakeOptionImplicit, FromNode = option, ToNode = after, From = OutPoint(option), To = InPoint(after), Color = GUIDE_EDGE, Label = labeled ? "" : "[choice] 치환", IsDashed = true });
                    labeled = true;
                }
            }

            // 메인 오프닝 독백에서 명시적 goto 없이 다음 문구로 이어지는 점선도 편집 가능한 선으로 모은다.
            // 중간에 끼어든 독립 분기 노드(@wake.branch_*)는 건너뛰고 다음 비-분기 노드(@greet 등)로 잇는다.
            List<Node> order = PlayOrder();
            for (int k = 0; k + 1 < order.Count; k++)
            {
                Node a = order[k];
                if (a.Kind == NodeKind.Option || order[k + 1].Kind == NodeKind.Option) continue;
                DialogueSourceEntry fromEntry = _doc.Entries[a.Entry];
                if (fromEntry.Section != DialogueSourceDocument.SECTION_LINE || !DialogueSourceDocument.IsWakeMainId(fromEntry.Id)) continue;
                if (fromEntry.Get("goto").Length > 0) continue;
                Node b = null;
                for (int next = k + 1; next < order.Count; next++)
                {
                    Node cand = order[next];
                    if (cand.Kind == NodeKind.Option) break;
                    DialogueSourceEntry candEntry = _doc.Entries[cand.Entry];
                    if (candEntry.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(candEntry.Id) && !DialogueSourceDocument.IsWakeMainId(candEntry.Id))
                        continue;
                    b = cand;
                    break;
                }
                if (b == null) continue;
                DialogueSourceEntry toEntry = _doc.Entries[b.Entry];
                if (toEntry.Section == DialogueSourceDocument.SECTION_SCENE && !IsRoot(b.Entry)) continue;
                _edges.Add(new EditableEdge { Kind = EdgeKind.WakeLineImplicit, FromNode = a, ToNode = b, From = OutPoint(a), To = InPoint(b), Color = GUIDE_EDGE, IsDashed = true });
            }

            if (_hoveredEdge >= _edges.Count) _hoveredEdge = -1;
        }

        /// <summary>
        /// 오프닝 이동 대상 ID(line 또는 scene)에 해당하는 노드를 찾는다.
        /// id를 사용하며, 노드 또는 null을 반환한다.
        /// </summary>
        private Node FindWakeOrSceneTarget(string id)
        {
            int line = _doc.FindTop(DialogueSourceDocument.SECTION_LINE, id);
            if (line >= 0) return NodeOfEntry(line);
            int scene = _doc.FindScene(id);
            return scene >= 0 ? NodeOfEntry(scene) : null;
        }

        /// <summary>
        /// 모든 편집 가능한 연결선과 반응 흐름선, 비오프닝 안내 점선을 그린다.
        /// 입력값은 없으며, 지금 노드 목록과 _edges를 사용한다.
        /// </summary>
        private void DrawEdges()
        {
            foreach (Node n in _nodes)
            {
                if (n.Kind != NodeKind.Reply || n.Parent.Length == 0) continue;
                Node from = NodeOfKey(n.Parent);
                if (from != null) Flow(OutPoint(from), InPoint(n), CHOICE_LINK, false);
            }

            for (int i = 0; i < _edges.Count; i++)
            {
                EditableEdge edge = _edges[i];
                bool detaching = _linkPort != PortKind.None && _linkExistingEdge.HasValue
                    && edge.FromNode.Key == _linkFromKey && edge.Kind == _linkExistingEdge.Value
                    && (edge.ToNode == null || edge.ToNode.Key == _linkOriginalTargetKey);
                if (detaching)
                {
                    Guide(edge.From, edge.To, "", new Color(1f, 0.85f, 0.45f, 0.35f));
                    continue;
                }
                bool hovered = i == _hoveredEdge && _linkPort == PortKind.None;
                bool edgeError = !edge.IsFlow && !edge.IsDashed && HasError(edge.FromNode);
                Color color = hovered ? EDGE_HOVER : edgeError ? ERROR : edge.Color;
                if (edge.IsFlow) Flow(edge.From, edge.To, color, hovered);
                else if (edge.IsDashed) Guide(edge.From, edge.To, edge.Label, color, hovered);
                else Arrow(edge.From, edge.To, color, edge.Label, hovered || edgeError);
            }

            // 오프닝 외 일반 문구(@greet, @abyss 등)와 결말 사이의 순서 안내 점선을 그린다.
            List<Node> order = PlayOrder();
            for (int k = 0; k + 1 < order.Count; k++)
            {
                Node a = order[k], b = order[k + 1];
                if (a.Kind == NodeKind.Option || b.Kind == NodeKind.Option) continue;
                DialogueSourceEntry fromEntry = _doc.Entries[a.Entry], toEntry = _doc.Entries[b.Entry];
                string from = fromEntry.Section, to = toEntry.Section;
                if (from == DialogueSourceDocument.SECTION_SCENE) continue;
                if (from == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(fromEntry.Id)) continue;
                if (to == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(toEntry.Id) && !DialogueSourceDocument.IsWakeMainId(toEntry.Id)) continue;
                if (to == DialogueSourceDocument.SECTION_SCENE && !IsRoot(b.Entry)) continue;
                if (from == DialogueSourceDocument.SECTION_ENDING && to == DialogueSourceDocument.SECTION_ENDING) continue;
                Guide(OutPoint(a), InPoint(b), "", GUIDE_EDGE);
            }
        }

        /// <summary>
        /// 장면 → 선택지 → 반응이나 독백 → 장소 선택 흐름을 곡선으로 잇는다.
        /// from, to(화면 위치), color, highlight를 사용한다.
        /// </summary>
        private void Flow(Vector2 from, Vector2 to, Color color, bool highlight = false)
        {
            float bend = Mathf.Max(20f, Mathf.Abs(to.y - from.y) * 0.5f);
            float width = Mathf.Max(highlight ? 2.5f : 1f, (highlight ? 3.5f : 2f) * _state.Zoom);
            Handles.DrawBezier(from, to, from + new Vector2(0f, bend), to - new Vector2(0f, bend), color, null, width);
        }

        /// <summary>
        /// 노드의 들어오는 연결 자리를 구한다.
        /// n을 사용하며, 노드 위쪽 가운데의 화면 위치를 반환한다.
        /// </summary>
        private Vector2 InPoint(Node n) => ToView(new Vector2(n.Rect.center.x, n.Rect.y));

        /// <summary>
        /// 노드의 나가는 연결 자리를 구한다.
        /// n을 사용하며, 노드 아래쪽 가운데의 화면 위치를 반환한다.
        /// </summary>
        private Vector2 OutPoint(Node n) => ToView(new Vector2(n.Rect.center.x, n.Rect.yMax));

        /// <summary>
        /// 연결선을 곡선 화살표로 그린다.
        /// from, to, color, label, highlight(호버 강조 여부)를 사용한다.
        /// </summary>
        private void Arrow(Vector2 from, Vector2 to, Color color, string label, bool highlight = false)
        {
            Vector2 t1, t2;
            ArrowTangents(from, to, out t1, out t2);
            float width = Mathf.Max(highlight ? 2.5f : 1.5f, (highlight ? 4f : 2.5f) * _state.Zoom);
            Handles.DrawBezier(from, to, t1, t2, color, null, width);
            Color old = Handles.color;
            Handles.color = color;
            float s = (highlight ? 7.5f : 6f) * Mathf.Max(0.6f, _state.Zoom);
            Handles.DrawAAConvexPolygon(to, to + new Vector2(-s, -s * 1.6f), to + new Vector2(s, -s * 1.6f));
            Handles.color = old;
            if (label.Length > 0) GUI.Label(new Rect((from + to) * 0.5f - new Vector2(60f, 9f), new Vector2(200f, 18f)), label, _small);
        }

        /// <summary>
        /// 화살표 베지어 곡선의 두 제어점을 구한다.
        /// from과 to(화면 위치)를 사용하며, t1과 t2에 제어점을 쓴다.
        /// </summary>
        private void ArrowTangents(Vector2 from, Vector2 to, out Vector2 t1, out Vector2 t2)
        {
            // 위에서 아래로 내려가는 곡선이다. 위쪽 노드로 돌아가는 선은 더 크게 휘어 노드를 덜 가린다.
            float bend = Mathf.Max(40f * _state.Zoom, Mathf.Abs(to.y - from.y) * 0.5f);
            if (to.y < from.y) bend += 60f * _state.Zoom;
            t1 = from + new Vector2(0f, bend);
            t2 = to - new Vector2(0f, bend);
        }

        /// <summary>
        /// 마우스 위치에서 잡을 수 있는 편집 가능한 화살표를 찾는다.
        /// p(화면 위치)와 tipOnly(화살촉 끝점 근처만 볼지)를 사용하며, 찾은 화살표 번호(없으면 -1)를 반환한다.
        /// </summary>
        private int HitEdge(Vector2 p, bool tipOnly)
        {
            const float TIP_RADIUS = 14f;
            const float CURVE_RADIUS = 9f;
            int best = -1;
            float bestDist = tipOnly ? TIP_RADIUS : CURVE_RADIUS;
            for (int i = _edges.Count - 1; i >= 0; i--)
            {
                EditableEdge edge = _edges[i];
                float tipDist = Vector2.Distance(p, edge.To);
                if (tipOnly)
                {
                    if (tipDist <= bestDist) { bestDist = tipDist; best = i; }
                    continue;
                }
                if (tipDist <= TIP_RADIUS && tipDist < bestDist) { bestDist = tipDist; best = i; }
                float d;
                if (edge.IsDashed)
                {
                    d = DistanceToSegment(p, edge.From, edge.To);
                }
                else if (edge.IsFlow)
                {
                    float bend = Mathf.Max(20f, Mathf.Abs(edge.To.y - edge.From.y) * 0.5f);
                    d = DistanceToBezier(p, edge.From, edge.From + new Vector2(0f, bend), edge.To - new Vector2(0f, bend), edge.To);
                }
                else
                {
                    Vector2 t1, t2;
                    ArrowTangents(edge.From, edge.To, out t1, out t2);
                    d = DistanceToBezier(p, edge.From, t1, t2, edge.To);
                }
                if (d < bestDist) { bestDist = d; best = i; }
            }
            return best;
        }

        /// <summary>
        /// 점과 3차 베지어 곡선 사이의 근사 최단 거리를 구한다.
        /// p와 곡선의 네 점(a, b, c, d)을 사용하며, 화면 픽셀 거리를 반환한다.
        /// </summary>
        private static float DistanceToBezier(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            const int STEPS = 18;
            float min = float.MaxValue;
            Vector2 prev = a;
            for (int s = 1; s <= STEPS; s++)
            {
                float t = s / (float)STEPS;
                float u = 1f - t;
                Vector2 cur = u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
                min = Mathf.Min(min, DistanceToSegment(p, prev, cur));
                prev = cur;
            }
            return min;
        }

        /// <summary>
        /// 점과 선분 사이의 최단 거리를 구한다.
        /// p와 선분 끝점(a, b)을 사용하며, 거리를 반환한다.
        /// </summary>
        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float sqr = ab.sqrMagnitude;
            if (sqr < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqr);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>
        /// 안내선이나 기본 흐름선을 점선으로 그린다.
        /// from, to, label, color, highlight를 사용한다.
        /// </summary>
        private void Guide(Vector2 from, Vector2 to, string label, Color color, bool highlight = false)
        {
            Color old = Handles.color;
            Handles.color = color;
            Handles.DrawDottedLine(from, to, highlight ? 2.5f : 4f);
            if (highlight)
            {
                float s = 6.5f * Mathf.Max(0.6f, _state.Zoom);
                Handles.DrawAAConvexPolygon(to, to + new Vector2(-s, -s * 1.5f), to + new Vector2(s, -s * 1.5f));
            }
            Handles.color = old;
            if (label.Length > 0) GUI.Label(new Rect((from + to) * 0.5f + new Vector2(6f, -8f), new Vector2(160f, 18f)), label, _small);
        }

        /// <summary>
        /// 연결점이나 화살표를 끄는 동안 마우스까지 선을 그린다.
        /// 기존 연결을 빈 곳으로 끌어 뗄 수 있는 상태면 마우스 옆에 안내 문구를 띄운다.
        /// 입력값은 없으며, 현재 연결 끌기 상태를 사용한다.
        /// </summary>
        private void DrawLinkDrag()
        {
            bool reparent = _linkExistingEdge == EdgeKind.WakeAttach || _linkExistingEdge == EdgeKind.SceneChoice;
            Node anchorNode = reparent ? NodeOfKey(_linkOriginalTargetKey) : NodeOfKey(_linkFromKey);
            if (anchorNode == null) return;
            Vector2 anchor = reparent ? InPoint(anchorNode) : ToView(PortRect(anchorNode).center);
            Node hoverTarget = NodeAt(_linkMouse);
            bool validTarget = hoverTarget != null && CanDropOn(hoverTarget);
            Arrow(anchor, _linkMouse, validTarget ? DROP_TARGET : SELECTED, "", true);

            if (!validTarget && Vector2.Distance(_linkMouse, _linkStartMouse) >= 6f && HasExistingLink() && _linkExistingEdge != EdgeKind.SceneChoice)
            {
                var badge = new Rect(_linkMouse.x + 12f, _linkMouse.y - 10f, 108f, 18f);
                EditorGUI.DrawRect(badge, new Color(0.1f, 0.1f, 0.12f, 0.9f));
                GUI.Label(new Rect(badge.x + 5f, badge.y + 1f, badge.width - 8f, badge.height), "놓으면 연결 끊기", EditorStyles.whiteMiniLabel);
            }
        }

        // ---------------------------------------------------------------- 입력

        /// <summary>
        /// 마우스와 키 입력을 처리한다. 확대, 화면 이동, 노드 옮기기, 대사 줄 순서 바꾸기, 선택, 연결 끌기, 우클릭 메뉴, Delete다.
        /// e, rect, editable을 사용하며, 개인 화면 상태와 선택을 바꾸고 고칠 때는 Edit를 부른다.
        /// </summary>
        private void HandleInput(Event e, Rect rect, bool editable)
        {
            bool inside = new Rect(Vector2.zero, rect.size).Contains(e.mousePosition);
            if (_inlineEntry >= 0 && HandleInlineInput(e)) return;

            // Space 누름/뗌은 포커스 컨트롤이나 마우스 진입 순서와 무관하게 원본 이벤트로 추적한다.
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Space && !EditorGUIUtility.editingTextField)
            {
                _spaceHeld = true;
                if (inside) e.Use();
                return;
            }
            if (e.type == EventType.KeyUp && e.keyCode == KeyCode.Space)
            {
                _spaceHeld = false;
                return;
            }

            EventType type = e.GetTypeForControl(_control);
            switch (type)
            {
                case EventType.MouseMove when inside:
                    int nextHover = editable && _linkPort == PortKind.None ? HoverEdgeAt(e.mousePosition) : -1;
                    if (nextHover != _hoveredEdge)
                    {
                        _hoveredEdge = nextHover;
                        GUI.changed = true;
                    }
                    break;
                case EventType.ScrollWheel when inside:
                    Zoom(e.mousePosition, e.delta.y);
                    e.Use();
                    break;
                case EventType.MouseDown when inside:
                    GUIUtility.keyboardControl = _control;
                    if (e.button == 2 || ((e.button == 0 || e.button == 1) && (e.alt || _spaceHeld))) { _panning = true; GUIUtility.hotControl = _control; e.Use(); }
                    else if (e.button == 0) MouseDown(e, editable);
                    else if (e.button == 1) { ContextMenu(e.mousePosition, editable); e.Use(); }
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == _control:
                    if (_resizeNode != null) ResizeNode(_resizeNode, _resizeStartSize + (ToGraph(e.mousePosition) - _resizeFrom));
                    else if (_lineKey.Length > 0)
                    {
                        _lineMouse = e.mousePosition;
                        _lineMoved |= Vector2.Distance(_lineMouse, _lineStartMouse) >= LINE_DRAG_START;
                    }
                    else if (_dragging) MoveSelected(ToGraph(e.mousePosition) - _dragFrom);
                    else if (_marquee) _marqueeTo = e.mousePosition;
                    else if (_panning) _state.Pan += e.delta;
                    else if (_linkPort != PortKind.None) _linkMouse = e.mousePosition;
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == _control:
                    if (_linkPort != PortKind.None && editable) DropLink(e.mousePosition);
                    if (_lineKey.Length > 0 && _lineMoved && editable) DropLine(e.mousePosition);
                    if (_marquee) FinishMarquee();
                    if (_dragging || _panning || _resizeNode != null) DialogueEditorPrefs.Instance.Save();
                    _dragging = false;
                    _lineKey = "";
                    _resizeNode = null;
                    _marquee = false;
                    _panning = false;
                    ClearLinkDrag();
                    GUIUtility.hotControl = 0;
                    e.Use();
                    break;
                case EventType.KeyDown when GUIUtility.keyboardControl == _control:
                    if ((e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace) && editable && Selected >= 0)
                    {
                        DeleteRequested?.Invoke(Selected);
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.F) { FrameAll(); e.Use(); }
                    else if (e.keyCode == KeyCode.Escape && _lineKey.Length > 0) { _lineKey = ""; e.Use(); }
                    else if (e.keyCode == KeyCode.Escape) { SelectedNodes.Clear(); Selected = -1; e.Use(); }
                    break;
            }
        }

        /// <summary>
        /// 줄을 더블클릭했을 때 그 자리에서 글을 고치기 시작한다.
        /// item을 사용하며, 고치는 항목과 글을 정한다.
        /// </summary>
        private void StartInline(Item item)
        {
            DialogueSourceEntry e = _doc.Entries[item.Entry];
            _inlineEntry = item.Entry;
            _inlineIndex = item.TextIndex;
            _inlineValue = item.TextIndex < e.Texts.Count ? e.Texts[item.TextIndex] : "";
            _inlineFocus = true;
            // 앞에서 고치던 줄의 글이 이 줄의 글 칸에 남지 않게 한다.
            DialogueEntryInspector.StopTyping();
        }

        /// <summary>
        /// 바로 고치는 중의 입력을 먼저 처리한다. Enter는 확정, Shift+Enter는 줄바꿈, Esc는 취소, 글 칸 밖 클릭은 확정이다.
        /// e를 사용하며, 이 이벤트를 다 처리해 다른 입력을 막아야 하면 true를 반환한다.
        /// </summary>
        private bool HandleInlineInput(Event e)
        {
            if (e.type == EventType.KeyDown)
            {
                bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n';
                if (enter && !e.shift) { CommitInline(); e.Use(); return true; }
                if (e.keyCode == KeyCode.Escape) { _inlineEntry = -1; e.Use(); return true; }
                return false;
            }
            if (e.type == EventType.MouseDown)
            {
                if (InlineRect(out Rect r) && r.Contains(e.mousePosition)) return true;
                CommitInline();
            }
            return false;
        }

        /// <summary>
        /// 바로 고친 글을 문서에 넣는다. 여러 줄 항목은 줄을 나눈 자리에서 문단을 나누고, 한 줄 항목은 줄바꿈을 띄어쓰기로 바꾼다.
        /// 입력값은 없으며, 글이 바뀌었으면 Edit를 부르고 고치기를 끝낸다.
        /// </summary>
        private void CommitInline()
        {
            int entry = _inlineEntry, index = _inlineIndex;
            string value = _inlineValue.Replace("\r", "");
            _inlineEntry = -1;
            if (entry < 0 || entry >= _doc.Entries.Count) return;
            DialogueSourceEntry e = _doc.Entries[entry];
            string current = index < e.Texts.Count ? e.Texts[index] : "";
            if (value == current) return;
            Edit?.Invoke("대사 수정", d =>
            {
                DialogueSourceEntry target = d.Entries[entry];
                if (!DialogueSourceDocument.IsMultiRow(target.Section))
                {
                    target.SetText(value.Replace("\n", " "));
                    return;
                }
                var parts = new List<string>();
                foreach (string part in value.Split('\n')) if (part.Trim().Length > 0) parts.Add(part.Trim());
                if (index < target.Texts.Count) target.Texts.RemoveAt(index);
                target.Texts.InsertRange(Mathf.Min(index, target.Texts.Count), parts);
            });
        }

        /// <summary>
        /// 바로 고치는 줄의 화면 자리를 찾는다.
        /// r에 화면 사각형을 쓰며, 그 줄이 지금 화면에 있으면 true를 반환한다.
        /// </summary>
        private bool InlineRect(out Rect r)
        {
            r = default;
            foreach (Node n in _nodes)
                foreach (Item item in n.Items)
                {
                    if (item.Entry != _inlineEntry || item.TextIndex != _inlineIndex) continue;
                    Rect ir = ToView(new Rect(n.Rect.position + item.Local.position, item.Local.size));
                    float summary = item.Summary.Length > 0 ? SUMMARY_HEIGHT * _state.Zoom : 0f;
                    r = new Rect(ir.x, ir.y, ir.width, Mathf.Max(ir.height - summary, LINE_HEIGHT * 2f * _state.Zoom));
                    return true;
                }
            return false;
        }

        /// <summary>
        /// 고치는 줄 위에 글 칸을 그린다. 처음 그릴 때 글 칸에 입력을 준다.
        /// 입력값은 없으며, _inlineValue를 바꾼다. 줄이 사라졌으면 고치기를 끝낸다.
        /// </summary>
        private void DrawInline()
        {
            if (!InlineRect(out Rect r)) { _inlineEntry = -1; return; }
            if (_inlineStyle == null || _inlineStyle.fontSize != _text.fontSize)
                _inlineStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true, fontSize = _text.fontSize };
            float h = Mathf.Max(r.height, _inlineStyle.CalcHeight(new GUIContent(_inlineValue), r.width) + 4f);
            GUI.SetNextControlName(INLINE_CONTROL);
            _inlineValue = EditorGUI.TextArea(new Rect(r.x, r.y, r.width, h), _inlineValue, _inlineStyle);
            // 입력이 없는 채로 한 번 그려 앞의 글을 비운 뒤에 입력을 준다.
            if (!_inlineFocus || Event.current.type != EventType.Repaint) return;
            GUI.FocusControl(INLINE_CONTROL);
            EditorGUI.FocusTextInControl(INLINE_CONTROL);
            _inlineFocus = false;
            HandleUtility.Repaint();
        }

        /// <summary>
        /// 왼쪽 단추를 누른 곳에 따라 연결 끌기, 화살표 직접 잡기, 크기 조절, 접기, 대사 줄 끌기, 노드 옮기기, 범위 선택을 시작한다.
        /// 대사가 두 줄 이상인 노드 하나만 골랐을 때 대사 줄을 끌면 순서를 바꾸고, 머리를 끌면 노드를 옮긴다.
        /// 고른 노드 묶음 안의 노드를 끌면 묶음 전체가 옮겨지고, Shift를 누르고 누르면 묶음에 더하거나 뺀다.
        /// e와 editable을 사용하며, 끌기 상태와 선택을 바꾼다.
        /// </summary>
        private void MouseDown(Event e, bool editable)
        {
            Vector2 p = e.mousePosition;
            for (int k = _nodes.Count - 1; k >= 0; k--)
            {
                Node n = _nodes[k];
                if (!ToView(n.Rect).Contains(p)) continue;
                if (editable && n.HasPort && ToView(PortRect(n)).Contains(p))
                {
                    BeginPortDrag(n, p);
                    e.Use();
                    return;
                }
                if (n.Kind != NodeKind.Terminal && ResizeRect(n).Contains(p))
                {
                    _resizeNode = n;
                    _resizeFrom = ToGraph(p);
                    _resizeStartSize = n.Rect.size;
                    GUIUtility.hotControl = _control;
                    e.Use();
                    return;
                }
                if (n.Collapsible && CollapseRect(n).Contains(p))
                {
                    DialogueEditorPrefs.NodeState s = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, true);
                    s.Collapsed = !s.Collapsed;
                    DialogueEditorPrefs.Instance.Save();
                    e.Use();
                    return;
                }
                break;
            }

            // 대상 노드 위쪽에 닿은 화살촉 끝점은 노드 선택보다 먼저 잡아 옮기거나 뗄 수 있게 한다.
            if (editable)
            {
                int tipEdge = HitEdge(p, true);
                if (tipEdge >= 0)
                {
                    BeginEdgeDrag(_edges[tipEdge], p);
                    e.Use();
                    return;
                }
            }

            for (int k = _nodes.Count - 1; k >= 0; k--)
            {
                Node n = _nodes[k];
                if (!ToView(n.Rect).Contains(p)) continue;
                Item hit = ItemAt(n, p);
                Selected = hit != null ? hit.Entry : n.Entry;
                if (editable && e.clickCount == 2 && hit != null && hit.TextIndex >= 0)
                {
                    StartInline(hit);
                    e.Use();
                    return;
                }
                if (e.shift)
                {
                    if (!SelectedNodes.Remove(n.Key)) SelectedNodes.Add(n.Key);
                }
                else if (!SelectedNodes.Contains(n.Key))
                {
                    SelectedNodes.Clear();
                    SelectedNodes.Add(n.Key);
                }
                if (!editable || e.shift || SelectedNodes.Count > 1 || !StartLineDrag(n, hit, p)) StartDrag(p);
                e.Use();
                return;
            }

            if (editable)
            {
                int bodyEdge = HitEdge(p, false);
                if (bodyEdge >= 0)
                {
                    BeginEdgeDrag(_edges[bodyEdge], p);
                    e.Use();
                    return;
                }
            }

            _marquee = true;
            _marqueeAdd = e.shift;
            _marqueeFrom = _marqueeTo = p;
            GUIUtility.hotControl = _control;
            e.Use();
        }

        /// <summary>
        /// 마우스 아래에서 호버 강조할 화살표 번호를 구한다. 노드 본체 위에서는 화살촉 끝점 근처만 잡는다.
        /// p(화면 위치)를 사용하며, 화살표 번호 또는 -1을 반환한다.
        /// </summary>
        private int HoverEdgeAt(Vector2 p)
        {
            int tip = HitEdge(p, true);
            if (tip >= 0) return tip;
            if (NodeAt(p) != null) return -1;
            return HitEdge(p, false);
        }

        /// <summary>
        /// 노드의 아래쪽 포트에서 연결 끌기를 시작한다.
        /// n과 p(화면 위치)를 사용하며, 연결 끌기 상태와 선택을 바꾼다.
        /// </summary>
        private void BeginPortDrag(Node n, Vector2 p)
        {
            _linkPort = n.Port;
            _linkEntry = n.Port == PortKind.Choice ? n.Choice : n.Entry;
            _linkOptionIndex = n.OptionIndex;
            _linkFromKey = n.Key;
            _linkExistingEdge = null;
            _linkOriginalTargetKey = "";
            _linkStartMouse = _linkMouse = p;
            Selected = _linkEntry;
            GUIUtility.hotControl = _control;
        }

        /// <summary>
        /// 이미 그려진 연결선을 직접 잡아 옮기거나 떼기 시작한다.
        /// edge와 p(화면 위치)를 사용하며, 연결 끌기 상태와 선택을 바꾼다.
        /// </summary>
        private void BeginEdgeDrag(EditableEdge edge, Vector2 p)
        {
            if (edge.Kind == EdgeKind.WakeAttach)
            {
                _linkPort = PortKind.WakeLine;
                _linkEntry = edge.ToNode.Entry;
                _linkOptionIndex = edge.ToNode.OptionIndex;
                _linkFromKey = edge.FromNode.Key;
                _linkExistingEdge = edge.Kind;
                _linkOriginalTargetKey = edge.ToNode.Key;
                _linkStartMouse = _linkMouse = p;
                Selected = _linkEntry;
                GUIUtility.hotControl = _control;
                return;
            }
            if (edge.Kind == EdgeKind.SceneChoice)
            {
                _linkPort = PortKind.Choice;
                _linkEntry = edge.ToNode.Choice;
                _linkOptionIndex = -1;
                _linkFromKey = edge.FromNode.Key;
                _linkExistingEdge = edge.Kind;
                _linkOriginalTargetKey = edge.ToNode.Key;
                _linkStartMouse = _linkMouse = p;
                Selected = _linkEntry;
                GUIUtility.hotControl = _control;
                return;
            }

            Node n = edge.FromNode;
            _linkPort = n.Port;
            _linkEntry = n.Port == PortKind.Choice ? n.Choice : n.Entry;
            _linkOptionIndex = n.OptionIndex;
            _linkFromKey = n.Key;
            _linkExistingEdge = edge.Kind;
            _linkOriginalTargetKey = edge.ToNode != null ? edge.ToNode.Key : "";
            _linkStartMouse = _linkMouse = p;
            Selected = _linkEntry;
            GUIUtility.hotControl = _control;
        }

        /// <summary>
        /// 연결 끌기 상태를 초기화한다.
        /// 입력값은 없다.
        /// </summary>
        private void ClearLinkDrag()
        {
            _linkPort = PortKind.None;
            _linkEntry = -1;
            _linkOptionIndex = -1;
            _linkFromKey = "";
            _linkExistingEdge = null;
            _linkOriginalTargetKey = "";
        }

        /// <summary>
        /// 지금 끄는 포트나 화살표에 이미 연결된 대상이 있는지 본다.
        /// 입력값은 없으며, 빈 곳에 놓았을 때 끊을 연결이 있으면 true를 반환한다.
        /// </summary>
        private bool HasExistingLink()
        {
            if (_linkExistingEdge.HasValue) return _linkExistingEdge.Value != EdgeKind.SceneChoice;
            if (_linkEntry < 0 || _linkEntry >= _doc.Entries.Count) return false;
            DialogueSourceEntry e = _doc.Entries[_linkEntry];
            if (_linkPort == PortKind.Choice) return e.Get("goto").Length > 0 || e.Get("ending").Length > 0;
            if (_linkPort == PortKind.WakeOption) return e.Get("goto") != DialogueSourceEdits.END_GOTO;
            if (_linkPort == PortKind.WakeLine) return e.Get("goto") != DialogueSourceEdits.END_GOTO && (e.Get("goto").Length > 0 || DialogueSourceDocument.IsWakeMainId(e.Id));
            return false;
        }

        /// <summary>
        /// 지금 끄는 화살표를 target 노드에 놓아 연결할 수 있는지 본다.
        /// target을 사용하며, 유효한 대상이면 true를 반환한다.
        /// </summary>
        private bool CanDropOn(Node target)
        {
            if (target == null) return false;
            if (_linkExistingEdge == EdgeKind.WakeAttach)
            {
                if (target.Kind != NodeKind.Top || target.Entry < 0) return false;
                DialogueSourceEntry t = _doc.Entries[target.Entry];
                return t.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(t.Id);
            }
            if (_linkExistingEdge == EdgeKind.SceneChoice)
            {
                return target.Kind == NodeKind.Top && target.Entry >= 0 && _doc.Entries[target.Entry].Section == DialogueSourceDocument.SECTION_SCENE;
            }
            if (_linkPort == PortKind.Choice)
            {
                if (target.Key == MAZE_KEY || target.Key == NEXT_KEY) return true;
                if (target.Kind != NodeKind.Top || target.Entry < 0) return false;
                string section = _doc.Entries[target.Entry].Section;
                return section == DialogueSourceDocument.SECTION_SCENE || section == DialogueSourceDocument.SECTION_ENDING;
            }
            if (_linkPort == PortKind.WakeOption)
            {
                if (target.Kind != NodeKind.Top || target.Entry < 0) return false;
                DialogueSourceEntry t = _doc.Entries[target.Entry];
                return t.Section == DialogueSourceDocument.SECTION_LINE || t.Section == DialogueSourceDocument.SECTION_SCENE;
            }
            if (_linkPort == PortKind.WakeLine)
            {
                if (target.Kind == NodeKind.Option) return true;
                if (target.Kind != NodeKind.Top || target.Entry < 0 || target.Entry == _linkEntry) return false;
                DialogueSourceEntry t = _doc.Entries[target.Entry];
                return t.Section == DialogueSourceDocument.SECTION_LINE || t.Section == DialogueSourceDocument.SECTION_SCENE;
            }
            return false;
        }

        /// <summary>
        /// 화면 위치 아래에 있는 가장 위 노드를 찾는다.
        /// p(화면 위치)를 사용하며, 노드 또는 null을 반환한다.
        /// </summary>
        private Node NodeAt(Vector2 p)
        {
            for (int k = _nodes.Count - 1; k >= 0; k--)
                if (ToView(_nodes[k].Rect).Contains(p)) return _nodes[k];
            return null;
        }

        /// <summary>
        /// 노드에서 글을 고칠 수 있는 대사 줄만 모은다.
        /// n을 사용하며, 위에서부터 차례로 담은 목록을 반환한다.
        /// </summary>
        private static List<Item> LinesOf(Node n) => n.Items.FindAll(item => item.TextIndex >= 0);

        /// <summary>
        /// 대사 줄의 순서를 바꾸는 끌기를 시작한다.
        /// n, hit(마우스 아래의 줄), p(화면 위치)를 사용하며, 줄 끌기 상태를 바꾸고 시작했으면 true를 반환한다. 대사가 한 줄뿐이면 시작하지 않는다.
        /// </summary>
        private bool StartLineDrag(Node n, Item hit, Vector2 p)
        {
            List<Item> lines = LinesOf(n);
            int from = lines.IndexOf(hit);
            if (from < 0 || lines.Count < 2) return false;
            _lineKey = n.Key;
            _lineFrom = from;
            _lineMoved = false;
            _lineStartMouse = _lineMouse = p;
            GUIUtility.hotControl = _control;
            return true;
        }

        /// <summary>
        /// 끄는 줄을 놓으면 들어갈 틈을 찾는다.
        /// p(화면 위치)와 줄 끌기 상태를 사용하며, 틈이 있으면 true를 반환하고 노드의 줄 목록을 lines에, 틈 위에 있는 줄 수를 slot에 담는다. 노드에서 벗어났으면 false를 반환한다.
        /// </summary>
        private bool FindLineSlot(Vector2 p, out List<Item> lines, out int slot)
        {
            lines = null;
            slot = 0;
            Node n = NodeOfKey(_lineKey);
            if (n == null) return false;
            lines = LinesOf(n);
            Rect r = ToView(n.Rect);
            var area = new Rect(r.x - LINE_DROP_MARGIN, r.y - LINE_DROP_MARGIN, r.width + LINE_DROP_MARGIN * 2f, r.height + LINE_DROP_MARGIN * 2f);
            if (_lineFrom >= lines.Count || !area.Contains(p)) return false;
            float y = ToGraph(p).y - n.Rect.y;
            foreach (Item line in lines) if (line.Local.center.y < y) slot++;
            return true;
        }

        /// <summary>
        /// 끌던 대사 줄을 놓은 틈으로 옮긴다. 제자리거나 노드 밖이면 그대로 둔다.
        /// p(화면 위치)를 사용하며, 순서가 바뀌면 Edit를 부르고 옮긴 줄을 고른다.
        /// </summary>
        private void DropLine(Vector2 p)
        {
            if (!FindLineSlot(p, out List<Item> lines, out int slot)) return;
            int from = _lineFrom;
            int to = slot > from ? slot - 1 : slot;
            if (to == from) return;
            Item line = lines[from], target = lines[to];
            if (line.Kind == ItemKind.Reply)
            {
                Edit?.Invoke("반응 순서", d => DialogueSourceEdits.MoveItem(d.Entries, line.Entry, target.Entry));
                Selected = target.Entry;
            }
            else Edit?.Invoke("대사 순서", d => DialogueSourceEdits.MoveItem(d.Entries[line.Entry].Texts, line.TextIndex, target.TextIndex));
        }

        /// <summary>
        /// 끄는 대사 줄을 어둡게 덮고, 들어갈 틈에 선을 긋고, 마우스 옆에 그 줄의 글을 띄운다.
        /// 입력값은 없으며, 줄 끌기 상태를 사용한다.
        /// </summary>
        private void DrawLineDrag()
        {
            if (!FindLineSlot(_lineMouse, out List<Item> lines, out int slot)) return;
            Node n = NodeOfKey(_lineKey);
            Rect body = BodyRect(n);
            Item line = lines[_lineFrom];
            Rect row = ToView(new Rect(n.Rect.position + line.Local.position, line.Local.size));
            EditorGUI.DrawRect(Intersect(row, body), LINE_DRAGGED);
            float y = slot < lines.Count ? lines[slot].Local.yMin : lines[lines.Count - 1].Local.yMax;
            float gap = Mathf.Min(ToView(n.Rect.position + new Vector2(0f, y)).y, body.yMax);
            EditorGUI.DrawRect(new Rect(body.x, gap - 1.5f, body.width, 3f), DROP_TARGET);

            var ghost = new Rect(_lineMouse.x + 12f, _lineMouse.y + 4f, row.width * 0.8f, _small.fontSize + 10f);
            EditorGUI.DrawRect(ghost, LINE_GHOST);
            GUI.Label(new Rect(ghost.x + 5f, ghost.y + 2f, ghost.width - 10f, ghost.height - 4f), line.Text, _small);
        }

        /// <summary>
        /// 고른 노드 묶음을 끌기 시작한다. 노드마다 처음 위치를 기억한다.
        /// 장면이나 선택지를 끌면 위치를 따로 정한 뒤쪽 노드(선택지, 반응)도 함께 옮긴다. 위치를 정하지 않은 노드는 자동 배치로 따라간다.
        /// p(화면 위치)를 사용하며, 끌기 상태를 바꾼다.
        /// </summary>
        private void StartDrag(Vector2 p)
        {
            _dragStarts.Clear();
            foreach (Node n in _nodes)
            {
                bool child = UnderSelected(n) && DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, false)?.HasPosition == true;
                if (SelectedNodes.Contains(n.Key) || child) _dragStarts[n.Key] = n.Rect.position;
            }
            _dragFrom = ToGraph(p);
            _dragging = _dragStarts.Count > 0;
            GUIUtility.hotControl = _control;
        }

        /// <summary>
        /// 노드의 앞쪽 노드(반응이면 선택지와 장면, 선택지면 장면) 중 고른 노드가 있는지 본다.
        /// n을 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private bool UnderSelected(Node n)
        {
            for (Node p = NodeOfKey(n.Parent); p != null; p = NodeOfKey(p.Parent))
                if (SelectedNodes.Contains(p.Key)) return true;
            return false;
        }

        /// <summary>
        /// 고른 노드 묶음을 끌기 시작한 위치에서 delta만큼 옮긴다.
        /// delta(노드 좌표 이동량)를 사용하며, 노드 위치와 개인 설정을 바꾼다.
        /// </summary>
        private void MoveSelected(Vector2 delta)
        {
            foreach (Node n in _nodes)
                if (_dragStarts.TryGetValue(n.Key, out Vector2 start)) MoveNode(n, start + delta);
        }

        /// <summary>
        /// 노드 크기를 바꾸고 개인 설정에 기록한다. 너무 작아지지 않게 최소 크기를 지킨다.
        /// n과 size(노드 좌표 크기)를 사용하며, 노드 크기와 개인 설정을 바꾼다. 파일 저장은 끌기를 끝낼 때 한다.
        /// </summary>
        private void ResizeNode(Node n, Vector2 size)
        {
            size = new Vector2(Mathf.Max(MIN_NODE_WIDTH, size.x), Mathf.Max(MIN_NODE_HEIGHT, size.y));
            DialogueEditorPrefs.NodeState s = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, true);
            s.Size = size;
            s.HasSize = true;
            n.Rect.size = size;
            n.Sized = true;
        }

        /// <summary>
        /// 범위 선택을 끝낸다. 사각형에 걸친 노드를 고르고, 거의 끌지 않았으면 선택을 푼다.
        /// 입력값은 없으며, SelectedNodes와 Selected를 바꾼다.
        /// </summary>
        private void FinishMarquee()
        {
            Rect area = MarqueeRect();
            if (!_marqueeAdd) SelectedNodes.Clear();
            if (area.width < 4f && area.height < 4f)
            {
                if (!_marqueeAdd) Selected = -1;
                return;
            }
            foreach (Node n in _nodes)
                if (area.Overlaps(ToView(n.Rect))) SelectedNodes.Add(n.Key);
            if (!_marqueeAdd) Selected = -1;
        }

        /// <summary>
        /// 범위 선택 사각형을 구한다.
        /// 입력값은 없으며, 시작점과 지금 마우스로 만든 화면 사각형을 반환한다.
        /// </summary>
        private Rect MarqueeRect() => Rect.MinMaxRect(Mathf.Min(_marqueeFrom.x, _marqueeTo.x), Mathf.Min(_marqueeFrom.y, _marqueeTo.y), Mathf.Max(_marqueeFrom.x, _marqueeTo.x), Mathf.Max(_marqueeFrom.y, _marqueeTo.y));

        /// <summary>
        /// 범위 선택 사각형을 그린다.
        /// 입력값은 없다.
        /// </summary>
        private void DrawMarquee()
        {
            Rect area = MarqueeRect();
            EditorGUI.DrawRect(area, MARQUEE_FILL);
            Outline(new Rect(area.x + 1f, area.y + 1f, area.width - 2f, area.height - 2f), MULTI_SELECTED);
        }

        /// <summary>
        /// 노드 안에서 마우스 아래의 줄을 찾는다.
        /// n과 p(화면 위치)를 사용하며, 줄 또는 null을 반환한다.
        /// </summary>
        private Item ItemAt(Node n, Vector2 p)
        {
            if (!BodyRect(n).Contains(p)) return null;
            foreach (Item item in n.Items)
                if (ToView(new Rect(n.Rect.position + item.Local.position, item.Local.size)).Contains(p)) return item;
            return null;
        }

        /// <summary>
        /// 노드를 새 위치로 옮기고 개인 설정에 기록한다.
        /// n과 position(노드 좌표)을 사용하며, 노드 상태를 바꾼다. 파일 저장은 끌기를 끝낼 때 한다.
        /// </summary>
        private void MoveNode(Node n, Vector2 position)
        {
            DialogueEditorPrefs.NodeState s = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, true);
            s.Position = position;
            s.HasPosition = true;
            n.Rect.position = position;
        }

        /// <summary>
        /// 마우스 위치를 기준으로 확대하거나 축소한다.
        /// mouse와 delta(휠 값)를 사용하며, 확대율과 화면 이동을 바꾼다.
        /// </summary>
        private void Zoom(Vector2 mouse, float delta)
        {
            float old = _state.Zoom;
            float zoom = Mathf.Clamp(old * (1f - delta * 0.04f), MIN_ZOOM, MAX_ZOOM);
            if (Mathf.Approximately(zoom, old)) return;
            _state.Pan = mouse - (mouse - _state.Pan) * (zoom / old);
            _state.Zoom = zoom;
        }

        /// <summary>
        /// 끌던 연결을 놓은 곳에 따라 이동 대상을 연결·변경하거나 빈 곳이면 연결을 끊는다.
        /// p(화면 위치)를 사용하며, 변경이 있으면 Edit를 부른다.
        /// </summary>
        private void DropLink(Vector2 p)
        {
            PortKind port = _linkPort;
            int entry = _linkEntry;
            int optionIndex = _linkOptionIndex;
            EdgeKind? existingEdge = _linkExistingEdge;
            string originalTarget = _linkOriginalTargetKey;

            Node targetNode = NodeAt(p);
            if (targetNode != null)
            {
                if (!CanDropOn(targetNode)) return;

                if (existingEdge == EdgeKind.WakeAttach)
                {
                    if (targetNode.Key == _linkFromKey) return;
                    int lineEntry = targetNode.Entry;
                    int moved = entry;
                    EditPreservingLayout("장소 선택 연결 변경", d => moved = DialogueSourceEdits.AttachWakeChoice(d, lineEntry, entry, optionIndex));
                    Selected = moved;
                    return;
                }
                if (existingEdge == EdgeKind.SceneChoice)
                {
                    if (targetNode.Key == _linkFromKey) return;
                    int sceneEntry = targetNode.Entry;
                    int moved = entry;
                    EditPreservingLayout("선택지 장면 이동", d => moved = DialogueSourceEdits.MoveChoiceToScene(d, entry, sceneEntry));
                    Selected = moved;
                    return;
                }

                if (existingEdge.HasValue && targetNode.Key == originalTarget
                    && existingEdge != EdgeKind.WakeOptionImplicit && existingEdge != EdgeKind.WakeLineImplicit) return;

                if (port == PortKind.Choice)
                {
                    if (targetNode.Key == MAZE_KEY || targetNode.Key == NEXT_KEY)
                    {
                        string command = targetNode.Key == MAZE_KEY ? DialogueSourceEdits.MAZE_GOTO : DialogueSourceEdits.NEXT_SCENE_GOTO;
                        EditPreservingLayout("이동 대상 변경", d =>
                        {
                            if (existingEdge == EdgeKind.ChoiceEnding) d.Entries[entry].Set("ending", "");
                            DialogueSourceEdits.Link(d, entry, "", command);
                        });
                        return;
                    }
                    DialogueSourceEntry target = _doc.Entries[targetNode.Entry];
                    string section = target.Section, id = target.Id;
                    EditPreservingLayout("이동 대상 변경", d =>
                    {
                        if (existingEdge == EdgeKind.ChoiceEnding && section != DialogueSourceDocument.SECTION_ENDING) d.Entries[entry].Set("ending", "");
                        if (existingEdge == EdgeKind.ChoiceGoto && section == DialogueSourceDocument.SECTION_ENDING) d.Entries[entry].Set("goto", "");
                        DialogueSourceEdits.Link(d, entry, section, id);
                    });
                    return;
                }

                if (port == PortKind.WakeOption)
                {
                    int targetEntry = targetNode.Entry;
                    int linked = entry;
                    EditPreservingLayout("오프닝 분기 연결", d => linked = DialogueSourceEdits.LinkWakeChoice(d, entry, optionIndex, targetEntry));
                    Selected = linked;
                    return;
                }

                if (port == PortKind.WakeLine)
                {
                    if (targetNode.Kind == NodeKind.Option)
                    {
                        int optEntry = targetNode.Entry, optIndex = targetNode.OptionIndex;
                        int attached = optEntry;
                        EditPreservingLayout("독백에 장소 선택 연결", d => attached = DialogueSourceEdits.AttachWakeChoice(d, entry, optEntry, optIndex));
                        Selected = attached;
                        return;
                    }
                    int targetEntry = targetNode.Entry;
                    EditPreservingLayout("오프닝 대사 연결", d => DialogueSourceEdits.LinkLine(d, entry, targetEntry));
                    return;
                }
                return;
            }

            // 빈 곳에 놓으면(최소 끌기 거리 이상) 기존 연결을 끊는다.
            if (Vector2.Distance(p, _linkStartMouse) < 6f || !HasExistingLink()) return;
            if (existingEdge == EdgeKind.WakeAttach)
            {
                int detached = entry;
                EditPreservingLayout("장소 선택 연결 끊기", d => detached = DialogueSourceEdits.DetachWakeChoice(d, entry, optionIndex));
                Selected = detached;
                return;
            }
            if (port == PortKind.Choice)
            {
                EditPreservingLayout("연결 끊기", d =>
                {
                    DialogueSourceEntry c = d.Entries[entry];
                    if (existingEdge == EdgeKind.ChoiceEnding) c.Set("ending", "");
                    else if (existingEdge == EdgeKind.ChoiceGoto) c.Set("goto", "");
                    else if (c.Get("goto").Length > 0) c.Set("goto", "");
                    else c.Set("ending", "");
                });
            }
            else if (port == PortKind.WakeOption)
            {
                int unlinked = entry;
                EditPreservingLayout("오프닝 분기 연결 끊기", d => unlinked = DialogueSourceEdits.LinkWakeChoice(d, entry, optionIndex, -1));
                Selected = unlinked;
            }
            else if (port == PortKind.WakeLine)
            {
                EditPreservingLayout("오프닝 대사 연결 끊기", d => DialogueSourceEdits.LinkLine(d, entry, -1));
            }
        }

        /// <summary>
        /// 문서를 고친 뒤에도 모든 노드가 원래 화면 위치·크기·접기 상태를 그대로 유지하도록 상태를 이관한다.
        /// label과 action을 사용하며, Edit 실행 전후의 노드를 내용 기준으로 맞춰 개인 설정에 위치를 기록한다.
        /// </summary>
        private void EditPreservingLayout(string label, Action<DialogueSourceDocument> action)
        {
            var snapshot = new Dictionary<string, (Vector2 pos, bool hasSize, Vector2 size, bool collapsed)>();
            var beforeCounts = new Dictionary<string, int>();
            foreach (Node n in _nodes)
            {
                string id = LayoutIdentity(n, beforeCounts);
                snapshot[id] = (n.Rect.position, n.Sized, n.Rect.size, n.Collapsed);
            }

            Edit?.Invoke(label, action);
            if (_doc == null || _state == null) return;

            Build();
            var afterCounts = new Dictionary<string, int>();
            foreach (Node n in _nodes)
            {
                string id = LayoutIdentity(n, afterCounts);
                if (!snapshot.TryGetValue(id, out var saved)) continue;
                DialogueEditorPrefs.NodeState s = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, true);
                s.Position = saved.pos;
                s.HasPosition = true;
                if (saved.hasSize)
                {
                    s.Size = saved.size;
                    s.HasSize = true;
                }
                s.Collapsed = saved.collapsed;
            }
            DialogueEditorPrefs.Instance.Save();
        }

        /// <summary>
        /// 연결 변경으로 항목 분리나 ID 변경이 일어나도 같은 노드를 찾을 수 있도록 내용 기준 식별 키를 만든다.
        /// n과 counts(중복 순번 기록)를 사용하며, 고유 식별 문자열을 반환한다.
        /// </summary>
        private string LayoutIdentity(Node n, Dictionary<string, int> counts)
        {
            string baseKey;
            if (n.Kind == NodeKind.Terminal)
            {
                baseKey = "T:" + n.Key;
            }
            else if (n.Kind == NodeKind.Option)
            {
                DialogueSourceEntry e = _doc.Entries[n.Entry];
                string text = n.OptionIndex >= 0 && n.OptionIndex < e.Texts.Count ? e.Texts[n.OptionIndex] : e.Text;
                baseKey = "O:" + text;
            }
            else if (n.Kind == NodeKind.Choice)
            {
                baseKey = "C:" + _doc.Entries[n.Choice].Text;
            }
            else if (n.Kind == NodeKind.Reply)
            {
                baseKey = "R:" + _doc.Entries[n.Choice].Text + "|" + _doc.Entries[n.Entry].Text;
            }
            else
            {
                DialogueSourceEntry e = _doc.Entries[n.Entry];
                baseKey = "N:" + e.Section + ":" + e.Text;
            }
            counts.TryGetValue(baseKey, out int seq);
            counts[baseKey] = seq + 1;
            return baseKey + "#" + seq;
        }

        /// <summary>
        /// 우클릭한 곳에 맞는 메뉴를 띄운다. 빈 곳은 새 항목, 노드 머리는 노드 동작, 선택지와 반응은 그 줄의 동작이다.
        /// p(화면 위치)와 editable을 사용하며, 고른 동작은 Edit나 DeleteRequested로 넘긴다.
        /// </summary>
        private void ContextMenu(Vector2 p, bool editable)
        {
            var menu = new GenericMenu();
            for (int k = _nodes.Count - 1; k >= 0; k--)
            {
                Node n = _nodes[k];
                if (!ToView(n.Rect).Contains(p)) continue;
                if (n.Entry < 0) return;
                Item hit = ItemAt(n, p);
                int entry = hit != null ? hit.Entry : n.Entry;
                Selected = entry;
                BuildEntryMenu(menu, entry, editable);
                menu.AddSeparator("");
                DialogueEditorPrefs.NodeState state = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, false);
                bool collapsed = state != null && state.Collapsed;
                menu.AddItem(new GUIContent(collapsed ? "펼치기" : "접기"), false, () =>
                {
                    DialogueEditorPrefs.NodeState s = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, true);
                    s.Collapsed = !s.Collapsed;
                    DialogueEditorPrefs.Instance.Save();
                });
                if (n.Sized)
                    menu.AddItem(new GUIContent("크기 자동으로"), false, () =>
                    {
                        DialogueEditorPrefs.NodeState s = DialogueEditorPrefs.Instance.NodeOf(_state, n.Key, true);
                        s.HasSize = false;
                        DialogueEditorPrefs.Instance.Save();
                    });
                menu.ShowAsContext();
                return;
            }

            Vector2 at = ToGraph(p);
            if (_doc.IsFlagDocument)
            {
                AddCreate(menu, editable, "플래그·파편(flag) 추가", DialogueSourceDocument.SECTION_FLAG, at);
            }
            else if (_doc.IsUiDocument)
            {
                AddCreate(menu, editable, "UI 문구(ui) 추가", DialogueSourceDocument.SECTION_UI, at);
            }
            else
            {
                AddCreate(menu, editable, "장면 추가", DialogueSourceDocument.SECTION_SCENE, at);
                AddCreate(menu, editable, "결말 추가", DialogueSourceDocument.SECTION_ENDING, at);
                AddCreate(menu, editable, "독백·문구 줄(line) 추가", DialogueSourceDocument.SECTION_LINE, at);
                AddCreate(menu, editable, "오프닝 장소 선택(wake_choice) 추가", DialogueSourceDocument.SECTION_WAKE_CHOICE, at);
                AddCreate(menu, editable, "필드 대사(talk) 추가", DialogueSourceDocument.SECTION_TALK, at);
                AddCreate(menu, editable, "조합 문구(fusion) 추가", DialogueSourceDocument.SECTION_FUSION, at);
            }
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("모두 보기 (F)"), false, FrameAll);
            menu.AddItem(new GUIContent("자동 배치로 되돌리기"), false, () =>
            {
                _state.Nodes.ForEach(s => s.HasPosition = false);
                DialogueEditorPrefs.Instance.Save();
            });
            menu.AddItem(new GUIContent("모든 노드 크기 자동으로"), false, () =>
            {
                _state.Nodes.ForEach(s => s.HasSize = false);
                DialogueEditorPrefs.Instance.Save();
            });
            menu.ShowAsContext();
        }

        /// <summary>
        /// 새 2단계 항목 메뉴 줄을 더한다. 만든 노드는 우클릭한 자리에 두고 선택한다.
        /// menu, editable, label, section, at(노드 좌표)을 사용한다.
        /// </summary>
        private void AddCreate(GenericMenu menu, bool editable, string label, string section, Vector2 at)
        {
            if (!editable) { menu.AddDisabledItem(new GUIContent(label)); return; }
            menu.AddItem(new GUIContent(label), false, () =>
            {
                int created = -1;
                Edit?.Invoke(label, d => created = DialogueSourceEdits.AddTop(d, section, Selected >= 0 && Selected < d.Entries.Count ? Selected : -1));
                if (created < 0) return;
                Place(KeyOf(_doc, created), at);
                Selected = created;
            });
        }

        /// <summary>
        /// 항목 종류에 맞는 추가, 이동, 연결 끊기, 삭제 메뉴 줄을 더한다.
        /// menu, entry, editable을 사용한다.
        /// </summary>
        private void BuildEntryMenu(GenericMenu menu, int entry, bool editable)
        {
            DialogueSourceEntry e = _doc.Entries[entry];
            var items = new List<(string label, Action<DialogueSourceDocument> action, Func<int> select)>();
            if (e.Section == DialogueSourceDocument.SECTION_SCENE)
            {
                int added = -1;
                items.Add(("선택지 추가", d => added = DialogueSourceEdits.AddChoice(d, entry), () => added));
            }
            if (e.Section == DialogueSourceDocument.SECTION_CHOICE)
            {
                int added = -1;
                items.Add(("반응 추가", d => added = DialogueSourceEdits.AddReply(d, entry, -1), () => added));
                if (e.Get("goto").Length > 0) items.Add(("이동 대상(goto) 비우기", d => d.Entries[entry].Set("goto", ""), () => entry));
                if (e.Get("ending").Length > 0) items.Add(("결말 연결(ending) 비우기", d => d.Entries[entry].Set("ending", ""), () => entry));
            }
            if (e.Section == DialogueSourceDocument.SECTION_REPLY)
            {
                int choice = entry - 1;
                while (choice >= 0 && _doc.Entries[choice].Section == DialogueSourceDocument.SECTION_REPLY) choice--;
                int added = -1;
                items.Add(("아래에 반응 추가", d => added = DialogueSourceEdits.AddReply(d, choice, entry), () => added));
                if (choice >= 0 && _doc.Entries[choice].Get("goto").Length > 0)
                    items.Add(("이동 대상(goto) 비우기", d => d.Entries[choice].Set("goto", ""), () => choice));
                if (choice >= 0 && _doc.Entries[choice].Get("ending").Length > 0)
                    items.Add(("결말 연결(ending) 비우기", d => d.Entries[choice].Set("ending", ""), () => choice));
            }
            if ((e.Section == DialogueSourceDocument.SECTION_WAKE_CHOICE
                || (e.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(e.Id)))
                && e.Get("goto").Length > 0)
            {
                items.Add(("이동 대상(goto) 비우기", d => d.Entries[entry].Set("goto", ""), () => entry));
            }
            int moved = entry;
            items.Add(("위로", d => moved = MoveEntry(d, entry, -1), () => moved));
            items.Add(("아래로", d => moved = MoveEntry(d, entry, 1), () => moved));

            foreach (var item in items)
            {
                if (!editable) { menu.AddDisabledItem(new GUIContent(item.label)); continue; }
                var captured = item;
                menu.AddItem(new GUIContent(captured.label), false, () =>
                {
                    EditPreservingLayout(captured.label, captured.action);
                    Selected = captured.select();
                });
            }
            menu.AddSeparator("");
            if (editable) menu.AddItem(new GUIContent("삭제 (Delete)"), false, () => DeleteRequested?.Invoke(entry));
            else menu.AddDisabledItem(new GUIContent("삭제 (Delete)"));
        }

        /// <summary>
        /// 항목 종류에 맞게 한 칸 옮긴다. 2단계 항목은 묶음째, 선택지는 같은 장면 안, 반응은 같은 선택지 안에서 옮긴다.
        /// d, entry, direction을 사용하며, 옮긴 뒤의 위치를 반환한다.
        /// </summary>
        public static int MoveEntry(DialogueSourceDocument d, int entry, int direction)
        {
            string section = d.Entries[entry].Section;
            if (DialogueSourceDocument.IsTopSection(section)) return DialogueSourceEdits.MoveTop(d, entry, direction);
            if (section == DialogueSourceDocument.SECTION_CHOICE) return DialogueSourceEdits.MoveChoice(d, entry, direction);
            return DialogueSourceEdits.MoveReply(d, entry, direction);
        }

        // ---------------------------------------------------------------- 찾기

        /// <summary>
        /// 항목을 보여 주는 노드를 찾는다. 반응 줄이면 그 줄이 든 반응 노드다.
        /// entry를 사용하며, 노드 또는 null을 반환한다.
        /// </summary>
        private Node NodeContaining(int entry)
        {
            foreach (Node n in _nodes)
            {
                if (n.Entry == entry) return n;
                foreach (Item item in n.Items) if (item.Entry == entry) return n;
            }
            return null;
        }

        /// <summary>
        /// 2단계 항목 위치로 그 노드를 찾는다. 장소 선택처럼 노드가 여럿이면 첫 노드다.
        /// entry를 사용하며, 노드 또는 null을 반환한다.
        /// </summary>
        private Node NodeOfEntry(int entry)
        {
            if (entry < 0) return null;
            foreach (Node n in _nodes) if (n.Entry == entry && (n.Kind == NodeKind.Top || n.Kind == NodeKind.Option)) return n;
            return null;
        }

        /// <summary>
        /// 키로 노드를 찾는다.
        /// key를 사용하며, 노드 또는 null을 반환한다.
        /// </summary>
        private Node NodeOfKey(string key)
        {
            foreach (Node n in _nodes) if (n.Key == key) return n;
            return null;
        }

        /// <summary>
        /// 두 사각형을 모두 덮는 사각형을 구한다.
        /// a와 b를 사용하며, 합친 사각형을 반환한다.
        /// </summary>
        private static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
    }
}
