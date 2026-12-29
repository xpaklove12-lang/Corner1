Shader "EmotionTree/Seoul/Namsan Backdrop"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("City and ridge silhouette", 2D) = "black" {}
        _Exposure ("City exposure", Range(0, 3)) = 0.78
        _WindowIntensity ("Window emission", Range(0, 12)) = 3.6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Night skyline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Exposure;
                float _WindowIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 city = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half peak = max(max(city.r, city.g), city.b);
                half windows = smoothstep(0.014h, 0.075h, peak);
                half3 lights = city.rgb * (windows * _WindowIntensity);
                return half4(city.rgb * _Exposure + lights, city.a);
            }
            ENDHLSL
        }
    }
}
