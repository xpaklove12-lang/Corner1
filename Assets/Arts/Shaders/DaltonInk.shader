Shader "EmotionTree/Dalton Ink"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _ClosedEyes("Closed eye art", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth test", Float) = 8
        _Color("Tint", Color) = (1,1,1,1)
        _Cutoff("Vertical Cutoff", Range(0,1)) = 0
        _Eyes("Eye centers (pixels from top left)", Vector) = (477,215,561.5,215)
        _Radius("Iris radius (pixels), use closed art, lid rest", Vector) = (11.4,10,1,0)
        _LeftLid("Left eye corners", Vector) = (447,212,499,221)
        _RightLid("Right eye corners", Vector) = (545,221,592,212)
        _LidArcs("Upper and lower lid heights", Vector) = (9.5,11.5,9.5,11.5)
        [HideInInspector] _Idle("Blink, chest, shoulders, jacket", Vector) = (0,0,0,0)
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
        ZTest [_ZTest]

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            TEXTURE2D(_ClosedEyes);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _Cutoff;
                float4 _Eyes;
                float4 _Radius;
                float4 _LeftLid;
                float4 _RightLid;
                float4 _LidArcs;
                float4 _Idle;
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

            // 원화의 턱과 허리는 고정하고 갈비뼈에서 소매로 갈수록 호흡을 늦춘다.
            float2 Breathe(float2 pixel)
            {
                float x = pixel.x - 512.0;
                float side = smoothstep(90.0, 205.0, abs(x));
                float sleeve = smoothstep(193.0, 298.0, abs(x));
                float weight = smoothstep(340.0 - side * 80.0, 430.0 - side * 76.0, pixel.y);
                weight *= 1.0 - smoothstep(525.0, 865.0, pixel.y);
                float lift = lerp(_Idle.y * 8.0, _Idle.z * 6.0, side);
                lift = lerp(lift, _Idle.w * 3.5, sleeve);
                float spread = lerp(_Idle.y * 4.0, _Idle.w * 2.0, sleeve);
                return pixel + float2(-clamp(x / 190.0, -1.0, 1.0) * spread, lift) * weight;
            }

            // 눈꼬리 두 점 사이에서 윗눈꺼풀이 원래 눈동자를 가리며 내려온다.
            half3 Blink(half3 ink, float2 pixel, float2 uv, float aa)
            {
                bool left = pixel.x < (_LeftLid.z + _RightLid.x) * 0.5;
                float4 ends = left ? _LeftLid : _RightLid;
                float2 heights = left ? _LidArcs.xy : _LidArcs.zw;
                float u = saturate((pixel.x - ends.x) / max(1.0, ends.z - ends.x));
                float arch = 4.0 * u * (1.0 - u);
                float chord = lerp(ends.y, ends.w, u);
                float upper = chord - heights.x * arch;
                float lower = chord + heights.y * arch;
                // 공허한 표정에서만 흰자 안의 동공을 살짝 아래로 내려 시선을 비킨다.
                if (_Radius.w > 0.0)
                {
                    float2 center = left ? _Eyes.xy : _Eyes.zw;
                    float2 gaze = center + float2(-9.0, 12.0) * _Radius.w;
                    float2 iris = (pixel - gaze) / _Radius.xy;
                    float interior = smoothstep(0.5, 2.0, min(pixel.y - upper, lower - pixel.y));
                    interior *= smoothstep(0.0, 3.0, min(pixel.x - ends.x, ends.z - pixel.x));
                    ink = lerp(ink, smoothstep(0.68, 1.05, dot(iris, iris)).xxx, interior);
                }
                float blink = lerp(_Radius.w, 1.0, _Idle.x);
                float shut = smoothstep(0.74, 1.0, _Idle.x);
                float target = lower - 0.6;
                if (_Radius.z > 0.5)
                {
                    // 정면 원화에서 눈을 감으면 바깥 눈꼬리가 안쪽보다 더 내려온다.
                    float outer = left ? 1.0 - u : u;
                    target = chord + lerp(3.0, 8.0, outer) + 6.5 * arch;
                }
                float lash = lerp(upper, target, blink);
                float inset = min(pixel.x - ends.x, ends.z - pixel.x);
                float span = smoothstep(-2.0 - aa, aa, inset);
                float cover = smoothstep(upper - 7.0, upper - 3.0, pixel.y);
                float edge = lerp(lash, target + 5.0, shut);
                cover *= 1.0 - smoothstep(edge - aa, edge + aa, pixel.y);
                float width = 0.65 + 1.9 * arch;
                float stroke = 1.0 - smoothstep(width - aa, width + aa, abs(pixel.y - lash));
                half3 lid = lerp(ink, 1.0, cover) * (1.0 - stroke);
                if (_Radius.z > 0.5 && shut > 0.0)
                {
                    half3 closed = SAMPLE_TEXTURE2D(_ClosedEyes, sampler_MainTex, uv).rgb;
                    float patch = smoothstep(198.0, 200.0, pixel.y)
                                * (1.0 - smoothstep(231.0, 234.0, pixel.y));
                    span = lerp(span, smoothstep(-3.8, -1.5, inset), shut);
                    lid = lerp(lid, closed, shut * patch);
                }
                return lerp(ink, lid, span * smoothstep(0.0, 0.14, blink));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.uv.y - _Cutoff);
                float2 pixel = float2(input.uv.x, 1.0 - input.uv.y) * _MainTex_TexelSize.zw;
                float2 uv = Breathe(pixel) * _MainTex_TexelSize.xy;
                uv.y = 1.0 - uv.y;
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                if (_Radius.x > 0 && _Radius.y > 0)
                {
                    float2 left = (pixel - _Eyes.xy) / _Radius.xy;
                    float2 right = (pixel - _Eyes.zw) / _Radius.xy;
                    float distanceSq = min(dot(left, left), dot(right, right));
                    color.rgb *= smoothstep(0.78, 1.04, distanceSq);
                    if (_Idle.x > 0.0 || _Radius.w > 0.0)
                        color.rgb = Blink(color.rgb, pixel, uv, clamp(fwidth(pixel.y) * 0.6, 0.6, 1.8));
                }
                return color * input.color;
            }
            ENDHLSL
        }
    }
}
