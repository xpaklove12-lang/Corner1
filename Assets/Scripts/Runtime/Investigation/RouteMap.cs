using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>사진 뷰어의 위치 지도에 도로와 하천, 확보한 사진의 경로와 현재 지점을 겹쳐 그린다.</summary>
    public sealed class RouteMap : BaseMeshEffect
    {
        private static readonly Color32 Road = new Color32(249, 211, 123, 255);
        private static readonly Color32 Border = new Color32(117, 159, 182, 255);
        private static readonly Color32 Water = new Color32(147, 205, 232, 255);
        private static readonly Color32 Street = new Color32(255, 255, 249, 255);
        private static readonly Color32 Rail = new Color32(92, 92, 100, 255);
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

        /// <summary>지도 기준 좌표로 골목과 간선도로, 강과 교량, 철길을 그린다.</summary>
        private void DrawDistrict()
        {
            // 강변과 철길 쪽 골목은 간선도로에서 갈라져 시설 사이로 이어진다.
            Line(new Vector2(28, 0), new Vector2(70, 90), 1.7f, Street);
            Line(new Vector2(0, 16), new Vector2(50, 16), 1.7f, Street);
            Line(new Vector2(50, 16), new Vector2(91, 59), 1.7f, Street);
            Line(new Vector2(50, 69), new Vector2(127, 29), 1.7f, Street);
            Line(new Vector2(74, 23), new Vector2(74, 56), 1.7f, Street);
            Line(new Vector2(91, 59), new Vector2(91, 90), 1.7f, Street);
            Line(new Vector2(91, 59), new Vector2(156, 59), 1.7f, Street);
            Line(new Vector2(147, 0), new Vector2(112, 90), 1.7f, Street);
            Line(new Vector2(109, 10), new Vector2(196, 10), 1.7f, Street);
            Line(new Vector2(138, 41), new Vector2(240, 41), 1.7f, Street);
            Line(new Vector2(159, 64), new Vector2(181, 12), 1.7f, Street);
            Line(new Vector2(183, 72), new Vector2(223, 0), 1.7f, Street);
            Line(new Vector2(231, 90), new Vector2(243, 48), 1.7f, Street);
            Line(new Vector2(219, 61), new Vector2(280, 77), 1.7f, Street);
            Line(new Vector2(226, 26), new Vector2(280, 13), 1.7f, Street);
            Line(new Vector2(0, 76), new Vector2(96, 7), 4, Road);
            Line(new Vector2(100, 0), new Vector2(183, 89), 3, Street);
            Line(new Vector2(149, 1), new Vector2(278, 44), 3, Street);
            Line(new Vector2(147, 87), new Vector2(276, 34), 3, Road);
            Line(new Vector2(191, 2), new Vector2(225, 89), 2, Road);
            Line(new Vector2(6, 1), new Vector2(49, 89), 17, Water);
            Line(new Vector2(17, 1), new Vector2(60, 89), 1, Border);
            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 p = _points[i];
                Line(new Vector2(1, p.y), new Vector2(279, p.y), 4, Street);
                Line(new Vector2(1, p.y), new Vector2(279, p.y), 2, Road);
                float x = i == 0 ? p.x : Mathf.Lerp(_points[i - 1].x, p.x, .55f);
                Line(new Vector2(x, 0), new Vector2(x, 90), 5, Street);
                Line(new Vector2(x, 0), new Vector2(x, 90), 3, Road);
            }
            Vector2 start = new Vector2(240, 0);
            Vector2 end = new Vector2(262, 90);
            Line(start, end, 4, Rail);
            // 철길은 회색 선 위에 흰 토막을 띄엄띄엄 얹어 도로와 구별한다.
            for (int i = 0; i < 12; i++) Line(Vector2.Lerp(start, end, (i + .25f) / 12), Vector2.Lerp(start, end, (i + .75f) / 12), 2, Color.white);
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
