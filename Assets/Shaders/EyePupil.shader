// 기계눈 그림 한 장에서 동공만 커지고 작아지고 움직이는 것처럼 보이게 하는 셰이더.
// 동공 둘레부터 홍채 가장자리까지의 결을 늘이거나 줄여 그린다. 홍채 바깥의 렌즈 틀은 그대로다.
// _PupilSize가 1이고 _Look이 0이면 원래 그림과 같다. _Glow는 홍채의 결에만 얹히는 빛이다.
Shader "EyeMaze/EyePupil"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _IrisRadius ("Iris Radius (uv)", Range(0.05, 0.5)) = 0.31
        _PupilRadius ("Pupil Radius (uv)", Range(0.01, 0.3)) = 0.091
        _PupilSize ("Pupil Size", Range(0.2, 2.5)) = 1
        _Look ("Look Offset (iris radius)", Vector) = (0, 0, 0, 0)
        _Glow ("Glow", Color) = (0, 0, 0, 0)
        _GlowGain ("Glow Gain", Range(0, 12)) = 5
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Glow;
                float4 _Look;
                float _IrisRadius;
                float _PupilRadius;
                float _PupilSize;
                float _GlowGain;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 홍채 반지름을 1로 본 자리
                float2 p = (input.uv - 0.5) / _IrisRadius;
                float rest = _PupilRadius / _IrisRadius;
                float size = min(rest * _PupilSize, 0.85);
                float inside = step(dot(p, p), 1.0);

                float2 fromPupil = p - _Look.xy;
                float away = max(length(fromPupil), 1e-4);
                float2 dir = fromPupil / away;
                // 동공 가운데에서 이 방향으로 홍채 가장자리까지의 거리
                float along = dot(_Look.xy, dir);
                float rim = -along + sqrt(max(along * along + 1.0 - dot(_Look.xy, _Look.xy), 0.0));
                float part = saturate((away - size) / max(rim - size, 1e-4));
                float2 rimPoint = _Look.xy + dir * rim;
                float2 stretched = normalize(lerp(dir, rimPoint, part)) * lerp(rest, 1.0, part);
                float2 warped = away < size ? dir * rest * (away / size) : stretched;
                float2 source = lerp(p, warped, inside);

                // 자리를 옮겨 읽어도 축소 그림을 고르는 기준은 원래 자리로 둔다.
                float2 uv = source * _IrisRadius + 0.5;
                half4 color = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, ddx(input.uv), ddy(input.uv)) * input.color;

                // 빛은 결이 밝은 곳에 맺히고 아래쪽이 더 환하다. 동공 안은 검게 남는다.
                float fibers = smoothstep(size, size + 0.06, away) * smoothstep(1.0, 0.8, length(p)) * inside;
                float low = lerp(1.25, 0.6, saturate(p.y * 0.5 + 0.5));
                color.rgb += color.rgb * _Glow.rgb * (_Glow.a * _GlowGain * low * fibers);
                return color;
            }
            ENDHLSL
        }
    }
}
