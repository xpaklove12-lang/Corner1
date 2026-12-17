using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 흰 동공에 가는 검은 금의 모양. 빛이 박힐 자리마다 거미줄처럼 금이 갈 자리를 미리 정해 두고, 금이 간 만큼 그린다.
    /// 언제 금이 가는지는 IrisStrokeLight가 정하고, 여기서는 모양과 색만 만든다.
    /// </summary>
    [Serializable]
    public class IrisStrokeCracks
    {
        private const int CIRCLE_SEGMENTS = 72;
        private const int SOLID = -1;
        private const int SPOKES = 9;

        [Tooltip("금의 색. 흰 동공 위에서 보이게 어둡게 한다")]
        [SerializeField] private Color _color = new Color(0.04f, 0.045f, 0.055f, 1f);
        [Tooltip("금의 굵기 (동공 반지름에 대한 비율)")]
        [SerializeField, Range(0.001f, 0.1f)] private float _width = 0.026f;
        [Tooltip("박힌 자리를 빙 도는 금이 보이는 비율. 크면 거미줄처럼, 작으면 뻗는 금만 남는다")]
        [SerializeField, Range(0f, 1f)] private float _rings = 0.35f;

        private readonly List<Edge> _edges = new List<Edge>();
        private readonly List<Vector2> _impacts = new List<Vector2>();
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private float[] _reaches = new float[0];
        private float _radius;

        /// <summary>
        /// 빛이 박힐 자리마다 거미줄 모양으로 나눠 금이 갈 자리를 정한다.
        /// 금이 퍼질 반지름 radius, 빛이 박힐 자리 impacts, 모양을 정하는 번호 seed를 사용하며, _radius, _edges, _impacts, _reaches를 새로 정한다.
        /// </summary>
        public void Build(float radius, IReadOnlyList<Vector2> impacts, int seed)
        {
            var random = new System.Random(seed);
            _radius = radius;
            _impacts.Clear();
            _impacts.AddRange(impacts);
            _edges.Clear();
            List<Vector2> sites = PlaceSites(random);
            for (int i = 0; i < sites.Count; i++) AddEdges(sites, i, random);
            _reaches = new float[_impacts.Count];
            foreach (Edge edge in _edges) _reaches[edge.Impact] = Mathf.Max(_reaches[edge.Impact], edge.FarDistance);
        }

        /// <summary>
        /// 금이 간 만큼의 모양을 mesh에 담는다.
        /// 자리마다 금이 간 정도 amounts(0~1)를 사용하며, mesh의 모양과 색을 바꾼다.
        /// </summary>
        public void Draw(Mesh mesh, IReadOnlyList<float> amounts)
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            foreach (Edge edge in _edges) DrawEdge(edge, amounts[edge.Impact]);
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0);
        }

        /// <summary>
        /// 빛이 박힐 자리마다 둘레에 고리 모양으로 칸의 중심을 놓는다. 다른 자리에 더 가까운 곳은 그 자리에 맡긴다.
        /// random과 _impacts, _radius를 사용하며, 칸의 중심들을 반환한다.
        /// </summary>
        private List<Vector2> PlaceSites(System.Random random)
        {
            var sites = new List<Vector2>();
            for (int impact = 0; impact < _impacts.Count; impact++)
            {
                // 고리마다 같은 방향에 중심을 놓아, 그 사이로 박힌 자리에서 바깥까지 길게 뻗는 금이 생긴다.
                var angles = new float[SPOKES];
                float turn = Range(random, 0f, 360f);
                for (int k = 0; k < SPOKES; k++) angles[k] = turn + 360f / SPOKES * (k + Range(random, -0.3f, 0.3f));
                for (float ring = 0.16f; ring < 2f; ring *= 1.9f)
                {
                    for (int k = 0; k < SPOKES; k++)
                    {
                        float angle = angles[k] + Range(random, -7f, 7f);
                        Vector2 site = _impacts[impact] + (Vector2)Shapes.Polar(_radius * ring * Range(random, 0.75f, 1.3f), angle);
                        if (site.magnitude < _radius * 1.05f && NearestImpact(site) == impact) sites.Add(site);
                    }
                }
            }
            return sites;
        }

        /// <summary>
        /// 중심 하나가 차지하는 칸을 원에서 잘라 내고, 이웃 칸과 닿는 변을 금이 갈 자리로 더한다.
        /// 모든 중심 sites, 중심의 번호 index, random을 사용하며, _edges에 더한다.
        /// </summary>
        private void AddEdges(List<Vector2> sites, int index, System.Random random)
        {
            // 각 꼭짓점에서 다음 꼭짓점까지의 변이 어느 이웃과 닿는지 함께 들고 다닌다.
            var corners = new List<Vector2>();
            var neighbors = new List<int>();
            for (int i = 0; i < CIRCLE_SEGMENTS; i++)
            {
                corners.Add(Shapes.Polar(_radius, 360f * i / CIRCLE_SEGMENTS));
                neighbors.Add(SOLID);
            }
            for (int other = 0; other < sites.Count && corners.Count > 0; other++)
            {
                if (other != index) Cut(ref corners, ref neighbors, sites[index], sites[other], other);
            }
            for (int i = 0; i < corners.Count; i++)
            {
                if (neighbors[i] <= index) continue;
                Vector2 a = corners[i];
                Vector2 b = corners[(i + 1) % corners.Count];
                int impact = NearestImpact((a + b) * 0.5f);
                // 박힌 자리를 빙 도는 금은 일부만 보여 벌집처럼 보이지 않게 한다.
                float along = Mathf.Abs(Vector2.Dot((b - a).normalized, ((a + b) * 0.5f - _impacts[impact]).normalized));
                if (along < 0.6f && Range(random, 0f, 1f) > _rings) continue;
                _edges.Add(new Edge(a, b, impact, _impacts[impact]));
            }
        }

        /// <summary>
        /// 칸에서 이웃 중심에 더 가까운 쪽을 잘라 낸다.
        /// 꼭짓점 corners, 변마다 닿은 이웃 neighbors, 칸의 중심 own, 이웃의 중심 other와 번호 id를 사용하며, corners와 neighbors를 잘린 것으로 바꾼다.
        /// </summary>
        private static void Cut(ref List<Vector2> corners, ref List<int> neighbors, Vector2 own, Vector2 other, int id)
        {
            Vector2 normal = other - own;
            float limit = Vector2.Dot(normal, (own + other) * 0.5f);
            var keptCorners = new List<Vector2>();
            var keptNeighbors = new List<int>();
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2 a = corners[i];
                Vector2 b = corners[(i + 1) % corners.Count];
                float da = Vector2.Dot(normal, a) - limit;
                float db = Vector2.Dot(normal, b) - limit;
                if (da <= 0f)
                {
                    keptCorners.Add(a);
                    keptNeighbors.Add(neighbors[i]);
                }
                if (da <= 0f == db <= 0f) continue;
                keptCorners.Add(Vector2.Lerp(a, b, da / (da - db)));
                // 밖으로 나가는 자리부터는 새로 자른 변이 이어진다.
                keptNeighbors.Add(da <= 0f ? id : neighbors[i]);
            }
            corners = keptCorners;
            neighbors = keptNeighbors;
        }

        /// <summary>
        /// 금 하나를 박힌 자리에서 가까운 끝부터 먼 끝으로 자란 만큼 그린다.
        /// edge와 그 자리에 금이 간 정도 amount를 사용하며, 모양에 더한다.
        /// </summary>
        private void DrawEdge(Edge edge, float amount)
        {
            float reach = amount * _reaches[edge.Impact];
            if (reach <= edge.NearDistance) return;
            float grown = Mathf.Clamp01((reach - edge.NearDistance) / Mathf.Max(1e-4f, edge.FarDistance - edge.NearDistance));
            // 박힌 자리에서 멀수록 가늘어진다.
            float width = _radius * _width * Mathf.Lerp(1.5f, 0.5f, edge.NearDistance / _reaches[edge.Impact]);
            Vector2 end = Vector2.Lerp(edge.Near, edge.Far, grown);
            Vector2 direction = (end - edge.Near).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * (width * 0.5f);
            int first = _vertices.Count;
            AddVertex(edge.Near - side);
            AddVertex(edge.Near + side);
            AddVertex(end + side);
            AddVertex(end - side);
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
        }

        /// <summary>
        /// 금의 색으로 꼭짓점 하나를 더한다.
        /// 자리 position과 _color를 사용하며, _vertices와 _colors에 더한다.
        /// </summary>
        private void AddVertex(Vector2 position)
        {
            _vertices.Add(position);
            // 직접 만든 모양의 색은 유니티가 바꿔 주지 않아 Linear 색으로 넣는다.
            _colors.Add(_color.linear);
        }

        /// <summary>
        /// 세 꼭짓점으로 삼각형을 채운다.
        /// 꼭짓점 번호 a, b, c를 사용하며, _triangles에 더한다.
        /// </summary>
        private void AddTriangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        /// <summary>
        /// 가장 가까운 빛이 박힐 자리를 찾는다.
        /// position과 _impacts를 사용하며, 자리의 번호를 반환한다.
        /// </summary>
        private int NearestImpact(Vector2 position)
        {
            int nearest = 0;
            for (int i = 1; i < _impacts.Count; i++)
            {
                if ((position - _impacts[i]).sqrMagnitude < (position - _impacts[nearest]).sqrMagnitude) nearest = i;
            }
            return nearest;
        }

        /// <summary>
        /// 두 값 사이의 무작위 값을 뽑는다.
        /// random과 min, max를 사용하며, 뽑은 값을 반환한다.
        /// </summary>
        private static float Range(System.Random random, float min, float max) => min + (max - min) * (float)random.NextDouble();

        /// <summary>
        /// 금이 갈 변 하나. 박힌 자리에서 가까운 끝과 먼 끝, 그 거리를 기억한다.
        /// </summary>
        private class Edge
        {
            public Vector2 Near { get; }
            public Vector2 Far { get; }
            public int Impact { get; }
            public float NearDistance { get; }
            public float FarDistance { get; }

            /// <summary>
            /// 두 끝 가운데 박힌 자리에 가까운 쪽을 앞에 두어 만든다.
            /// 두 끝 a와 b, 자리의 번호 impact와 위치 at을 사용하며, 모든 값을 정한다.
            /// </summary>
            public Edge(Vector2 a, Vector2 b, int impact, Vector2 at)
            {
                bool swap = (b - at).sqrMagnitude < (a - at).sqrMagnitude;
                Near = swap ? b : a;
                Far = swap ? a : b;
                Impact = impact;
                NearDistance = Vector2.Distance(Near, at);
                FarDistance = Vector2.Distance(Far, at);
            }
        }
    }
}
