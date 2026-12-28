Shader "Investigation/IrisScan"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        _Resolution ("Scan diameter", Range(96,512)) = 192
        _Strength ("Dithering", Range(0,1)) = 0.85
        _Steps ("Grays", Range(3,32)) = 9
        _Pupil ("Pupil radius", Range(0.12,0.55)) = 0.31
        _Contrast ("Contrast", Range(0.2,2)) = 1
        _IrisPeak ("Iris highlight", Range(0,0.5)) = 0.265
        [Toggle] _FullScreen ("Optical view", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            float _Resolution, _Strength, _Steps, _Pupil, _Contrast, _FullScreen, _IrisPeak;

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            float bayer(float2 p)
            {
                float2 b = fmod(p, 2.0);
                return 2.0 * abs(b.x - b.y) + b.y;
            }

            float hash(float2 v)
            {
                float3 p = frac(v.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise(float2 p)
            {
                float2 a = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(a), hash(a + float2(1,0)), f.x),
                            lerp(hash(a + float2(0,1)), hash(a + 1), f.x), f.y);
            }

            float3 housing(float2 xy, float2 p, float r)
            {
                float a = atan2(xy.y, xy.x) * .15915494;
                float shade = saturate(.42 + dot(xy,float2(-.38,.5)));
                float3 metal = lerp(float3(.04,.076,.09),float3(.19,.32,.34),shade);
                float3 brass = float3(.87,.69,.38);
                float3 base = float3(.018,.037,.054);
                float grain = hash(p);
                float glow = exp(-abs(r-1.12)*4);
                float3 col = base + metal * glow * .22;
                if (r < 1.032) col = base;
                if (r > 1.019 && r < 1.026) col = metal * 1.5;
                if (r > 1.045 && r < 1.14)
                {
                    col = metal * .54;
                    float tick = abs(frac(a*180+.5)-.5);
                    float major = abs(frac(a*36+.5)-.5);
                    if ((tick < .1 && r < 1.077) || (major < .033 && r < 1.116))
                        col = major < .033 ? brass : float3(.38,.58,.58);
                }
                if (abs(r-1.15)<.006) col = brass*(.22+shade*.42);
                if (abs(r-1.175)<.007 || abs(r-1.225)<.003) col = metal;
                if (r>1.225)
                {
                    float2 gr = abs(frac(xy*6+.5)-.5);
                    col += float3(.025,.08,.083) * (1-step(.017,min(gr.x,gr.y))) * glow;
                    if (abs(xy.y)<.003 || abs(xy.x)<.003) col = metal*.6;
                    if (abs(xy.y)<.026 && abs(abs(xy.x)-1.25)<.013) col = brass;
                }
                col = floor((col+grain*.033)*14 + (bayer(p)+.5)*.25)/14;
                return col;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                // 홍채 조직의 격자와 독립적으로 화면 한 픽셀 너비에서 렌즈 경계를 혼합한다.
                float2 lens = i.uv * 2.0 - 1.0;
                float radius = length(lens);
                float halfPixel = max(fwidth(radius) * .78, .00001);
                float coverage = 1.0 - smoothstep(1.0 - 2.0 * halfPixel, 1.0, radius);
                float2 p = _FullScreen > .5 ? floor((i.uv + 1.0) * _Resolution) : floor(i.pos.xy);
                float2 xy = _FullScreen > .5 ? (p + 0.5) * (2.0 / _Resolution) - 3.0 : lens;
                float r = length(xy);
                if (radius >= 1.0)
                {
                    if (_FullScreen < .5) return 0;
                    float3 metal = housing(xy, p, r);
                    #if !defined(UNITY_COLORSPACE_GAMMA)
                        metal = GammaToLinearSpace(metal);
                    #endif
                    return fixed4(metal, 1);
                }
                if (_FullScreen > .5) coverage = 1.0;
                if (r < _Pupil) return fixed4(0,0,0,i.color.a * coverage);

                float2 dir = xy / r;
                float t = (r - _Pupil) / (1 - _Pupil);
                float2 tangent = float2(-dir.y, dir.x);
                float2 strand = dir + tangent * (noise(xy * 11) - 0.5) * 0.08;
                float band = noise(dir * 19 + t * 2);
                float ridge = abs(t - (0.29 + 0.15 * band + 0.06 * noise(dir * 34)));
                float fibers = noise(strand * 113 + t * 3);
                float rays = noise(strand * 47 - t * 4);
                float scan = 0.06 + 0.29 * band + 0.31 * rays + 0.31 * fibers;
                scan += 0.20 * exp(-ridge * 37) - 0.12 * exp(-abs(ridge - 0.065) * 23);
                scan *= smoothstep(0, 0.09, t) * (1 - smoothstep(0.71, 1, t));
                float threshold = (4 * bayer(p) + bayer(floor(p * 0.5)) + 0.5) / 16;
                float level = floor(saturate(scan * _Contrast) * _Steps + lerp(0.5, threshold, _Strength)) / _Steps;
                float graphite = _IrisPeak * level * (.56 + .44 * level);
                if (_FullScreen > .5) graphite *= .94 + .06 * fmod(p.y,2);
                float3 ink = graphite.xxx;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    ink = GammaToLinearSpace(ink);
                #endif
                return fixed4(ink, coverage) * i.color;
            }
            ENDCG
        }
    }
}
