using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>책상 미리보기의 단색 배경과 작업 표시줄을 브라운관 유리의 곡면에 맞춘다.</summary>
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class CrtSurface : BaseMeshEffect
    {
        private const int COLUMNS = 32;
        private const int ROWS = 24;

        [Header("브라운관 표시 영역")]
        [SerializeField] private RectTransform _glass;
        [SerializeField] private Vector2 _depth = new Vector2(7.6f, 4.2f);
        [SerializeField] private Vector2 _inset = new Vector2(2.5f, 2.2f);
        [SerializeField, Range(0, 1)] private float _edgeShade = .35f;

        /// <summary>
        /// 원래 단색 사각형의 정점 버퍼 vertices를 유리 좌표의 격자로 교체한다.
        /// 유리 크기와 깊이, 가장자리 여백에 따라 정점 위치와 밝기를 조절한다.
        /// </summary>
        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || !_glass || vertices.currentVertCount != 4) return;

            UIVertex vertex = default;
            vertices.PopulateUIVertex(ref vertex, 0);
            Color32 tint = vertex.color;
            Rect rect = graphic.rectTransform.rect;
            Rect glass = _glass.rect;
            Matrix4x4 toGlass = _glass.worldToLocalMatrix * transform.localToWorldMatrix;
            Matrix4x4 toLocal = toGlass.inverse;
            int rows = Mathf.Max(1, Mathf.CeilToInt(ROWS * rect.height / glass.height));
            vertices.Clear();
            for (int row = 0; row <= rows; row++)
            {
                for (int col = 0; col <= COLUMNS; col++)
                {
                    Vector2 uv = new Vector2((float)col / COLUMNS, (float)row / rows);
                    Vector3 p = toGlass.MultiplyPoint3x4(Rect.NormalizedToPoint(rect, uv));
                    Vector2 n = Rect.PointToNormalized(glass, p) * 2f - Vector2.one;
                    float x2 = n.x * n.x;
                    float y2 = n.y * n.y;
                    p.x -= n.x * y2 * _inset.x;
                    p.y -= n.y * x2 * _inset.y;
                    p.z += _depth.x * x2 + _depth.y * y2;
                    vertex.position = toLocal.MultiplyPoint3x4(p);
                    float light = 1 - _edgeShade * Mathf.Clamp01((x2 * x2 + y2 * y2) * .65f);
                    vertex.color = new Color32((byte)(tint.r * light), (byte)(tint.g * light),
                        (byte)(tint.b * light), tint.a);
                    int index = vertices.currentVertCount;
                    vertices.AddVert(vertex);
                    if (row == 0 || col == 0) continue;
                    int below = index - COLUMNS - 1;
                    vertices.AddTriangle(below - 1, index - 1, index);
                    vertices.AddTriangle(below - 1, index, below);
                }
            }
        }
    }
}
