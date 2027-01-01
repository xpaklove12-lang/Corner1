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
        _Turn ("Digits on, spread, cleared and seconds", Vector) = (0,0,0,0)
        _TurnDots ("Digit dots across the lens", Range(96,360)) = 180
        _LitPeak ("Iris highlight before digits", Range(0,2)) = 1
        _LitTint ("Iris tint before digits", Color) = (.78,.93,.97,1)
        _DigitWhite ("Iris level of the brightest digit", Range(.05,1)) = .5
        _DigitInk ("Digit color", Color) = (.34,.77,.96,1)
        _DigitHot ("Digit color at the moving edge", Color) = (.66,1,1,1)
        _DigitHaze ("Glow around digits", Range(0,.3)) = 0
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
            #include "IrisDigits.cginc"
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            float _Resolution, _Strength, _Steps, _Pupil, _Contrast, _FullScreen, _IrisPeak;
            float _LitPeak, _DigitWhite, _DigitHaze;
            float4 _DigitInk, _DigitHot;
            float4 _LitTint;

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

            // 렌즈 좌표 xy, 중심에서의 거리 r인 곳의 홍채 결이 얼마나 밝은지 구한다.
            float tissue(float2 xy, float r)
            {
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
                return scan;
            }

            // 숫자 칸 cell이 덮은 홍채의 평균 밝기를 구한다. 동공은 0이다.
            float cellLight(float2 cell)
            {
                float sum = 0;
                for (int n = 0; n < 6; n++)
                {
                    float2 at = digitPlace(cell + float2(fmod(n, 2) * .5 - .25, floor(n / 2) / 3 - 1 / 3.0));
                    float r = length(at);
                    if (r <= _Pupil || r >= 1) continue;
                    float level = saturate(tissue(at, r) * _Contrast);
                    sum += level * (.56 + .44 * level);
                }
                return sum / 6;
            }

            // 숫자로 바뀐 칸의 색을 감마 값으로 구한다. 숫자의 밝기는 그 자리의 눈을 따르고 번지는 가장자리는 더 밝다.
            float3 digits(float2 place, float2 cell, float spread, float cleared)
            {
                float bright = saturate(cellLight(cell) / _DigitWhite);
                float flips = floor(digitNoise(cell + 31) * 2) + floor(_Turn.w * 9 * digitNoise(cell + 57) + digitNoise(cell));
                float on = digitStroke(place - cell * float2(4, 6), fmod(flips, 2));
                float glow = saturate(exp(-abs(spread) / .07) + exp(-abs(cleared) / .07));
                float strength = step(.06, bright) * (.12 + .88 * bright) + .9 * glow;
                float3 cool = _DigitInk.rgb, hot = _DigitHot.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    cool = LinearToGammaSpace(cool);
                    hot = LinearToGammaSpace(hot);
                #endif
                float3 ink = lerp(cool, hot, glow);
                // 글자 둘레에는 칸이 칠해진 만큼의 옅은 빛이 번진다.
                return ink * saturate(saturate(on * strength) + _DigitHaze * saturate(strength));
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
                // 연출하는 동안에는 숫자가 걷힌 칸부터 판독 중인 어두운 눈으로 바뀐다.
                bool lit = false;
                if (_Turn.x > .5)
                {
                    float2 place = digitDot(i.pos.xy, lens);
                    float2 cell = floor(place / float2(4, 6));
                    float cleared = digitFront(cell, _Turn.z);
                    float spread = digitFront(cell, _Turn.y);
                    lit = cleared <= 0;
                    if (lit && spread > 0)
                    {
                        float3 code = digits(place, cell, spread, cleared);
                        #if !defined(UNITY_COLORSPACE_GAMMA)
                            code = GammaToLinearSpace(code);
                        #endif
                        return fixed4(code, i.color.a * coverage);
                    }
                }
                if (r < _Pupil) return fixed4(0,0,0,i.color.a * coverage);

                float scan = tissue(xy, r);
                float threshold = (4 * bayer(p) + bayer(floor(p * 0.5)) + 0.5) / 16;
                float level = floor(saturate(scan * _Contrast) * _Steps + lerp(0.5, threshold, _Strength)) / _Steps;
                float graphite = (lit ? _LitPeak : _IrisPeak) * level * (.56 + .44 * level);
                if (_FullScreen > .5) graphite *= .94 + .06 * fmod(p.y,2);
                float3 ink = graphite.xxx;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    ink = GammaToLinearSpace(ink);
                #endif
                return fixed4(ink, coverage) * (lit ? fixed4(_LitTint.rgb, i.color.a) : i.color);
            }
            ENDCG
        }
    }
}
