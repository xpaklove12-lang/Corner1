using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 구슬 홈 모양의 UI 그림. RectTransform 가운데에 둥근 받침을 그리고, 받침 가운데에 구슬이 들어갈 둥근 홈을 판다.
    /// 받침은 네 조각으로 나뉘어 있어 열리면 조각들이 바깥으로 벌어진다. 받침은 Graphic의 색, 홈은 따로 정한 색을 쓴다.
    /// </summary>
    public class LockGraphic : MaskableGraphic
    {
        private const int PIECES = 4;
        private const int PIECE_SEGMENTS = 10;
        private const int HOLE_SEGMENTS = 32;

        [Header("모양")]
        [Tooltip("홈 반지름 비율 (받침 반지름 기준, 0~1)")]
        [SerializeField, Range(0.2f, 0.9f)] private float _holeRatio = 0.55f;
        [Tooltip("받침 조각 사이 틈 (도)")]
        [SerializeField, Range(0f, 20f)] private float _gapDegrees = 4f;
        [Tooltip("다 열렸을 때 받침 조각이 바깥으로 벌어지는 거리 (받침 반지름 기준)")]
        [SerializeField, Range(0f, 1f)] private float _openSpread = 0.3f;
        [Tooltip("홈 색")]
        [SerializeField] private Color _holeColor = new Color(0.12f, 0.09f, 0.02f, 1f);
        [Tooltip("받침이 열린 정도 (0 닫힘 ~ 1 다 열림). 열리면 받침 조각이 바깥으로 벌어진다")]
        [SerializeField, Range(0f, 1f)] private float _open;

        /// <summary>받침이 열린 정도 (0~1). 바뀌면 다시 그린다.</summary>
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
        /// 홈(가운데 원)과 그 둘레의 받침 네 조각을 만든다. 열린 정도만큼 조각을 대각선 바깥으로 옮긴다.
        /// vh와 모양 비율, 색, _open, RectTransform 크기를 사용하며, vh의 꼭짓점과 삼각형을 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color32 c = color;
            Color32 hole = _holeColor * new Color(1f, 1f, 1f, color.a);
            Vector2 center = r.center;
            // 벌어진 조각도 RectTransform 안에 들도록 반지름을 줄여 둔다.
            float outerR = Mathf.Min(r.width, r.height) * 0.5f / (1f + _openSpread);
            float innerR = outerR * _holeRatio;

            // 홈: 받침 안쪽 반지름보다 조금 크게 그려 조각 사이 틈에서도 바탕이 비치지 않게 한다.
            int hc = vh.currentVertCount;
            vh.AddVert(center, hole, Vector2.zero);
            for (int i = 0; i < HOLE_SEGMENTS; i++)
            {
                float a = Mathf.PI * 2f * i / HOLE_SEGMENTS;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * innerR * 1.02f, hole, Vector2.zero);
            }
            for (int i = 0; i < HOLE_SEGMENTS; i++) vh.AddTriangle(hc, hc + 1 + i, hc + 1 + (i + 1) % HOLE_SEGMENTS);

            // 받침 조각: 대각선 방향(45도, 135도…)을 가운데로 하는 사분원 띠.
            float gap = _gapDegrees * Mathf.Deg2Rad;
            float span = Mathf.PI * 2f / PIECES;
            for (int p = 0; p < PIECES; p++)
            {
                float mid = span * p + span * 0.5f;
                Vector2 shift = new Vector2(Mathf.Cos(mid), Mathf.Sin(mid)) * outerR * _openSpread * _open;
                float from = mid - span * 0.5f + gap * 0.5f;
                float to = mid + span * 0.5f - gap * 0.5f;
                int start = vh.currentVertCount;
                for (int i = 0; i <= PIECE_SEGMENTS; i++)
                {
                    float a = Mathf.Lerp(from, to, (float)i / PIECE_SEGMENTS);
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    vh.AddVert(center + shift + dir * outerR, c, Vector2.zero);
                    vh.AddVert(center + shift + dir * innerR, c, Vector2.zero);
                }
                for (int i = 0; i < PIECE_SEGMENTS; i++)
                {
                    int o0 = start + i * 2, i0 = o0 + 1, o1 = o0 + 2, i1 = o0 + 3;
                    vh.AddTriangle(o0, o1, i1);
                    vh.AddTriangle(o0, i1, i0);
                }
            }
        }
    }
}
