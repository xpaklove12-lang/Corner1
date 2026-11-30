using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 가로로 누운 열쇠 모양의 UI 그림. 왼쪽에 구멍 뚫린 고리, 오른쪽으로 뻗은 막대, 막대 끝 아래의 이빨을 RectTransform 안에 그린다.
    /// 같은 시드면 같은 이빨 모양이고, 색은 Graphic의 색을 쓴다.
    /// </summary>
    public class KeyGraphic : MaskableGraphic
    {
        private const int RING_SEGMENTS = 20;

        [Header("모양")]
        [Tooltip("이빨 모양을 정하는 수. 값이 다르면 이빨 수와 길이가 달라진다")]
        [SerializeField] private int _seed;
        [Tooltip("고리 구멍 반지름 비율 (고리 반지름 기준, 0~1)")]
        [SerializeField, Range(0f, 0.9f)] private float _holeRatio = 0.45f;
        [Tooltip("막대 두께 비율 (높이 기준, 0~1)")]
        [SerializeField, Range(0.05f, 0.5f)] private float _shaftRatio = 0.2f;

        /// <summary>이빨 모양을 정하는 수. 바뀌면 다시 그린다.</summary>
        public int Seed
        {
            get => _seed;
            set
            {
                if (_seed == value) return;
                _seed = value;
                SetVerticesDirty();
            }
        }

        /// <summary>
        /// 파편 플래그로 열쇠 이빨 시드를 만든다. 같은 플래그면 어디서든 같은 모양이 된다.
        /// flag를 사용하며, 시드를 반환한다.
        /// </summary>
        public static int SeedOf(string flag)
        {
            int seed = 17;
            foreach (char ch in flag ?? "") seed = seed * 31 + ch;
            return seed;
        }

        /// <summary>
        /// 고리(구멍 뚫린 원), 막대, 이빨을 이어 열쇠 모양을 만든다. 이빨 수와 길이는 시드로 정한다.
        /// vh와 _seed, 모양 비율, RectTransform 크기를 사용하며, vh의 꼭짓점과 삼각형을 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color32 c = color;
            float h = r.height;
            float ringR = Mathf.Min(h * 0.5f, r.width * 0.3f);
            float holeR = ringR * _holeRatio;
            Vector2 ringCenter = new Vector2(r.xMin + ringR, r.center.y);

            // 고리: 바깥 원과 안쪽 원 사이를 띠로 채운다.
            int start = vh.currentVertCount;
            for (int i = 0; i < RING_SEGMENTS; i++)
            {
                float a = Mathf.PI * 2f * i / RING_SEGMENTS;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(ringCenter + dir * ringR, c, Vector2.zero);
                vh.AddVert(ringCenter + dir * holeR, c, Vector2.zero);
            }
            for (int i = 0; i < RING_SEGMENTS; i++)
            {
                int o0 = start + i * 2, i0 = o0 + 1;
                int o1 = start + (i + 1) % RING_SEGMENTS * 2, i1 = o1 + 1;
                vh.AddTriangle(o0, o1, i1);
                vh.AddTriangle(o0, i1, i0);
            }

            // 막대: 고리 오른쪽 끝 조금 안쪽에서 그림 오른쪽 끝까지.
            float shaftHalf = h * _shaftRatio * 0.5f;
            float shaftLeft = ringCenter.x + ringR * 0.8f;
            AddQuad(vh, new Rect(shaftLeft, r.center.y - shaftHalf, r.xMax - shaftLeft, shaftHalf * 2f), c);

            // 이빨: 막대 오른쪽 절반 아래에 시드로 정한 수와 길이로 붙인다.
            var random = new System.Random(_seed);
            int teeth = random.Next(2, 4);
            float zoneLeft = Mathf.Lerp(shaftLeft, r.xMax, 0.4f);
            float slot = (r.xMax - zoneLeft) / teeth;
            float toothWidth = slot * 0.6f;
            float maxLength = r.center.y - shaftHalf - r.yMin;
            for (int i = 0; i < teeth; i++)
            {
                float length = maxLength * Mathf.Lerp(0.45f, 1f, (float)random.NextDouble());
                float x = zoneLeft + slot * i + (slot - toothWidth);
                AddQuad(vh, new Rect(x, r.center.y - shaftHalf - length, toothWidth, length), c);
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
