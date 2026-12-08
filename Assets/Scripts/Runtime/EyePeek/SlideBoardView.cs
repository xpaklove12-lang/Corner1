using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 미끄러짐 미로 판의 벽과 칸 안내선을 메시 하나로 그린다. Play 중에는 메시로, 에디터에서는 기즈모로 보인다.
    /// 메시는 실행 중에만 만들어 씬에 저장하지 않는다.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SlideBoardView : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("그릴 판")]
        [SerializeField] private SlideBoard _board;

        [Header("벽")]
        [SerializeField] private Color _wallColor = new Color(0.96f, 0.86f, 0.66f, 1f);
        [Tooltip("벽 두께 (로컬 단위)")]
        [SerializeField, Min(0.001f)] private float _wallWidth = 0.06f;

        [Header("안내선")]
        [Tooltip("칸 경계를 옅게 보여 주는 선의 색. 투명도 0이면 그리지 않는다")]
        [SerializeField] private Color _guideColor = new Color(1f, 1f, 1f, 0.06f);
        [SerializeField, Min(0.001f)] private float _guideWidth = 0.015f;

        [Header("모양")]
        [Tooltip("원호를 나누는 각도 (도). 작을수록 매끈하다")]
        [SerializeField, Range(0.5f, 10f)] private float _arcStep = 3f;
        [Tooltip("벽 끝을 둥글게 하는 원의 분할 수")]
        [SerializeField, Range(4, 24)] private int _capSegments = 10;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        void Start()
        {
            Mesh mesh = new Mesh { name = "미끄러짐 미로 벽" };
            Build(mesh);
            GetComponent<MeshFilter>().mesh = mesh;
        }

        void OnDrawGizmos()
        {
            if (Application.isPlaying || _board == null || _board.Rings == 0) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = _wallColor;
            ForEachWall(points =>
            {
                for (int i = 0; i + 1 < points.Count; i++) Gizmos.DrawLine(points[i], points[i + 1]);
            });
        }

        /// <summary>
        /// 안내선과 벽을 모아 메시를 채운다. 안내선을 먼저 넣어 벽 밑에 깔리게 한다.
        /// _board와 그리기 설정을 사용하며, mesh의 정점, 색, 삼각형을 바꾼다.
        /// </summary>
        private void Build(Mesh mesh)
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            if (_guideColor.a > 0f) ForEachGuide(points => AddStroke(points, _guideWidth, _guideColor, false));
            ForEachWall(points => AddStroke(points, _wallWidth, _wallColor, true));
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// 판의 모든 벽을 선(점 목록)으로 하나씩 넘긴다. 바깥 테두리, 칸막이, 둥근 벽, 출구 말고 막힌 동공 둘레 순이다.
        /// _board를 사용하며, 벽마다 draw를 부른다.
        /// </summary>
        private void ForEachWall(Action<List<Vector3>> draw)
        {
            int rings = _board.Rings;
            int sectors = _board.Sectors;
            draw(ArcPoints(_board.OuterRadius, 0f, sectors));
            for (int r = 0; r < rings; r++)
            {
                for (int line = 0; line < sectors; line++)
                {
                    if (!_board.HasDivider(r, line)) continue;
                    float angle = _board.LineAngle(line);
                    draw(new List<Vector3> { Shapes.Polar(_board.RingInner(r), angle), Shapes.Polar(_board.RingOuter(r), angle) });
                }
                for (int s = 0; s < sectors; s++)
                    if (_board.HasInnerWall(r, s)) draw(ArcPoints(_board.RingInner(r), s, s + 1));
            }
        }

        /// <summary>
        /// 칸 경계 안내선을 선(점 목록)으로 하나씩 넘긴다. 고리 경계 원과 칸 경계 선이다.
        /// _board를 사용하며, 선마다 draw를 부른다.
        /// </summary>
        private void ForEachGuide(Action<List<Vector3>> draw)
        {
            for (int r = 1; r < _board.Rings; r++) draw(ArcPoints(_board.RingOuter(r), 0f, _board.Sectors));
            for (int line = 0; line < _board.Sectors; line++)
            {
                float angle = _board.LineAngle(line);
                draw(new List<Vector3> { Shapes.Polar(_board.InnerRadius, angle), Shapes.Polar(_board.OuterRadius, angle) });
            }
        }

        /// <summary>
        /// 선 번호 from부터 to까지 이어지는 원호의 점들을 만든다.
        /// radius, from, to와 _arcStep을 사용하며, 로컬 좌표 목록을 반환한다.
        /// </summary>
        private List<Vector3> ArcPoints(float radius, float from, float to)
        {
            float a0 = _board.LineAngle(from);
            float a1 = _board.LineAngle(to);
            int segments = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / _arcStep));
            List<Vector3> points = new List<Vector3>(segments + 1);
            for (int i = 0; i <= segments; i++) points.Add(Shapes.Polar(radius, Mathf.Lerp(a0, a1, i / (float)segments)));
            return points;
        }

        /// <summary>
        /// 점 목록을 이은 굵은 선을 메시 목록에 더한다. caps면 점마다 둥근 마개를 얹어 꺾인 곳과 끝이 매끈하게 이어진다.
        /// 반투명한 선은 마개가 겹친 곳이 진해지므로 마개를 빼고 그린다.
        /// points, width, color, caps를 사용하며, _vertices, _colors, _triangles에 더한다.
        /// </summary>
        private void AddStroke(List<Vector3> points, float width, Color color, bool caps)
        {
            float half = width * 0.5f;
            for (int i = 0; i + 1 < points.Count; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                Vector3 dir = b - a;
                if (dir.sqrMagnitude < 1e-10f) continue;
                Vector3 side = new Vector3(-dir.y, dir.x, 0f).normalized * half;
                int start = _vertices.Count;
                _vertices.Add(a - side);
                _vertices.Add(a + side);
                _vertices.Add(b + side);
                _vertices.Add(b - side);
                for (int k = 0; k < 4; k++) _colors.Add(color);
                _triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            if (caps) foreach (Vector3 p in points) AddCap(p, half, color);
        }

        /// <summary>
        /// 점 하나에 둥근 마개(꽉 찬 원)를 더한다.
        /// center, radius, color와 _capSegments를 사용하며, _vertices, _colors, _triangles에 더한다.
        /// </summary>
        private void AddCap(Vector3 center, float radius, Color color)
        {
            int start = _vertices.Count;
            _vertices.Add(center);
            _colors.Add(color);
            for (int i = 0; i < _capSegments; i++)
            {
                _vertices.Add(center + Shapes.Polar(radius, 360f * i / _capSegments));
                _colors.Add(color);
                _triangles.AddRange(new[] { start, start + 1 + (i + 1) % _capSegments, start + 1 + i });
            }
        }
    }
}
