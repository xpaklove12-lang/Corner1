Shader "Investigation/Seoul Night"
{
    Properties
    {
        [MainTexture] _MainTex ("Facade", 2D) = "white" {}
        [Enum(Solid,0,Street,1,Highrise,2,Sky,3)] _Style ("Surface", Float) = 0
        [HDR] _Tint ("Night tint", Color) = (0.1,0.15,0.21,1)
        [HDR] _Glow ("Emission", Color) = (0,0,0,1)
        _Grid ("Window columns, rows, offset X/Y", Vector) = (4,5,0,0)
        _Pane ("Window width, height, minimum V, storefront V", Vector) = (0.67,0.45,0,0)
        _Occupancy ("Lit fraction", Range(0,1)) = 0.35
        _Intensity ("Window intensity", Range(0,2)) = 0.25
        _Haze ("Distance haze", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "SeoulNight"
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Tint, _Glow, _Grid, _Pane;
                float _Style, _Occupancy, _Intensity, _Haze;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 block : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float seed : TEXCOORD3;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.seed = dot(GetObjectToWorldMatrix()._m03_m13_m23, float3(2.41, 0.25, 1.92));
                o.block = float2(abs(input.normalOS.x) > 0.5 ? input.positionOS.y : input.positionOS.x, input.positionOS.z);
                o.color = input.color;
                return o;
            }

            float3 WindowRandom(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(.1031, .1030, .0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Style > 2.5)
                {
                    float v = i.uv.y;
                    float ridge = .449 + .032 * sin(i.uv.x * 32) + .012 * sin(i.uv.x * 84) + .003 * sin(i.uv.x * 375);
                    half3 sky = lerp(_Tint.rgb, _Glow.rgb, smoothstep(.44, .95, v));
                    sky *= lerp(.45, 1.0, smoothstep(ridge - .002, ridge + .002, v));
                    return half4(sky, 1);
                }

                float2 uv = i.uv;
                half3 base = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                float side = saturate(.65 - .4 * i.normalWS.x + .16 * i.normalWS.y);
                half3 col = _Tint.rgb * (.12 + base) * side + _Glow.rgb * i.color.rgb;
                if (_Style > .5)
                {
                    bool highrise = _Style > 1.5;
                    float2 grid = (highrise ? i.block : uv) * _Grid.xy + _Grid.zw;
                    float2 cell = floor(grid);
                    float2 dist = abs(frac(grid) - .5);
                    float2 aa = clamp(.5 * fwidth(grid), .002, .45);
                    float2 pane = 1 - smoothstep(.5 * _Pane.xy - aa, .5 * _Pane.xy + aa, dist);
                    float3 rand = WindowRandom(cell + float2(i.seed, 19.31));
                    half3 warm = lerp(half3(1,.42,.13), half3(1,.81,.51), rand.z);
                    half3 light = rand.y > .58 ? lerp(half3(.21,.58,.95),half3(.68,.92,1),rand.z) : warm;
                    float visible = pane.x * pane.y * step(.5, 1 - abs(i.normalWS.y));
                    float brightness = step(rand.x, _Occupancy) * (.13 + .87 * rand.z * rand.z);
                    if (!highrise)
                    {
                        visible *= step(_Pane.z, frac(uv.y)) * (.26 + saturate(base.g * 1.75));
                        col += base * step(frac(uv.y), _Pane.w) * half3(.25,.31,.38);
                    }
                    else
                    {
                        col *= .42 + .7 * base.g;
                        visible *= .75 + .25 * step(.06, dist.x);
                    }
                    col += visible * _Intensity * (brightness * light + half3(.005,.015,.027));
                }
                return half4(lerp(col, half3(.032,.072,.11), _Haze), 1);
            }
            ENDHLSL
        }
    }
}
