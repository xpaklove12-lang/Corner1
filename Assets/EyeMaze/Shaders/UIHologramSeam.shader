// 홀로그램 큰 창의 1px 토막 선. 낱장의 회색 값에 청록을 곱한 색을, 알파 보정 없이 선형으로 얹는다.
// 낱장은 sRGB 변환 없는 데이터 텍스처로 읽는다.
Shader "EyeMaze/UI Hologram Seam"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        // 회색 값에 곱할 색 (sRGB 0~1, 선형 변환 없이 그대로 쓴다)
        _SeamColor ("심 색 sRGB", Vector) = (0.749, 1, 0.9686, 0)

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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }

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
            float4 _SeamColor;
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
                float4 data = tex2D(_MainTex, i.texcoord);
                float3 srgb = saturate(data.r * _SeamColor.rgb);
                // 회색 값을 곱한 sRGB 색을 선형으로 바꾼다.
                float3 lin = float3(GammaToLinearSpaceExact(srgb.r), GammaToLinearSpaceExact(srgb.g), GammaToLinearSpaceExact(srgb.b));
                half4 color = half4(lin * i.color.rgb, data.a * i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
