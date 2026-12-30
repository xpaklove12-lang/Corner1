// 글자를 뺀 영상에 글자 판을 얹는다. 판의 글자 자리만 바꾸므로 영상의 빛, 얼룩, 알갱이가 글자 위에도 그대로 남는다.
Shader "EyeMaze/Video Letters"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #pragma target 3.0
        #include "UnityCG.cginc"

        // 영상 파일의 위쪽 3분의 2는 화면, 아래쪽 3분의 1은 글자 판이 보이는 곳
        #define SCREEN_FROM (1.0 / 3.0)
        // 글자가 든 옛 영상에서 잰 값: 밝은 글자의 색이 바래는 정도, 어두운 화면의 바닥 밝기
        #define LIGHT_FADE 0.5
        #define LIFT 0.003
        // 판이 받은 빛을 잴 때 옆으로 떨어진 거리. 1이 판의 너비다
        #define POWER_STEP 0.12
        sampler2D _Video; float4 _Video_TexelSize;

        float2 ScreenPart(float2 at) { return float2(at.x, max(lerp(SCREEN_FROM, 1, at.y), SCREEN_FROM + _Video_TexelSize.y)); }
        float2 SeenPart(float2 at) { return float2(at.x, min(at.y * SCREEN_FROM, SCREEN_FROM - _Video_TexelSize.y)); }
        ENDCG

        Pass
        {
            Name "Video"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            float4 Fragment(v2f_img i) : SV_Target { return float4(tex2D(_Video, ScreenPart(i.uv)).rgb, 1); }
            ENDCG
        }

        Pass
        {
            Name "Letters"
            Blend One One
            ColorMask RGB
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            sampler2D _Blank, _Lettered;
            float4x4 _ToPicture;
            float4 _Blank_TexelSize;
            float _Share, _Soft, _Glare, _Color, _Rich;
            float4 _Lamp;

            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 picture : TEXCOORD1; };

            Varying Vertex(appdata_base v)
            {
                Varying o;
                float4 at = mul(_ToPicture, float4(v.vertex.xyz, 1));
                o.picture = at.xyw;
                o.position = float4(at.xy * 2 - at.w, at.w * 0.5, at.w);
                #if UNITY_UV_STARTS_AT_TOP
                o.position.y = -o.position.y;
                #endif
                o.uv = v.texcoord.xy;
                return o;
            }

            // 눈에 보이는 밝기. Unity의 Luminance는 이 색 공간에서 절반쯤 어둡게 나와 쓰지 않는다.
            float Brightness(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            // 화면의 밝기를 그 자리에 든 빛의 양으로 되돌린다. glare가 클수록 하얗게 날아간 자리를 센 빛으로 본다.
            float3 ToLight(float3 color, float glare)
            {
                color = min(color, 0.98);
                // 거의 하얀 자리는 빛이 얼마나 셌는지 알 수 없으므로, 완전히 날아간 자리에서만 아주 센 빛으로 본다.
                return color / max(1 - glare * color, lerp(0.03, 0.005, smoothstep(0.86, 0.92, color)));
            }

            // 빛의 양을 화면의 밝기로 바꾼다. ToLight의 반대다.
            float3 ToColor(float3 light, float glare)
            {
                return light / (1 + glare * light);
            }

            // 캠코더 화면에서는 작은 글자의 색에 둘레의 색이 섞여 바랜다.
            float3 Fade(float3 color)
            {
                return lerp(color, dot(color, 1.0 / 3), LIGHT_FADE);
            }

            float3 Blank(float2 uv) { return max(tex2Dbias(_Blank, float4(uv, 0, _Soft)).rgb, 0.002); }
            float3 Lit(float2 at) { return max(tex2Dlod(_Video, float4(ScreenPart(at), 0, 0)).rgb - LIFT * min(_Glare, 1), 0); }
            float Open(float2 at) { return saturate((LinearToGammaSpace(tex2Dlod(_Video, float4(SeenPart(at), 0, 0)).rgb).g - 0.08) / 0.84); }

            // 가리는 물건의 경계를 부드럽게 한다. 보이는 곳 그림은 세로가 화면의 4분의 1이라 그대로 쓰면 비스듬한 경계에 계단이 진다.
            float SmoothOpen(float2 at)
            {
                float2 texel = float2(_Video_TexelSize.x, _Video_TexelSize.y / SCREEN_FROM) * 0.75;
                float sum = Open(at) * 2;
                sum += Open(at + float2(texel.x, 0)) + Open(at - float2(texel.x, 0));
                sum += Open(at + float2(0, texel.y)) + Open(at - float2(0, texel.y));
                sum += (Open(at + texel) + Open(at - texel) + Open(at + texel * float2(1, -1)) + Open(at + texel * float2(-1, 1))) * 0.5;
                return sum / 8;
            }

            // 화면의 at 자리, 판의 uv 자리가 받은 빛의 세기. 판이 가려졌거나 화면이나 판을 벗어난 자리면 -1을 돌려준다.
            float Power(float2 at, float2 uv)
            {
                bool lost = any(at < 0) || any(at > 1) || any(uv < 0) || any(uv > 1) || Open(at) < 0.9;
                float power = ToLight(Brightness(Lit(at)), 1).r / Brightness(Fade(Blank(uv)));
                return lost ? -1 : power;
            }

            // 판이 받은 빛의 세기를 가로로 나란한 다섯 자리의 가운데 값으로 정한다. 통에 비친 좁은 광택을 센 빛으로 보지 않게 한다.
            float SteadyPower(float2 at, float2 uv)
            {
                float2 across = ddx(uv), down = ddy(uv);
                float2 pixels = float2(down.y, -across.y) / (across.x * down.y - across.y * down.x) * POWER_STEP;
                float2 move = ddx(at) * pixels.x + ddy(at) * pixels.y;
                float2 along = float2(POWER_STEP, 0);
                float e = Power(at, uv), a = Power(at - move, uv - along), b = Power(at + move, uv + along);
                float c = Power(at - move * 2, uv - along * 2), d = Power(at + move * 2, uv + along * 2);
                // 물건의 경계에 반쯤 가려진 자리는 가장 가까운 옆 자리의 빛을 쓴다. 0으로 두면 글자가 칼로 자른 듯 끊긴다.
                e = e < 0 ? max(a, b) : e;
                e = max(e < 0 ? max(c, d) : e, 0);
                a = a < 0 ? e : a;
                b = b < 0 ? e : b;
                c = c < 0 ? e : c;
                d = d < 0 ? e : d;
                float low = max(min(a, b), min(c, d)), high = min(max(a, b), max(c, d));
                return max(min(e, low), min(max(e, low), high));
            }

            // 판의 한 점을 바탕색에서 글자색으로 바꿀 때 화면에서 달라지는 색을 구한다. lit는 그 자리의 화면 색, power는 판이 받은 빛의 세기다.
            float3 Change(float3 blank, float3 ink, float3 lit, float power)
            {
                // 바탕보다 밝은 글자는 판이 받은 빛만큼 더 돌려준다.
                float3 light = ToLight(lit, 1);
                float3 more = Fade(ink) - Fade(blank);
                float3 lighter = ToColor(max(light + power * _Lamp.rgb * more, 0), 1) - ToColor(light, 1);

                // 바탕보다 어두운 글자는 빛을 그만큼 덜 돌려준다. 잉크도 빛을 조금은 되비춘다. 색마다 따로 날아가지 않게 빛은 밝기 하나로 잰다.
                float bright = max(Brightness(lit), 0.0001);
                float strength = ToLight(bright, _Glare).r;
                float whole = Brightness(ink) / Brightness(blank);
                float spill = 0.02 * _Glare * (1 - whole);
                float3 kept = lerp(whole, min(ink / blank, 1), _Color) + spill;
                float3 deep = pow(max(lit, 0.0001) / bright, _Rich * saturate(1 - whole));
                float3 before = lit * strength / bright / (1 + _Glare * strength);
                float3 darker = lit * strength / bright * kept * deep / (1 + _Glare * strength * (whole + spill)) - before;

                // 밝은 글자와 그 그늘이 만나는 자리에 테가 남지 않게 두 색을 이어 준다. 한 색이라도 바탕보다 밝으면 밝은 글자가 섞인 자리다.
                float raised = saturate(max(more.r, max(more.g, more.b)) / Brightness(blank) * 8);
                return lerp(darker, lighter, whole < 1 ? raised * smoothstep(0.4, 0.9, whole) : 1);
            }

            // 화면의 at 자리에 판의 uv 자리 글자를 얹을 때 달라지는 색을 구한다. 흐릴 때는 번진 넓이 안의 아홉 점을 따로 구해 섞는다.
            // 잉크를 먼저 섞고 빛을 비추면 밝은 글자와 그늘 사이에 붉은 테가 생긴다.
            float3 Letters(float2 at, float2 uv)
            {
                int count = _Soft > 0 ? 3 : 1;
                float2 across = ddx(uv) * exp2(_Soft) / count, down = ddy(uv) * exp2(_Soft) / count;
                float3 lit = Lit(at), sum = 0;
                float power = SteadyPower(at, uv);
                for (int n = 0; n < count * count; n++)
                {
                    float2 spot = uv + across * (n % (uint)count - (count - 1) * 0.5) + down * (n / (uint)count - (count - 1) * 0.5);
                    sum += Change(max(tex2Dgrad(_Blank, spot, across, down).rgb, 0.002), max(tex2Dgrad(_Lettered, spot, across, down).rgb, 0.002), lit, power);
                }
                return sum / (count * count);
            }

            // 판이 보는 사람을 얼마나 마주 보는지 구한다. 뒷면은 0이고, 둥근 통이 돌아 들어가 옆을 보는 자리는 서서히 0이 된다.
            float Facing(float2 at, float2 uv)
            {
                float2 right = ddx(at), up = ddy(at);
                float2 across = ddx(uv) * _Blank_TexelSize.zw, down = ddy(uv) * _Blank_TexelSize.zw;
                float area = (across.x * down.y - across.y * down.x) * sign(right.x * up.y - right.y * up.x);
                float seen = smoothstep(0.15, 0.4, area / max(max(dot(across, across), dot(down, down)), 0.000001));
                return seen * seen;
            }

            float4 Fragment(Varying i) : SV_Target
            {
                float2 at = i.picture.xy / i.picture.z;
                return float4(Letters(at, i.uv) * SmoothOpen(at) * Facing(at, i.uv) * _Share, 0);
            }
            ENDCG
        }
    }
}
