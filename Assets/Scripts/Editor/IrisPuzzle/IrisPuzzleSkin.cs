using System.Collections.Generic;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>눈 퍼즐 편집 창의 색과 글자, 단추 모양. Unity의 밝은 테마에서도 눈 그림에 맞춘 어두운 색을 쓴다.</summary>
    internal static class IrisPuzzleSkin
    {
        internal const float ROW = 28f;
        private const float RADIUS = 6f;
        internal static readonly Color Header = new Color(0.082f, 0.086f, 0.094f);
        internal static readonly Color Panel = new Color(0.098f, 0.102f, 0.112f);
        internal static readonly Color Line = new Color(1f, 1f, 1f, 0.07f);
        internal static readonly Color Bright = new Color(0.93f, 0.94f, 0.95f);
        internal static readonly Color Dim = new Color(0.6f, 0.62f, 0.66f);
        internal static readonly Color Good = new Color(0.45f, 0.94f, 0.89f);
        internal static readonly Color Warning = new Color(1f, 0.8f, 0.3f);
        internal static readonly Color Bad = new Color(1f, 0.42f, 0.38f);
        private static readonly Color CardBack = new Color(0.135f, 0.14f, 0.152f);
        private static readonly Color Well = new Color(0.075f, 0.078f, 0.086f);
        private static readonly Color Control = new Color(0.2f, 0.207f, 0.224f);
        private static readonly Color ControlHover = new Color(0.255f, 0.264f, 0.285f);
        private static readonly Color Chosen = new Color(0.14f, 0.34f, 0.335f);
        private static readonly Color OnGood = new Color(0.04f, 0.13f, 0.125f);

        private static readonly Dictionary<(int, Color, bool, TextAnchor, bool), GUIStyle> Texts = new Dictionary<(int, Color, bool, TextAnchor, bool), GUIStyle>();
        private static GUIStyle _card;
        private static GUIStyle _stack;

        /// <summary>크기 size, 색 color, 굵기 bold, 맞춤 anchor, 줄바꿈 wrap에 맞는 글자 모양을 반환한다. 만든 것은 다시 쓴다.</summary>
        internal static GUIStyle Text(int size, Color color, bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
        {
            if (Texts.TryGetValue((size, color, bold, anchor, wrap), out GUIStyle style)) return style;
            style = new GUIStyle(bold ? EditorStyles.boldLabel : EditorStyles.label)
            {
                fontSize = size,
                alignment = anchor,
                wordWrap = wrap,
                clipping = TextClipping.Clip,
                padding = new RectOffset(),
                margin = new RectOffset()
            };
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
            Texts[(size, color, bold, anchor, wrap)] = style;
            return style;
        }

        /// <summary>자리 rect를 모서리 반지름 radius로 둥글려 color로 채운다.</summary>
        internal static void Fill(Rect rect, Color color, float radius) => Shape(rect, color, 0f, radius);

        /// <summary>자리 rect의 안쪽 가장자리에 굵기 width의 color 테두리를 두른다.</summary>
        internal static void Frame(Rect rect, Color color, float width, float radius) => Shape(rect, color, width, radius);

        /// <summary>옆 칸의 너비를 채우는 높이 height의 자리를 잡아 반환한다.</summary>
        internal static Rect Row(float height) => GUILayoutUtility.GetRect(10f, 10000f, height, height);

        /// <summary>content가 그리는 판들을 옆 칸의 좌우 여백 안에 세로로 쌓는다.</summary>
        internal static void Stack(System.Action content)
        {
            _stack ??= new GUIStyle { padding = new RectOffset(12, 12, 0, 0) };
            using (new EditorGUILayout.VerticalScope(_stack)) content();
        }

        /// <summary>둥근 판 하나를 깔고 그 안에 제목 title과 content가 그리는 것을 넣는다. height가 0보다 크면 내용과 상관없이 그 높이다.</summary>
        internal static void Card(string title, System.Action content, float height = 0f)
        {
            _card ??= new GUIStyle { padding = new RectOffset(14, 14, 12, 14), margin = new RectOffset(0, 0, 0, 10) };
            using (var scope = height > 0f ? new EditorGUILayout.VerticalScope(_card, GUILayout.Height(height)) : new EditorGUILayout.VerticalScope(_card))
            {
                Fill(scope.rect, CardBack, 8f);
                GUI.Label(Row(16f), title, Text(11, Dim));
                GUILayout.Space(8f);
                content();
            }
        }

        /// <summary>자리 rect에 글 label의 단추를 그리고 눌렸는지 반환한다. main이 참이면 가장 중요한 단추의 색이다.</summary>
        internal static bool Button(Rect rect, GUIContent label, bool main = false)
        {
            Back(rect, main && GUI.enabled ? Good : Control, main && GUI.enabled ? Color.Lerp(Good, Color.white, 0.3f) : ControlHover);
            GUI.Label(rect, label.text, Text(12, !GUI.enabled ? Dim : main ? OnGood : Bright, false, TextAnchor.MiddleCenter));
            return Press(rect, label.tooltip);
        }

        /// <summary>자리 rect에 고른 값 label과 아래 화살표를 그리고 눌렸는지 반환한다.</summary>
        internal static bool Dropdown(Rect rect, string label)
        {
            Back(rect, Control, ControlHover);
            GUI.Label(new Rect(rect.x + 10f, rect.y, rect.width - 30f, rect.height), label, Text(12, Bright));
            GUI.Label(new Rect(rect.xMax - 20f, rect.y, 12f, rect.height), "▾", Text(11, Dim, false, TextAnchor.MiddleCenter));
            return Press(rect, "");
        }

        /// <summary>자리 rect를 나눠 labels를 나란히 놓고 고른 번호를 반환한다. chosen은 지금 번호, dots는 글 앞의 색 점이다. null이거나 투명한 색이면 점이 없다.</summary>
        internal static int Segments(Rect rect, int chosen, string[] labels, Color[] dots = null)
        {
            Fill(rect, Well, RADIUS);
            float width = (rect.width - 4f) / labels.Length;
            int result = chosen;
            for (int i = 0; i < labels.Length; i++)
            {
                var spot = new Rect(rect.x + 2f + width * i, rect.y + 2f, width, rect.height - 4f);
                if (i == chosen) Fill(spot, GUI.enabled ? Chosen : Control, RADIUS - 1f);
                else if (Hovers(spot)) Fill(spot, Control, RADIUS - 1f);
                GUIStyle style = Text(12, i == chosen && GUI.enabled ? Bright : Dim, false, TextAnchor.MiddleCenter);
                Rect text = spot;
                if (dots != null && dots[i].a > 0f)
                {
                    const float DOT = 8f;
                    float left = spot.center.x - (style.CalcSize(new GUIContent(labels[i])).x + DOT + 6f) / 2f;
                    Fill(new Rect(left, spot.center.y - DOT / 2f, DOT, DOT), dots[i], DOT / 2f);
                    text.x += (DOT + 6f) / 2f;
                }
                GUI.Label(text, labels[i], style);
                if (Press(spot, "")) result = i;
            }
            return result;
        }

        /// <summary>자리 spot의 왼쪽 위에서 시작하는 한 줄 알림 message를 글 길이에 맞춰 color 색으로 그린다. tooltip은 도움말이다.</summary>
        internal static void Notice(Rect spot, string message, Color color, string tooltip = "")
        {
            GUIStyle style = Text(11, Color.Lerp(color, Color.white, 0.45f));
            spot.width = style.CalcSize(new GUIContent(message)).x + 30f;
            Fill(spot, CardBack, 5f);
            Fill(new Rect(spot.x + 10f, spot.center.y - 3f, 6f, 6f), color, 3f);
            GUI.Label(new Rect(spot.x + 22f, spot.y, spot.width - 22f, spot.height), new GUIContent(message, tooltip), style);
        }

        /// <summary>조작 key와 하는 일 action의 짝 hints를 자리 area의 가운데에 한 줄로 그린다.</summary>
        internal static void Hints(Rect area, params (string key, string action)[] hints)
        {
            const float PAD = 7f;
            const float GAP = 16f;
            GUIStyle keys = Text(10, Bright, false, TextAnchor.MiddleCenter);
            GUIStyle actions = Text(11, Dim);
            float total = -GAP;
            foreach (var (key, action) in hints)
                total += keys.CalcSize(new GUIContent(key)).x + PAD * 3f + actions.CalcSize(new GUIContent(action)).x + GAP;
            float x = area.center.x - total / 2f;
            foreach (var (key, action) in hints)
            {
                var cap = new Rect(x, area.y, keys.CalcSize(new GUIContent(key)).x + PAD * 2f, area.height);
                Fill(cap, Control, 4f);
                GUI.Label(cap, key, keys);
                float width = actions.CalcSize(new GUIContent(action)).x;
                GUI.Label(new Rect(cap.xMax + PAD, area.y, width + 2f, area.height), action, actions);
                x = cap.xMax + PAD + width + GAP;
            }
        }

        /// <summary>도구 단추의 바탕을 rect에 그린다. 고른 것 chosen이면 색을 채우고 테두리를 두르며, 아니면 마우스가 올라올 때만 보인다.</summary>
        internal static void Tile(Rect rect, bool chosen)
        {
            Fill(rect, chosen ? Chosen : Hovers(rect) ? Control : Color.clear, RADIUS);
            if (chosen) Frame(rect, Good, 1.5f, RADIUS);
        }

        /// <summary>자리 rect를 덮는 보이지 않는 단추를 놓고 눌렸는지 반환한다. tooltip은 도움말이다.</summary>
        internal static bool Press(Rect rect, string tooltip)
        {
            if (GUI.enabled) EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
            return GUI.Button(rect, new GUIContent("", tooltip), GUIStyle.none);
        }

        /// <summary>쓸 수 있는 자리 rect 위에 마우스가 있는지 반환한다.</summary>
        private static bool Hovers(Rect rect) => GUI.enabled && rect.Contains(Event.current.mousePosition);

        /// <summary>단추 자리 rect를 평소에는 idle, 마우스가 올라오면 hover로 채운다. 쓸 수 없으면 옅게 칠한다.</summary>
        private static void Back(Rect rect, Color idle, Color hover)
        {
            if (!GUI.enabled) idle.a = 0.45f;
            Fill(rect, Hovers(rect) ? hover : idle, RADIUS);
        }

        /// <summary>둥근 네모 rect를 color로 그린다. width가 0이면 안을 채우고 아니면 그 굵기의 테두리만 그린다.</summary>
        private static void Shape(Rect rect, Color color, float width, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, width, radius);
        }
    }
}
