// 따로 찍은 그림(빛과 선)을 굵은 도트로 바꿔 보이는 UI 셰이더. 찍은 그림은 도트 하나를 가로세로 두 칸씩으로 나눈 크기다.
// 도트의 절반 넘게 꽉 찬 곳은 흰색부터 회색 몇 단계로 칠하고, 옅게 번지는 빛은 점 무늬로 바꾼다. 어둡게 덮는 그림은 어둠 그대로 둔다. 원래 색은 버린다.
// 순백색은 눈이 아프므로 밝은 도트일수록 정해 둔 빛의 색으로 물들인다. 어두운 회색은 회색으로 남는다.
// 꽉 찬 도트의 둘레에는 검은 도트를 둘러 뒤의 홍채 무늬와 떼어 놓는다. 붉은 그림은 바둑판 무늬로 그려 흰 그림과 가른다.
Shader "EyeMaze/DotLayer"
{
    Properties
    {
        [PerRendererData] _MainTex ("찍은 그림", 2D) = "black" {}
        _Levels ("회색 단계 수", Range(1, 16)) = 4
        _Solid ("꽉 찬 것으로 볼 불투명도", Range(0.1, 1)) = 0.8
        _Outline ("검은 테두리 (0 없음, 1 있음)", Range(0, 1)) = 1
        _Red ("바둑판 무늬로 그릴 붉은 정도 (빨강이 초록의 몇 배인지)", Range(1, 8)) = 2.5
        _Glow ("번지는 빛이 점 무늬로 남는 세기", Range(0, 2)) = 1
        _Bright ("가장 밝은 도트의 색. 어두운 도트일수록 회색에 가깝다", Color) = (0.68, 0.8, 0.87, 1)
        _GlowDot ("번지는 빛의 점 무늬 색", Color) = (0.5, 0.64, 0.73, 1)
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "UnityCG.cginc"
            #include "DotScreen.hlsl"

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Texture2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Levels;
            float _Solid;
            float _Outline;
            float _Red;
            float _Glow;
            float4 _Bright;
            float4 _GlowDot;

            static const float BAYER[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(input.vertex);
                o.uv = input.uv;
                return o;
            }

            // 도트 cell 안에서 꽉 찬 칸의 수. paint에는 그 칸들의 색을, light에는 도트 전체의 빛의 세기(x)와 불투명도(y)를 담는다.
            int Read(int2 cell, out float3 paint, out float2 light)
            {
                int count = 0;
                paint = 0;
                light = 0;
                int2 last = int2(_MainTex_TexelSize.zw) - 1;
                for (int i = 0; i < 4; i++)
                {
                    float4 taken = _MainTex.Load(int3(clamp(cell * 2 + int2(i & 1, i >> 1), 0, last), 0));
                    light += float2(max(taken.r, max(taken.g, taken.b)), taken.a) * 0.25;
                    if (taken.a < _Solid) continue;
                    paint += taken.rgb / taken.a;
                    count++;
                }
                paint /= max(count, 1);
                return count;
            }

            bool IsSolid(int2 cell)
            {
                float3 paint;
                float2 light;
                return Read(cell, paint, light) >= 2;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                int2 cell = int2(input.uv * _MainTex_TexelSize.zw * 0.5);
                float3 paint;
                float2 light;
                if (Read(cell, paint, light) >= 2)
                {
                    float level = DotLevel(DotLight(paint), _Levels);
                    if (paint.r > paint.g * _Red && ((cell.x + cell.y) & 1) == 1) level = 0;
                    return float4(DotLinear(level) * lerp(1, _Bright.rgb, level), 1);
                }
                if (_Outline > 0.5 && (IsSolid(cell + int2(1, 0)) || IsSolid(cell - int2(1, 0)) || IsSolid(cell + int2(0, 1)) || IsSolid(cell - int2(0, 1))))
                    return float4(0, 0, 0, 1);
                float rank = (BAYER[(cell.y & 3) * 4 + (cell.x & 3)] + 0.5) / 16;
                if (light.x * _Glow > rank) return float4(_GlowDot.rgb, 1);
                return float4(0, 0, 0, saturate(light.y - light.x));
            }
            ENDHLSL
        }
    }
}
