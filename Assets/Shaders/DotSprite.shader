// 스프라이트를 흑백 도트로 그리는 셰이더. 도트는 그림에 붙어 있어, 가까이 다가가면 그림과 함께 커진다.
// 그림의 밝기는 몇 단계의 회색이 되고, 렌더러의 색이 거기에 곱해진다. 그림의 불투명도도 같은 단계로 나뉜다.
Shader "EyeMaze/DotSprite"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _DotCells ("Dots Per Image Height", Range(8, 512)) = 102
        _Levels ("Grey Levels", Range(1, 16)) = 4
        _Top ("Brightest Level", Range(0, 1)) = 0.8
        _Black ("Black Point", Range(0, 1)) = 0
        _Gain ("Brightness Gain", Range(0, 4)) = 1
        _AlphaGain ("Alpha Gain", Range(0, 2)) = 1
        _Hole ("Empty Center Radius (uv)", Range(0, 0.5)) = 0
        [Toggle] _Fill ("Fill With Color Only", Float) = 0
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            #include "DotScreen.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _DotCells;
                float _Levels;
                float _Top;
                float _Black;
                float _Gain;
                float _AlphaGain;
                float _Hole;
                float _Fill;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = DotUV(input.uv, _DotCells);
                // 도트 한 칸만큼 뭉갠 축소 그림을 읽는다. 화면에서의 크기와 상관없이 같은 값이 나온다.
                half4 source = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, float2(1.0 / _DotCells, 0.0), float2(0.0, 1.0 / _DotCells));
                float level = DotLevel((DotLight(source.rgb) - _Black) * _Gain, _Levels);
                float lit = max(_Fill, DotLinear(level * _Top));
                float shown = DotLevel(source.a, _Levels) * saturate(input.color.a * _AlphaGain) * step(_Hole, length(uv - 0.5));
                return half4(input.color.rgb * lit, shown);
            }
            ENDHLSL
        }
    }
}
