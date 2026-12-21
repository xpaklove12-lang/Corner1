using UnityEngine;

namespace EyeMaze
{
    /// <summary>제조판의 한 이미지 안에 안정 구간, 현재 육각형과 다음 방울의 예상 윤곽을 그린다.</summary>
    public sealed class MedicineHexagon : UnityEngine.UI.BaseMeshEffect
    {
        [Header("감정 도표")]
        [SerializeField] private Color _ink = new Color(1f, 0.94f, 0.81f);
        [SerializeField] private Color _guide = new Color(0.46f, 0.81f, 1f);
        [SerializeField] private Color _stable = new Color(0.4f, 0.96f, 0.73f);
        [SerializeField, Min(1f)] private float _width = 3.5f;
        private MedicineMixture _mix;
        private bool _preview;

        /// <summary>mix와 다음 배합 표시 여부 preview를 받아 현재 그래픽을 다시 그리도록 표시한다.</summary>
        internal void Draw(MedicineMixture mix, bool preview)
        {
            _mix = mix;
            _preview = preview;
            graphic.SetVerticesDirty();
        }

        /// <summary>원래 이미지의 mesh를 비우고 설정된 크기에 맞는 여섯 축, 안정 범위와 수치별 윤곽선을 채운다.</summary>
        public override void ModifyMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            if (!IsActive() || _mix == null) return;
            Rect rect = graphic.rectTransform.rect;
            Vector2 center = rect.center;
            float unit = Mathf.Min(rect.width, rect.height) * 0.5f / MedicineMixture.MAX_LEVEL;
            Color line = _mix.Ready ? _stable : _ink;
            for (int i = 0; i < MedicineMixture.AXES; i++)
            {
                int j = (i + 1) % MedicineMixture.AXES;
                Vector2 a = Direction(i) * unit;
                Vector2 b = Direction(j) * unit;
                Segment(mesh, center, center + a * MedicineMixture.MAX_LEVEL, 1.4f, Tint(_ink, 0.27f));
                for (int r = 2; r <= MedicineMixture.MAX_LEVEL; r += 2)
                    Segment(mesh, center + r * a, center + r * b, 1.5f, Tint(_ink, r == MedicineMixture.MAX_LEVEL ? 0.55f : 0.16f));
                Quad(mesh, center + a * _mix.Low, center + a * _mix.High,
                    center + b * _mix.High, center + b * _mix.Low, Tint(_stable, 0.27f));
                Segment(mesh, center + a * _mix.Low, center + b * _mix.Low, 1.8f, Tint(_stable, 0.8f));
                Segment(mesh, center + a * _mix.High, center + b * _mix.High, 1.8f, Tint(_stable, 0.8f));
                Vector2 p = center + a * _mix.Current[i];
                Vector2 q = center + b * _mix.Current[j];
                Quad(mesh, center, p, q, center, Tint(line, 0.1f));
                Segment(mesh, p, q, _width, line);
                Mark(mesh, p, _width * 2.3f, line);
                if (!_preview) continue;
                Vector2 u = center + a * _mix.Next[i];
                Vector2 v = center + b * _mix.Next[j];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(u, v) / 14f));
                for (int k = 0; k < steps; k++)
                    Segment(mesh, Vector2.Lerp(u, v, (float)k / steps),
                        Vector2.Lerp(u, v, (k + 0.54f) / steps), _width * 0.8f, _guide);
                if (_mix.Current[i] != _mix.Next[i]) Mark(mesh, u, _width * 1.6f, _guide);
            }
        }

        /// <summary>시계 열두 시부터 시계 방향으로 index번째 축의 단위 벡터를 반환한다.</summary>
        private static Vector2 Direction(int index)
        {
            float angle = index * 2f * Mathf.PI / MedicineMixture.AXES;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }

        /// <summary>색 color의 불투명도에 strength를 곱한 사본을 반환한다.</summary>
        private static Color Tint(Color color, float strength)
        {
            color.a *= strength;
            return color;
        }

        /// <summary>mesh의 p에 반경 size와 색 color로 수치 위치를 표시하는 마름모를 그린다.</summary>
        private static void Mark(UnityEngine.UI.VertexHelper mesh, Vector2 p, float size, Color color)
        {
            Quad(mesh, p + Vector2.up * size, p + Vector2.right * size,
                p + Vector2.down * size, p + Vector2.left * size, color);
        }

        /// <summary>from에서 to까지 두께 width와 색 color의 선분을 mesh에 더한다.</summary>
        private static void Segment(UnityEngine.UI.VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 normal = Vector2.Perpendicular(to - from).normalized * (width * 0.5f);
            Quad(mesh, from + normal, to + normal, to - normal, from - normal, color);
        }

        /// <summary>네 꼭짓점 a부터 d까지 color로 칠한 면을 mesh에 추가한다.</summary>
        private static void Quad(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            if (a != d) mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
