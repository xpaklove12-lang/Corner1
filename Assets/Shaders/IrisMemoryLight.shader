Shader "EyeMaze/IrisMemoryLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Glow ("Glow", Range(0, 2)) = 0.85
        _Flow ("Flow", Range(0, 3)) = 1.0
        [PerRendererData] _LightTint ("Light Tint", Vector) = (1, 1, 1, 1)
        [PerRendererData] _Cut ("Cut", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One One
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Glow, _Flow, _Cut;
            float4 _LightTint;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 localPos : TEXCOORD0;
            };

            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.localPos = (input.texcoord.xy - 0.5) * 4.0;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 w = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), w.x),
                    lerp(hash(i + float2(0, 1)), hash(i + 1.0), w.x), w.y);
            }

            // 네 가지 형상은 빛의 밀도에만 쓰고 외곽선을 닫지 않는다.
            float shape(float2 p)
            {
                float2 a = abs(p);
                if (_Cut < 0.5) return (a.x + abs(p.y - 0.1) * 0.87) * 0.92;
                if (_Cut < 1.5) return max(max(a.x * 1.37, a.y), (a.x + a.y) * 0.72);
                if (_Cut < 2.5) return length(p * float2(0.95, 1.17));
                return length(float2(p.x * 1.32 / max(0.38, 1.0 - p.y * 0.63), p.y + 0.1));
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Flow + _Cut * 7.9;
                float2 p = i.localPos;
                float r2 = dot(p, p);
                float2 drift = float2(cos(t), sin(t)) * 0.25;
                float n = noise2(p * 2.6 + drift);
                float grain = noise2(p * 9.0 - drift + n);
                float2 q = p + float2(p.y, -p.x) * (0.45 * (1.0 - r2) + 0.22 * (n - 0.5));
                float d = shape(q) + (n - 0.5) * 0.18 + (grain - 0.5) * 0.055;
                float light = saturate(0.5 + 0.5 * sin(5.3 * q.x - 3.5 * q.y + 3.0 * n + t));
                float wisp = 0.0;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float bend = 0.19 * sin(t + k * 2.1 + p.y * 3.0);
                    float shell = shape(q + float2(q.y, -q.x) * bend) + 0.07 * n;
                    float distance = abs(shell - (0.57 + k * 0.19 + bend * 0.47));
                    float mask = saturate(sin(t + 2.3 * k + 4.1 * p.y + 2.6 * p.x + n));
                    wisp += mask * (0.65 * exp(-distance * 41.0) + 0.35 * exp(-distance * 10.0));
                }
                float mist = exp(-1.82 * r2) * (0.25 + 0.3 * n);
                float body = exp(-2.9 * d * d) * (0.51 + 0.6 * grain);
                float veil = exp(-abs(d - 0.78) * 7.1) * (0.08 + light * 0.43);
                float3 color = _LightTint.rgb * (body + veil + wisp * 0.59 + _Glow * mist);
                float2 core = q + float2(0.08, -0.05);
                float glint = exp(-dot(core, core) * 48.0);
                color += float3(1.0, 0.96, 0.88) * (glint * 0.8 + wisp * wisp * 0.26 + 0.08 * body);
                return float4(color * (1.0 - smoothstep(1.38, 1.98, sqrt(r2))), 0);
            }
            ENDCG
        }
    }
}
