using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>대화의 파일 행마다 기존 이미지의 배경, 아이콘 또는 단추 그림을 반복한다.</summary>
    public sealed class ChatCardLayer : BaseMeshEffect
    {
        [Header("파일 행")]
        [SerializeField, Min(1f)] private float _height;
        [SerializeField] private bool _stretchToLines;
        private readonly List<Vector2> _rows = new();
        private readonly List<UIVertex> _vertices = new List<UIVertex>();

        /// <summary>각 첨부의 첫 줄과 마지막 줄 위치 rows를 저장하고 그림을 다시 그린다.</summary>
        internal void Place(List<Vector2> rows)
        {
            _rows.Clear();
            _rows.AddRange(rows);
            graphic.SetVerticesDirty();
        }

        /// <summary>원본 이미지의 정점 mesh를 행 높이에 맞춰 반복하고 단추의 위아래 테두리 두께를 유지한다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            _vertices.Clear();
            mesh.GetUIVertexStream(_vertices);
            mesh.Clear();
            Rect rect = graphic.rectTransform.rect;
            bool sliced = graphic is Image image && image.type == Image.Type.Sliced;
            foreach (Vector2 row in _rows)
            {
                float height = _stretchToLines ? _height + row.y - row.x : _height;
                float center = sliced ? row.y : (row.x + row.y) * .5f;
                int start = mesh.currentVertCount;
                for (int i = 0; i < _vertices.Count; i++)
                {
                    UIVertex vertex = _vertices[i];
                    float y = vertex.position.y;
                    // 단추의 테두리는 두께를 지키고 아이콘의 투명 여백은 행 높이에 비례해 줄인다.
                    float offset = (Mathf.InverseLerp(rect.yMin, rect.yMax, y) - .5f) * height;
                    if (sliced)
                        offset = y > rect.center.y ? height * 0.5f + y - rect.yMax : -height * 0.5f + y - rect.yMin;
                    vertex.position.y = rect.yMax - center + offset;
                    mesh.AddVert(vertex);
                    if (i % 3 == 2) mesh.AddTriangle(start + i - 2, start + i - 1, start + i);
                }
            }
        }
    }
}
