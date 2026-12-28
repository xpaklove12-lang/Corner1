Shader "Investigation/WindowShaft"
{
    Properties
    {
        _Density ("Scattering", Range(0,0.09)) = 0.012
        _Start ("Distance to window", Range(0,40)) = 15
        _Falloff ("Fade inside room", Range(0,0.25)) = 0.045
        [IntRange] _Steps ("Shadow samples", Range(8,64)) = 36
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "WindowScattering"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Front
            ZTest Always
            ZWrite Off
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Density, _Start, _Falloff, _Steps;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 origin = GetCameraPositionWS();
                float3 view = normalize(i.positionWS - origin);
                float3 localView = TransformWorldToObjectDir(view, false);
                float3 localOrigin = TransformWorldToObject(origin);
                float3 inv = rcp(lerp(localView, 1e-7, abs(localView) < 1e-7));
                float3 a = (-0.5 - localOrigin) * inv;
                float3 b = (0.5 - localOrigin) * inv;
                float3 entry = min(a,b);
                float nearT = max(0, max(entry.x, max(entry.y, entry.z)));
                float depth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float farT = min(length(i.positionWS - origin), depth / max(0.001, -TransformWorldToViewDir(view).z));
                if (farT <= nearT) return 0;

                // 조명 아래 놓인 상자의 뒤쪽 면 중심이 광원이다.
                float3 source = TransformObjectToWorld(float3(0,0,-0.5));
                float3 axis = TransformObjectToWorldDir(float3(0,0,1));
                float3 offset = origin - source;
                float facing = dot(view, axis);
                float axial = dot(offset, axis);
                float closest = (axial * facing - dot(offset, view)) / max(0.0001, 1 - facing * facing);
                InputData inputData = (InputData)0;
                inputData.positionWS = origin + view * clamp(closest, nearT, farT);
                inputData.normalizedScreenSpaceUV = uv;
                int index = -1;
                LIGHT_LOOP_BEGIN((uint)GetAdditionalLightsCount())
                    #if USE_CLUSTER_LIGHT_LOOP
                        int candidate = lightIndex;
                    #else
                        int candidate = GetPerObjectLightIndex(lightIndex);
                    #endif
                    #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
                        float3 delta = _AdditionalLightsBuffer[candidate].position.xyz - source;
                    #else
                        float3 delta = _AdditionalLightsPosition[candidate].xyz - source;
                    #endif
                    if (dot(delta,delta) < 0.0001) index = candidate;
                LIGHT_LOOP_END
                if (index < 0) return 0;

                // 원뿔과 시선이 겹치는 구간만 촘촘하게 적분한다.
                #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
                    float2 spot = _AdditionalLightsBuffer[index].attenuation.zw;
                #else
                    float2 spot = _AdditionalLightsAttenuation[index].zw;
                #endif
                float cutoff = -spot.y / max(spot.x, 1e-5);
                float c2 = cutoff * cutoff;
                float quadratic = c2 - facing * facing;
                float linearTerm = dot(offset, view) * c2 - axial * facing;
                float constantTerm = dot(offset, offset) * c2 - axial * axial;
                float discriminant = linearTerm * linearTerm - quadratic * constantTerm;
                if (discriminant <= 0) return 0;
                if (quadratic > 0.0001)
                {
                    float halfSpan = sqrt(discriminant);
                    nearT = max(nearT, (-linearTerm - halfSpan) / quadratic);
                    farT = min(farT, (-linearTerm + halfSpan) / quadratic);
                }
                if (facing < -0.0001) farT = min(farT, (_Start - axial) / facing);
                if (facing > 0.0001) nearT = max(nearT, (_Start - axial) / facing);
                if (farT <= nearT) return 0;

                // 블라인드와 소품이 가리는 곳은 광원의 그림자 지도를 따라 비워 둔다.
                float stepSize = (farT - nearT) / _Steps;
                float3 position = origin + view * (nearT + stepSize * 0.5);
                float3 scattering = 0;
                [loop] for (int k=0; k < (int)_Steps; k++)
                {
                    float travel = dot(position - source, axis) - _Start;
                    Light light = GetAdditionalPerObjectLight(index, position);
                    if (travel > 0 && light.distanceAttenuation > 0)
                    {
                        half shadow = AdditionalLightRealtimeShadow(index, position, light.direction);
                        float density = saturate(travel) * exp2(-travel * _Falloff);
                        scattering += light.color * (light.distanceAttenuation * shadow * density);
                    }
                    position += view * stepSize;
                }
                return half4(scattering * (_Density * stepSize), 0);
            }
            ENDHLSL
        }
    }
}
