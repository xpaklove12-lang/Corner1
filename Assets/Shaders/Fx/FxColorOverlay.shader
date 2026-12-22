// 화면 색을 정한 색 쪽으로 양만큼 섞는다. 번쩍임과 페이드가 쓴다.
Shader "Hidden/EyeMaze/Fx/ColorOverlay"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "ColorOverlay"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "FxMaskCommon.hlsl"

            float4 _FxColor;
            float _FxAmount;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                color.rgb = lerp(color.rgb, _FxColor.rgb, saturate(_FxAmount) * FxMaskAt(input.texcoord));
                return color;
            }
            ENDHLSL
        }
    }
}
