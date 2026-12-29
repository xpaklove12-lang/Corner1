using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>기존 단말의 돌출·오목 테두리를 유지하면서 스크롤바의 표시 폭과 손잡이 홈을 그린다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class ScrollbarFace : BaseMeshEffect
    {
        [Header("스크롤바 모양")]
        [SerializeField] private bool _handle;
        [SerializeField, Min(12f)] private float _width = 18f;

        /// <summary>Image가 만든 테두리 정점을 안쪽으로 옮기고 mesh에 레일이나 손잡이 홈을 더한다. 원래 입력 폭은 유지한다.</summary>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            Image image = (Image)graphic;
            Rect rect = image.GetPixelAdjustedRect();
            float width = Mathf.Min(rect.width, _width);
            float left = Mathf.Round(rect.center.x - width * .5f);
            float right = left + width;
            UIVertex vertex = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.position.x += vertex.position.x < rect.center.x ? left - rect.xMin : right - rect.xMax;
                mesh.SetUIVertex(vertex, i);
            }

            // 트랙은 오목한 테두리 안쪽의 밝은 회색을 쓴다.
            Sprite sprite = image.sprite;
            Vector4 inner = DataUtility.GetInnerUV(sprite);
            float halfPixel = .5f / sprite.texture.height;
            float u = (inner.x + inner.z) * .5f;
            if (!_handle)
            {
                Vector4 edge = sprite.border / (image.pixelsPerUnit * image.pixelsPerUnitMultiplier);
                Rect rail = Rect.MinMaxRect(left + edge.x, rect.yMin + edge.y, right - edge.z, rect.yMax - edge.w);
                Fill(mesh, rail, new Vector2(u, inner.y - halfPixel));
                return;
            }

            // CRT에서 홈이 뭉개지지 않도록 단추의 짙은 외곽선과 흰빛을 짝지어 그린다.
            if (rect.height < 18f || width < 8f) return;
            Vector2 lower = new Vector2(u, DataUtility.GetOuterUV(sprite).y + halfPixel);
            Vector2 upper = new Vector2(u, inner.w + halfPixel);
            float grip = Mathf.Min(10f, width - 6f);
            float x = Mathf.Round(rect.center.x - grip * .5f);
            float y = Mathf.Round(rect.center.y);
            for (int offset = -4; offset <= 4; offset += 4)
            {
                Fill(mesh, new Rect(x, y + offset, grip, 1f), lower);
                Fill(mesh, new Rect(x, y + offset - 1f, grip, 1f), upper);
            }
        }

        /// <summary>스프라이트의 uv 지점 색으로 rect를 채우는 정점과 삼각형을 mesh에 추가한다.</summary>
        private static void Fill(VertexHelper mesh, Rect rect, Vector2 uv)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(rect.xMin, rect.yMin), Color.white, uv);
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax), Color.white, uv);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax), Color.white, uv);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMin), Color.white, uv);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
