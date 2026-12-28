Shader "Investigation/WindowFog"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap ("Fog atlas (2 x 2)", 2D) = "white" {}
        [MainColor] _BaseColor ("Ambient mist", Color) = (.40, .50, .57, 1)
        _Density ("Density", Range(0, 2)) = 0.7
        _Scattering ("Light response", Range(0, 1)) = 0.32
        _Softness ("Intersection fade", Range(0.05, 5)) = 1.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass
        {
            Name "SoftWindowFog"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Density, _Scattering, _Softness;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = uv;
                o.color = color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 mist = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * i.color;
                half alpha = mist.a * _BaseColor.a * _Density;
                if (alpha < 0.001h) return 0;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                float depth = LinearEyeDepth(SampleSceneDepth(inputData.normalizedScreenSpaceUV), _ZBufferParams);
                float distanceToMist = -TransformWorldToView(i.positionWS).z;
                alpha *= smoothstep(0.0, _Softness, depth - distanceToMist);
                half3 illumination = 0;
                LIGHT_LOOP_BEGIN((uint)GetAdditionalLightsCount())
                    Light light = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                    illumination += light.color * (light.distanceAttenuation * light.shadowAttenuation);
                LIGHT_LOOP_END
                half3 tint = _BaseColor.rgb + _Scattering * illumination / (1 + illumination);
                return half4(mist.rgb * tint, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
