using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 기억 조각을 작은 홍채처럼 그리는 UI 그래픽. 바깥으로 번지는 빛무리, 숨 쉬듯 일렁이는 밝은 속 빛,
    /// 서로 다른 방향으로 천천히 도는 끊긴 고리들, 홍채 결 같은 가는 방사선, 둘레를 도는 빛 알갱이를 한 메시로 그린다.
    /// 크기는 RectTransform 너비를 지름으로 쓰고, 색은 Graphic의 color(알파 포함)를 따른다. Lock이 1이면 고리들의 틈이 한 줄로 맞물려 멈춘다.
    /// Seal이 1이면 흰 껍질(동공) 안에 구슬이 작고 희미하게 비치는 봉인 상태로 그리고, Crack만큼 껍질에 빛나는 금이 가며, Shatter만큼 껍질 조각이 바깥으로 흩어져 사라진다.
    /// </summary>
    public class MemoryOrbGraphic : MaskableGraphic
    {
        private const int FAN_SEGMENTS = 40;
        private const int ARC_SEGMENTS_PER_TURN = 72;
        private const int MOTE_SEGMENTS = 10;

        [Header("빛")]
        [Tooltip("빛무리 반지름 (조각 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _haloScale = 1.9f;
        [Tooltip("빛무리 가운데 진하기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _haloAlpha = 0.35f;
        [Tooltip("몸통 원 반지름 (조각 반지름에 대한 비율). 가장자리로 갈수록 옅어진다")]
        [SerializeField, Min(0f)] private float _bodyScale = 1f;
        [Tooltip("몸통 원 가운데 진하기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _bodyAlpha = 0.55f;
        [Tooltip("흰 속 빛 반지름 (조각 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _coreScale = 0.32f;
        [Tooltip("속 빛과 빛무리가 일렁이는 폭 (비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _flicker = 0.18f;
        [Tooltip("일렁이는 빠르기")]
        [SerializeField, Min(0f)] private float _flickerSpeed = 1.6f;

        [Header("고리")]
        [Tooltip("고리마다의 반지름 (조각 반지름에 대한 비율). 안쪽부터 쓴다")]
        [SerializeField] private float[] _ringRadii = { 0.5f, 0.72f, 0.94f };
        [Tooltip("고리마다의 도는 빠르기(초당 도). 음수면 반대로 돈다")]
        [SerializeField] private float[] _ringSpeeds = { 40f, -26f, 15f };
        [Tooltip("고리마다의 끊긴 틈 수. 링 미로 벽처럼 틈이 있다")]
        [SerializeField] private int[] _ringGaps = { 1, 2, 3 };
        [Tooltip("틈 하나의 각도(도)")]
        [SerializeField, Range(0f, 120f)] private float _gapAngle = 34f;
        [Tooltip("고리 선 두께 (조각 반지름에 대한 비율). 양쪽으로 부드럽게 번진다")]
        [SerializeField, Min(0f)] private float _ringWidth = 0.05f;
        [Tooltip("고리 진하기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _ringAlpha = 0.9f;

        [Header("결")]
        [Tooltip("속 빛에서 뻗는 홍채 결 수")]
        [SerializeField, Range(0, 32)] private int _fiberCount = 14;
        [Tooltip("홍채 결이 닿는 반지름 (조각 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _fiberLength = 0.62f;
        [Tooltip("홍채 결 진하기 (0~1). 결마다 따로 깜빡인다")]
        [SerializeField, Range(0f, 1f)] private float _fiberAlpha = 0.35f;

        [Header("봉인")]
        [Tooltip("봉인 상태의 껍질(동공) 색")]
        [SerializeField] private Color _shellColor = new Color(0.9f, 0.92f, 0.96f, 1f);
        [Tooltip("봉인 상태에서 껍질 안에 비치는 구슬 크기 (드러난 크기에 대한 비율)")]
        [SerializeField, Range(0.1f, 1f)] private float _sealedInnerScale = 0.5f;
        [Tooltip("봉인 상태에서 껍질 안에 비치는 구슬 진하기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _sealedInnerAlpha = 0.55f;
        [Tooltip("봉인 상태에서 고리가 도는 빠르기 배율")]
        [SerializeField, Range(0f, 1f)] private float _sealedSpin = 0.15f;
        [Tooltip("껍질이 깨지는 조각 수. 금도 조각 경계를 따라 간다")]
        [SerializeField, Range(3, 16)] private int _shardCount = 12;
        [Tooltip("껍질을 가운데에서 가장자리까지 나누는 고리 수. 조각 수와 곱한 만큼 작은 조각이 생긴다")]
        [SerializeField, Range(1, 5)] private int _shardRings = 3;
        [Tooltip("조각이 날아가며 작아지는 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _shardShrink = 0.5f;
        [Tooltip("금 선 두께 (조각 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _crackWidth = 0.035f;
        [Tooltip("깨진 껍질 조각이 날아가는 거리 (조각 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _shardDistance = 1.2f;
        [Tooltip("깨진 껍질 조각이 날아가며 도는 각도(도)")]
        [SerializeField] private float _shardSpin = 90f;

        [Header("모여드는 빛 알갱이")]
        [Tooltip("봉인된 동공이 다시 맺힐 때 가운데로 모여드는 빛 알갱이 수")]
        [SerializeField, Range(0, 48)] private int _gatherCount = 18;
        [Tooltip("빛 알갱이가 출발하는 거리 (껍질 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _gatherRadius = 3.5f;
        [Tooltip("빛 알갱이가 모여드는 동안 도는 바퀴 수")]
        [SerializeField] private float _gatherTurns = 0.6f;
        [Tooltip("빛 알갱이 크기 (껍질 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _gatherSize = 0.09f;
        [Tooltip("빛 알갱이마다 출발이 늦어지는 폭 (모여드는 전체 시간에 대한 비율)")]
        [SerializeField, Range(0f, 0.9f)] private float _gatherStagger = 0.5f;

        [Header("빛 알갱이")]
        [Tooltip("둘레를 도는 빛 알갱이 수")]
        [SerializeField, Range(0, 8)] private int _moteCount = 3;
        [Tooltip("빛 알갱이가 도는 반지름 (조각 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _moteOrbit = 1.25f;
        [Tooltip("빛 알갱이 크기 (조각 반지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _moteSize = 0.07f;
        [Tooltip("빛 알갱이가 도는 빠르기(초당 도)")]
        [SerializeField] private float _moteSpeed = 50f;

        // 조각마다 다르게 움직이도록 정하는 출발점
        private float _seed;
        private float _time;
        // 고리마다 지금까지 돈 각도. 도는 빠르기가 바뀌어도 튀지 않게 쌓는다.
        private float[] _ringTurns = new float[0];
        // 껍질 조각 경계 각도들. 조각마다 다르게 깨지도록 한 번 정한다.
        private float[] _shardAngles = new float[0];

        /// <summary>고리들이 맞물린 정도 (0 각자 돎 ~ 1 틈이 한 줄로 맞물려 멈춤)</summary>
        public float Lock { get; set; }
        /// <summary>봉인된 정도 (0 드러남 ~ 1 흰 껍질 안에 희미하게 비침)</summary>
        public float Seal { get; set; }
        public float Reflection { get; set; }
        /// <summary>껍질에 금이 간 정도 (0~1)</summary>
        public float Crack { get; set; }
        /// <summary>껍질 조각이 흩어진 정도 (0~1). 0보다 크면 껍질 진하기는 Seal 대신 이 값으로 옅어진다</summary>
        public float Shatter { get; set; }
        /// <summary>빛 알갱이가 가운데로 모여든 정도 (0~1). 0이나 1이면 그리지 않는다</summary>
        public float Gather { get; set; }
        /// <summary>껍질을 그리는 진하기 배율 (0~1). 다른 그림이 껍질을 대신 그리는 동안 0으로 둔다</summary>
        public float ShellAlpha { get; set; } = 1f;

        protected override void Awake()
        {
            base.Awake();
            _seed = Random.Range(0f, 100f);
            _shardAngles = new float[_shardCount];
            float step = 360f / _shardCount;
            for (int i = 0; i < _shardCount; i++) _shardAngles[i] = i * step + Random.Range(-0.3f, 0.3f) * step;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            _time += dt;
            if (_ringTurns.Length != _ringSpeeds.Length) _ringTurns = new float[_ringSpeeds.Length];
            float spin = Mathf.Lerp(1f, _sealedSpin, Mathf.Clamp01(Seal));
            for (int k = 0; k < _ringTurns.Length; k++) _ringTurns[k] += _ringSpeeds[k] * spin * dt;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 center = rect.center;
            float r = Mathf.Min(rect.width, rect.height) * 0.5f;
            if (r <= 0f || color.a <= 0f) return;

            float seal = Mathf.Clamp01(Seal);
            float crack = Mathf.Clamp01(Crack);
            float shatter = Mathf.Clamp01(Shatter);
            float shellAlpha = (shatter > 0f ? 1f - shatter : seal) * Mathf.Clamp01(ShellAlpha);
            // 봉인되면 안쪽 구슬이 작고 희미해지고, 금이 갈수록 안에서 빛이 새어 나온다.
            float inner = Mathf.Lerp(1f, _sealedInnerAlpha + (1f - _sealedInnerAlpha) * crack * 0.6f, seal);
            float scale = Mathf.Lerp(1f, _sealedInnerScale, seal);
            float shellR = r;
            r *= scale;
            float t = _time * _flickerSpeed;
            float flicker = 1f + _flicker * (Mathf.PerlinNoise(t, _seed) * 2f - 1f);
            float haloFlicker = 1f + _flicker * (Mathf.PerlinNoise(t * 0.6f, _seed + 7f) * 2f - 1f);
            Color tint = color;
            Color white = Color.Lerp(tint, Color.white, 0.85f);
            white.a = tint.a;

            AddFan(vh, center, r * _haloScale * haloFlicker, Fade(tint, _haloAlpha * haloFlicker * inner), Fade(tint, 0f));
            if (shellAlpha > 0f) AddShell(vh, center, shellR, shatter, Fade(_shellColor, shellAlpha * tint.a));
            AddFan(vh, center, r * _bodyScale, Fade(tint, _bodyAlpha * inner), Fade(tint, _bodyAlpha * 0.15f * inner));

            for (int k = 0; k < _fiberCount; k++)
            {
                float angle = k * 360f / _fiberCount + 7f * Mathf.Sin(_time * 0.4f + k);
                float blink = 0.5f + 0.5f * Mathf.PerlinNoise(_time * 0.9f + k * 3.1f, _seed);
                AddSpoke(vh, center, r * _coreScale * 0.8f, r * _fiberLength, angle, r * 0.02f, Fade(white, _fiberAlpha * blink * inner));
            }

            int rings = Mathf.Min(_ringRadii.Length, Mathf.Min(_ringSpeeds.Length, _ringGaps.Length));
            float free = 1f - Mathf.Clamp01(Lock);
            for (int k = 0; k < rings; k++)
            {
                // 틈은 맞물렸을 때 모두 위쪽(90도)에서 한 줄로 선다.
                float turned = k < _ringTurns.Length ? _ringTurns[k] : 0f;
                float spin = (turned + _seed * 37f * (k + 1)) * free;
                AddBrokenRing(vh, center, r * _ringRadii[k], r * _ringWidth, 90f + spin, _ringGaps[k], Fade(white, _ringAlpha * inner));
            }

            AddFan(vh, center, r * _coreScale * flicker, Fade(Color.white, tint.a * inner), Fade(white, 0f));
            if (Reflection > 0f)
            {
                AddFan(vh, center, r * 2f, Fade(tint, Reflection), Fade(tint, 0f));
                AddFan(vh, center, r * 0.48f, Fade(Color.white, Reflection * tint.a), Fade(tint, 0f));
            }
            if (crack > 0f && shatter < 1f) AddCracks(vh, center, shellR, crack, Fade(Color.white, tint.a * (1f - shatter)));

            if (Gather > 0f && Gather < 1f) AddGather(vh, center, shellR, Gather, tint);

            float motes = 1f - seal;
            for (int k = 0; k < _moteCount && motes > 0f; k++)
            {
                float angle = _moteSpeed * _time * (1f + 0.3f * k) + k * 360f / Mathf.Max(1, _moteCount) + _seed * 11f;
                float wobble = 1f + 0.12f * Mathf.Sin(_time * 1.7f + k * 2.3f);
                Vector2 at = center + (Vector2)Shapes.Polar(r * _moteOrbit * wobble, angle);
                float twinkle = 0.4f + 0.6f * Mathf.PerlinNoise(_time * 2f + k * 5f, _seed + 3f);
                AddFan(vh, at, r * _moteSize * 2f, Fade(white, twinkle * motes), Fade(white, 0f), MOTE_SEGMENTS);
            }
        }

        /// <summary>
        /// 바깥에서 소용돌이치며 가운데로 모여드는 빛 알갱이들을 그린다. 알갱이마다 조금씩 늦게 출발하고, 가까워질수록 작아지며 모두 gather가 1일 때 가운데에 닿는다.
        /// center, 껍질 반지름 radius, gather(0~1), tint와 모여드는 빛 알갱이 설정을 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private void AddGather(VertexHelper vh, Vector2 center, float radius, float gather, Color tint)
        {
            for (int i = 0; i < _gatherCount; i++)
            {
                float start = _gatherStagger * Mathf.PerlinNoise(_seed + i * 1.7f, 0.5f);
                float p = Mathf.Clamp01((gather - start) / (1f - start));
                if (p <= 0f || p >= 1f) continue;
                float eased = p * p;
                float baseAngle = i * 137.5f + _seed * 13f;
                float distance = radius * _gatherRadius * (0.7f + 0.3f * Mathf.PerlinNoise(_seed, i * 0.9f)) * (1f - eased);
                Vector2 at = center + (Vector2)Shapes.Polar(distance, baseAngle + _gatherTurns * 360f * eased);
                float alpha = Mathf.SmoothStep(0f, 1f, p / 0.25f) * tint.a;
                float size = radius * _gatherSize * Mathf.Lerp(1f, 0.4f, eased);
                AddFan(vh, at, size * 2.2f, Fade(tint, alpha * 0.6f), Fade(tint, 0f), MOTE_SEGMENTS);
                AddFan(vh, at, size, Fade(Color.white, alpha), Fade(Color.white, 0f), MOTE_SEGMENTS);
            }
        }

        /// <summary>
        /// 흰 껍질을 조각 경계 각도와 고리 경계로 나눈 작은 조각들로 그린다. shatter만큼 조각이 작아지며 바깥으로 날아가 돈다. 바깥 고리 조각일수록 멀리 날아간다.
        /// center, 껍질 반지름 radius, shatter(0~1), color, 조각 경계 각도, 조각 고리 수를 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private void AddShell(VertexHelper vh, Vector2 center, float radius, float shatter, Color color)
        {
            int count = _shardAngles.Length;
            if (count == 0)
            {
                AddFan(vh, center, radius, color, color);
                return;
            }
            float fly = 1f - (1f - shatter) * (1f - shatter);
            for (int i = 0; i < count; i++)
            {
                float from = _shardAngles[i];
                float to = i + 1 < count ? _shardAngles[i + 1] : _shardAngles[0] + 360f;
                int segments = Mathf.Max(2, Mathf.CeilToInt((to - from) / 360f * FAN_SEGMENTS));
                for (int k = 0; k < _shardRings; k++)
                {
                    float inner = BandRadius(i, k, radius);
                    float outer = BandRadius(i, k + 1, radius);
                    int piece = i * _shardRings + k;
                    // 조각마다 날아가는 방향을 조금씩 흩뜨린다.
                    float mid = (from + to) * 0.5f + (Mathf.PerlinNoise(_seed + piece * 0.73f, 2.5f) - 0.5f) * (to - from) * 0.8f;
                    Vector2 dir = Shapes.Polar(1f, mid);
                    Vector2 pivot = center + (Vector2)Shapes.Polar((inner + outer) * 0.5f, (from + to) * 0.5f);
                    float reach = 0.5f + (k + 1f) / _shardRings;
                    Vector2 offset = dir * radius * _shardDistance * reach * fly;
                    float turn = _shardSpin * fly * (piece % 2 == 0 ? 1f : -1f) * (0.6f + 0.8f * Mathf.PerlinNoise(_seed, piece * 1.1f));
                    float scale = 1f - _shardShrink * fly;
                    // 조각마다 밝기를 조금 달리해 깨진 면이 보이게 한다.
                    Color shade = Color.Lerp(color, Fade(Color.white, color.a), 0.15f * (piece % 3) * shatter);
                    int start = vh.currentVertCount;
                    for (int s = 0; s <= segments; s++)
                    {
                        float angle = Mathf.Lerp(from, to, s / (float)segments);
                        Vector2 a = center + (Vector2)Shapes.Polar(inner, angle);
                        Vector2 b = center + (Vector2)Shapes.Polar(outer, angle);
                        vh.AddVert(Piece(a, pivot, turn, scale) + offset, shade, Vector4.zero);
                        vh.AddVert(Piece(b, pivot, turn, scale) + offset, shade, Vector4.zero);
                    }
                    for (int s = 0; s < segments; s++)
                    {
                        int v = start + s * 2;
                        vh.AddTriangle(v, v + 1, v + 3);
                        vh.AddTriangle(v, v + 3, v + 2);
                    }
                }
            }
        }

        /// <summary>
        /// 껍질 조각 경계를 따라 가운데에서 바깥으로 뻗는 들쭉날쭉한 금과, 고리 경계를 따라 도는 금을 그린다. crack만큼 자라고, 고리 금은 뻗는 금이 지나간 뒤에 생긴다.
        /// center, 껍질 반지름 radius, crack(0~1), color, 조각 경계 각도, 조각 고리 수를 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private void AddCracks(VertexHelper vh, Vector2 center, float radius, float crack, Color color)
        {
            const int STEPS = 5;
            const int ARC_STEPS = 4;
            float width = radius * _crackWidth;
            int count = _shardAngles.Length;
            for (int i = 0; i < count; i++)
            {
                // 금마다 자라기 시작하는 때를 조금씩 늦춰 한꺼번에 갈라지지 않게 한다.
                float grow = Mathf.Clamp01(crack * 1.4f - (i % 3) * 0.15f);
                if (grow <= 0f) continue;
                Vector2 prev = center;
                for (int s = 1; s <= STEPS; s++)
                {
                    float k = s / (float)STEPS;
                    if (k > grow) break;
                    float jag = (Mathf.PerlinNoise(_seed + i * 3.7f, s * 1.3f) - 0.5f) * 28f;
                    Vector2 next = center + (Vector2)Shapes.Polar(radius * k, _shardAngles[i] + jag);
                    AddSegment(vh, prev, next, width * (1.2f - k * 0.6f), color);
                    prev = next;
                }
                float from = _shardAngles[i];
                float to = i + 1 < count ? _shardAngles[i + 1] : _shardAngles[0] + 360f;
                for (int k = 1; k < _shardRings; k++)
                {
                    float band = BandRadius(i, k, radius);
                    float arc = Mathf.Clamp01((grow - band / radius) * 2.5f);
                    if (arc <= 0f) continue;
                    Vector2 last = center + (Vector2)Shapes.Polar(band, from);
                    for (int s = 1; s <= ARC_STEPS; s++)
                    {
                        float u = s / (float)ARC_STEPS;
                        if (u > arc) break;
                        Vector2 next = center + (Vector2)Shapes.Polar(band, Mathf.Lerp(from, to, u));
                        AddSegment(vh, last, next, width * 0.7f, color);
                        last = next;
                    }
                }
            }
        }

        /// <summary>
        /// 껍질 조각의 고리 경계 반지름을 구한다. 경계마다 조금씩 흔들어 조각 모양이 고르지 않게 한다.
        /// 조각 번호 wedge, 경계 번호 band(0 가운데 ~ 고리 수 가장자리), 껍질 반지름 radius, _seed를 사용하며, 경계 반지름을 반환한다.
        /// </summary>
        private float BandRadius(int wedge, int band, float radius)
        {
            if (band <= 0) return 0f;
            if (band >= _shardRings) return radius;
            float jitter = (Mathf.PerlinNoise(_seed + wedge * 2.3f, band * 4.1f) - 0.5f) * 0.25f;
            return radius * Mathf.Clamp01(band / (float)_shardRings + jitter / _shardRings);
        }

        /// <summary>
        /// 조각의 한 점을 pivot을 중심으로 줄이고 돌린다.
        /// point, pivot, degrees, scale을 사용하며, 바뀐 점을 반환한다.
        /// </summary>
        private static Vector2 Piece(Vector2 point, Vector2 pivot, float degrees, float scale)
        {
            return pivot + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * ((point - pivot) * scale));
        }

        /// <summary>
        /// 두 점을 잇는 굵은 선분 하나를 그린다.
        /// a, b, 두께 width, color를 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x) * width * 0.5f;
            int start = vh.currentVertCount;
            vh.AddVert(a - side, color, Vector4.zero);
            vh.AddVert(a + side, color, Vector4.zero);
            vh.AddVert(b + side, color, Vector4.zero);
            vh.AddVert(b - side, color, Vector4.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        /// <summary>
        /// 색의 알파에 a를 곱한 색을 만든다.
        /// color와 a를 사용하며, 새 색을 반환한다.
        /// </summary>
        private static Color Fade(Color color, float a)
        {
            color.a *= a;
            return color;
        }

        /// <summary>
        /// 가운데에서 바깥으로 색이 바뀌는 꽉 찬 원을 그린다.
        /// center, 반지름 radius, 가운데 색 inner, 가장자리 색 outer, 분할 수 segments를 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private static void AddFan(VertexHelper vh, Vector2 center, float radius, Color inner, Color outer, int segments = FAN_SEGMENTS)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, inner, Vector4.zero);
            for (int i = 0; i < segments; i++) vh.AddVert(center + (Vector2)Shapes.Polar(radius, 360f * i / segments), outer, Vector4.zero);
            for (int i = 0; i < segments; i++) vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        }

        /// <summary>
        /// 틈이 같은 간격으로 난 고리를 그린다. 선은 가운데가 진하고 양쪽 가장자리로 옅어진다.
        /// center, 반지름 radius, 선 두께 width, 첫 틈 가운데 각도 gapCenter(도), 틈 수 gaps, color를 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private void AddBrokenRing(VertexHelper vh, Vector2 center, float radius, float width, float gapCenter, int gaps, Color color)
        {
            if (gaps <= 0)
            {
                AddArc(vh, center, radius, width, gapCenter, gapCenter + 360f, color);
                return;
            }
            float step = 360f / gaps;
            float gap = Mathf.Min(_gapAngle, step * 0.9f);
            for (int g = 0; g < gaps; g++)
            {
                float from = gapCenter + g * step + gap * 0.5f;
                AddArc(vh, center, radius, width, from, from + step - gap, color);
            }
        }

        /// <summary>
        /// 원호 하나를 부드러운 선으로 그린다. 안쪽, 가운데, 바깥쪽 세 겹의 정점을 두고 가운데만 진하게 칠한다.
        /// center, 반지름 radius, 선 두께 width, 시작 각도 from과 끝 각도 to(도), color를 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private static void AddArc(VertexHelper vh, Vector2 center, float radius, float width, float from, float to, Color color)
        {
            int segments = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) / 360f * ARC_SEGMENTS_PER_TURN));
            Color clear = Fade(color, 0f);
            int start = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (float)segments);
                // 끝으로 갈수록 옅어져 고리 끝이 뭉툭하지 않게 한다.
                float end = Mathf.Min(i, segments - i) / (float)segments;
                Color mid = Fade(color, Mathf.Clamp01(end * 6f));
                vh.AddVert(center + (Vector2)Shapes.Polar(radius - width, angle), clear, Vector4.zero);
                vh.AddVert(center + (Vector2)Shapes.Polar(radius, angle), mid, Vector4.zero);
                vh.AddVert(center + (Vector2)Shapes.Polar(radius + width, angle), clear, Vector4.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int a = start + i * 3;
                int b = a + 3;
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
                vh.AddTriangle(a + 1, a + 2, b + 2);
                vh.AddTriangle(a + 1, b + 2, b + 1);
            }
        }

        /// <summary>
        /// 가운데에서 바깥으로 뻗는 가는 결 하나를 그린다. 안쪽이 진하고 바깥 끝으로 옅어진다.
        /// center, 시작 반지름 from, 끝 반지름 to, angle(도), 두께 width, color를 사용하며, vh에 정점과 삼각형을 더한다.
        /// </summary>
        private static void AddSpoke(VertexHelper vh, Vector2 center, float from, float to, float angle, float width, Color color)
        {
            Vector2 dir = Shapes.Polar(1f, angle);
            Vector2 side = new Vector2(-dir.y, dir.x) * width;
            Color clear = Fade(color, 0f);
            int start = vh.currentVertCount;
            vh.AddVert(center + dir * from - side, color, Vector4.zero);
            vh.AddVert(center + dir * from + side, color, Vector4.zero);
            vh.AddVert(center + dir * to + side * 0.3f, clear, Vector4.zero);
            vh.AddVert(center + dir * to - side * 0.3f, clear, Vector4.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
