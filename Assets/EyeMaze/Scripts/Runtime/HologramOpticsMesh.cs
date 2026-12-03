using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 홀로그램 광학 판의 정점에 판 크기를 싣는다.
    /// 광학 판 셰이더가 이 값으로 9-slice와 칸 자리를 판 크기에 맞춰 계산한다.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class HologramOpticsMesh : BaseMeshEffect
    {
        /// <summary>
        /// 모든 정점의 uv0.z, uv0.w에 판의 가로, 세로 크기(캔버스 단위)를 넣는다.
        /// vh(그림의 메시)와 그림의 RectTransform 크기를 사용하며, vh 정점의 uv0을 바꾼다.
        /// </summary>
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;

            Vector2 size = graphic.rectTransform.rect.size;
            UIVertex vertex = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                vertex.uv0 = new Vector4(vertex.uv0.x, vertex.uv0.y, size.x, size.y);
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
