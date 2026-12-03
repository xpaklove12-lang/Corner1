// 홀로그램 글을 흐리게 그리는 UI 글 셰이더. 글꼴 그림의 투명도를 둘레 5×5 자리에서 고르게 섞는다.
Shader "EyeMaze/UI Blur Text"
{
    Properties
    {
        [PerRendererData] _MainTex ("Font Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Blur ("Blur (texels)", Range(0, 8)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float _Blur;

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
                float2 step = _MainTex_TexelSize.xy * _Blur;
                half alpha = 0;
                [unroll] for (int y = -2; y <= 2; y++)
                {
                    [unroll] for (int x = -2; x <= 2; x++)
                    {
                        alpha += (tex2D(_MainTex, i.texcoord + float2(x, y) * step) + _TextureSampleAdd).a;
                    }
                }
                half4 color = half4(i.color.rgb, i.color.a * alpha / 25.0);
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
