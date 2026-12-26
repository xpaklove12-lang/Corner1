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
        private readonly List<float> _centers = new List<float>();
        private readonly List<UIVertex> _vertices = new List<UIVertex>();

        /// <summary>본문 상단에서 잰 파일 행의 중심 거리들을 저장하고 해당 그림을 다시 그린다.</summary>
        internal void Place(List<float> centers)
        {
            _centers.Clear();
            _centers.AddRange(centers);
            graphic.SetVerticesDirty();
        }

        /// <summary>원본 이미지의 정점 mesh를 행 높이에 맞춰 반복한다. 테두리가 있는 그림은 위아래 테두리 두께를 유지하고, 나머지는 여백까지 같은 비율로 줄인다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            _vertices.Clear();
            mesh.GetUIVertexStream(_vertices);
            mesh.Clear();
            Rect rect = graphic.rectTransform.rect;
            bool sliced = graphic is Image image && image.type == Image.Type.Sliced;
            foreach (float center in _centers)
            {
                int start = mesh.currentVertCount;
                for (int i = 0; i < _vertices.Count; i++)
                {
                    UIVertex vertex = _vertices[i];
                    float y = vertex.position.y;
                    // 테두리가 없는 그림은 투명한 여백이 대화 길이만큼 늘어나지 않게 비율로 맞춘다.
                    float offset = !sliced ? (y - rect.center.y) / rect.height * _height
                        : y > rect.center.y ? _height * 0.5f + y - rect.yMax : -_height * 0.5f + y - rect.yMin;
                    vertex.position.y = rect.yMax - center + offset;
                    mesh.AddVert(vertex);
                    if (i % 3 == 2) mesh.AddTriangle(start + i - 2, start + i - 1, start + i);
                }
            }
        }
    }
}
