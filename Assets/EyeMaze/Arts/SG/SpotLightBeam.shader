Shader "EmotionTree/Environment/SpotLightBeam"
{
    Properties
    {
        _BeamColor("Beam Color", Color) = (1, 1, 1, 1)
        _Intensity("Intensity", Range(0, 2)) = 0.3
        _BeamRange("Beam Range", Float) = 10
        _TanHalfAngle("Tan Half Angle", Float) = 0.27
        _StartRadius("Start Radius", Float) = 0.1
        _FadePower("Fade Power", Range(0.1, 5)) = 1.5
        _EdgePower("Edge Power", Range(0.1, 8)) = 2
        _DotPattern("Dot Pattern", Range(0, 1)) = 0
        _DotSize("Dot Size", Range(1, 8)) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        Pass
        {
            Name "ForwardBeam"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ColorMask RGB
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor;
                float _Intensity;
                float _BeamRange;
                float _TanHalfAngle;
                float _StartRadius;
                float _FadePower;
                float _EdgePower;
                float _DotPattern;
                float _DotSize;
            CBUFFER_END

            static const float BAYER[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 distanceCap : TEXCOORD1;
            };

            /// <summary>
            /// 기본 Cylinder의 정점을 조명 앞으로 뻗는 원뿔로 옮긴다.
            /// 정점 위치와 조명의 거리, 각도, 시작 반지름을 사용하며, 변환한 위치와 조명에서의 거리 비율을 반환한다.
            /// </summary>
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float ratio = input.positionOS.y * 0.5 + 0.5;
                float along = ratio * _BeamRange;
                float radius = _StartRadius + along * _TanHalfAngle;

                // 조명 범위는 오브젝트 크기를 따르지 않으므로 방향만 쓴다.
                float3 right = TransformObjectToWorldDir(float3(1, 0, 0));
                float3 up = TransformObjectToWorldDir(float3(0, 1, 0));
                float3 forward = TransformObjectToWorldDir(float3(0, 0, 1));
                float2 ring = input.positionOS.xz * 2.0 * radius;
                output.positionWS = TransformObjectToWorld(float3(0, 0, 0)) + right * ring.x + up * ring.y + forward * along;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.distanceCap = float2(ratio, abs(input.normalOS.y));
                return output;
            }

            /// <summary>
            /// 빛줄기 표면의 밝기를 구한다.
            /// 거리 비율, 시선과 원뿔 표면의 각도, 밝기 설정을 사용하며, 더할 빛의 색을 반환한다.
            /// </summary>
            half4 Frag(Varyings input) : SV_Target
            {
                // Cylinder의 양 끝 뚜껑은 그리지 않는다.
                clip(0.5 - input.distanceCap.y);

                float3 forward = TransformObjectToWorldDir(float3(0, 0, 1));
                float3 offset = input.positionWS - TransformObjectToWorld(float3(0, 0, 0));
                float3 radial = normalize(offset - forward * dot(offset, forward));
                float3 normalWS = normalize(radial - forward * _TanHalfAngle);

                // 앞면과 뒷면을 절반씩 더해 카메라가 빛줄기 안에 있어도 보이게 한다.
                float facing = abs(dot(normalWS, GetWorldSpaceNormalizeViewDir(input.positionWS)));
                float beam = pow(saturate(1.0 - input.distanceCap.x), _FadePower) * pow(facing, _EdgePower) * _Intensity * 0.5;

                // 점무늬는 밝기를 점의 밀도로 바꾼다.
                uint2 cell = uint2(input.positionCS.xy / max(_DotSize, 1.0)) % 4;
                float dotted = step((BAYER[cell.y * 4 + cell.x] + 0.5) / 16.0, beam);
                beam = _DotPattern > 0.5 ? dotted : beam;

                return half4(_BeamColor.rgb * beam, 1);
            }
            ENDHLSL
        }
    }
}
