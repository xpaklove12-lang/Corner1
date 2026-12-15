// 렌즈 안을 초점이 맞지 않은 모습으로 그리는 UI 셰이더. 네모 그림에 꽉 차는 원 안에만 그린다.
// 그림 색의 불투명도가 흐린 정도(0 = 또렷함, 1 = 가장 흐림)다. 중간쯤에서는 뿌연 빛이 번지고, 양 끝에서는 빛이 없다.
Shader "EyeMaze/LensFocus"
{
    Properties
    {
        [PerRendererData] _MainTex ("렌즈 안", 2D) = "black" {}
        _Haze ("뿌연 빛 색", Color) = (0.5, 0.56, 0.62, 1)
        _HazeAmount ("뿌연 빛 세기", Range(0, 1)) = 0.5
        _Radius ("가장 흐릴 때 번지는 거리(원 반지름 기준)", Range(0, 0.5)) = 0.2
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
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            #define TAPS 64

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 p : TEXCOORD0;
                float blur : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Haze;
            float _HazeAmount;
            float _Radius;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.p = v.uv * 2 - 1;
                o.blur = v.color.a;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float r = length(i.p);
                float px = fwidth(i.p.x) + 1e-5;
                float radius = _Radius * i.blur;
                // 점 사이가 벌어진 만큼 작은 밉을 읽어 점무늬가 보이지 않게 한다.
                float lod = max(0, log2(radius * 0.5 * _MainTex_TexelSize.z / 4 + 1e-4));
                float3 sum = 0;
                [loop]
                for (int k = 0; k < TAPS; k++)
                {
                    float a = k * 2.3999632;
                    float2 q = i.p + float2(cos(a), sin(a)) * sqrt((k + 0.5) / TAPS) * radius;
                    // 렌즈 테의 밝은 금속이 안으로 번지지 않게 원 안에서만 읽는다.
                    q *= min(1, 0.97 / max(length(q), 1e-4));
                    sum += tex2Dlod(_MainTex, float4(q * 0.5 + 0.5, 0, lod)).rgb;
                }
                float3 color = sum / TAPS;
                float haze = 4 * i.blur * (1 - i.blur) * _HazeAmount * (1 - 0.6 * r * r);
                color = color + _Haze.rgb * haze;
                // 거의 또렷해지면 아래의 진짜 화면으로 넘긴다. 테 쪽 가장자리는 부드럽게 잇는다.
                float alpha = saturate(i.blur / 0.06) * (1 - smoothstep(0.955, 0.99, r));
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
}
