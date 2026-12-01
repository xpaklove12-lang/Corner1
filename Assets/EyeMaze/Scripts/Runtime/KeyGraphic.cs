using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 구슬 모양의 UI 그림. RectTransform 안에 맞는 원을 그리고, 그 안에 휘어진 띠 무늬와 왼쪽 위 반사광을 그린다.
    /// 같은 시드면 같은 속 무늬이고, 바탕은 Graphic의 색, 띠는 그 색을 밝힌 색이다.
    /// 깨진 구슬이면 오른쪽 반을 울퉁불퉁한 금을 따라 잘라 내고, 갈라진 면을 밝은 테두리로 그린다.
    /// </summary>
    public class KeyGraphic : MaskableGraphic
    {
        private const int CIRCLE_SEGMENTS = 32;
        private const int BAND_SEGMENTS = 16;
        private const int CRACK_SALT = 0x5A17;

        [Header("모양")]
        [Tooltip("속 무늬를 정하는 수. 값이 다르면 띠의 수, 방향, 휘어짐이 달라진다")]
        [SerializeField] private int _seed;
        [Tooltip("속 띠가 바탕색을 흰색 쪽으로 밝히는 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _bandLighten = 0.55f;
        [Tooltip("속 띠 두께 비율 (구슬 반지름 기준)")]
        [SerializeField, Range(0.05f, 0.5f)] private float _bandWidth = 0.22f;
        [Tooltip("반사광 반지름 비율 (구슬 반지름 기준)")]
        [SerializeField, Range(0f, 0.5f)] private float _highlightRatio = 0.2f;
        [Tooltip("반사광 투명도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _highlightAlpha = 0.75f;

        [Header("깨진 구슬")]
        [Tooltip("켜면 왼쪽 반만 남은 깨진 구슬로 그린다. 갈라진 면은 로컬 오른쪽을 본다")]
        [SerializeField] private bool _broken;
        [Tooltip("금을 이루는 꺾인 마디 수")]
        [SerializeField, Range(3, 24)] private int _crackSegments = 9;
        [Tooltip("금이 좌우로 울퉁불퉁한 정도 (구슬 반지름 기준)")]
        [SerializeField, Range(0f, 0.4f)] private float _crackJag = 0.12f;
        [Tooltip("갈라진 면 테두리 두께 (구슬 반지름 기준)")]
        [SerializeField, Range(0f, 0.3f)] private float _crackRimWidth = 0.07f;
        [Tooltip("갈라진 면 테두리가 바탕색을 흰색 쪽으로 밝히는 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _crackRimLighten = 0.7f;

        private readonly List<UIVertex> _stream = new List<UIVertex>();
        private readonly List<UIVertex> _clipA = new List<UIVertex>();
        private readonly List<UIVertex> _clipB = new List<UIVertex>();
        private readonly List<Vector2> _crack = new List<Vector2>();

        /// <summary>속 무늬를 정하는 수. 바뀌면 다시 그린다.</summary>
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

        /// <summary>조합해야 하는 반쪽 구슬로 그릴지 여부. 바뀌면 다시 그린다.</summary>
        public bool Broken
        {
            get => _broken;
            set
            {
                if (_broken == value) return;
                _broken = value;
                SetVerticesDirty();
            }
        }

        /// <summary>
        /// 파편 플래그로 구슬 속 무늬 시드를 만든다. 같은 플래그면 어디서든 같은 무늬가 된다.
        /// flag를 사용하며, 시드를 반환한다.
        /// </summary>
        public static int SeedOf(string flag)
        {
            int seed = 17;
            foreach (char ch in flag ?? "") seed = seed * 31 + ch;
            return seed;
        }

        /// <summary>
        /// 바탕 원, 시드로 정한 속 띠, 반사광을 차례로 그려 구슬 모양을 만든다. 구슬은 RectTransform 가운데에 짧은 변 길이로 놓인다.
        /// vh와 _seed, 모양 비율, 색, RectTransform 크기를 사용하며, vh의 꼭짓점과 삼각형을 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color c = color;
            float radius = Mathf.Min(r.width, r.height) * 0.5f;
            Vector2 center = r.center;

            AddDisc(vh, center, radius, c);

            // 속 띠: 구슬 안을 가로지르는 휘어진 띠를 시드로 정한 수와 방향으로 그린다.
            var random = new System.Random(_seed);
            Color band = Color.Lerp(c, Color.white, _bandLighten);
            band.a = c.a;
            int bands = random.Next(1, 4);
            float baseAngle = (float)random.NextDouble() * Mathf.PI * 2f;
            for (int i = 0; i < bands; i++)
            {
                float angle = baseAngle + Mathf.PI * i / bands + Mathf.Lerp(-0.3f, 0.3f, (float)random.NextDouble());
                float bend = Mathf.Lerp(-0.45f, 0.45f, (float)random.NextDouble());
                float width = _bandWidth * Mathf.Lerp(0.6f, 1.2f, (float)random.NextDouble());
                AddBand(vh, center, radius, angle, bend, width, band);
            }

            // 반사광: 왼쪽 위에 작은 흰 원을 얹는다.
            Color shine = new Color(1f, 1f, 1f, _highlightAlpha * c.a);
            AddDisc(vh, center + new Vector2(-0.38f, 0.38f) * radius, radius * _highlightRatio, shine);

            if (_broken) BreakInHalf(vh, center, radius, c);
        }

        /// <summary>
        /// 이미 그린 구슬을 시드로 정한 울퉁불퉁한 세로 금을 따라 잘라 왼쪽 반만 남기고, 금을 따라 밝은 테두리를 그린다.
        /// vh에 그린 삼각형과 center, radius, c, _seed, 금 설정값을 사용하며, vh를 잘린 꼭짓점과 삼각형으로 바꾼다.
        /// </summary>
        private void BreakInHalf(VertexHelper vh, Vector2 center, float radius, Color c)
        {
            // 금은 아래에서 위로 이어진 꺾은선이다. 양 끝은 구슬 가장자리에 닿게 가운데 쪽으로 모은다.
            var random = new System.Random(_seed ^ CRACK_SALT);
            _crack.Clear();
            for (int i = 0; i <= _crackSegments; i++)
            {
                float t = Mathf.Lerp(-1f, 1f, (float)i / _crackSegments);
                float x = Mathf.Lerp(-_crackJag, _crackJag, (float)random.NextDouble()) * Mathf.Sqrt(1f - t * t);
                _crack.Add(center + new Vector2(x, t) * radius);
            }

            vh.GetUIVertexStream(_stream);
            vh.Clear();
            for (int tri = 0; tri + 2 < _stream.Count; tri += 3)
            {
                for (int i = 0; i < _crackSegments; i++)
                {
                    _clipA.Clear();
                    _clipA.Add(_stream[tri]);
                    _clipA.Add(_stream[tri + 1]);
                    _clipA.Add(_stream[tri + 2]);
                    // 금 한 마디가 맡는 가로 띠 안에서 그 마디 선의 왼쪽만 남긴다. 맨 위와 맨 아래 띠는 끝없이 늘린다.
                    Vector2 p0 = _crack[i], p1 = _crack[i + 1];
                    if (i > 0) ClipHalfPlane(_clipA, _clipB, Vector2.down, -p0.y);
                    if (i < _crackSegments - 1) ClipHalfPlane(_clipA, _clipB, Vector2.up, p1.y);
                    Vector2 dir = (p1 - p0).normalized;
                    Vector2 right = new Vector2(dir.y, -dir.x);
                    ClipHalfPlane(_clipA, _clipB, right, Vector2.Dot(right, p0));
                    AddFan(vh, _clipA);
                }
            }

            if (_crackRimWidth <= 0f) return;
            Color rim = Color.Lerp(c, Color.white, _crackRimLighten);
            rim.a = c.a;
            Vector2 inset = Vector2.left * _crackRimWidth * radius;
            for (int i = 0; i < _crackSegments; i++)
            {
                Vector2 a = _crack[i], b = _crack[i + 1];
                AddClippedToCircle(vh, center, radius, rim, a + inset, a, b);
                AddClippedToCircle(vh, center, radius, rim, a + inset, b, b + inset);
            }
        }

        /// <summary>
        /// 삼각형 하나를 구슬 원(CIRCLE_SEGMENTS각형) 안쪽만 남겨 더한다.
        /// center, radius, c와 세 꼭짓점 a, b, d를 사용하며, vh에 꼭짓점과 삼각형을 더한다.
        /// </summary>
        private void AddClippedToCircle(VertexHelper vh, Vector2 center, float radius, Color c, Vector2 a, Vector2 b, Vector2 d)
        {
            _clipA.Clear();
            _clipA.Add(MakeVert(a, c));
            _clipA.Add(MakeVert(b, c));
            _clipA.Add(MakeVert(d, c));
            float edge = radius * Mathf.Cos(Mathf.PI / CIRCLE_SEGMENTS);
            for (int i = 0; i < CIRCLE_SEGMENTS && _clipA.Count > 0; i++)
            {
                // 원을 그린 다각형의 각 변 바깥을 잘라 낸다.
                float angle = Mathf.PI * 2f * (i + 0.5f) / CIRCLE_SEGMENTS;
                Vector2 normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                ClipHalfPlane(_clipA, _clipB, normal, Vector2.Dot(normal, center) + edge);
            }
            AddFan(vh, _clipA);
        }

        /// <summary>
        /// 볼록 다각형을 dot(normal, p)가 limit 이하인 쪽만 남게 자른다. 잘린 변의 꼭짓점 색은 두 끝 색을 섞는다.
        /// poly(다각형 꼭짓점), scratch(임시 목록), normal, limit를 사용하며, poly를 잘린 다각형으로 바꾼다.
        /// </summary>
        private static void ClipHalfPlane(List<UIVertex> poly, List<UIVertex> scratch, Vector2 normal, float limit)
        {
            if (poly.Count == 0) return;
            scratch.Clear();
            for (int i = 0; i < poly.Count; i++)
            {
                UIVertex cur = poly[i], next = poly[(i + 1) % poly.Count];
                float dc = Vector2.Dot(normal, cur.position) - limit;
                float dn = Vector2.Dot(normal, next.position) - limit;
                if (dc <= 0f) scratch.Add(cur);
                if ((dc < 0f && dn > 0f) || (dc > 0f && dn < 0f))
                {
                    float k = dc / (dc - dn);
                    UIVertex v = cur;
                    v.position = Vector3.Lerp(cur.position, next.position, k);
                    v.color = Color32.Lerp(cur.color, next.color, k);
                    scratch.Add(v);
                }
            }
            poly.Clear();
            poly.AddRange(scratch);
        }

        /// <summary>
        /// 볼록 다각형을 첫 꼭짓점에서 부채꼴 삼각형으로 더한다. 꼭짓점이 셋보다 적으면 아무것도 더하지 않는다.
        /// poly를 사용하며, vh에 꼭짓점과 삼각형을 더한다.
        /// </summary>
        private static void AddFan(VertexHelper vh, List<UIVertex> poly)
        {
            if (poly.Count < 3) return;
            int start = vh.currentVertCount;
            foreach (UIVertex v in poly) vh.AddVert(v);
            for (int i = 1; i < poly.Count - 1; i++)
                vh.AddTriangle(start, start + i, start + i + 1);
        }

        /// <summary>
        /// 자리와 색으로 UI 꼭짓점 하나를 만든다.
        /// p, c를 사용하며, 만든 꼭짓점을 반환한다.
        /// </summary>
        private static UIVertex MakeVert(Vector2 p, Color c)
        {
            UIVertex v = UIVertex.simpleVert;
            v.position = p;
            v.color = c;
            return v;
        }

        /// <summary>
        /// 구슬 안을 지나는 휘어진 띠 하나를 더한다. 띠는 원 밖으로 나가지 않게 양 끝에서 가늘어진다.
        /// center, radius, angle(띠 방향), bend(휘어짐, 반지름 비율), width(두께, 반지름 비율), c를 사용하며, vh에 꼭짓점과 삼각형을 더한다.
        /// </summary>
        private static void AddBand(VertexHelper vh, Vector2 center, float radius, float angle, float bend, float width, Color c)
        {
            Vector2 along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 side = new Vector2(-along.y, along.x);
            int start = vh.currentVertCount;
            for (int i = 0; i <= BAND_SEGMENTS; i++)
            {
                float t = Mathf.Lerp(-0.9f, 0.9f, (float)i / BAND_SEGMENTS);
                // 가운데가 bend만큼 옆으로 휜 곡선을 따라가고, 원 가장자리에 가까울수록 가늘어진다.
                float offset = bend * (1f - t * t);
                float half = width * 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                Vector2 mid = center + (along * t + side * offset) * radius;
                vh.AddVert(mid + side * half * radius, c, Vector2.zero);
                vh.AddVert(mid - side * half * radius, c, Vector2.zero);
            }
            for (int i = 0; i < BAND_SEGMENTS; i++)
            {
                int a0 = start + i * 2, b0 = a0 + 1, a1 = a0 + 2, b1 = a0 + 3;
                vh.AddTriangle(a0, a1, b1);
                vh.AddTriangle(a0, b1, b0);
            }
        }

        /// <summary>
        /// 꽉 찬 원 하나를 부채꼴 삼각형으로 더한다.
        /// center, radius, c를 사용하며, vh에 꼭짓점과 삼각형을 더한다.
        /// </summary>
        private static void AddDisc(VertexHelper vh, Vector2 center, float radius, Color c)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int i = 0; i < CIRCLE_SEGMENTS; i++)
            {
                float a = Mathf.PI * 2f * i / CIRCLE_SEGMENTS;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c, Vector2.zero);
            }
            for (int i = 0; i < CIRCLE_SEGMENTS; i++)
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % CIRCLE_SEGMENTS);
        }
    }
}
