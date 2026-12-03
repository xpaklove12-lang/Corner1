// 홀로그램 작은 창의 광학 판. 판 하나가 창 둘레 10px 여유까지 덮는다.
// 유리와 내용 칸마다 테(아래) → 면 → 심을 얹고, 가로 결, 점 격자, 유리 결을 차례로 계산한다.
// 면은 방의 흐린 표본으로 비침을 계산하고, 판이 닿은 곳은 방 사본 위에서 계산한 결과를 그대로 그린다.
Shader "EyeMaze/UI Hologram Optics Small"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [NoScaleOffset] _GlassMap ("유리 깊이", 2D) = "black" {}
        [NoScaleOffset] _GlassBevel ("유리 안쪽 결", 2D) = "black" {}
        [NoScaleOffset] _GlassBefore ("유리 테", 2D) = "black" {}
        [NoScaleOffset] _GlassLip ("유리 심", 2D) = "black" {}
        [NoScaleOffset] _SummaryMap ("내용 칸 깊이", 2D) = "black" {}
        [NoScaleOffset] _SummaryBevel ("내용 칸 안쪽 결", 2D) = "black" {}
        [NoScaleOffset] _SummaryBefore ("내용 칸 테", 2D) = "black" {}
        [NoScaleOffset] _SummaryLip ("내용 칸 심", 2D) = "black" {}
        [NoScaleOffset] _SurfaceGuard ("유리 결 보호", 2D) = "black" {}
        [NoScaleOffset] _GlassGuard ("화면 결 보호", 2D) = "black" {}
        [NoScaleOffset] _ScanTile ("가로 결 타일", 2D) = "black" {}
        [NoScaleOffset] _GridTile ("점 격자 타일", 2D) = "black" {}
        [NoScaleOffset] _GrainTile ("유리 결 타일", 2D) = "black" {}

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

            Texture2D _GlassMap, _GlassBevel, _GlassBefore, _GlassLip;
            Texture2D _SummaryMap, _SummaryBevel, _SummaryBefore, _SummaryLip;
            Texture2D _SurfaceGuard, _GlassGuard, _ScanTile, _GridTile, _GrainTile;

            // 1배 화면에서의 작은 창과 내용 칸 (화면 px)
            static const float4 IDLE = float4(1360, 568, 436, 232);
            static const float4 SUMMARY = float4(1384, 592, 388, 184);
            static const float PAD = 10;
            // 테 색 (sRGB 0~255)
            static const float3 GLASS_TINT = float3(52, 194, 180);
            static const float3 SUMMARY_TINT = float3(65, 186, 174);

            float4 CellRect(float4 cell, float2 win)
            {
                float l = round(PAD + (cell.x - IDLE.x) * win.x / IDLE.z);
                float t = round(PAD + (cell.y - IDLE.y) * win.y / IDLE.w);
                float r = round(PAD + (cell.x + cell.z - IDLE.x) * win.x / IDLE.z);
                float b = round(PAD + (cell.y + cell.w - IDLE.y) * win.y / IDLE.w);
                return float4(l, t, r - l, b - t);
            }

            float2 Design(float2 local, float4 target, float4 reference)
            {
                return reference.xy + (local - target.xy) * reference.zw / target.zw;
            }

            // 면의 선형 색. kind 0 유리, 1 내용 칸.
            float3 Face(int kind, float amb, float grade, float interior, float2 p)
            {
                float glassV = min(0.319 + 0.257 * amb + 0.083 * grade + 0.015 * interior, 0.497);
                float glassS = clamp(0.80 - 0.343 * amb, 0.47, 0.80);
                float3 outer = HoloL(HoloTone(glassV, glassS));
                if (kind == 0) return outer;

                float raw = 0.229 + 0.129 * amb + 0.053 * grade + 0.020 * interior;
                raw -= 0.045 * exp(-HoloSq((p.x - 1100) / 454) - HoloSq((p.y - 189) / 85));
                float v = raw - 0.92 * max(raw - 0.3157, 0) * HoloEase(amb, 0.57, 0.80);
                float sat = clamp(0.985 - 0.262 * amb, 0.745, 0.985);
                float3 rgb = HoloTone(v, sat);
                rgb.b += v * sat * 0.024 * HoloEase(amb, 0.40, 0.78);
                return HoloL(rgb);
            }

            // 한 영역(유리나 내용 칸)의 테 → 면 → 심을 얹는다.
            void Region(int kind, float4 target, float4 reference, float border, float2 source, float3 tint,
                Texture2D bodyMap, Texture2D bevelMap, Texture2D beforeMap, Texture2D lipMap,
                float2 local, float2 roomUV, inout float3 c, inout float cover)
            {
                float4 area = float4(target.xy - PAD, target.zw + 2 * PAD);
                float2 q = local - area.xy;
                if (any(q < 0) || any(q >= area.zw)) return;
                float2 uv = HoloNineUV(q, area.zw, source, border);
                float4 body = HoloTap(bodyMap, uv);
                float4 bevel = HoloTap(bevelMap, uv);
                float4 before = HoloTap(beforeMap, uv);
                float4 lip = HoloTap(lipMap, uv);
                // 설계 식의 X, Y는 픽셀 번호(왼쪽 위 모서리)로 센다.
                float2 p = Design(local - 0.5, target, reference);

                c = HoloGammaOver(c, round(before.r * tint) / 255, before.a, cover);
                float3 face = Face(kind, HoloAmbient(roomUV), body.r - 0.5, bevel.r, p);
                c = face * body.a + c * (1 - body.a);
                cover = max(cover, body.a);
                c = HoloGammaOver(c, HoloHue(lip.r), lip.a, cover);
            }

            fixed4 frag (HoloV2F i) : SV_Target
            {
                float2 local = i.local;
                float2 roomUV = i.roomUV;
                HoloSnap(local, roomUV);
                float2 win = i.size - 2 * PAD;
                float4 glassRect = float4(PAD, PAD, win);

                float3 room = _HoloRoomTex.SampleLevel(sampler_linear_clamp, roomUV, 0).rgb;
                float3 c = room;
                float cover = 0;

                Region(0, glassRect, IDLE, 52, float2(456, 252), GLASS_TINT,
                    _GlassMap, _GlassBevel, _GlassBefore, _GlassLip, local, roomUV, c, cover);
                Region(1, CellRect(SUMMARY, win), SUMMARY, 33, float2(408, 204), SUMMARY_TINT,
                    _SummaryMap, _SummaryBevel, _SummaryBefore, _SummaryLip, local, roomUV, c, cover);

                // 가로 결, 점 격자, 유리 결은 창 안에만 얹는다. 화면 자리는 창 왼쪽 위를 1배 화면의 창 자리에 맞춰 센다.
                float2 qWin = local - PAD;
                if (all(qWin >= 0) && all(qWin < win))
                {
                    float2 uv = HoloStretchUV(qWin, win);
                    // 결과 점 격자는 화면 px 반복이라 창 크기가 바뀌어도 간격을 늘이지 않는다.
                    float2 p = IDLE.xy + floor(local - PAD);
                    float glassGuard = HoloTap(_GlassGuard, uv).r;
                    float surfaceGuard = HoloTap(_SurfaceGuard, uv).r;
                    float stripe = HoloTile(_ScanTile, float2(0, p.y), float2(96, 96)).r;
                    c = HoloL(saturate(HoloS(c) * (1 + 0.043 * stripe * glassGuard)));
                    float dots = HoloTile(_GridTile, p, float2(100, 100)).r;
                    c = HoloL(saturate(HoloS(c) * (1 + 0.067 * dots * glassGuard)));
                    float4 grain = HoloTile(_GrainTile, p, float2(96, 96));
                    float grainAlpha = round(grain.a * 255 * surfaceGuard * 0.27) / 255;
                    c = HoloGammaOver(c, grain.rgb, grainAlpha, cover);
                }

                return HoloOutput(c, room, cover, i);
            }
            ENDCG
        }
    }
}
