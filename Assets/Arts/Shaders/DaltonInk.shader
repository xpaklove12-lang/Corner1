Shader "EmotionTree/Dalton Ink"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _Cutoff("Vertical Cutoff", Range(0,1)) = 0
        _Eyes("Eye centers (pixels from top left)", Vector) = (477,215,561.5,215)
        _Radius("Iris radius (pixels)", Vector) = (11.4,10,0,0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _Cutoff;
                float4 _Eyes;
                float4 _Radius;
            CBUFFER_END

            float4 _MainTex_TexelSize;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color * _Color;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.uv.y - _Cutoff);
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                if (_Radius.x > 0 && _Radius.y > 0)
                {
                    float2 pixel = float2(input.uv.x, 1.0 - input.uv.y) * _MainTex_TexelSize.zw;
                    float2 left = (pixel - _Eyes.xy) / _Radius.xy;
                    float2 right = (pixel - _Eyes.zw) / _Radius.xy;
                    float distanceSq = min(dot(left, left), dot(right, right));
                    color.rgb *= smoothstep(0.78, 1.04, distanceSq);
                }
                return color;
            }
            ENDHLSL
        }
    }
}
