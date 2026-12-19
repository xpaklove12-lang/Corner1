// 선 둘레로 번지는 빛을 그리는 셰이더. 꼭짓점 색의 투명도가 빛의 세기다.
// 겹친 곳에서 더 밝은 쪽만 남기므로, 길이 꺾이거나 이어지는 자리에 얼룩이 지지 않는다.
Shader "EyeMaze/StrokeGlow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend One One
        BlendOp Max
        ColorMask RGB
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color.rgb * input.color.a, 1);
            }
            ENDHLSL
        }
    }
}
