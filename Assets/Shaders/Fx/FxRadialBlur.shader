// 중심을 두고 빙글 도는 흐림. 각 픽셀을 중심 둘레로 정한 각도만큼 돌린 자리의 표본을 모아 섞는다.
Shader "Hidden/EyeMaze/Fx/RadialBlur"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "RadialBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "FxMaskCommon.hlsl"

            float4 _FxCenter;
            float _FxAngle;
            float _FxAspect;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // 화면 비율을 펴서 원을 그리며 돌고, 다시 비율을 접어 표본을 읽는다.
                float2 d = input.texcoord - _FxCenter.xy;
                d.x *= _FxAspect;
                half4 sum = 0;
                [unroll]
                for (int i = 0; i < 16; i++)
                {
                    float a = (i / 15.0 - 0.5) * _FxAngle;
                    float s = sin(a);
                    float c = cos(a);
                    float2 r = float2(d.x * c - d.y * s, d.x * s + d.y * c);
                    r.x /= max(_FxAspect, 0.0001);
                    sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, _FxCenter.xy + r);
                }
                // 가림판 밖은 원래 화면을 그대로 둔다.
                half4 original = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                return lerp(original, sum / 16.0, FxMaskAt(input.texcoord));
            }
            ENDHLSL
        }
    }
}
