using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>게임에서 읽은 진행 순서를 분기 도표로 배치하고 화면 이동과 선택을 처리한다.</summary>
    internal sealed class DialogueCanvas
    {
        private const float WIDTH = 300;
        private const float GAP = 52;
        private static readonly Color Gold = new Color(1f, 0.8f, 0.25f);
        private static readonly Color Blue = new Color(0.55f, 0.75f, 1f);
        private static readonly Color Teal = new Color(0.16f, 0.46f, 0.46f);

        private readonly IReadOnlyList<DialogueFlow.Row> _rows;
        private readonly Rect[] _nodes;
        private Vector2 _pan;
        private Vector2 _size;
        private float _zoom = 0.92f;
        private bool _center = true;
        private int _drag = -2;
        private int _focus = -1;

        /// <summary>대화 행과 비교 표시 여부를 받아 카드 영역을 만들고 처음 위치를 정한다.</summary>
        internal DialogueCanvas(IReadOnlyList<DialogueFlow.Row> rows, bool compare)
        {
            _rows = rows;
            _nodes = new Rect[rows.Count];
            if (rows.Count > 0) Place(0, 0, 0, compare);
        }

        /// <summary>자식 경로를 가로로 나누고 부모를 가운데 배치한 뒤 이 경로의 전체 폭을 반환한다.</summary>
        private float Place(int index, float x, float y, bool compare)
        {
            var row = _rows[index];
            float height = row.Branch ? 40 : row.Id == 0 ? 65 : compare ? 152 : 100;
            float width = 0;
            for (int i = index + 1; i < _rows.Count; i++)
            {
                if (_rows[i].Parent != index) continue;
                if (width > 0) width += GAP;
                width += Place(i, x + width, y + height + GAP, compare);
            }
            width = Mathf.Max(width, WIDTH);
            _nodes[index] = new Rect(x + (width - WIDTH) / 2, y, WIDTH, height);
            return width;
        }

        /// <summary>지정한 행을 읽을 수 있는 배율로 화면 중앙에 표시하도록 예약한다.</summary>
        internal void Focus(int index) => _focus = index;

        /// <summary>카드 좌표 전체를 포함하는 배율과 화면 원점을 계산한다.</summary>
        internal void Fit()
        {
            if (_nodes.Length == 0) return;
            Vector2 min = new Vector2(_nodes.Min(n => n.x), _nodes.Min(n => n.y));
            Vector2 max = new Vector2(_nodes.Max(n => n.xMax), _nodes.Max(n => n.yMax));
            _zoom = Mathf.Clamp(Mathf.Min((_size.x - 40) / (max.x - min.x), (_size.y - 40) / (max.y - min.y)), 0.07f, 1.2f);
            _pan = (_size - (min + max) * _zoom) / 2;
            _center = false;
        }

        /// <summary>도표 영역에 연결선과 카드를 그리고 클릭한 대사 번호를 반환한다.</summary>
        internal int Draw(Rect area, int selected, Func<int, string[]> content)
        {
            if (_nodes.Length == 0) return -1;
            GUI.BeginGroup(area);
            var viewport = new Rect(Vector2.zero, area.size);
            if (area.width > 10 && area.height > 10)
            {
                _size = area.size;
                if (_center) _pan = new Vector2(area.width / 2 - _nodes[0].center.x * _zoom, 32);
                _center = false;
                if (_focus >= 0 && _focus < _nodes.Length)
                {
                    _zoom = Mathf.Max(_zoom, 0.86f);
                    _pan = area.size / 2 - _nodes[_focus].center * _zoom;
                    _focus = -1;
                }
            }
            int clicked = HandleInput(viewport);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(viewport, new Color(0.15f, 0.15f, 0.16f));
                float grid = Mathf.Max(12, 32 * _zoom);
                Color line = new Color(1, 1, 1, 0.045f);
                for (float x = _pan.x % grid; x < area.width; x += grid) EditorGUI.DrawRect(new Rect(x, 0, 1, area.height), line);
                for (float y = _pan.y % grid; y < area.height; y += grid) EditorGUI.DrawRect(new Rect(0, y, area.width, 1), line);
                for (int i = 0; i < _nodes.Length; i++)
                {
                    var row = _rows[i];
                    if (row.Parent >= 0) Edge(row.Parent, i, false, selected);
                    if (row.Link >= 0) Edge(i, row.Link, true, selected);
                }
                for (int i = 0; i < _nodes.Length; i++)
                    if (ScreenRect(i).Overlaps(viewport)) Card(i, content(i), i == selected);
                GUI.Label(new Rect(10, area.height - 24, 72, 20), $"{_zoom:P0}", EditorStyles.whiteMiniLabel);
            }
            GUI.EndGroup();
            return clicked;
        }

        /// <summary>마우스 휠과 드래그로 확대율, 원점, 카드 위치를 바꾸고 선택한 행 또는 -1을 반환한다.</summary>
        private int HandleInput(Rect viewport)
        {
            Event e = Event.current;
            Vector2 point = e.mousePosition;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (viewport.Contains(point) && e.type == EventType.ScrollWheel)
            {
                float previous = _zoom;
                _zoom = Mathf.Clamp(_zoom * Mathf.Pow(1.08f, -e.delta.y), 0.07f, 2);
                _pan = point - (point - _pan) * (_zoom / previous);
                e.Use();
            }
            if (viewport.Contains(point) && e.type == EventType.MouseDown && e.button <= 2)
            {
                _drag = -1;
                if (e.button == 0)
                    for (int i = _nodes.Length - 1; i >= 0; i--)
                        if (ScreenRect(i).Contains(point)) { _drag = i; break; }
                GUIUtility.hotControl = id;
                GUIUtility.keyboardControl = 0;
                if (e.clickCount == 2 && _drag >= 0) Focus(_drag);
                e.Use();
                return _drag;
            }
            if (GUIUtility.hotControl == id && e.type == EventType.MouseDrag)
            {
                if (_drag >= 0) _nodes[_drag].position += e.delta / _zoom;
                else _pan += e.delta;
                e.Use();
            }
            if (GUIUtility.hotControl == id && e.rawType == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                _drag = -2;
                e.Use();
            }
            return -1;
        }

        /// <summary>행 번호의 도표 위치와 크기를 화면 좌표로 변환한다.</summary>
        private Rect ScreenRect(int index) => new Rect(_pan + _nodes[index].position * _zoom, _nodes[index].size * _zoom);

        /// <summary>두 행을 곡선 화살표로 잇고 우회 경로와 선택 경로의 색을 구분한다.</summary>
        private void Edge(int from, int to, bool side, int selected)
        {
            Rect a = ScreenRect(from);
            Rect b = ScreenRect(to);
            bool up = a.y > b.y;
            Vector2 dir = side ? (up ? Vector2.left : Vector2.right) : Vector2.up;
            Vector2 start = side ? a.center + dir * a.width / 2 : new Vector2(a.center.x, a.yMax);
            Vector2 end = side ? b.center + dir * b.width / 2 : new Vector2(b.center.x, b.y);
            float bend = (side ? 92 : 34) * _zoom;
            Color color = selected == from || selected == to ? Gold : side ? new Color(0.8f, 0.6f, 1f) : Blue;
            Handles.DrawBezier(start, end, start + dir * bend, end + (side ? dir : -dir) * bend, color, null, 2);
            Vector2 back = (side ? dir : -dir) * Mathf.Clamp(9 * _zoom, 3, 14);
            Vector2 normal = new Vector2(-back.y, back.x) * 0.55f;
            using (new Handles.DrawingScope(color))
                Handles.DrawAAConvexPolygon(end, end + back + normal, end + back - normal);
        }

        /// <summary>행과 언어별 문구를 사용해 머리글, 원문, 번역과 연결 이벤트를 그린다.</summary>
        private void Card(int index, string[] lines, bool selected)
        {
            Rect rect = ScreenRect(index);
            var row = _rows[index];
            Color header = row.Branch ? new Color(0.74f, 0.38f, 0.08f) : row.Id == 0 ? Teal :
                row.Title.Contains("수사관") ? new Color(0.24f, 0.46f, 0.28f) : new Color(0.22f, 0.36f, 0.58f);
            if (selected) EditorGUI.DrawRect(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), Gold);
            EditorGUI.DrawRect(rect, new Color(0.22f, 0.22f, 0.24f));
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, (row.Branch ? 40 : 27) * _zoom), header);
            if (_zoom < 0.28f) return;
            var style = new GUIStyle(EditorStyles.whiteLabel) { fontSize = Mathf.RoundToInt(13 * _zoom), clipping = TextClipping.Clip, fontStyle = FontStyle.Bold };
            Rect label = new Rect(rect.x + 9 * _zoom, rect.y, rect.width - 18 * _zoom, (row.Branch ? 40 : 27) * _zoom);
            GUI.Label(label, row.Title, style);
            if (row.Branch) return;
            style.fontStyle = FontStyle.Normal;
            style.wordWrap = true;
            style.alignment = TextAnchor.UpperLeft;
            label.y = rect.y + 32 * _zoom;
            label.height = 44 * _zoom;
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) style.normal.textColor = new Color(0.65f, 0.87f, 1f);
                GUI.Label(label, new GUIContent(lines[i], lines[i]), style);
                label.y += 52 * _zoom;
            }
            label.y = rect.yMax - 21 * _zoom;
            label.height = 19 * _zoom;
            style.fontSize = Mathf.RoundToInt(11 * _zoom);
            style.normal.textColor = new Color(0.6f, 0.83f, 0.72f);
            GUI.Label(label, row.Method + "()", style);
        }
    }
}
