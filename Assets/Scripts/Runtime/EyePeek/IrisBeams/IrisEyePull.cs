using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>표적이 동공에 모이는 동안 두 눈 그림에만 같은 변형과 잔상을 적용한다.</summary>
    [Serializable]
    internal sealed class IrisEyePull
    {
        [Header("흡수할 때 눈의 휘어짐과 잔상")]
        [SerializeField] private SpriteRenderer _sclera;
        [SerializeField] private SpriteRenderer _iris;
        [SerializeField] private Material _effect;
        [SerializeField, Range(0f, 2f)] private float _warp = 1f;
        [SerializeField, Range(0f, 2f)] private float _motionBlur = 0.8f;
        private Material _scleraPull;
        private Material _irisPull;
        private Material _originalSclera;
        private Material _originalIris;

        /// <summary>흡수 진행률 t로 눈의 변형량과 직전 위치까지의 간격을 계산해 두 그림에만 전달한다.</summary>
        internal void Draw(float t)
        {
            if (t >= 1f)
            {
                Restore();
                return;
            }
            if (t <= 0.21f || _effect == null || _sclera == null || _iris == null) return;
            if (_scleraPull == null)
            {
                _originalSclera = _sclera.sharedMaterial;
                _originalIris = _iris.sharedMaterial;
                _scleraPull = Bind(_sclera);
                _irisPull = Bind(_iris);
            }
            float pull = Amount(t);
            float trail = (pull - Amount(t - 0.082f)) * _motionBlur;
            var motion = new Vector4(pull * _warp, trail, 0f, 0f);
            _scleraPull.SetVector("_Pull", motion);
            _irisPull.SetVector("_Pull", motion);
        }

        /// <summary>layer의 원화와 월드 크기를 전용 재질에 고정해 두 그림이 각각 자기 좌표에서 휘도록 연결하고 재질을 반환한다.</summary>
        private Material Bind(SpriteRenderer layer)
        {
            var material = new Material(_effect);
            material.SetTexture("_EyeArt", layer.sprite.texture);
            material.SetVector("_Extent", layer.bounds.size);
            layer.sharedMaterial = material;
            return material;
        }

        /// <summary>진행률 t에서 선의 꼬리가 빨려들 때 가장 커지고 보상이 맺히기 전에 풀리는 압축 비율을 반환한다.</summary>
        private static float Amount(float t)
        {
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.21f, 0.73f, t));
            return rise * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.73f, 0.91f, t)));
        }

        /// <summary>전환 종료 또는 비활성화 시 보관한 원본 재질을 되돌리고 전환 전용 재질을 해제한다.</summary>
        internal void Restore()
        {
            if (_scleraPull == null) return;
            if (_sclera != null) _sclera.sharedMaterial = _originalSclera;
            if (_iris != null) _iris.sharedMaterial = _originalIris;
            UnityEngine.Object.Destroy(_scleraPull);
            UnityEngine.Object.Destroy(_irisPull);
            _scleraPull = null;
            _irisPull = null;
        }
    }
}
