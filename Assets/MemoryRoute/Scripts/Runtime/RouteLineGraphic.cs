using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace MemoryRoute
{
    /// <summary>
    /// 점 목록을 차례로 잇는 uGUI 선. 점 좌표는 이 그래픽의 RectTransform 로컬 좌표다.
    /// </summary>
    public class RouteLineGraphic : MaskableGraphic
    {
        [Header("선 모양")]
        [SerializeField, Min(1f)] private float _thickness = 6f;

        [Header("상태")]
        private readonly List<Vector2> _points = new List<Vector2>();

        /// <summary>
        /// 선이 지나갈 점 목록 points를 받아 저장하고 메시를 다시 그리도록 표시한다.
        /// </summary>
        public void SetPoints(IReadOnlyList<Vector2> points)
        {
            _points.Clear();
            _points.AddRange(points);
            SetVerticesDirty();
        }

        /// <summary>
        /// 저장된 점 사이마다 두께 _thickness인 사각형 구간을 만들어 vh에 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            for (int i = 0; i < _points.Count - 1; i++)
            {
                AddSegment(vh, _points[i], _points[i + 1]);
            }
        }

        /// <summary>
        /// from에서 to까지 한 구간을 사각형 정점 4개와 삼각형 2개로 vh에 추가한다.
        /// 이음매가 비지 않도록 양 끝을 두께의 절반만큼 늘린다.
        /// </summary>
        private void AddSegment(VertexHelper vh, Vector2 from, Vector2 to)
        {
            Vector2 direction = to - from;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            float halfThickness = _thickness * 0.5f;
            Vector2 along = direction.normalized * halfThickness;
            Vector2 normal = new Vector2(-along.y, along.x);
            int startIndex = vh.currentVertCount;

            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;

            vertex.position = from - along - normal;
            vh.AddVert(vertex);
            vertex.position = from - along + normal;
            vh.AddVert(vertex);
            vertex.position = to + along + normal;
            vh.AddVert(vertex);
            vertex.position = to + along - normal;
            vh.AddVert(vertex);

            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vh.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
        }
    }
}
