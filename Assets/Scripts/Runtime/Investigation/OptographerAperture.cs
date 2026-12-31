using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>광학부의 눈금 링과 조리개 날을 움직이고 렌즈 표시는 제자리에 유지한다.</summary>
    [Serializable]
    internal sealed class OptographerAperture
    {
        private static readonly int OPENING = Shader.PropertyToID("_Opening");

        [Header("조리개 구동")]
        [SerializeField] private MeshRenderer _shutter;
        [SerializeField, Range(0f, 1f)] private float _approachStart = .7f;
        [SerializeField, Min(.1f)] private float _seconds = 1.12f;
        [SerializeField, Range(-180f, 180f)] private float _rotation = -62f;
        [SerializeField, Range(0f, .8f)] private float _release = .28f;
        private MaterialPropertyBlock _properties;
        private Transform _barrel;
        private Transform _display;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Quaternion _displayRotation;
        private Vector3 _pivot;
        private bool _open;
        internal float Progress { get; private set; }
        internal float Opening { get; private set; }

        /// <summary>렌즈 표시부 display와 광학부의 씬 배치를 읽어 회전축과 대기 자세를 기록하고 조리개를 닫아 둔다.</summary>
        internal void Bind(Transform display)
        {
            _properties = new MaterialPropertyBlock();
            _display = display;
            _barrel = display.parent;
            _homePosition = _barrel.localPosition;
            _homeRotation = _barrel.localRotation;
            _displayRotation = display.localRotation;
            _pivot = Vector3.Scale(display.localPosition, _barrel.localScale);
            // 다가가기 전에도 닫힌 날이 보이도록 대기 자세를 적용한다.
            Apply(0f);
        }

        /// <summary>정해 둔 작동 시간으로 조리개를 연다. 이동 경과 시간 elapsed와 이동 길이 travel로 개방 자세를 적용하고 기동이 끝났는지 반환한다.</summary>
        internal bool Open(float elapsed, float travel) => Open(elapsed, travel, _seconds);

        /// <summary>이동 길이 travel의 끝 무렵부터 seconds초에 걸쳐 조리개를 연다. 이동 경과 시간 elapsed에 맞는 자세를 적용하고 완전히 열렸는지 반환한다.</summary>
        internal bool Open(float elapsed, float travel, float seconds)
        {
            float t = Mathf.Clamp01((elapsed - travel * _approachStart) / seconds);
            Apply(t);
            _open = t >= 1f;
            return _open;
        }

        /// <summary>장비에서 멀어지는 진행률 travel에 맞춰 열린 조리개와 눈금 링을 대기 자세로 되돌린다.</summary>
        internal void Close(float travel)
        {
            if (!_open) return;
            float t = 1f - Mathf.Clamp01(travel * 1.7f);
            Apply(t);
            if (t <= 0f) _open = false;
        }

        /// <summary>진행률 t로 눈금 링을 먼저 돌리고 날을 열며, 진행률과 열린 정도를 저장한다. 표시부에는 반대 회전을 적용해 판독 중심과 방향을 고정한다.</summary>
        private void Apply(float t)
        {
            float turn = Mathf.SmoothStep(0f, 1f, t / .93f);
            Quaternion spin = Quaternion.AngleAxis(_rotation * turn, _displayRotation * Vector3.forward);
            _barrel.localRotation = _homeRotation * spin;
            _barrel.localPosition = _homePosition + _homeRotation * (_pivot - spin * _pivot);
            _display.localRotation = Quaternion.Inverse(spin) * _displayRotation;

            Progress = t;
            Opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_release, 1f, t));
            _properties.SetFloat(OPENING, Opening);
            _shutter.SetPropertyBlock(_properties);
            _shutter.enabled = t < 1f;
        }
    }
}
