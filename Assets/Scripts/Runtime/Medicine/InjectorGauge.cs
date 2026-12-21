using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>목 뒤 포트를 기준으로 압력계, 움직이는 피스톤과 남은 약액을 한 면에 그린다.</summary>
    public sealed class InjectorGauge : BaseMeshEffect
    {
        private const int SIDES = 64;
        private const float BAR_LEFT = -956f;
        private const float BAR_RIGHT = -356f;
        private const float BAR_Y = 177f;

        [Header("펜선과 신호")]
        [SerializeField] private Color _ink = new Color(0.035f, 0.031f, 0.027f);
        [SerializeField] private Color _paper = new Color(0.98f, 0.94f, 0.85f);
        [SerializeField] private Color _liquid = new Color(0.49f, 0.82f, 1f);
        [SerializeField] private Color _stable = new Color(0.45f, 0.95f, 0.76f);
        [SerializeField] private Color _warning = new Color(1f, 0.46f, 0.36f);
        [SerializeField, Range(40f, 150f)] private float _travel = 125f;

        private float _min;
        private float _max;
        private float _pressure;
        private float _dose;
        private float _connection;
        private Vector2 _origin;
        private float _scale;

        /// <summary>low와 high를 압력 막대에서 정상으로 표시할 양쪽 경계로 저장한다.</summary>
        internal void SetRange(float low, float high)
        {
            _min = low;
            _max = high;
        }

        /// <summary>pressure가 안정 구간에 있는지, 과압인지에 따라 표시할 잉크색을 반환한다.</summary>
        internal Color Signal(float pressure) => pressure > _max ? _warning : pressure >= _min ? _stable : _paper;

        /// <summary>연결 비율 connection, 압력 pressure, 주입 비율 dose의 변경을 반영할 때만 메시를 갱신한다.</summary>
        internal void Draw(float connection, float pressure, float dose)
        {
            if (connection == _connection && pressure == _pressure && dose == _dose) return;
            _connection = connection;
            _pressure = pressure;
            _dose = dose;
            graphic.SetVerticesDirty();
        }

        /// <summary>mesh를 비우고 편집기에 배치한 면의 피벗에 포트가 맞도록 계기와 주입기를 그린다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!IsActive()) return;
            _scale = graphic.rectTransform.rect.width / 1200f;
            _origin = Vector2.zero;
            Color lamp = _dose >= 1f ? _stable : Signal(_pressure);
            DrawPressure(mesh, lamp);
            DrawSocket(mesh, lamp);
            _origin.x -= _travel * (1f - _connection) * _scale;
            DrawCartridge(mesh, lamp);
        }

        /// <summary>mesh에 안정 구간과 현재 압력을 그린다. 눈금 위의 삼각형과 세로선이 lamp 색을 따른다.</summary>
        private void DrawPressure(VertexHelper mesh, Color lamp)
        {
            float left = Mathf.Lerp(BAR_LEFT, BAR_RIGHT, _min);
            float right = Mathf.Lerp(BAR_LEFT, BAR_RIGHT, _max);
            float x = Mathf.Lerp(BAR_LEFT, BAR_RIGHT, _pressure);
            Bar(mesh, BAR_LEFT, BAR_RIGHT, BAR_Y, 2f, Alpha(_paper, 0.65f));
            Bar(mesh, left, right, BAR_Y, 30f, Alpha(_stable, 0.25f));
            Bar(mesh, left, right, BAR_Y + 15f, 2f, _stable);
            Bar(mesh, left, right, BAR_Y - 15f, 2f, _stable);
            for (int i = 0; i <= 30; i++)
            {
                float tick = Mathf.Lerp(BAR_LEFT, BAR_RIGHT, i / 30f);
                Bar(mesh, tick - 1, tick + 1, BAR_Y, i % 5 == 0 ? 24 : 9, Alpha(_paper, 0.8f));
            }
            Bar(mesh, x - 8, x + 8, BAR_Y, 51, Alpha(lamp, 0.15f));
            Bar(mesh, x - 3, x + 3, BAR_Y, 51, lamp);
            Quad(mesh, new Vector2(x - 10, BAR_Y + 35), new Vector2(x + 10, BAR_Y + 35),
                new Vector2(x, BAR_Y + 22), new Vector2(x, BAR_Y + 22), lamp);
        }

        /// <summary>mesh에 목 뒤 접점의 네 조준 호와 주입량에 따라 채워지는 lamp 색 원호를 그린다.</summary>
        private void DrawSocket(VertexHelper mesh, Color lamp)
        {
            for (int i = 0; i < 4; i++)
            {
                float start = i / 4f + 0.048f;
                Arc(mesh, start, start + 0.154f, 78, 8, _ink);
                Arc(mesh, start, start + 0.154f, 78, 3, _liquid);
            }
            Arc(mesh, 0, 1, 54, 8, _ink);
            Arc(mesh, 0, _dose, 54, 6, _stable);
            Arc(mesh, 0, 1, 19, 5, lamp);
            if (_connection < 1f)
                for (int i = 0; i < 4; i++)
                    Bar(mesh, -118 + i * 23, -107 + i * 23, 0, 3, _liquid);
        }

        /// <summary>mesh에 금속 결합부와 밀대, 주입 비율에 따른 잔량을 그리고 lamp 색으로 상태를 나타낸다.</summary>
        private void DrawCartridge(VertexHelper mesh, Color lamp)
        {
            float piston = Mathf.Lerp(-663, -317, _dose);
            Bar(mesh, -327, 4, 0, 22, _ink);
            Bar(mesh, -327, 4, 0, 10, _paper);
            Bar(mesh, -287, 0, 0, 4, _liquid);
            Casing(mesh, -62, -6, 32);
            Casing(mesh, -32, -17, 42);
            Casing(mesh, -265, -213, 42);
            Casing(mesh, -307, -249, 68);
            for (int i = 0; i < 5; i++) Bar(mesh, -293 + i * 8, -290 + i * 8, 0, 46, _paper);

            Bar(mesh, piston - 218, piston, 0, 30, _paper);
            Bar(mesh, piston - 218, piston, 0, 20, _ink);
            Casing(mesh, piston - 234, piston - 205, 103);
            Casing(mesh, -700, -291, 107);
            Bar(mesh, piston, -310, 0, 75, Alpha(_liquid, 0.75f));
            Bar(mesh, piston, -310, 23, 4, _liquid);
            for (int i = 0; i <= 16; i++)
            {
                float x = -651 + 20 * i;
                float h = i % 4 == 0 ? 28 : 14;
                Bar(mesh, x, x + 2, -38 + h / 2, h, _paper);
            }
            Bar(mesh, piston - 14, piston, 0, 86, _paper);
            Bar(mesh, piston - 10, piston - 5, 0, 86, _ink);
            Casing(mesh, -719, -692, 146);
            Casing(mesh, -312, -290, 119);
            Bar(mesh, -306, -296, 0, 82, lamp);
        }

        /// <summary>mesh에 좌우 범위 left, right와 높이 height로 검은 면과 밝은 외곽선을 겹친 금속 부품을 더한다.</summary>
        private void Casing(VertexHelper mesh, float left, float right, float height)
        {
            Bar(mesh, left - 3, right + 3, 0, height + 6, _ink);
            Bar(mesh, left, right, 0, height, _paper);
            Bar(mesh, left + 3, right - 3, 0, height - 7, _ink);
        }

        /// <summary>mesh의 중심 기준 왼쪽 left부터 오른쪽 right까지 높이 h의 가로 면을 y 위치에 color로 더한다.</summary>
        private void Bar(VertexHelper mesh, float left, float right, float y, float h, Color color)
        {
            float half = h * 0.5f;
            Quad(mesh, new Vector2(left, y - half), new Vector2(left, y + half),
                new Vector2(right, y + half), new Vector2(right, y - half), color);
        }

        /// <summary>한 바퀴에서 start부터 end까지 해당하는 원호를 radius 반경에 width 두께와 color 색으로 mesh에 추가한다.</summary>
        private void Arc(VertexHelper mesh, float start, float end, float radius, float width, Color color)
        {
            float inner = radius - width * 0.5f;
            float outer = inner + width;
            Vector2 a = Direction(start);
            int steps = Mathf.CeilToInt((end - start) * SIDES);
            for (int i = 1; i <= steps; i++)
            {
                Vector2 b = Direction(Mathf.Lerp(start, end, (float)i / steps));
                Quad(mesh, a * inner, a * outer, b * outer, b * inner, color);
                a = b;
            }
        }

        /// <summary>시계 방향 회전량 turn을 받아 열두 시를 기준으로 한 단위 방향을 반환한다.</summary>
        private static Vector2 Direction(float turn)
        {
            float angle = turn * Mathf.PI * 2f;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }

        /// <summary>색 color에서 알파만 opacity로 바꾼 사본을 반환한다.</summary>
        private static Color Alpha(Color color, float opacity)
        {
            color.a = opacity;
            return color;
        }

        /// <summary>mesh에 a부터 d까지의 네 꼭짓점을 포트 기준 좌표로 옮겨 color로 채운 면을 더한다.</summary>
        private void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(_origin + a * _scale, color, Vector2.zero);
            mesh.AddVert(_origin + b * _scale, color, Vector2.zero);
            mesh.AddVert(_origin + c * _scale, color, Vector2.zero);
            mesh.AddVert(_origin + d * _scale, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            if (c != d) mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
