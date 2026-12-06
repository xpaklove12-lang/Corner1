// 미로 문 선에 결 띠 그림을 입히는 셰이더.
// 회색 결 밝기에, 색 자리 표시가 있는 곳만 선 색을 곱하고 나머지는 _NeutralColor만 곱해 흑백으로 남긴다.
// 선의 앞뒤 끝은 끝 그림을, 그 사이는 띠 그림을 반복한다. 선 길이(_LengthU, 띠 반복 단위)는 선마다 MaterialPropertyBlock으로 받는다.
Shader "EyeMaze/MazeGateFiber"
{
    Properties
    {
        _MainTex ("Fiber Tile", 2D) = "white" {}
        _TintTex ("Fiber Tile Tint Mask", 2D) = "white" {}
        _EndTex ("Ends (left half head, right half tail)", 2D) = "white" {}
        _EndTintTex ("Ends Tint Mask", 2D) = "white" {}
        _LengthU ("Line Length In Tiles", Float) = 1
        _NeutralColor ("Neutral Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _TintTex;
            sampler2D _EndTex;
            sampler2D _EndTintTex;
            float4 _MainTex_TexelSize;
            float4 _EndTex_TexelSize;
            float _LengthU;
            fixed4 _NeutralColor;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.texcoord;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float u = i.uv.x;
                float v = i.uv.y;
                // 끝 그림 한쪽(가로 절반)의 길이를 띠 반복 단위로 바꾼다.
                float endU = (_EndTex_TexelSize.z * 0.5 / _EndTex_TexelSize.w) / (_MainTex_TexelSize.z / _MainTex_TexelSize.w);
                float half_ = _LengthU * 0.5;
                float headEnd = min(endU, half_);
                float tailStart = max(_LengthU - endU, half_);

                float2 dx = ddx(i.uv);
                float2 dy = ddy(i.uv);
                float endScale = 0.5 / endU;
                float2 endDx = float2(dx.x * endScale, dx.y);
                float2 endDy = float2(dy.x * endScale, dy.y);

                float2 headUv = float2(saturate(u / endU) * 0.5, v);
                float2 tailUv = float2(0.5 + saturate((u - (_LengthU - endU)) / endU) * 0.5, v);
                float2 tileUv = float2(u - endU, v);

                fixed4 tileShade = tex2Dgrad(_MainTex, tileUv, dx, dy);
                fixed tileMask = tex2Dgrad(_TintTex, tileUv, dx, dy).a;
                fixed4 headShade = tex2Dgrad(_EndTex, headUv, endDx, endDy);
                fixed headMask = tex2Dgrad(_EndTintTex, headUv, endDx, endDy).a;
                fixed4 tailShade = tex2Dgrad(_EndTex, tailUv, endDx, endDy);
                fixed tailMask = tex2Dgrad(_EndTintTex, tailUv, endDx, endDy).a;

                float isHead = step(u, headEnd);
                float isTail = (1.0 - isHead) * step(tailStart, u);
                float isTile = 1.0 - isHead - isTail;
                fixed4 shade = headShade * isHead + tailShade * isTail + tileShade * isTile;
                fixed mask = headMask * isHead + tailMask * isTail + tileMask * isTile;

                // 그림은 sRGB 변환 없이 읽으므로 섞기도 감마 공간에서 하고, 마지막에 화면 색 공간으로 바꾼다.
                // 리니어 공간에서 거르면 가는 어두운 홈이 밝게 번져 시안보다 옅어진다.
                float3 tint = i.color.rgb;
                float3 neutral = _NeutralColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                tint = LinearToGammaSpace(tint);
                neutral = LinearToGammaSpace(neutral);
                #endif
                float3 rgb = shade.rgb * lerp(neutral, tint, mask);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return fixed4(rgb, shade.a * i.color.a);
            }
            ENDCG
        }
    }
}
