// 홀로그램 흑백 판. 큰 창과 작은 창이 같이 쓴다.
// 상담실 1배 화면에서 미리 구운 흑백 바탕에, 방이 구울 때와 달라진 만큼만 비침 기울기로 더한다.
// 판 밖으로 번지는 빛까지 바탕에 들어 있고, 범위 밖은 방을 그대로 둔다.
Shader "EyeMaze/UI Hologram Gray"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [NoScaleOffset] _GrayBase ("구운 바탕 (R 밝기, G 흐린 방, B 방 밝기, A 범위)", 2D) = "black" {}
        [NoScaleOffset] _GraySlope ("비침 기울기 (R 흐린 방 기울기의 4배, G 선명한 방 기울기)", 2D) = "black" {}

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
            #pragma vertex HoloVert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "HologramOptics.cginc"

            Texture2D _GrayBase, _GraySlope;

            static const float3 LUMA = float3(0.2126, 0.7152, 0.0722);

            // 범위 안 결과를 sRGB 섞기로 낸다. 반투명일 때 뒤 방도 흑백으로 섞어 색이 남지 않게 한다.
            fixed4 GrayOutput(float3 c, float3 room, float cover, HoloV2F i)
            {
                float3 lit = c * i.color.rgb;
                float a = i.color.a;
                float3 roomS = HoloS(room);
                // 대화 중 투명도 0.7부터는 뒤 방을 완전히 흑백으로 섞고, 맺히는 동안은 색에서 천천히 넘어간다.
                float3 under = lerp(roomS, dot(roomS, LUMA).xxx, saturate(a / 0.7));
                float3 target = HoloL(lerp(under, HoloS(lit), a));
                float3 need = max((room - target) / max(room, 0.0001), (target - room) / max(1 - room, 0.0001));
                float alpha = saturate(max(a, max(need.r, max(need.g, need.b))));
                float3 shown = alpha > 0.0001 ? saturate((target - room * (1 - alpha)) / alpha) : lit;
                float4 color = float4(shown, saturate(cover * 255) * alpha);
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }

            fixed4 frag (HoloV2F i) : SV_Target
            {
                float2 local = i.local;
                float2 roomUV = i.roomUV;
                HoloSnap(local, roomUV);
                float3 room = _HoloRoomTex.SampleLevel(sampler_linear_clamp, roomUV, 0).rgb;

                // 바탕은 판 크기에 맞춰 늘여 읽는다. 1배에서는 픽셀이 그대로 맞는다.
                float2 uv = HoloStretchUV(local, i.size);
                float4 baked = HoloTap(_GrayBase, uv);
                float4 slope = HoloTap(_GraySlope, uv);

                // 0~255 sRGB 밝기로 센다. 흐린 방은 세 채널 평균, 선명한 방은 휘도다.
                float sharp = dot(HoloS(room), LUMA) * 255;
                float ambient = HoloAmbient(roomUV) * 255;
                float g = baked.r * 255
                    + slope.r * 0.25 * (ambient - baked.g * 255)
                    + slope.g * (sharp - baked.b * 255);
                float3 c = HoloL(saturate(g / 255).xxx);
                return GrayOutput(c, room, baked.a, i);
            }
            ENDCG
        }
    }
}
