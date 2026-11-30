using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 자물쇠 모양의 UI 그림. 위쪽 반원 고리와 다리, 아래쪽 몸통, 몸통 가운데의 열쇠 구멍을 RectTransform 안에 그린다.
    /// 고리와 몸통은 Graphic의 색, 열쇠 구멍은 따로 정한 색을 쓴다.
    /// </summary>
    public class LockGraphic : MaskableGraphic
    {
        private const int ARC_SEGMENTS = 16;
        private const int HOLE_SEGMENTS = 12;

        [Header("모양")]
        [Tooltip("몸통이 차지하는 높이 비율 (아래부터, 0~1)")]
        [SerializeField, Range(0.3f, 0.8f)] private float _bodyRatio = 0.58f;
        [Tooltip("고리 두께 비율 (너비 기준, 0~1)")]
        [SerializeField, Range(0.05f, 0.3f)] private float _shackleRatio = 0.14f;
        [Tooltip("열쇠 구멍 색")]
        [SerializeField] private Color _holeColor = new Color(0.12f, 0.09f, 0.02f, 1f);
        [Tooltip("고리가 열린 정도 (0 닫힘 ~ 1 다 열림). 열리면 고리가 위로 들리고 오른쪽 다리가 몸통에서 빠진다")]
        [SerializeField, Range(0f, 1f)] private float _open;

        /// <summary>고리가 열린 정도 (0~1). 바뀌면 다시 그린다.</summary>
        public float Open
        {
            get => _open;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(_open, value)) return;
                _open = value;
                SetVerticesDirty();
            }
        }

        /// <summary>
        /// 고리(반원 띠와 양쪽 다리), 몸통, 열쇠 구멍(원과 아래 홈)을 만든다.
        /// vh와 모양 비율, 색, RectTransform 크기를 사용하며, vh의 꼭짓점과 삼각형을 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color32 c = color;
            Color32 hole = _holeColor * new Color(1f, 1f, 1f, color.a);
            float bodyTop = r.yMin + r.height * _bodyRatio;
            float thick = r.width * _shackleRatio;
            float outerR = r.width * 0.36f;
            float innerR = outerR - thick;
            // 열리면 고리 전체를 위로 들어 올린다.
            float lift = r.height * 0.22f * _open;
            Vector2 arcCenter = new Vector2(r.center.x, Mathf.Max(bodyTop, r.yMax - outerR) + lift);

            // 고리: 위쪽 반원 띠와, 반원 양 끝에서 몸통까지 내려오는 다리.
            int start = vh.currentVertCount;
            for (int i = 0; i <= ARC_SEGMENTS; i++)
            {
                float a = Mathf.PI * i / ARC_SEGMENTS;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(arcCenter + dir * outerR, c, Vector2.zero);
                vh.AddVert(arcCenter + dir * innerR, c, Vector2.zero);
            }
            for (int i = 0; i < ARC_SEGMENTS; i++)
            {
                int o0 = start + i * 2, i0 = o0 + 1, o1 = o0 + 2, i1 = o0 + 3;
                vh.AddTriangle(o0, o1, i1);
                vh.AddTriangle(o0, i1, i0);
            }
            // 왼쪽 다리는 몸통까지 이어지고, 오른쪽 다리는 들린 만큼 몸통에서 떨어진다.
            float legHeight = arcCenter.y - bodyTop;
            AddQuad(vh, new Rect(arcCenter.x - outerR, bodyTop, thick, legHeight), c);
            AddQuad(vh, new Rect(arcCenter.x + innerR, bodyTop + lift, thick, Mathf.Max(0f, legHeight - lift)), c);

            // 몸통.
            AddQuad(vh, new Rect(r.xMin, r.yMin, r.width, bodyTop - r.yMin), c);

            // 열쇠 구멍: 몸통 가운데보다 조금 위의 원과 그 아래로 좁아지는 홈.
            float bodyH = bodyTop - r.yMin;
            float holeR = Mathf.Min(r.width, bodyH) * 0.16f;
            Vector2 holeCenter = new Vector2(r.center.x, r.yMin + bodyH * 0.6f);
            int hc = vh.currentVertCount;
            vh.AddVert(holeCenter, hole, Vector2.zero);
            for (int i = 0; i < HOLE_SEGMENTS; i++)
            {
                float a = Mathf.PI * 2f * i / HOLE_SEGMENTS;
                vh.AddVert(holeCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * holeR, hole, Vector2.zero);
            }
            for (int i = 0; i < HOLE_SEGMENTS; i++) vh.AddTriangle(hc, hc + 1 + i, hc + 1 + (i + 1) % HOLE_SEGMENTS);
            AddQuad(vh, new Rect(holeCenter.x - holeR * 0.45f, r.yMin + bodyH * 0.2f, holeR * 0.9f, holeCenter.y - (r.yMin + bodyH * 0.2f)), hole);
        }

        /// <summary>
        /// 사각형 하나를 삼각형 두 개로 더한다.
        /// vh, rect, c를 사용하며, vh에 꼭짓점 넷과 삼각형 둘을 더한다.
        /// </summary>
        private static void AddQuad(VertexHelper vh, Rect rect, Color32 c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector2(rect.xMin, rect.yMin), c, Vector2.zero);
            vh.AddVert(new Vector2(rect.xMin, rect.yMax), c, Vector2.zero);
            vh.AddVert(new Vector2(rect.xMax, rect.yMax), c, Vector2.zero);
            vh.AddVert(new Vector2(rect.xMax, rect.yMin), c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
