// 기계눈 그림 한 장에서 동공만 커지고 작아지고 움직이는 것처럼 보이게 하는 셰이더.
// 동공 둘레부터 홍채 가장자리까지의 결을 늘이거나 줄여 그린다. 홍채 바깥의 렌즈 틀은 그대로다.
// _PupilSize가 1이고 _Look이 0이면 원래 그림과 같다. _Glow는 홍채의 결에만 얹히는 빛이다.
// _DotCells가 0보다 크면 그림에 붙은 도트로 그린다. 이때 홍채의 결은 멈춰 있고 동공만 움직인다. 0이면 매끈하게 그린다.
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
        _DotCells ("Dots Per Image Height (0 = smooth)", Range(0, 512)) = 0
        _DotLevels ("Dot Grey Levels", Range(1, 16)) = 4
        _DotTop ("Dot Brightest Level", Range(0, 1)) = 0.8
        _DotBlack ("Dot Black Point", Range(0, 1)) = 0
        _DotShade ("Dot Color Level", Range(0, 1)) = 1
        _DotGlowShade ("Dot Color Level When Glowing", Range(0, 1)) = 1
        _DotGain ("Dot Brightness Gain", Range(0, 4)) = 1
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
            #include "DotScreen.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Glow;
                float4 _Look;
                float _IrisRadius;
                float _PupilRadius;
                float _PupilSize;
                float _GlowGain;
                float _DotCells;
                float _DotLevels;
                float _DotTop;
                float _DotBlack;
                float _DotGain;
                float _DotShade;
                float _DotGlowShade;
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
                bool dotted = _DotCells > 0.0;
                float2 at = dotted ? DotUV(input.uv, _DotCells) : input.uv;
                // 홍채 반지름을 1로 본 자리
                float2 p = (at - 0.5) / _IrisRadius;
                float rest = _PupilRadius / _IrisRadius;
                float size = min(rest * _PupilSize, 0.85);
                float inside = step(dot(p, p), 1.0);

                float2 fromPupil = p - _Look.xy;
                float away = max(length(fromPupil), 1e-4);
                float2 dir = fromPupil / away;
                // 동공 가운데에서 이 방향으로 홍채 가장자리까지의 거리
                float along = dot(_Look.xy, dir);
                float rim = -along + sqrt(max(along * along + 1.0 - dot(_Look.xy, _Look.xy), 0.0));
                // 도트에서는 결을 가장 작은 동공에 맞춰 한 번만 늘려 두고 움직이지 않는다. 동공은 그 위를 덮는다.
                float drawn = size;
                float2 center = _Look.xy;
                float gone = away;
                if (dotted)
                {
                    drawn = rest * 0.5;
                    center = 0.0;
                    gone = max(length(p), 1e-4);
                    dir = p / gone;
                    rim = 1.0;
                }
                float part = saturate((gone - drawn) / max(rim - drawn, 1e-4));
                float2 rimPoint = center + dir * rim;
                float2 stretched = normalize(lerp(dir, rimPoint, part)) * lerp(rest, 1.0, part);
                float2 warped = gone < drawn ? dir * rest * (gone / drawn) : stretched;
                float2 source = lerp(p, warped, inside);

                // 자리를 옮겨 읽어도 축소 그림을 고르는 기준은 원래 자리로 둔다.
                float2 uv = source * _IrisRadius + 0.5;
                half4 color = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, dotted ? float2(1.0 / _DotCells, 0.0) : ddx(input.uv), dotted ? float2(0.0, 1.0 / _DotCells) : ddy(input.uv)) * input.color;

                // 빛은 결이 밝은 곳에 맺히고 아래쪽이 더 환하다. 동공 안은 검게 남는다.
                float fibers = smoothstep(size, size + 0.06, away) * smoothstep(1.0, 0.8, length(p)) * inside;
                float low = lerp(1.25, 0.6, saturate(p.y * 0.5 + 0.5));
                // 도트의 바탕은 색 없는 회색이다.
                if (dotted) color.rgb = max(color.r, max(color.g, color.b));
                float litBefore = DotLight(color.rgb);
                color.rgb += color.rgb * _Glow.rgb * (_Glow.a * _GlowGain * low * fibers);

                // 도트에서는 빛이 결을 뭉개지 않도록, 결의 밝기는 그대로 두고 빛의 색만 물들인다.
                if (dotted)
                {
                    float peak = max(max(color.r, max(color.g, color.b)), 1e-4);
                    color.rgb = color.rgb / peak * lerp(_DotShade, _DotGlowShade, saturate(_Glow.a * fibers)) * DotLinear(DotLevel((litBefore - _DotBlack) * _DotGain, _DotLevels) * _DotTop);
                    // 동공 안은 검게 덮는다.
                    color.rgb *= max(step(size, away), 1.0 - inside);
                    color.a = DotLevel(color.a, _DotLevels);
                }
                return color;
            }
            ENDHLSL
        }
    }
}
