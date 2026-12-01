using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 자물쇠 모양의 UI 그림. 위쪽 반원 고리와 다리, 아래쪽 몸통, 몸통 가운데의 열쇠 구멍을 RectTransform 안에 그린다.
    /// 고리와 몸통은 Graphic의 색, 열쇠 구멍은 따로 정한 색을 쓴다. 먼지 진행이 0보다 크면 자물쇠 대신 흩어지는 먼지 알갱이를 그린다.
    /// </summary>
    public class LockGraphic : MaskableGraphic
    {
        private const int ARC_SEGMENTS = 16;
        private const int HOLE_SEGMENTS = 12;
        // 먼지 알갱이 자리를 매번 같게 뽑는 시드와, 알갱이가 몸통에서 나오는 비율(나머지는 고리)
        private const int DUST_SEED = 7;
        private const float DUST_BODY_SHARE = 0.7f;

        [Header("모양")]
        [Tooltip("몸통이 차지하는 높이 비율 (아래부터, 0~1)")]
        [SerializeField, Range(0.3f, 0.8f)] private float _bodyRatio = 0.58f;
        [Tooltip("고리 두께 비율 (너비 기준, 0~1)")]
        [SerializeField, Range(0.05f, 0.3f)] private float _shackleRatio = 0.14f;
        [Tooltip("열쇠 구멍 색")]
        [SerializeField] private Color _holeColor = new Color(0.12f, 0.09f, 0.02f, 1f);
        [Tooltip("고리가 열린 정도 (0 닫힘 ~ 1 다 열림). 열리면 고리가 위로 들리고 오른쪽 다리가 몸통에서 빠진다")]
        [SerializeField, Range(0f, 1f)] private float _open;

        // 맞는 열쇠가 닿으면 자물쇠가 먼지로 흩어지는 모습 추가
        [Header("먼지")]
        [Tooltip("자물쇠가 흩어질 때의 먼지 알갱이 수")]
        [SerializeField, Range(4, 200)] private int _dustCount = 60;
        [Tooltip("먼지 알갱이 크기 비율 (너비 기준)")]
        [SerializeField, Range(0.01f, 0.2f)] private float _dustGrainRatio = 0.06f;
        [Tooltip("다 흩어졌을 때 알갱이가 퍼지는 거리 비율 (너비 기준)")]
        [SerializeField, Min(0f)] private float _dustSpread = 0.6f;
        [Tooltip("다 흩어졌을 때 알갱이가 아래로 가라앉는 거리 비율 (너비 기준)")]
        [SerializeField, Min(0f)] private float _dustFall = 0.3f;
        [Tooltip("먼지로 흩어진 정도 (0 자물쇠 그대로 ~ 1 다 사라짐)")]
        [SerializeField, Range(0f, 1f)] private float _dust;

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

        /// <summary>먼지로 흩어진 정도 (0~1). 바뀌면 다시 그린다.</summary>
        public float Dust
        {
            get => _dust;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(_dust, value)) return;
                _dust = value;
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
            // 먼지로 흩어지는 중이면 자물쇠 모양 대신 알갱이를 그린다.
            if (_dust > 0f) { AddDust(vh, r); return; }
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
        /// 자물쇠 몸통과 고리 자리에서 나온 알갱이가 흩어지며 가라앉고, 작아지고 옅어지며 사라지는 모습을 그린다. 같은 설정이면 알갱이 자리가 매번 같다.
        /// vh, r(그림 사각형)과 _dust, 먼지 설정, 모양 비율, 색을 사용하며, vh에 알갱이 사각형을 더한다.
        /// </summary>
        private void AddDust(VertexHelper vh, Rect r)
        {
            float bodyTop = r.yMin + r.height * _bodyRatio;
            float outerR = r.width * 0.36f;
            float innerR = outerR - r.width * _shackleRatio;
            Vector2 arcCenter = new Vector2(r.center.x, Mathf.Max(bodyTop, r.yMax - outerR));
            var rng = new System.Random(DUST_SEED);
            for (int i = 0; i < _dustCount; i++)
            {
                // 알갱이마다 같은 수의 난수를 뽑아, 진행이 바뀌어도 알갱이 자리와 방향이 그대로이게 한다.
                bool fromBody = rng.NextDouble() < DUST_BODY_SHARE;
                float u = (float)rng.NextDouble();
                float v = (float)rng.NextDouble();
                float angle = Mathf.PI * 2f * (float)rng.NextDouble();
                float speed = Mathf.Lerp(0.4f, 1f, (float)rng.NextDouble());
                float life = Mathf.Lerp(0.6f, 1f, (float)rng.NextDouble());
                float k = Mathf.Clamp01(_dust / life);
                if (k >= 1f) continue;
                Vector2 start = fromBody
                    ? new Vector2(Mathf.Lerp(r.xMin, r.xMax, u), Mathf.Lerp(r.yMin, bodyTop, v))
                    : arcCenter + new Vector2(Mathf.Cos(Mathf.PI * u), Mathf.Sin(Mathf.PI * u)) * Mathf.Lerp(innerR, outerR, v);
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (r.width * _dustSpread * speed * _dust)
                    + Vector2.down * (r.width * _dustFall * _dust * _dust);
                float size = r.width * _dustGrainRatio * (1f - 0.8f * k);
                Color grain = color;
                grain.a *= 1f - k;
                AddQuad(vh, new Rect(start + offset - Vector2.one * (size * 0.5f), Vector2.one * size), grain);
            }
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
