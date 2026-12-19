using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 빛이 가루로 흩날리다가 한 곳으로 모여드는 그림. 알갱이는 저마다 다른 때에 떨어져 나와 흩어진 뒤 모일 자리로 빨려 간다.
    /// 자리는 모두 이 그림의 RectTransform 안 좌표이고, 그림의 색이 가루의 색이다.
    /// </summary>
    public class LightDustGraphic : MaskableGraphic
    {
        /// <summary>가루 알갱이 하나의 출발 자리와 움직임</summary>
        private struct Grain
        {
            public Vector2 Start;
            public Vector2 Drift;
            public float Release;
            public float Fly;
            public float Size;
            public float Phase;
        }

        private const int SIDES = 6;
        // 알갱이가 날아가는 시간이 저마다 달라지는 폭
        private const float FLY_VARIATION = 0.2f;

        [Header("가루")]
        [Tooltip("알갱이 수")]
        [SerializeField, Range(1, 400)] private int _count = 140;
        [Tooltip("알갱이 반지름 (빛 지름에 대한 비율)")]
        [SerializeField, Min(0.001f)] private float _grainSize = 0.09f;
        [Tooltip("흩어지는 거리 (빛 지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _scatter = 2.2f;
        [Tooltip("흩날리며 옆으로 흔들리는 폭 (빛 지름에 대한 비율)")]
        [SerializeField, Min(0f)] private float _sway = 0.35f;

        [Header("시간")]
        [Tooltip("첫 알갱이부터 마지막 알갱이까지 떨어져 나오는 시간(초)")]
        [SerializeField, Min(0f)] private float _releaseSeconds = 0.9f;
        [Tooltip("알갱이 하나가 흩어졌다가 모일 자리에 닿기까지의 시간(초)")]
        [SerializeField, Min(0.05f)] private float _flySeconds = 1.2f;

        private Grain[] _grains = new Grain[0];
        private Vector2 _target;
        // 한 곳으로 모이는지. 거짓이면 흩어진 채 옅어져 사라진다.
        private bool _gathers;
        private float _t;
        private float _diameter;

        /// <summary>첫 알갱이가 떨어져 나온 뒤 마지막 알갱이가 닿기까지의 시간(초)</summary>
        public float Duration => _releaseSeconds + _flySeconds * (1f + FLY_VARIATION);

        /// <summary>빛에서 가루가 떨어져 나간 정도 (0~1)</summary>
        public float Released => _releaseSeconds > 0f ? Mathf.Clamp01(_t / _releaseSeconds) : 1f;

        /// <summary>모일 자리에 닿은 알갱이의 비율 (0~1)</summary>
        public float Arrived { get; private set; }

        /// <summary>
        /// 둥근 빛이 있던 자리에서 가루를 새로 만든다.
        /// from(빛의 자리)과 diameter(빛의 지름), 가루와 시간 설정을 사용하며, 알갱이들과 _t, Arrived를 바꾸고 그림을 켠다.
        /// </summary>
        public void Begin(Vector2 from, float diameter)
        {
            Prepare(diameter);
            for (int i = 0; i < _count; i++)
            {
                Vector2 offset = Random.insideUnitCircle;
                // 빛의 가운데에서 바깥쪽으로 흩어지되 방향이 조금씩 어긋나게 한다.
                _grains[i] = MakeGrain(from + offset * (diameter * 0.45f), offset.normalized + Random.insideUnitCircle * 0.8f);
            }
        }

        /// <summary>
        /// 글줄처럼 네모난 자리 전체에서 가루를 새로 만든다. 줄 높이를 빛 지름으로 삼는다.
        /// area(가루가 나올 네모)와 가루와 시간 설정을 사용하며, 알갱이들과 _t, Arrived를 바꾸고 그림을 켠다.
        /// </summary>
        public void Begin(Rect area)
        {
            Prepare(area.height);
            for (int i = 0; i < _count; i++)
            {
                Vector2 start = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                _grains[i] = MakeGrain(start, Random.insideUnitCircle * 1.5f);
            }
        }

        /// <summary>
        /// 네모난 자리 여러 곳에서 한꺼번에 가루를 새로 만든다. 알갱이를 자리마다 고르게 나누고, 첫 자리의 높이를 빛 지름으로 삼는다.
        /// areas(가루가 나올 네모들, 하나 이상)와 가루와 시간 설정을 사용하며, 알갱이들과 _t, Arrived를 바꾸고 그림을 켠다.
        /// </summary>
        public void Begin(IReadOnlyList<Rect> areas)
        {
            Prepare(areas[0].height);
            for (int i = 0; i < _count; i++)
            {
                Rect area = areas[i % areas.Count];
                Vector2 start = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                _grains[i] = MakeGrain(start, Random.insideUnitCircle * 1.5f);
            }
        }

        /// <summary>
        /// 새 가루를 만들 준비를 한다.
        /// diameter(크기와 흩어지는 거리의 기준이 되는 빛 지름)를 사용하며, _grains, _diameter, _t, Arrived를 바꾸고 그림을 켠다.
        /// </summary>
        private void Prepare(float diameter)
        {
            _grains = new Grain[_count];
            _diameter = diameter;
            _t = 0f;
            Arrived = 0f;
            enabled = true;
        }

        /// <summary>
        /// 알갱이 하나의 움직임을 정한다.
        /// start(출발 자리)와 direction(흩어질 방향), _diameter, 가루와 시간 설정을 사용하며, 알갱이를 반환한다.
        /// </summary>
        private Grain MakeGrain(Vector2 start, Vector2 direction) => new Grain
        {
            Start = start,
            Drift = direction * (Random.Range(0.4f, 1f) * _scatter * _diameter),
            Release = Random.value * _releaseSeconds,
            Fly = _flySeconds * Random.Range(1f - FLY_VARIATION, 1f + FLY_VARIATION),
            Size = _grainSize * _diameter * Random.Range(0.4f, 1.2f),
            Phase = Random.value * 2f * Mathf.PI,
        };

        /// <summary>
        /// 가루를 그 순간의 모습으로 옮긴다.
        /// t(가루가 떨어져 나오기 시작한 뒤의 시간)와 target(모일 자리)을 사용하며, _t, _target, _gathers, Arrived를 바꾸고 다시 그리게 한다.
        /// </summary>
        public void Place(float t, Vector2 target)
        {
            _target = target;
            _gathers = true;
            Advance(t);
        }

        /// <summary>
        /// 가루를 그 순간의 모습으로 옮기되, 한 곳으로 모으지 않고 흩어진 채 옅어지며 사라지게 한다.
        /// t(가루가 떨어져 나오기 시작한 뒤의 시간)를 사용하며, _t, _gathers, Arrived를 바꾸고 다시 그리게 한다.
        /// </summary>
        public void Scatter(float t)
        {
            _gathers = false;
            Advance(t);
        }

        /// <summary>
        /// 가루의 시간을 옮기고 움직임이 끝난 알갱이의 비율을 센다.
        /// t와 알갱이들을 사용하며, _t, Arrived를 바꾸고 다시 그리게 한다.
        /// </summary>
        private void Advance(float t)
        {
            _t = t;
            int arrived = 0;
            foreach (Grain grain in _grains)
                if (t >= grain.Release + grain.Fly) arrived++;
            Arrived = _grains.Length > 0 ? (float)arrived / _grains.Length : 1f;
            SetVerticesDirty();
        }

        /// <summary>
        /// 날아가는 중인 알갱이를 가운데가 밝고 가장자리가 옅은 작은 빛으로 그린다.
        /// vh, 알갱이들, _t, _target, _gathers, 색을 사용하며, vh에 꼭짓점과 삼각형을 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Grain grain in _grains)
            {
                float u = (_t - grain.Release) / grain.Fly;
                if (u <= 0f || u >= 1f) continue;
                Vector2 side = new Vector2(-grain.Drift.y, grain.Drift.x).normalized;
                Vector2 floating = grain.Start + grain.Drift * (1f - (1f - u) * (1f - u))
                                   + side * (Mathf.Sin(u * 7f + grain.Phase) * Mathf.Sin(u * Mathf.PI) * _sway * _diameter);
                // 처음에는 흩날리다가 끝으로 갈수록 빠르게 빨려 간다.
                Vector2 position = _gathers ? Vector2.Lerp(floating, _target, u * u * u) : floating;
                float alpha = Mathf.Clamp01(u * 8f) * (0.75f + 0.25f * Mathf.Sin(_t * 18f + grain.Phase));
                if (!_gathers) alpha *= 1f - u;
                AddGrain(vh, position, grain.Size * Mathf.Lerp(1f, 0.6f, u), alpha);
            }
        }

        /// <summary>
        /// 알갱이 하나를 그린다.
        /// vh와 position, radius, alpha, 그림의 색을 사용하며, vh에 꼭짓점과 삼각형을 더한다.
        /// </summary>
        private void AddGrain(VertexHelper vh, Vector2 position, float radius, float alpha)
        {
            Color center = color;
            center.a *= alpha;
            Color edge = center;
            edge.a = 0f;
            int first = vh.currentVertCount;
            vh.AddVert(position, center, Vector4.zero);
            for (int i = 0; i < SIDES; i++)
            {
                float angle = i * 2f * Mathf.PI / SIDES;
                vh.AddVert(position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, edge, Vector4.zero);
                vh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % SIDES);
            }
        }
    }
}
