using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판이 나타나며 길이 그려질 때 길 끝에서 흩날리고 점을 얻거나 빛이 동공에 박힐 때 튀는 작은 반짝임. 길 끝이 나아간 거리만큼 알갱이를 날리고, 알갱이는 깜빡이며 작아져 사라진다.
    /// </summary>
    [Serializable]
    public class IrisStrokeSparkle
    {
        private const int MAX_GRAINS = 600;

        [Tooltip("알갱이를 그리는 재질. 아래 그림에 밝기를 더하는 부드러운 점이 어울린다")]
        [SerializeField] private Material _material;
        [Tooltip("길이 1만큼 그려질 때 날리는 알갱이 수")]
        [SerializeField, Min(0f)] private float _perLength = 10f;
        [Tooltip("알갱이가 남아 있는 가장 짧은 시간과 가장 긴 시간(초)")]
        [SerializeField] private Vector2 _seconds = new Vector2(0.4f, 1f);
        [Tooltip("알갱이의 가장 작은 지름과 가장 큰 지름")]
        [SerializeField] private Vector2 _size = new Vector2(0.06f, 0.16f);
        [Tooltip("알갱이가 사방으로 흩어지는 빠르기")]
        [SerializeField, Min(0f)] private float _spread = 0.35f;
        [Tooltip("한 자리에서 터질 때 흩어지는 빠르기에 곱하는 배율")]
        [SerializeField, Min(1f)] private float _burstSpread = 3f;
        [Tooltip("알갱이가 길이 온 쪽으로 밀려나는 빠르기")]
        [SerializeField, Min(0f)] private float _backward = 0.25f;
        [Tooltip("알갱이가 바람에 날리듯 휘는 세기")]
        [SerializeField, Min(0f)] private float _drift = 0.25f;
        [SerializeField] private Color _color = new Color(0.75f, 0.93f, 1f, 1f);
        [Tooltip("알갱이 색이 위의 색에서 흰색 쪽으로 섞이는 가장 큰 정도")]
        [SerializeField, Range(0f, 1f)] private float _whiteness = 0.7f;

        private ParticleSystem _grains;

        /// <summary>
        /// 알갱이를 그릴 파티클을 만든다. 이미 만들었으면 그대로 쓴다.
        /// 부모 parent와 Sorting Order인 sortingOrder, 재질을 사용하며, _grains를 정한다.
        /// </summary>
        public void Prepare(Transform parent, int sortingOrder)
        {
            if (_grains != null) return;
            var go = new GameObject("반짝임");
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            _grains = go.AddComponent<ParticleSystem>();
            _grains.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _grains.main;
            main.playOnAwake = false;
            main.maxParticles = MAX_GRAINS;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = _grains.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _grains.shape;
            shape.enabled = false;
            ParticleSystem.NoiseModule noise = _grains.noise;
            noise.enabled = true;
            noise.strength = _drift;
            ParticleSystem.SizeOverLifetimeModule twinkle = _grains.sizeOverLifetime;
            twinkle.enabled = true;
            // 커졌다 작아지기를 두 번 하고 사라져 깜빡이는 것처럼 보인다.
            twinkle.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(0.4f, 0.3f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f)));
            ParticleSystemRenderer grainRenderer = go.GetComponent<ParticleSystemRenderer>();
            grainRenderer.sharedMaterial = _material;
            grainRenderer.sortingOrder = sortingOrder;
        }

        /// <summary>
        /// 길 끝이 나아간 자리를 따라 기본 색 알갱이를 날린다.
        /// 월드 좌표 from, to와 알갱이 설정을 사용하며, _grains에 알갱이를 내보낸다.
        /// </summary>
        public void Emit(Vector3 from, Vector3 to) => Emit(from, to, _color);

        /// <summary>
        /// 무언가가 나아간 자리를 따라 알갱이를 날린다.
        /// 월드 좌표 from, to와 알갱이 색 color, 알갱이 설정을 사용하며, _grains에 알갱이를 내보낸다.
        /// </summary>
        public void Emit(Vector3 from, Vector3 to, Color color)
        {
            float amount = Vector3.Distance(from, to) * _perLength;
            // 조금 나아가 알갱이 하나에 못 미치면 그 몫만큼의 확률로 날린다.
            int count = Mathf.FloorToInt(amount) + (UnityEngine.Random.value < amount % 1f ? 1 : 0);
            Vector3 back = (from - to).normalized * _backward;
            for (int i = 0; i < count; i++) EmitGrain(Vector3.Lerp(from, to, UnityEngine.Random.value), back, 1f, color);
        }

        /// <summary>
        /// 한 자리에서 알갱이를 사방으로 터뜨린다.
        /// 월드 좌표 at, 알갱이 수 count, 색 color와 _burstSpread를 사용하며, _grains에 알갱이를 내보낸다.
        /// </summary>
        public void Burst(Vector3 at, int count, Color color)
        {
            for (int i = 0; i < count; i++) EmitGrain(at, Vector3.zero, _burstSpread, color);
        }

        /// <summary>
        /// 알갱이 하나를 날린다.
        /// 월드 좌표 at, 더할 속도 velocity, 흩어지는 빠르기의 배율 spread, 색 color와 알갱이 설정을 사용하며, _grains에 내보낸다.
        /// </summary>
        private void EmitGrain(Vector3 at, Vector3 velocity, float spread, Color color)
        {
            var grain = new ParticleSystem.EmitParams
            {
                position = at,
                velocity = velocity + (Vector3)(UnityEngine.Random.insideUnitCircle * (_spread * spread)),
                startLifetime = UnityEngine.Random.Range(_seconds.x, _seconds.y),
                startSize = UnityEngine.Random.Range(_size.x, _size.y),
                startColor = Color.Lerp(color, Color.white, UnityEngine.Random.value * _whiteness),
            };
            _grains.Emit(grain, 1);
        }
    }
}
