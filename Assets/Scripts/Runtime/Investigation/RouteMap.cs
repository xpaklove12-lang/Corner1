using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>재단의 내부 도면에 판독한 사진의 위치와 경로를 겹쳐 그린다.</summary>
    public sealed class RouteMap : BaseMeshEffect
    {
        private static readonly Color32 Wall = new Color32(87, 114, 119, 255);
        private static readonly Color32 Room = new Color32(203, 217, 210, 255);
        private static readonly Color32 Hall = new Color32(246, 244, 223, 255);
        private static readonly Color32 Fixture = new Color32(135, 158, 158, 255);
        private static readonly Color32 Track = new Color32(14, 62, 168, 255);

        [Header("위치 신호")]
        [SerializeField, Min(.1f)] private float _pulsePeriod = 1.6f;
        private Vector2[] _points;
        private int _last = -1;
        private float _progress;
        private VertexHelper _vertices;
        private Vector2 _size;
        private float _heightScale;

        /// <summary>사진의 지도 좌표 points와 최근 지점 last, 판독률 progress를 받아 지도 메시를 갱신한다.</summary>
        internal void Trace(Vector2[] points, int last, float progress)
        {
            if (last < 0 && _last < 0 && _points == points) return;
            _points = points;
            _last = last;
            _progress = progress;
            graphic.SetVerticesDirty();
        }

        /// <summary>지도 이미지의 기본 사각형 위에 누적된 이동 경로와 위치 신호를 mesh로 그린다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || _points == null) return;
            _vertices = mesh;
            _size = graphic.rectTransform.rect.size;
            if (_size.y <= 0f) return;
            _heightScale = _size.x * 90f / (_size.y * 280f);
            DrawDistrict();
            for (int i = 0; i <= _last; i++)
            {
                Vector2 target = _points[i];
                float fraction = i == _last ? _progress : 1;
                if (i > 0)
                {
                    Vector2 from = _points[i - 1];
                    Vector2 bend = new Vector2(from.x + (target.x - from.x) * .55f, from.y);
                    Vector2 corner = new Vector2(bend.x, target.y);
                    Segment(from, bend, Mathf.Clamp01(fraction * 3));
                    Segment(bend, corner, Mathf.Clamp01(fraction * 3 - 1));
                    Segment(corner, target, Mathf.Clamp01(fraction * 3 - 2));
                }
                if (fraction < 1) continue;
                Square(target, 5, Color.white);
                Square(target, 4, i == _last ? new Color32(201, 32, 32, 255) : Track);
                if (i == _last) Pulse(target);
            }
        }

        /// <summary>후보 핀의 열과 행에 맞춰 세 동의 방, 이중 복도와 계단을 도면에 그린다.</summary>
        private void DrawDistrict()
        {
            const float CELL = 280f / 12;
            for (int wing = 0; wing < 3; wing++)
            {
                float left = CELL * wing * 4;
                for (int row = 0; row < 9; row++)
                {
                    float y = row * 10 + 5;
                    for (int col = 0; col < 4; col++)
                    {
                        float x = left + (col + .5f) * CELL;
                        float door = col % 2 == 0 ? 1 : -1;
                        Line(new Vector2(x - 10, y), new Vector2(x + 10, y), 9.5f, Wall);
                        Line(new Vector2(x - 9.4f, y), new Vector2(x + 9.4f, y), 8.4f, Room);
                        Line(new Vector2(x + door * 9, y), new Vector2(x + door * 11.7f, y), 2.6f, Hall);
                        float side = x - door * 7.8f;
                        if (row == 0 || (row + col + wing) % 5 == 0)
                        {
                            for (int step = -2; step <= 2; step++)
                                Line(new Vector2(side, y + step), new Vector2(side + door * 4, y + step), .48f, Fixture);
                        }
                        else
                        {
                            Line(new Vector2(side, y - 3.7f), new Vector2(side, y + 1.4f), 1.5f, Fixture);
                            Line(new Vector2(side, y + 2.9f), new Vector2(side + door * 5, y + 2.9f), .65f, Fixture);
                        }
                    }
                }
                for (int lane = 1; lane <= 3; lane += 2)
                {
                    float x = left + CELL * lane;
                    Line(new Vector2(x, 0), new Vector2(x, 90), 3.1f, Hall);
                }
            }
            for (int y = 30; y <= 60; y += 30)
            {
                Line(new Vector2(0, y), new Vector2(280, y), 3, Hall);
                for (int x = 0; x < 280; x += 5)
                    Line(new Vector2(x, y), new Vector2(x + 2.5f, y), .5f, Fixture);
            }
        }

        /// <summary>지점 point에 주기 설정에 따라 퍼지는 위치 신호를 그린다.</summary>
        private void Pulse(Vector2 point)
        {
            float phase = Mathf.Repeat(Time.unscaledTime / _pulsePeriod, 1);
            float radius = 7 + phase * 8;
            Color32 pulse = new Color32(213, 24, 24, (byte)(255 * (1 - phase)));
            for (int j = 0; j < 24; j++)
            {
                float a = j * Mathf.PI / 12;
                float b = (j + 1) * Mathf.PI / 12;
                Line(point + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * _heightScale) * radius,
                    point + new Vector2(Mathf.Cos(b), Mathf.Sin(b) * _heightScale) * radius, 1.6f, pulse);
            }
            Square(point, 1.7f, Color.white);
        }

        /// <summary>선분 from에서 to까지 fraction만큼 진행한 파란 경로와 방향 화살표를 그린다.</summary>
        private void Segment(Vector2 from, Vector2 to, float fraction)
        {
            if (fraction <= 0) return;
            Line(from, Vector2.Lerp(from, to, fraction), 2.2f, Track);
            if (fraction < .65f) return;
            Vector2 delta = (to - from).normalized;
            Vector2 tip = (from + to) * .5f + delta * 3;
            Vector2 normal = new Vector2(-delta.y, delta.x);
            Line(tip, tip - delta * 5 + normal * 3, 1.7f, Track);
            Line(tip, tip - delta * 5 - normal * 3, 1.7f, Track);
        }

        /// <summary>점 p를 중심으로 반폭 r인 사각형을 색 c로 표시한다.</summary>
        private void Square(Vector2 p, float r, Color32 c) => Line(p - Vector2.right * r, p + Vector2.right * r, r * 2 * _heightScale, c);

        /// <summary>지도 기준 좌표 a와 b 사이에 너비 width와 색 c를 가진 사각형을 메시로 추가한다.</summary>
        private void Line(Vector2 a, Vector2 b, float width, Color32 c)
        {
            Vector2 normal = new Vector2(a.y - b.y, b.x - a.x).normalized * (width * .5f);
            int first = _vertices.currentVertCount;
            Vertex(a - normal, c);
            Vertex(a + normal, c);
            Vertex(b + normal, c);
            Vertex(b - normal, c);
            _vertices.AddTriangle(first, first + 1, first + 2);
            _vertices.AddTriangle(first, first + 2, first + 3);
        }

        /// <summary>좌표 point를 판독 화면의 크기에 맞춰 변환하고 색 c로 꼭짓점을 추가한다.</summary>
        private void Vertex(Vector2 point, Color32 c)
        {
            Vector2 uv = new Vector2(Mathf.Clamp01(point.x / 280f), Mathf.Clamp01(1 - point.y / 90f));
            _vertices.AddVert(Vector2.Scale(uv - Vector2.one * .5f, _size), c, Vector2.zero);
        }
    }
}
