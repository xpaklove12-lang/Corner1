// 가로(패스 0)와 세로(패스 1)로 나눠 흐린다. 초점을 켜면 초점 자리 안은 흐림 반지름이 0으로 줄어든다.
Shader "Hidden/EyeMaze/Fx/Blur"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
    #include "FxMaskCommon.hlsl"

    // x, y는 한 픽셀의 UV 크기, z는 화면 가로 세로 비율이다.
    float4 _FxTexel;
    float _FxRadius;
    // x, y는 초점 중심, z는 초점 반지름(화면 높이 비율), w는 가장자리 부드러움이다.
    float4 _FxFocus;
    float _FxFocusOn;

    float FocusMask(float2 uv)
    {
        if (_FxFocusOn < 0.5) return 1.0;
        float2 d = uv - _FxFocus.xy;
        d.x *= _FxTexel.z;
        return smoothstep(_FxFocus.z, _FxFocus.z + max(_FxFocus.w, 0.0001), length(d));
    }

    half4 BlurAlong(float2 uv, float2 direction)
    {
        float radius = _FxRadius * FocusMask(uv) * FxMaskAt(uv);
        half4 center = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
        if (radius < 0.01) return center;
        // 13개 표본을 반지름 안에 고르게 두고 가우스 무게로 섞는다.
        float stepPixels = radius / 6.0;
        half4 sum = center;
        float total = 1.0;
        [unroll]
        for (int i = 1; i <= 6; i++)
        {
            float w = exp(-(i * i) / 18.0);
            float2 offset = direction * _FxTexel.xy * (stepPixels * i);
            sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + offset) * w;
            sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - offset) * w;
            total += 2.0 * w;
        }
        return sum / total;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "BlurHorizontal"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return BlurAlong(input.texcoord, float2(1.0, 0.0));
            }
            ENDHLSL
        }

        Pass
        {
            Name "BlurVertical"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return BlurAlong(input.texcoord, float2(0.0, 1.0));
            }
            ENDHLSL
        }
    }
}
