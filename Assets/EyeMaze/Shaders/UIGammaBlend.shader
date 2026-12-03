// 반투명 UI 그림을 그림 도구(감마 섞기)와 같은 밝기로 보이게 하는 UI 셰이더.
// 리니어 색 공간에서는 반투명 픽셀이 그림 도구보다 밝게 섞이므로, 어두운 배경 위에서 감마 섞기와 같아지도록 투명도를 낮춘다.
Shader "EyeMaze/UI Gamma Blend"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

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
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "HologramShard.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 shard : TEXCOORD1;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;

            v2f vert (appdata_t v)
            {
                v2f o;
                float4 moved = v.vertex;
                half shardAlpha;
                // 홀로그램 조각 연출 중이면 조각마다 옮기고 투명도를 곱한다. 가림 영역은 움직이기 전 자리로 계산한다.
                HoloShardMove(v.shard, moved, shardAlpha);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(moved);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                o.color.a *= shardAlpha;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                half4 color = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                #ifndef UNITY_COLORSPACE_GAMMA
                // 가장 밝은 채널이 검은 배경 위에서 감마 섞기와 같은 밝기가 되도록 투명도를 고친다.
                float peak = max(max(color.r, color.g), color.b);
                if (peak > 0.0001 && color.a < 0.999)
                {
                    color.a = GammaToLinearSpaceExact(color.a * LinearToGammaSpaceExact(peak)) / peak;
                }
                #endif
                return color;
            }
            ENDCG
        }
    }
}
