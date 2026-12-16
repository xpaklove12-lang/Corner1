using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 화면을 한 색으로 덮는 효과의 바탕. 셰이더가 화면 색을 정한 색 쪽으로 양만큼 섞는다.
    /// </summary>
    [Serializable]
    public abstract class FxColorCover : FxScreenEffect
    {
        private static readonly int COLOR = Shader.PropertyToID("_FxColor");
        private static readonly int AMOUNT = Shader.PropertyToID("_FxAmount");

        [Header("효과")]
        [FxLabel("색")]
        [SerializeField] private Color _color = Color.black;

        public override FxCategory Category => FxCategory.Fade;
        public override FxShaderKind ShaderKind => FxShaderKind.ColorOverlay;
        public override bool HasReturnOption => false;

        /// <summary>
        /// 덮을 색을 처음 값으로 정한다.
        /// color를 사용하며, _color를 바꾼다.
        /// </summary>
        protected FxColorCover(Color color)
        {
            _color = color;
        }

        /// <summary>
        /// 덮을 색과 양을 재질에 넣는다.
        /// material, amount와 _color를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public override void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point)
        {
            material.SetColor(COLOR, _color);
            material.SetFloat(AMOUNT, amount);
        }
    }

    /// <summary>
    /// ScreenFlash: 화면이 한 색으로 번쩍 덮였다 걷힌다.
    /// </summary>
    [Serializable]
    public class FxScreenFlash : FxColorCover
    {
        public override string DisplayName => "ScreenFlash";

        /// <summary>
        /// 흰색 번쩍임의 처음 시간 값을 넣는다.
        /// 입력값은 없으며, 공통 시간 값을 바꾼다.
        /// </summary>
        public FxScreenFlash() : base(Color.white)
        {
            SetTiming(0.22f, 0.02f, 0.18f, 0.75f);
            // 번쩍임은 뚝 켜지고 빠르게 걷히다 끝이 남는다.
            SetEases(FxEase.Cut, FxEase.EaseOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 번쩍임의 진하기와 길이를 넣는다.
        /// level을 사용하며, 공통 시간 값과 세기를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetTiming(0.16f, 0.02f, 0.12f, 0.4f); break;
                case FxLevel.Mid: SetTiming(0.22f, 0.02f, 0.18f, 0.75f); break;
                default: SetTiming(0.35f, 0.02f, 0.28f, 1f); break;
            }
        }
    }

    /// <summary>
    /// FadeOut and In: 화면이 어두워졌다 다시 밝아진다. 들어가는 시간이 어두워지는 시간, 나가는 시간이 밝아지는 시간이다.
    /// </summary>
    [Serializable]
    public class FxFadeOutIn : FxColorCover
    {
        public override bool ElementByAlpha => true;

        public override string DisplayName => "FadeOut and In";

        /// <summary>
        /// 검은 페이드의 처음 시간 값을 넣는다.
        /// 입력값은 없으며, 공통 시간 값을 바꾼다.
        /// </summary>
        public FxFadeOutIn() : base(Color.black)
        {
            SetTiming(1.2f, 0.4f, 0.4f, 1f);
        }

        /// <summary>
        /// 약·중·강에 맞춰 어두운 정도와 길이를 넣는다.
        /// level을 사용하며, 공통 시간 값과 세기를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetTiming(0.8f, 0.25f, 0.25f, 0.5f); break;
                case FxLevel.Mid: SetTiming(1.2f, 0.4f, 0.4f, 0.85f); break;
                default: SetTiming(1.8f, 0.6f, 0.6f, 1f); break;
            }
        }
    }

    /// <summary>
    /// FadeIn and Out: 덮인 화면이 밝아졌다 다시 어두워진다. 들어가는 시간이 밝아지는 시간, 나가는 시간이 어두워지는 시간이다.
    /// 다 어두워진 뒤에는 다음 줄이 뜰 때까지 덮여 있다.
    /// </summary>
    [Serializable]
    public class FxFadeInOut : FxColorCover
    {
        public override bool ElementByAlpha => true;

        public override string DisplayName => "FadeIn and Out";
        public override bool KeepsEndUntilNextLine => true;

        /// <summary>
        /// 검은 페이드의 처음 시간 값을 넣는다.
        /// 입력값은 없으며, 공통 시간 값을 바꾼다.
        /// </summary>
        public FxFadeInOut() : base(Color.black)
        {
            // 밝아진 화면을 볼 시간을 두도록 밝아지는 1초, 밝은 채 1.5초, 어두워지는 1초로 둔다.
            SetTiming(3.5f, 1f, 1f, 1f);
        }

        /// <summary>
        /// 약·중·강에 맞춰 어두운 정도와 길이를 넣는다.
        /// level을 사용하며, 공통 시간 값과 세기를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: SetTiming(2.5f, 0.7f, 0.7f, 0.5f); break;
                case FxLevel.Mid: SetTiming(3.5f, 1f, 1f, 0.85f); break;
                default: SetTiming(5f, 1.5f, 1.5f, 1f); break;
            }
        }

        /// <summary>
        /// 세기 곡선을 뒤집어, 곡선이 0일 때 덮이고 1일 때 걷히게 한다.
        /// envelope와 세기를 사용하며, 덮는 양을 반환한다.
        /// </summary>
        public override float Amount(float envelope)
        {
            return (1f - envelope) * Intensity;
        }
    }
}
