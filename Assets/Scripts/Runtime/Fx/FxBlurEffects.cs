using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 가로와 세로로 나눠 흐리는 블러 효과의 바탕. 흐림 반지름은 1080 높이 화면 기준 픽셀이고, 초점 자리를 켜면 그 안은 흐리지 않는다.
    /// </summary>
    [Serializable]
    public abstract class FxSeparableBlur : FxScreenEffect
    {
        private const float REFERENCE_HEIGHT = 1080f;

        private static readonly int TEXEL = Shader.PropertyToID("_FxTexel");
        private static readonly int RADIUS = Shader.PropertyToID("_FxRadius");
        private static readonly int FOCUS = Shader.PropertyToID("_FxFocus");
        private static readonly int FOCUS_ON = Shader.PropertyToID("_FxFocusOn");

        public override FxCategory Category => FxCategory.Blur;
        public override FxShaderKind ShaderKind => FxShaderKind.Blur;
        public override int PassCount => 2;
        /// <summary>다 걸렸을 때의 흐림 반지름(1080 높이 기준 픽셀)</summary>
        protected abstract float Radius { get; }

        /// <summary>
        /// 흐림을 끝 세기까지 올린 뒤 다음 줄까지 머무는 효과로 만든다. 영상 편집에서 장면에 거는 흐림처럼 그 줄 동안 걸려 있다.
        /// 입력값은 없으며, 공통 시간 값을 정한다.
        /// </summary>
        protected FxSeparableBlur()
        {
            SetHoldUntilNextLine(0.3f, 0.3f);
            // 흐림은 빠르게 번지다 부드럽게 자리잡고, 걷힐 때는 천천히 시작해 천천히 맑아진다.
            SetEases(FxEase.EaseOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 흐림 반지름, 화면 픽셀 크기, 초점 자리를 재질에 넣는다.
        /// material, amount, texel과 반지름, 초점 설정을 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float screenHeight = texel.y > 0f ? 1f / texel.y : REFERENCE_HEIGHT;
            material.SetVector(TEXEL, new Vector4(texel.x, texel.y, texel.y > 0f ? texel.y / texel.x : 1f, 0f));
            material.SetFloat(RADIUS, Radius * amount * screenHeight / REFERENCE_HEIGHT);
            bool focusOn = TryGetFocus(out Vector4 focus);
            material.SetVector(FOCUS, focus);
            material.SetFloat(FOCUS_ON, focusOn ? 1f : 0f);
        }

        /// <summary>
        /// 흐리지 않을 초점 자리를 알려 준다. 기본은 초점 없이 화면 전체를 흐린다.
        /// 입력값은 없으며, 초점이 있으면 true와 (중심 x, 중심 y, 반지름, 부드러움)을 반환한다.
        /// </summary>
        protected virtual bool TryGetFocus(out Vector4 focus)
        {
            focus = Vector4.zero;
            return false;
        }
    }

    /// <summary>
    /// GaussianBlur: 화면 전체가 고르게 흐려진다.
    /// </summary>
    [Serializable]
    public class FxGaussianBlur : FxSeparableBlur
    {
        [Header("효과")]
        [FxLabel("흐림 반지름(픽셀)", 0f, 40f)]
        [SerializeField] private float _radius = 6f;

        public override string DisplayName => "GaussianBlur";
        protected override float Radius => _radius;

        /// <summary>
        /// 약·중·강에 맞춰 흐림 반지름을 넣는다.
        /// level을 사용하며, _radius를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _radius = level == FxLevel.Low ? 2f : level == FxLevel.Mid ? 6f : 14f;
        }
    }

    /// <summary>
    /// DepthOfField: 정한 초점 자리만 선명하고 그 밖은 흐려진다. 2D 그림에는 깊이 값이 없어 화면 자리로 초점을 정한다.
    /// </summary>
    [Serializable]
    public class FxDepthOfField : FxSeparableBlur
    {
        [Header("효과")]
        [FxLabel("흐림 반지름(픽셀)", 0f, 40f)]
        [SerializeField] private float _radius = 7f;
        [FxLabel("초점 중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _focus = new Vector2(0.5f, 0.55f);
        [FxLabel("초점 크기(화면 높이 비율)", 0f, 1f)]
        [SerializeField] private float _focusSize = 0.22f;
        [FxLabel("초점 가장자리 부드러움", 0f, 1f)]
        [SerializeField] private float _softness = 0.18f;

        public override string DisplayName => "DepthOfField";

        /// <summary>
        /// 요소 대상일 때 고른 요소만 선명하고 나머지가 흐리도록 범위 처음 값을 요소 밖으로 둔다.
        /// 입력값은 없으며, 범위 값을 정한다.
        /// </summary>
        public FxDepthOfField()
        {
            SetDefaultArea(FxArea.Outside);
            // 초점 옮김은 렌즈를 돌리듯 천천히 시작해 천천히 맞는다.
            SetHoldUntilNextLine(0.45f, 0.35f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }
        public override bool HasScreenPoint => true;
        /// <summary>선명하게 남는 둥근 곳의 반지름(화면 높이 비율). 편집기가 초점 원을 그릴 때 쓴다</summary>
        public float FocusSize => _focusSize;
        public override Vector2 ScreenPoint
        {
            get => _focus;
            set => _focus = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }
        protected override float Radius => _radius;

        /// <summary>
        /// 약·중·강에 맞춰 흐림 반지름을 넣는다.
        /// level을 사용하며, _radius를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _radius = level == FxLevel.Low ? 3f : level == FxLevel.Mid ? 7f : 14f;
        }

        /// <summary>
        /// 초점 중심, 크기, 부드러움을 넘긴다. 요소 대상이면 초점 자리 대신 요소 가림판으로 선명한 곳을 정하므로 쓰지 않는다.
        /// 초점 설정과 대상을 사용하며, 쓸 때 true와 초점 값을 반환한다.
        /// </summary>
        protected override bool TryGetFocus(out Vector4 focus)
        {
            focus = new Vector4(_focus.x, _focus.y, _focusSize, _softness);
            return Target == FxTarget.Screen;
        }
    }

    /// <summary>
    /// ZoomBlur: 한 점에서 바깥으로 뻗는 흐림.
    /// </summary>
    [Serializable]
    public class FxZoomBlur : FxScreenEffect
    {
        private static readonly int CENTER = Shader.PropertyToID("_FxCenter");
        private static readonly int STRENGTH = Shader.PropertyToID("_FxStrength");

        [Header("효과")]
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [FxLabel("뻗는 길이", 0f, 0.6f)]
        [SerializeField] private float _strength = 0.12f;

        public override string DisplayName => "ZoomBlur";

        /// <summary>
        /// 줌 블러의 처음 시간과 보간을 넣는다. 충격처럼 빠르게 뻗고, 걷힐 때는 빠르게 줄다 끝이 남는다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxZoomBlur()
        {
            SetTiming(0.6f, 0.15f, 0.35f, 1f);
            SetEases(FxEase.EaseOut, FxEase.EaseOut);
        }
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }
        public override FxCategory Category => FxCategory.Blur;
        public override FxShaderKind ShaderKind => FxShaderKind.ZoomBlur;

        /// <summary>
        /// 약·중·강에 맞춰 뻗는 길이를 넣는다.
        /// level을 사용하며, _strength를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _strength = level == FxLevel.Low ? 0.05f : level == FxLevel.Mid ? 0.12f : 0.25f;
        }

        /// <summary>
        /// 중심과 뻗는 길이를 재질에 넣는다.
        /// material, amount, point(중심 화면 위치)와 설정을 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            material.SetVector(CENTER, new Vector4(point.x, point.y, 0f, 0f));
            material.SetFloat(STRENGTH, _strength * amount);
        }
    }

    /// <summary>
    /// RadialBlur: 한 점을 중심으로 빙글 도는 흐림.
    /// </summary>
    [Serializable]
    public class FxRadialBlur : FxScreenEffect
    {
        private static readonly int CENTER = Shader.PropertyToID("_FxCenter");
        private static readonly int ANGLE = Shader.PropertyToID("_FxAngle");
        private static readonly int ASPECT = Shader.PropertyToID("_FxAspect");

        [Header("효과")]
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [FxLabel("도는 각도(도)", 0f, 30f)]
        [SerializeField] private float _angle = 4f;

        public override string DisplayName => "RadialBlur";

        /// <summary>
        /// 회전 블러의 처음 시간과 보간을 넣는다. 빠르게 돌기 시작해 부드럽게 자리잡고, 걷힐 때는 빠르게 줄다 끝이 남는다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxRadialBlur()
        {
            SetTiming(0.8f, 0.2f, 0.35f, 1f);
            SetEases(FxEase.EaseOut, FxEase.EaseOut);
        }
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }
        public override FxCategory Category => FxCategory.Blur;
        public override FxShaderKind ShaderKind => FxShaderKind.RadialBlur;

        /// <summary>
        /// 약·중·강에 맞춰 도는 각도를 넣는다.
        /// level을 사용하며, _angle을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _angle = level == FxLevel.Low ? 1.5f : level == FxLevel.Mid ? 4f : 10f;
        }

        /// <summary>
        /// 중심, 도는 각도(라디안), 화면 비율을 재질에 넣는다.
        /// material, amount, texel, point(중심 화면 위치)와 설정을 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            material.SetVector(CENTER, new Vector4(point.x, point.y, 0f, 0f));
            material.SetFloat(ANGLE, _angle * amount * Mathf.Deg2Rad);
            material.SetFloat(ASPECT, texel.y > 0f ? texel.y / texel.x : 1f);
        }
    }
}
