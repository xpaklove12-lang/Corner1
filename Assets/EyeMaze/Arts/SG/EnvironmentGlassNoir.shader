Shader "EmotionTree/Environment/GlassNoir"
{
    Properties
    {
        _ReflectionStrength("Reflection Strength", Range(0, 4)) = 2
        _Smoothness("Smoothness", Range(0, 1)) = 0.95
        _FresnelPower("Fresnel Power", Range(0.5, 10)) = 5
        _FresnelStrength("Fresnel Strength", Range(0, 2)) = 0.5
        _Threshold("Threshold", Range(0, 2)) = 0.3
        _Softness("Softness", Range(0, 0.5)) = 0
        _GlassOpacity("Glass Opacity", Range(0, 1)) = 0
        _LightColorInfluence("Light Color Influence", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardGlass"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _ReflectionStrength;
                float _Smoothness;
                float _FresnelPower;
                float _FresnelStrength;
                float _Threshold;
                float _Softness;
                float _GlassOpacity;
                float _LightColorInfluence;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            /// <summary>
            /// 꼭짓점을 클립 공간으로 옮기고 월드 위치와 노멀을 넘긴다.
            /// input의 오브젝트 공간 위치와 노멀을 사용하며, Varyings를 반환한다.
            /// </summary>
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            /// <summary>
            /// 선형 공간 색의 휘도를 구한다.
            /// color를 사용하며, 휘도를 반환한다.
            /// </summary>
            float GlassLuma(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            /// <summary>
            /// 반사와 Fresnel로 유리 픽셀을 흰 하이라이트 또는 투명으로 판정한다.
            /// 월드 위치, 노멀, 화면 UV와 머티리얼 값을 사용하며, 프리멀티플라이된 색과 알파를 반환한다.
            /// </summary>
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 normalWS = normalize(input.normalWS);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);

                float3 reflectVector = reflect(-viewDir, normalWS);
                float3 reflection = GlossyEnvironmentReflection(reflectVector, input.positionWS, 1.0 - _Smoothness, 1.0, screenUV);

                // 비스듬히 볼수록 유리 가장자리가 밝아진다.
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), _FresnelPower);
                float light = GlassLuma(reflection) * _ReflectionStrength + fresnel * _FresnelStrength;
                float lit = _Softness > 0.0
                    ? smoothstep(_Threshold - _Softness, _Threshold + _Softness, light)
                    : step(_Threshold, light);

                // 하이라이트는 비친 색에서 밝기를 뺀 색만 가져온다.
                float peak = max(max(reflection.r, reflection.g), reflection.b);
                float3 hue = peak > 0.0001 ? reflection / peak : float3(1.0, 1.0, 1.0);
                float3 color = lerp(float3(1.0, 1.0, 1.0), hue, _LightColorInfluence);

                // 하이라이트가 아닌 곳은 Glass Opacity만큼 검게 덮는다.
                float alpha = lit + (1.0 - lit) * _GlassOpacity;
                return half4(color * lit, alpha);
            }
            ENDHLSL
        }
    }
}
