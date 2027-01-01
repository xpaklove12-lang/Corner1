Shader "Investigation/Reading Room Window"
{
    Properties
    {
        _MainTex ("Reading room", 2D) = "black" {}
        _Concrete ("Concrete", Float) = 0
        _Brightness ("Room brightness", Range(0, 4)) = 1.5
        _WallColor ("Concrete tint", Color) = (0.34, 0.38, 0.4, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _WallColor;
                float _Concrete, _Brightness;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }

            float Grain(float2 p)
            {
                float3 q = frac(floor(p).xyx * float3(.1031, .1030, .0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                if (_Concrete < .5)
                {
                    half3 room = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(1 - uv.x, uv.y)).rgb;
                    return half4(room * _Brightness, 1);
                }

                float2 panel = uv * float2(3.2, 4.8) + float2(.13, .21);
                float2 edge = .5 - abs(frac(panel) - .5);
                float seam = smoothstep(.001, .017, min(edge.x * 2, edge.y));
                float hole = length((frac(panel * float2(2, 1)) - .5));
                float shade = .68 + .15 * Grain(panel) + .22 * Grain(panel * float2(150, 75));
                shade += .09 * Grain(panel * float2(95, 6));
                shade *= lerp(.38, 1, seam) * lerp(.16, 1, smoothstep(.024, .038, hole));
                shade *= .45 + .55 * uv.y;
                return half4(_WallColor.rgb * shade, 1);
            }
            ENDHLSL
        }
    }
}
