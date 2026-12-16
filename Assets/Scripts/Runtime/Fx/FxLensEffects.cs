using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 렌즈와 색 보정 효과의 바탕. 한 셰이더(FxLens)를 쓰고 효과마다 모드와 값을 넣는다.
    /// </summary>
    [Serializable]
    public abstract class FxLensEffect : FxScreenEffect
    {
        private static readonly int MODE = Shader.PropertyToID("_FxLensMode");
        private static readonly int AMOUNT = Shader.PropertyToID("_FxAmount");
        private static readonly int COLOR = Shader.PropertyToID("_FxColor");
        private static readonly int CENTER = Shader.PropertyToID("_FxCenter");
        private static readonly int PARAMS = Shader.PropertyToID("_FxParams");

        public override FxShaderKind ShaderKind => FxShaderKind.Lens;

        /// <summary>
        /// 셰이더의 모드와 값을 재질에 넣는다.
        /// material, mode(0 비네트, 1 흑백, 2 색수차, 3 레터박스, 4 색 물들이기, 7 글리치, 8 눈 깜빡임, 9 충격파, 10 집중선, 11 물결, 12 반전, 13 세피아, 14 원형 닫힘, 16 조명, 18 임팩트 프레임, 19 휙 돌리기, 20 밝기·대비, 21 아지랑이, 22 색 단계 줄이기, 24 색 온도, 27 빛 새기, 29 소용돌이, 30 두 색 입히기), amount, color, center, values를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        protected static void SetLens(Material material, int mode, float amount, Color color, Vector2 center, Vector4 values)
        {
            material.SetFloat(MODE, mode);
            material.SetFloat(AMOUNT, amount);
            material.SetColor(COLOR, color);
            material.SetVector(CENTER, new Vector4(center.x, center.y, 0f, 0f));
            material.SetVector(PARAMS, values);
        }
    }

    /// <summary>
    /// Vignette: 화면 가장자리가 어두워져 시선이 가운데로 모인다.
    /// </summary>
    [Serializable]
    public class FxVignette : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("색")]
        [SerializeField] private Color _color = Color.black;
        [FxLabel("밝게 남는 크기", 0f, 0.8f)]
        [SerializeField] private float _size = 0.3f;
        [FxLabel("경계 부드러움", 0.01f, 1f)]
        [SerializeField] private float _softness = 0.45f;
        [FxLabel("둥근 정도", 0f, 1f)]
        [SerializeField] private float _roundness = 1f;
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);

        public override string DisplayName => "Vignette";
        public override FxCategory Category => FxCategory.Lens;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 비네트의 처음 시간과 보간을 넣는다. 가장자리가 천천히 조여 들고 천천히 풀린다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxVignette()
        {
            SetHoldUntilNextLine(0.6f, 0.5f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
            SetIntensity(0.75f);
        }

        /// <summary>
        /// 약·중·강에 맞춰 밝게 남는 크기와 진하기를 넣는다.
        /// level을 사용하며, _size와 세기를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _size = 0.4f; _softness = 0.5f; SetIntensity(0.45f); break;
                case FxLevel.Mid: _size = 0.3f; _softness = 0.45f; SetIntensity(0.75f); break;
                default: _size = 0.18f; _softness = 0.35f; SetIntensity(1f); break;
            }
        }

        /// <summary>
        /// 색, 중심, 크기, 부드러움, 둥근 정도를 재질에 넣는다.
        /// material, amount, texel(화면 비율 계산용), point(중심 화면 위치)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float aspect = texel.y / Mathf.Max(texel.x, 0.000001f);
            SetLens(material, 0, amount, _color, point, new Vector4(_size, _softness, aspect, _roundness));
        }
    }

    /// <summary>
    /// Grayscale: 화면에서 색이 빠져 흑백이 된다. 물들일 색을 바꾸면 세피아 같은 한 색 화면이 된다.
    /// </summary>
    [Serializable]
    public class FxGrayscale : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("물들일 색 (흰색이면 흑백)")]
        [SerializeField] private Color _tint = Color.white;

        public override string DisplayName => "Grayscale";
        public override FxCategory Category => FxCategory.Color;

        /// <summary>
        /// 흑백의 처음 시간과 보간을 넣는다. 색이 서서히 빠지고 서서히 돌아온다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxGrayscale()
        {
            SetHoldUntilNextLine(0.5f, 0.5f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 색이 빠지는 정도를 넣는다.
        /// level을 사용하며, 세기를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            SetIntensity(level == FxLevel.Low ? 0.5f : level == FxLevel.Mid ? 0.8f : 1f);
        }

        /// <summary>
        /// 물들일 색과 양을 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 1, amount, _tint, point, Vector4.zero);
        }
    }

    /// <summary>
    /// ChromaticAberration: 가장자리로 갈수록 빨강과 파랑이 어긋나 화면이 갈라져 보인다. 충격이나 어지러움에 쓴다.
    /// </summary>
    [Serializable]
    public class FxChromaticAberration : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("갈라지는 폭", 0f, 0.1f)]
        [SerializeField] private float _spread = 0.02f;
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);

        public override string DisplayName => "ChromaticAberration";
        public override FxCategory Category => FxCategory.Lens;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 색수차의 처음 시간과 보간을 넣는다. 충격처럼 뚝 갈라지고, Return을 켜거나 Reset이 풀면 빠르게 줄다 끝이 남으며 걷힌다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxChromaticAberration()
        {
            SetTiming(0.4f, 0.04f, 0.25f, 1f);
            SetEases(FxEase.Cut, FxEase.EaseOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 갈라지는 폭을 넣는다.
        /// level을 사용하며, _spread를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _spread = level == FxLevel.Low ? 0.008f : level == FxLevel.Mid ? 0.02f : 0.045f;
        }

        /// <summary>
        /// 중심과 갈라지는 폭을 재질에 넣는다.
        /// material, amount, point(중심 화면 위치)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 2, amount, Color.white, point, new Vector4(_spread, 0f, 0f, 0f));
        }
    }

    /// <summary>
    /// Letterbox: 위아래에서 검은 띠가 들어와 영화 화면처럼 좁아진다.
    /// </summary>
    [Serializable]
    public class FxLetterbox : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("띠 높이(화면 비율)", 0f, 0.3f)]
        [SerializeField] private float _height = 0.128f;
        [FxLabel("색")]
        [SerializeField] private Color _color = Color.black;

        public override string DisplayName => "Letterbox";
        public override FxCategory Category => FxCategory.Lens;
        public override bool SupportsElement => false;

        /// <summary>
        /// 레터박스의 처음 시간과 보간을 넣는다. 띠가 부드럽게 미끄러져 들어오고 나간다. 띠 높이 처음 값은 영화 화면 비율(2.39:1)이다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxLetterbox()
        {
            SetHoldUntilNextLine(0.6f, 0.5f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 띠 높이를 넣는다.
        /// level을 사용하며, _height를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            // 중은 16:9 화면을 영화 화면 비율 2.39:1로 좁히는 높이다.
            _height = level == FxLevel.Low ? 0.07f : level == FxLevel.Mid ? 0.128f : 0.18f;
        }

        /// <summary>
        /// 띠 높이와 색을 재질에 넣는다. 세기는 띠가 들어온 정도로 쓴다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 3, amount, _color, point, new Vector4(_height, 0f, 0f, 0f));
        }
    }

    /// <summary>
    /// Tint: 화면이 한 색 기운으로 물든다. 위험한 순간의 붉은 기운, 회상의 푸른 기운처럼 분위기를 바꿀 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxTint : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("색")]
        [SerializeField] private Color _color = new Color(1f, 0.45f, 0.4f);
        [FxLabel("어두운 곳에 더하는 색", 0f, 0.5f)]
        [SerializeField] private float _lift = 0.08f;

        public override string DisplayName => "Tint";
        public override FxCategory Category => FxCategory.Color;

        /// <summary>
        /// 물들이기의 처음 시간과 보간을 넣는다. 분위기가 서서히 번지고 서서히 빠진다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxTint()
        {
            SetHoldUntilNextLine(0.6f, 0.6f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
            SetIntensity(0.7f);
        }

        /// <summary>
        /// 약·중·강에 맞춰 물드는 정도를 넣는다.
        /// level을 사용하며, 세기를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            SetIntensity(level == FxLevel.Low ? 0.4f : level == FxLevel.Mid ? 0.7f : 1f);
        }

        /// <summary>
        /// 색, 더하는 색의 양, 세기를 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 4, amount, _color, point, new Vector4(_lift, 0f, 0f, 0f));
        }
    }

    /// <summary>
    /// Glitch: 화면의 가로 띠가 옆으로 튀고 색이 어긋난다. 디지털 오류, 기억이 끊기는 순간에 쓴다.
    /// </summary>
    [Serializable]
    public class FxGlitch : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("띠가 튀는 폭(화면 비율)", 0f, 0.2f)]
        [SerializeField] private float _shift = 0.04f;
        [FxLabel("가로 띠 수", 4f, 120f)]
        [SerializeField] private float _slices = 28f;
        [FxLabel("색 어긋남(화면 비율)", 0f, 0.05f)]
        [SerializeField] private float _split = 0.006f;
        [FxLabel("1초에 바뀌는 수", 1f, 60f)]
        [SerializeField] private float _rate = 14f;

        public override string DisplayName => "Glitch";
        public override FxCategory Category => FxCategory.Distort;

        /// <summary>
        /// 글리치의 처음 시간과 보간을 넣는다. 오류처럼 뚝 켜지고, Return을 켜면 0.35초 만에 뚝 꺼진다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxGlitch()
        {
            SetTiming(0.35f, 0f, 0.05f, 1f);
            SetEases(FxEase.Cut, FxEase.Cut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 튀는 폭과 색 어긋남을 넣는다.
        /// level을 사용하며, _shift와 _split을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _shift = 0.015f; _split = 0.003f; break;
                case FxLevel.Mid: _shift = 0.04f; _split = 0.006f; break;
                default: _shift = 0.09f; _split = 0.014f; break;
            }
        }

        /// <summary>
        /// 튀는 폭, 1초에 정한 수만큼 바뀌는 씨앗, 띠 수, 색 어긋남을 재질에 넣는다.
        /// material, amount, time(효과 시작 기준 실제 시간)을 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float seed = Mathf.Floor((time - Start) * _rate) % 89f;
            SetLens(material, 7, amount, Color.white, point, new Vector4(_shift, seed, _slices, _split));
        }
    }

    /// <summary>
    /// Blink: 위아래 눈꺼풀이 둥글게 감겼다 뜬다. 정신을 잃거나 시간이 지나는 순간에 쓴다.
    /// </summary>
    [Serializable]
    public class FxBlink : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("색")]
        [SerializeField] private Color _color = Color.black;
        [FxLabel("눈꺼풀 둥근 정도", 0f, 1f)]
        [SerializeField] private float _curve = 0.6f;
        [FxLabel("가장자리 부드러움", 0.001f, 0.2f)]
        [SerializeField] private float _softness = 0.04f;

        public override string DisplayName => "Blink";
        public override FxCategory Category => FxCategory.Fade;
        public override bool HasReturnOption => false;
        public override bool SupportsElement => false;

        /// <summary>
        /// 깜빡임의 처음 시간과 보간을 넣는다. 눈꺼풀은 점점 빨라지며 감기고, 잠깐 감긴 뒤 처음엔 빠르게 떠지다 천천히 다 뜬다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxBlink()
        {
            SetTiming(0.5f, 0.15f, 0.25f, 1f);
            SetEases(FxEase.EaseIn, FxEase.EaseOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 감긴 채 있는 시간과 전체 길이를 넣는다.
        /// level을 사용하며, 공통 시간 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetTiming(0.3f, 0.1f, 0.15f, 1f); break;
                case FxLevel.Mid: SetTiming(0.5f, 0.15f, 0.25f, 1f); break;
                default: SetTiming(1.2f, 0.3f, 0.5f, 1f); break;
            }
        }

        /// <summary>
        /// 색, 둥근 정도, 부드러움과 감긴 정도를 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 8, amount, _color, point, new Vector4(0f, _curve, _softness, 0f));
        }
    }

    /// <summary>
    /// Shockwave: 한 점에서 둥근 고리가 퍼지며 화면이 일렁인다. 폭발, 큰 충격, 깨달음에 쓴다.
    /// </summary>
    [Serializable]
    public class FxShockwave : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [FxLabel("퍼지는 끝 반지름(화면 높이 비율)", 0.1f, 2f)]
        [SerializeField] private float _radius = 0.9f;
        [FxLabel("고리 두께(화면 높이 비율)", 0.01f, 0.4f)]
        [SerializeField] private float _width = 0.12f;
        [FxLabel("고리가 퍼지는 보간")]
        [SerializeField] private FxEase _spreadEase = FxEase.EaseOut;
        [FxLabel("고리가 퍼지는 곡선")]
        [SerializeField] private AnimationCurve _spreadCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        [FxLabel("일렁임 세기", 0f, 0.1f)]
        [SerializeField] private float _strength = 0.03f;

        public override string DisplayName => "Shockwave";
        public override FxCategory Category => FxCategory.Distort;
        public override bool HasReturnOption => false;
        public FxEase SpreadEase => _spreadEase;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 충격파의 처음 시간과 보간을 넣는다. 고리가 바로 생겨 빠르게 퍼지다 느려지고, 퍼질수록 일렁임이 잦아든다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxShockwave()
        {
            SetTiming(0.8f, 0f, 0.6f, 1f);
            SetEases(FxEase.Cut, FxEase.EaseIn);
        }

        /// <summary>
        /// 약·중·강에 맞춰 퍼지는 반지름과 일렁임 세기를 넣는다.
        /// level을 사용하며, _radius와 _strength를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _radius = 0.5f; _strength = 0.015f; break;
                case FxLevel.Mid: _radius = 0.9f; _strength = 0.03f; break;
                default: _radius = 1.4f; _strength = 0.06f; break;
            }
        }

        /// <summary>
        /// 시작부터 지난 시간으로 고리 반지름을 구해 중심, 두께, 세기와 함께 재질에 넣는다. 고리는 "고리가 퍼지는 보간"으로 퍼지고, 상자의 들어갈 때·나갈 때 보간은 일렁임 세기에만 쓴다.
        /// material, amount, time(효과 시작 기준 실제 시간), texel(화면 비율 계산용), point(중심 화면 위치)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float progress = Curve(_spreadEase, _spreadCurve, (time - Start) / Mathf.Max(Duration, 0.01f));
            float aspect = texel.y / Mathf.Max(texel.x, 0.000001f);
            // 셰이더는 고리 가운데에서 한쪽 폭을 받으므로 두께의 반을 넘긴다.
            SetLens(material, 9, amount, Color.white, point, new Vector4(_radius * progress, _width * 0.5f, _strength, aspect));
        }
    }

    /// <summary>
    /// SpeedLines: 만화의 집중선처럼 한 점을 향한 선들이 화면 가장자리에서 번뜩인다. 놀람, 돌진, 결정적인 한마디에 쓴다.
    /// </summary>
    [Serializable]
    public class FxSpeedLines : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("선 색")]
        [SerializeField] private Color _color = Color.white;
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [FxLabel("선 칸 수", 24f, 360f)]
        [SerializeField] private float _count = 120f;
        [FxLabel("비워 둘 안쪽 반지름", 0f, 0.8f)]
        [SerializeField] private float _inner = 0.3f;
        [FxLabel("1초에 바뀌는 수", 1f, 30f)]
        [SerializeField] private float _rate = 12f;

        public override string DisplayName => "SpeedLines";
        public override FxCategory Category => FxCategory.Comic;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 집중선의 처음 시간과 보간을 넣는다. 만화 칸처럼 뚝 나타나고, Return을 켜거나 Reset이 풀면 짧게 걷힌다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxSpeedLines()
        {
            SetTiming(0.6f, 0f, 0.2f, 1f);
            SetEases(FxEase.Cut, FxEase.EaseOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 선이 차지하는 정도와 비워 둘 안쪽 크기를 넣는다.
        /// level을 사용하며, 세기와 _inner를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetIntensity(0.5f); _inner = 0.4f; break;
                case FxLevel.Mid: SetIntensity(1f); _inner = 0.3f; break;
                default: SetIntensity(1f); _inner = 0.18f; break;
            }
        }

        /// <summary>
        /// 선 색, 중심, 칸 수, 1초에 정한 수만큼 바뀌는 씨앗, 안쪽 반지름을 재질에 넣는다.
        /// material, amount, time(효과 시작 기준 실제 시간), texel(화면 비율 계산용), point(중심 화면 위치)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float aspect = texel.y / Mathf.Max(texel.x, 0.000001f);
            float seed = Mathf.Floor((time - Start) * _rate) % 97f;
            SetLens(material, 10, amount, _color, point, new Vector4(Mathf.Round(_count), seed, _inner, aspect));
        }
    }

    /// <summary>
    /// Wave: 화면이 물속처럼 좌우로 일렁인다. 꿈, 어지러움, 기억 속으로 들어가는 순간에 쓴다.
    /// </summary>
    [Serializable]
    public class FxWave : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("일렁이는 폭(화면 비율)", 0f, 0.05f)]
        [SerializeField] private float _amplitude = 0.008f;
        [FxLabel("화면 높이에 든 물결 수", 0.5f, 20f)]
        [SerializeField] private float _waves = 3f;
        [FxLabel("1초에 지나가는 물결 수", 0f, 3f)]
        [SerializeField] private float _speed = 0.3f;

        public override string DisplayName => "Wave";
        public override FxCategory Category => FxCategory.Distort;

        /// <summary>
        /// 물결의 처음 시간과 보간을 넣는다. 일렁임이 서서히 생기고 서서히 가라앉는다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxWave()
        {
            SetHoldUntilNextLine(0.8f, 0.8f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 일렁이는 폭을 넣는다.
        /// level을 사용하며, _amplitude를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _amplitude = level == FxLevel.Low ? 0.004f : level == FxLevel.Mid ? 0.008f : 0.018f;
        }

        /// <summary>
        /// 폭, 효과 시작부터 흐른 위상, 물결 수를 재질에 넣는다.
        /// material, amount, time(효과 시작 기준 실제 시간)을 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float phase = ((time - Start) * _speed % 1f) * Mathf.PI * 2f;
            SetLens(material, 11, amount, Color.white, point, new Vector4(_amplitude, phase, _waves, 0f));
        }
    }

    /// <summary>
    /// Invert: 화면의 색이 뒤집힌다. 충격의 한 순간을 찍거나 비현실적인 장면에 쓴다.
    /// </summary>
    [Serializable]
    public class FxInvert : FxLensEffect
    {
        public override string DisplayName => "Invert";
        public override FxCategory Category => FxCategory.Color;
        public override bool HasReturnOption => false;

        /// <summary>
        /// 반전의 처음 시간과 보간을 넣는다. 한 순간 뚝 뒤집혔다 뚝 돌아오는 충격 컷이다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxInvert()
        {
            SetTiming(0.12f, 0f, 0f, 1f);
            SetEases(FxEase.Cut, FxEase.Cut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 뒤집힌 채 있는 시간을 넣는다.
        /// level을 사용하며, 공통 시간 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetTiming(0.06f, 0f, 0f, 1f); break;
                case FxLevel.Mid: SetTiming(0.12f, 0f, 0f, 1f); break;
                default: SetTiming(0.3f, 0f, 0f, 1f); break;
            }
        }

        /// <summary>
        /// 뒤집는 양을 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 12, amount, Color.white, point, Vector4.zero);
        }
    }

    /// <summary>
    /// Sepia: 화면이 옛 사진처럼 누런 갈색으로 바랜다. 회상, 지난 일, 오래된 기록에 쓴다.
    /// </summary>
    [Serializable]
    public class FxSepia : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("종이 색")]
        [SerializeField] private Color _paper = new Color(0.94f, 0.86f, 0.7f, 1f);
        [FxLabel("바랜 정도", 0f, 0.6f)]
        [SerializeField] private float _fade = 0.12f;

        public override string DisplayName => "Sepia";
        public override FxCategory Category => FxCategory.Color;

        /// <summary>
        /// 세피아의 처음 시간과 보간을 넣는다. 회상으로 넘어가듯 천천히 물들고 천천히 돌아온다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxSepia()
        {
            SetHoldUntilNextLine(0.8f, 0.6f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
            // 밝은 곳이 하얗게 뭉치지 않도록 처음 세기는 다 물들이지 않는다.
            SetIntensity(0.85f);
        }

        /// <summary>
        /// 약·중·강에 맞춰 물드는 세기와 바랜 정도를 넣는다.
        /// level을 사용하며, 세기와 _fade를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetIntensity(0.5f); _fade = 0.06f; break;
                case FxLevel.Mid: SetIntensity(0.85f); _fade = 0.12f; break;
                default: SetIntensity(1f); _fade = 0.3f; break;
            }
        }

        /// <summary>
        /// 물드는 양, 종이 색, 바랜 정도를 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 13, amount, _paper, point, new Vector4(_fade, 0f, 0f, 0f));
        }
    }

    /// <summary>
    /// Iris: 화면이 한 점을 향해 원으로 닫혔다가 다시 열린다. 장면을 끊고 넘길 때나 한 곳을 콕 집을 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxIris : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("덮는 색")]
        [SerializeField] private Color _color = Color.black;
        [FxLabel("닫히는 곳(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [FxLabel("가장자리 부드러움", 0f, 0.2f)]
        [SerializeField] private float _softness = 0.01f;

        public override string DisplayName => "Iris";
        public override FxCategory Category => FxCategory.Fade;
        public override bool HasReturnOption => false;
        public override bool SupportsElement => false;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 원형 닫힘의 처음 시간과 보간을 넣는다. 점점 빨라지며 닫히고, 닫힌 채 잠깐 머문 뒤, 처음엔 빠르게 열리다 천천히 다 열린다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxIris()
        {
            SetTiming(1.2f, 0.45f, 0.45f, 1f);
            SetEases(FxEase.EaseIn, FxEase.EaseOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 닫히고 열리는 빠르기와 닫혀 있는 시간을 넣는다.
        /// level을 사용하며, 공통 시간 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetTiming(0.8f, 0.3f, 0.3f, 1f); break;
                case FxLevel.Mid: SetTiming(1.2f, 0.45f, 0.45f, 1f); break;
                default: SetTiming(2f, 0.7f, 0.7f, 1f); break;
            }
        }

        /// <summary>
        /// 닫힌 정도로 남은 원의 반지름을 구해 색, 닫히는 곳, 가장자리 폭과 함께 재질에 넣는다. 다 닫히면 화면 전체가 덮인다.
        /// material, amount, texel(화면 비율 계산용), point(닫히는 곳)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float aspect = texel.y / Mathf.Max(texel.x, 0.000001f);
            float farX = Mathf.Max(point.x, 1f - point.x) * aspect;
            float farY = Mathf.Max(point.y, 1f - point.y);
            float far = Mathf.Sqrt(farX * farX + farY * farY);
            // 가장자리 폭은 셰이더와 같은 값을 써서 다 닫혔을 때 가운데에 구멍이 남지 않게 한다.
            float soft = Mathf.Max(_softness, 0.0005f);
            float radius = (far + soft) * (1f - Mathf.Clamp01(amount)) - soft;
            SetLens(material, 14, 1f, _color, point, new Vector4(radius, soft, aspect, 0f));
        }
    }

    /// <summary>
    /// Spotlight: 한 곳만 둥글게 비추고 나머지를 어둡게 가린다. 한 인물이나 물건에 시선을 붙들 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxSpotlight : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("어둠 색")]
        [SerializeField] private Color _color = new Color(0f, 0f, 0f, 0.75f);
        [FxLabel("비추는 곳(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [FxLabel("비추는 반지름(화면 높이 비율)", 0.02f, 1f)]
        [SerializeField] private float _radius = 0.25f;
        [FxLabel("가장자리 부드러움", 0f, 0.5f)]
        [SerializeField] private float _softness = 0.08f;

        public override string DisplayName => "Spotlight";
        public override FxCategory Category => FxCategory.Lens;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 조명의 처음 시간과 보간을 넣는다. 무대 조명처럼 어둠이 서서히 내려앉고 서서히 걷힌다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxSpotlight()
        {
            SetHoldUntilNextLine(0.5f, 0.5f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 어둠의 진하기와 비추는 크기를 넣는다.
        /// level을 사용하며, _color의 투명도와 _radius를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _color.a = 0.55f; _radius = 0.35f; break;
                case FxLevel.Mid: _color.a = 0.75f; _radius = 0.25f; break;
                default: _color.a = 1f; _radius = 0.16f; break;
            }
        }

        /// <summary>
        /// 어둠 색, 비추는 곳, 반지름, 가장자리 폭, 화면 비율을 재질에 넣는다.
        /// material, amount, texel(화면 비율 계산용), point(비추는 곳)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float aspect = texel.y / Mathf.Max(texel.x, 0.000001f);
            SetLens(material, 16, amount, _color, point, new Vector4(_radius, Mathf.Max(_softness, 0.0005f), aspect, 0f));
        }
    }

    /// <summary>
    /// ImpactFrame: 한 순간 화면이 검정과 흰색 두 색으로 갈라진다. 타격, 깨달음 같은 결정적 한 컷에 쓴다.
    /// </summary>
    [Serializable]
    public class FxImpactFrame : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("어두운 쪽 색")]
        [SerializeField] private Color _ink = Color.black;
        [FxLabel("나누는 밝기", 0.05f, 0.95f)]
        [SerializeField] private float _threshold = 0.35f;
        [FxLabel("밝고 어두움 뒤집기")]
        [SerializeField] private bool _invert = true;

        public override string DisplayName => "ImpactFrame";
        public override FxCategory Category => FxCategory.Comic;
        public override bool HasReturnOption => false;

        /// <summary>
        /// 임팩트 프레임의 처음 시간과 보간을 넣는다. 뚝 바뀌어 아주 잠깐 머물고 뚝 돌아오는 한 컷이다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxImpactFrame()
        {
            SetTiming(0.15f, 0f, 0f, 1f);
            SetEases(FxEase.Cut, FxEase.Cut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 머무는 시간을 넣는다.
        /// level을 사용하며, 공통 시간 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetTiming(0.08f, 0f, 0f, 1f); break;
                case FxLevel.Mid: SetTiming(0.15f, 0f, 0f, 1f); break;
                default: SetTiming(0.3f, 0f, 0f, 1f); break;
            }
        }

        /// <summary>
        /// 어두운 쪽 색, 나누는 밝기, 뒤집기를 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 18, amount, _ink, point, new Vector4(_threshold, _invert ? 1f : 0f, 0f, 0f));
        }
    }

    /// <summary>
    /// WhipPan: 카메라를 휙 돌린 듯 화면이 옆으로 밀리며 길게 끌렸다 돌아온다. 시선이 급히 옮겨 가는 순간이나 장면을 잇는 데 쓴다.
    /// </summary>
    [Serializable]
    public class FxWhipPan : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("밀리는 거리(화면 폭 비율)", 0f, 0.5f)]
        [SerializeField] private float _distance = 0.15f;
        [FxLabel("끌린 자국 길이(화면 폭 비율)", 0f, 0.5f)]
        [SerializeField] private float _smear = 0.2f;
        [FxLabel("카메라를 오른쪽으로 돌리기(그림은 왼쪽으로 밀림)")]
        [SerializeField] private bool _toRight = true;

        public override string DisplayName => "WhipPan";
        public override FxCategory Category => FxCategory.Camera;
        public override bool HasReturnOption => false;
        public override bool SupportsElement => false;

        /// <summary>
        /// 휙 돌리기의 처음 시간과 보간을 넣는다. 점점 빨라지며 밀려 나가고, 빠르게 돌아오다 천천히 멈춘다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxWhipPan()
        {
            SetTiming(0.3f, 0.12f, 0.18f, 1f);
            SetEases(FxEase.EaseIn, FxEase.EaseOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 밀리는 거리와 끌린 자국 길이를 넣는다.
        /// level을 사용하며, _distance와 _smear를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _distance = 0.06f; _smear = 0.1f; break;
                case FxLevel.Mid: _distance = 0.15f; _smear = 0.2f; break;
                default: _distance = 0.3f; _smear = 0.4f; break;
            }
        }

        /// <summary>
        /// 밀리는 거리, 끌린 자국 길이, 방향을 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 19, amount, Color.white, point, new Vector4(_distance, _smear, _toRight ? 1f : -1f, 0f));
        }
    }

    /// <summary>
    /// BrightnessContrast: 화면의 밝기와 대비를 바꾼다. 장면을 어둡게 가라앉히거나 날카롭게 세울 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxBrightnessContrast : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("밝기(더하는 양)", -0.5f, 0.5f)]
        [SerializeField] private float _brightness = -0.08f;
        [FxLabel("대비(배)", 0.3f, 2f)]
        [SerializeField] private float _contrast = 1.1f;

        public override string DisplayName => "BrightnessContrast";
        public override FxCategory Category => FxCategory.Color;

        /// <summary>
        /// 밝기·대비의 처음 시간과 보간을 넣는다. 조명이 바뀌듯 부드럽게 바뀌고 부드럽게 돌아온다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxBrightnessContrast()
        {
            SetHoldUntilNextLine(0.6f, 0.6f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 어둡게 하는 양과 대비를 넣는다.
        /// level을 사용하며, _brightness와 _contrast를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _brightness = -0.04f; _contrast = 1.05f; break;
                case FxLevel.Mid: _brightness = -0.08f; _contrast = 1.1f; break;
                default: _brightness = -0.2f; _contrast = 1.3f; break;
            }
        }

        /// <summary>
        /// 대비와 밝기를 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 20, amount, Color.white, point, new Vector4(_contrast, _brightness, 0f, 0f));
        }
    }

    /// <summary>
    /// HeatHaze: 뜨거운 공기처럼 화면이 잘게 일렁인다. 더위, 열기, 흐려지는 정신에 쓴다.
    /// </summary>
    [Serializable]
    public class FxHeatHaze : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("일렁이는 폭(화면 비율)", 0f, 0.02f)]
        [SerializeField] private float _amplitude = 0.003f;
        [FxLabel("촘촘함", 10f, 200f)]
        [SerializeField] private float _density = 60f;
        [FxLabel("1초에 지나가는 물결 수", 0f, 5f)]
        [SerializeField] private float _speed = 1.2f;

        public override string DisplayName => "HeatHaze";
        public override FxCategory Category => FxCategory.Distort;

        /// <summary>
        /// 아지랑이의 처음 시간과 보간을 넣는다. 열기가 서서히 피어오르고 서서히 가라앉는다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxHeatHaze()
        {
            SetHoldUntilNextLine(1f, 0.8f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 일렁이는 폭을 넣는다.
        /// level을 사용하며, _amplitude를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _amplitude = level == FxLevel.Low ? 0.0015f : level == FxLevel.Mid ? 0.003f : 0.007f;
        }

        /// <summary>
        /// 폭, 효과 시작부터 흐른 위상, 촘촘함을 재질에 넣는다.
        /// material, amount, time(효과 시작 기준 실제 시간)을 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float phase = ((time - Start) * _speed % 10f) * Mathf.PI * 2f;
            SetLens(material, 21, amount, Color.white, point, new Vector4(_amplitude, phase, _density, 0f));
        }
    }

    /// <summary>
    /// Posterize: 색 단계를 줄여 포스터나 옛 게임 화면처럼 만든다. 낯선 세계, 기억이 거칠어지는 순간에 쓴다.
    /// </summary>
    [Serializable]
    public class FxPosterize : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("채널마다 남길 단계 수", 2f, 32f)]
        [SerializeField] private float _levels = 6f;

        public override string DisplayName => "Posterize";
        public override FxCategory Category => FxCategory.Color;

        /// <summary>
        /// 색 단계 줄이기의 처음 시간과 보간을 넣는다. 서서히 거칠어지고 서서히 돌아온다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxPosterize()
        {
            SetHoldUntilNextLine(0.4f, 0.4f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 남길 단계 수를 넣는다. 강할수록 단계가 적다.
        /// level을 사용하며, _levels를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _levels = level == FxLevel.Low ? 12f : level == FxLevel.Mid ? 6f : 3f;
        }

        /// <summary>
        /// 단계 수를 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 22, amount, Color.white, point, new Vector4(Mathf.Max(Mathf.Round(_levels), 2f), 0f, 0f, 0f));
        }
    }

    /// <summary>
    /// ColorTemperature: 화면을 따뜻한 주황빛이나 차가운 푸른빛으로 바꾼다. 따뜻한 기억, 차가운 현실을 가를 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxColorTemperature : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("온도(-1 차가움 ~ 1 따뜻함)", -1f, 1f)]
        [SerializeField] private float _temperature = 0.5f;

        public override string DisplayName => "ColorTemperature";
        public override FxCategory Category => FxCategory.Color;

        /// <summary>
        /// 색 온도의 처음 시간과 보간을 넣는다. 빛이 바뀌듯 천천히 물들고 천천히 돌아온다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxColorTemperature()
        {
            SetHoldUntilNextLine(0.8f, 0.8f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 온도의 크기를 넣는다. 지금 고른 따뜻함·차가움 방향은 지킨다.
        /// level을 사용하며, _temperature를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            float size = level == FxLevel.Low ? 0.25f : level == FxLevel.Mid ? 0.5f : 1f;
            _temperature = _temperature < 0f ? -size : size;
        }

        /// <summary>
        /// 온도를 재질에 넣는다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            SetLens(material, 24, amount, Color.white, point, new Vector4(_temperature, 0f, 0f, 0f));
        }
    }

    /// <summary>
    /// LightLeak: 필름에 빛이 새듯 화면 한쪽에서 따뜻한 빛이 번져 들어온다. 따뜻한 회상, 아련한 순간에 쓴다.
    /// </summary>
    [Serializable]
    public class FxLightLeak : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("빛 색")]
        [SerializeField] private Color _color = new Color(1f, 0.55f, 0.25f, 0.6f);
        [FxLabel("빛이 들어오는 곳(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.95f, 0.85f);
        [FxLabel("번지는 반지름(화면 높이 비율)", 0.1f, 2f)]
        [SerializeField] private float _radius = 0.8f;
        [FxLabel("일렁이는 빠르기(1초에 몇 번)", 0f, 2f)]
        [SerializeField] private float _speed = 0.3f;

        public override string DisplayName => "LightLeak";
        public override FxCategory Category => FxCategory.Lens;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 빛 새기의 처음 시간과 보간을 넣는다. 빛이 천천히 스며들고 천천히 빠진다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxLightLeak()
        {
            SetHoldUntilNextLine(1f, 0.8f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 빛의 진하기와 번지는 크기를 넣는다.
        /// level을 사용하며, _color의 투명도와 _radius를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _color.a = 0.35f; _radius = 0.6f; break;
                case FxLevel.Mid: _color.a = 0.6f; _radius = 0.8f; break;
                default: _color.a = 0.9f; _radius = 1.2f; break;
            }
        }

        /// <summary>
        /// 빛 색, 들어오는 곳, 반지름, 효과 시작부터 흐른 일렁임 위상, 화면 비율을 재질에 넣는다.
        /// material, amount, time(효과 시작 기준 실제 시간), texel(화면 비율 계산용), point(빛이 들어오는 곳)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float aspect = texel.y / Mathf.Max(texel.x, 0.000001f);
            float phase = ((time - Start) * _speed % 1f) * Mathf.PI * 2f;
            SetLens(material, 27, amount, _color, point, new Vector4(_radius, phase, aspect, 0f));
        }
    }

    /// <summary>
    /// Twirl: 한 점을 중심으로 화면이 소용돌이친다. 어지러움, 정신이 아득해지는 순간, 기억 속으로 빨려 드는 장면에 쓴다.
    /// </summary>
    [Serializable]
    public class FxTwirl : FxLensEffect
    {
        [Header("효과")]
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _center = new Vector2(0.5f, 0.5f);
        [FxLabel("휘는 반지름(화면 높이 비율)", 0.05f, 1.5f)]
        [SerializeField] private float _radius = 0.5f;
        [FxLabel("가운데 휘는 각도(도)", -720f, 720f)]
        [SerializeField] private float _degrees = 90f;

        public override string DisplayName => "Twirl";
        public override FxCategory Category => FxCategory.Distort;
        public override bool HasScreenPoint => true;
        public override Vector2 ScreenPoint
        {
            get => _center;
            set => _center = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }

        /// <summary>
        /// 소용돌이의 처음 시간과 보간을 넣는다. 천천히 감기기 시작해 점점 세게 감기고, 풀릴 때는 부드럽게 풀린다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxTwirl()
        {
            SetHoldUntilNextLine(0.8f, 0.6f);
            SetEases(FxEase.EaseIn, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 휘는 각도를 넣는다. 지금 고른 방향은 지킨다.
        /// level을 사용하며, _degrees를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            float size = level == FxLevel.Low ? 40f : level == FxLevel.Mid ? 90f : 270f;
            _degrees = _degrees < 0f ? -size : size;
        }

        /// <summary>
        /// 중심, 반지름, 가운데 휘는 각도, 화면 비율을 재질에 넣는다.
        /// material, amount, texel(화면 비율 계산용), point(중심)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            float aspect = texel.y / Mathf.Max(texel.x, 0.000001f);
            SetLens(material, 29, amount, Color.white, point, new Vector4(_radius, _degrees * Mathf.Deg2Rad, aspect, 0f));
        }
    }

    /// <summary>
    /// Duotone: 화면을 그림자 색과 밝은 색 두 가지로만 칠한다. 만화 표지나 포스터 같은 강한 분위기에 쓴다.
    /// </summary>
    [Serializable]
    public class FxDuotone : FxLensEffect
    {
        private static readonly int SHADOW = Shader.PropertyToID("_FxColor2");

        [Header("효과")]
        [FxLabel("그림자 색")]
        [SerializeField] private Color _shadow = new Color(0.1f, 0.05f, 0.25f, 1f);
        [FxLabel("밝은 색")]
        [SerializeField] private Color _light = new Color(1f, 0.75f, 0.45f, 1f);

        public override string DisplayName => "Duotone";
        public override FxCategory Category => FxCategory.Color;

        /// <summary>
        /// 두 색 입히기의 처음 시간과 보간을 넣는다. 색이 서서히 바뀌고 서서히 돌아온다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxDuotone()
        {
            SetHoldUntilNextLine(0.6f, 0.6f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
            SetIntensity(0.75f);
        }

        /// <summary>
        /// 약·중·강에 맞춰 두 색이 덮는 세기를 넣는다.
        /// level을 사용하며, 세기를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            SetIntensity(level == FxLevel.Low ? 0.4f : level == FxLevel.Mid ? 0.75f : 1f);
        }

        /// <summary>
        /// 밝은 색과 그림자 색을 둘 다 색 칸으로 재질에 넣는다. 같은 방식으로 넣어 두 색의 색 공간이 같다.
        /// material과 amount를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            material.SetColor(SHADOW, _shadow);
            SetLens(material, 30, amount, _light, point, Vector4.zero);
        }
    }
}
