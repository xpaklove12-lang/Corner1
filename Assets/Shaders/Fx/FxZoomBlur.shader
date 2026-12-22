// 중심에서 바깥으로 뻗는 흐림. 각 픽셀에서 중심 쪽으로 정한 길이만큼 표본을 모아 섞는다.
Shader "Hidden/EyeMaze/Fx/ZoomBlur"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "ZoomBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "FxMaskCommon.hlsl"

            float4 _FxCenter;
            float _FxStrength;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 toPixel = uv - _FxCenter.xy;
                half4 sum = 0;
                [unroll]
                for (int i = 0; i < 16; i++)
                {
                    float scale = 1.0 - _FxStrength * (i / 15.0);
                    sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, _FxCenter.xy + toPixel * scale);
                }
                // 가림판 밖은 원래 화면을 그대로 둔다.
                half4 original = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                return lerp(original, sum / 16.0, FxMaskAt(uv));
            }
            ENDHLSL
        }
    }
}
