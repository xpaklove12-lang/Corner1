// 그림의 투명한 부분 중 보이는 모양에 맞닿은 곳을 외곽선 색으로 칠하는 UI 셰이더.
// 굵기는 화면 픽셀 단위이고, 선은 그림 칸 안에만 그려진다.
Shader "EyeMaze/ImageOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Width (screen px)", Float) = 4

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #define DIRECTIONS 16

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
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _TextureSampleAdd;
            fixed4 _Color;
            fixed4 _OutlineColor;
            float _OutlineWidth;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 body = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;

                // 둘레 방향의 가장 진한 알파를 모아 외곽선 자리를 정한다.
                float2 reach = fwidth(i.texcoord) * _OutlineWidth;
                float around = 0;
                for (int k = 0; k < DIRECTIONS; k++)
                {
                    float angle = 6.2831853 * k / DIRECTIONS;
                    float2 uv = i.texcoord + float2(cos(angle), sin(angle)) * reach;
                    around = max(around, tex2Dlod(_MainTex, float4(uv, 0, 0)).a);
                }

                float lineAlpha = around * _OutlineColor.a * i.color.a * (1.0 - body.a);
                float alpha = body.a + lineAlpha;
                fixed4 c = fixed4((body.rgb * body.a + _OutlineColor.rgb * lineAlpha) / max(alpha, 0.001), alpha);

                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
