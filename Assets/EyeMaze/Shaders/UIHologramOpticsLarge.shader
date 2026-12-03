// 홀로그램 큰 창의 광학 판. 판 하나가 창 둘레 20px 여유까지 덮는다.
// 유리, 위 칸, 기록 칸마다 테 번짐(아래) → 면 → 테 번짐(위) → 심을 얹고, 빛 흐름과 바깥 번짐 증감, 점 결과 가로 결, 바깥 심을 차례로 계산한다.
// 면은 방의 흐린 표본으로 비침을 계산하고, 판이 닿은 곳은 방 사본 위에서 계산한 결과를 그대로 그린다.
Shader "EyeMaze/UI Hologram Optics Large"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [NoScaleOffset] _GlassMap ("유리 깊이", 2D) = "black" {}
        [NoScaleOffset] _GlassBevel ("유리 안쪽 결", 2D) = "black" {}
        [NoScaleOffset] _GlassBefore ("유리 테 번짐 아래", 2D) = "black" {}
        [NoScaleOffset] _GlassInside ("유리 테 번짐 위", 2D) = "black" {}
        [NoScaleOffset] _GlassLip ("유리 심", 2D) = "black" {}
        [NoScaleOffset] _ProfileMap ("위 칸 깊이", 2D) = "black" {}
        [NoScaleOffset] _ProfileBevel ("위 칸 안쪽 결", 2D) = "black" {}
        [NoScaleOffset] _ProfileBefore ("위 칸 테 번짐 아래", 2D) = "black" {}
        [NoScaleOffset] _ProfileInside ("위 칸 테 번짐 위", 2D) = "black" {}
        [NoScaleOffset] _ProfileLip ("위 칸 심", 2D) = "black" {}
        [NoScaleOffset] _RecordMap ("기록 칸 깊이", 2D) = "black" {}
        [NoScaleOffset] _RecordBevel ("기록 칸 안쪽 결", 2D) = "black" {}
        [NoScaleOffset] _RecordBefore ("기록 칸 테 번짐 아래", 2D) = "black" {}
        [NoScaleOffset] _RecordInside ("기록 칸 테 번짐 위", 2D) = "black" {}
        [NoScaleOffset] _RecordLip ("기록 칸 심", 2D) = "black" {}
        [NoScaleOffset] _NotchTopBefore ("윗홈 테 번짐 아래", 2D) = "black" {}
        [NoScaleOffset] _NotchTopInside ("윗홈 테 번짐 위", 2D) = "black" {}
        [NoScaleOffset] _NotchTopLip ("윗홈 심", 2D) = "black" {}
        [NoScaleOffset] _NotchBottomBefore ("아랫홈 테 번짐 아래", 2D) = "black" {}
        [NoScaleOffset] _NotchBottomInside ("아랫홈 테 번짐 위", 2D) = "black" {}
        [NoScaleOffset] _NotchBottomLip ("아랫홈 심", 2D) = "black" {}
        [NoScaleOffset] _EdgeCore ("바깥 심", 2D) = "black" {}
        [NoScaleOffset] _NotchTop ("윗홈 바깥 심", 2D) = "black" {}
        [NoScaleOffset] _NotchBottom ("아랫홈 바깥 심", 2D) = "black" {}
        [NoScaleOffset] _Flow ("빛 흐름", 2D) = "black" {}
        [NoScaleOffset] _FlowChroma ("빛 흐름 채널 나머지", 2D) = "black" {}
        [NoScaleOffset] _FlowRoom ("상담실 빛 흐름 보정", 2D) = "black" {}
        [NoScaleOffset] _FlowRoomChroma ("상담실 빛 흐름 보정 채널 나머지", 2D) = "black" {}
        [NoScaleOffset] _EdgeGlow ("바깥 번짐", 2D) = "black" {}
        [NoScaleOffset] _EdgeGlowChroma ("바깥 번짐 채널 나머지", 2D) = "black" {}
        [NoScaleOffset] _EdgeGlowRoom ("상담실 바깥 번짐 보정", 2D) = "black" {}
        [NoScaleOffset] _EdgeGlowRoomChroma ("상담실 바깥 번짐 보정 채널 나머지", 2D) = "black" {}
        [NoScaleOffset] _CloudTile ("칸 빛 결 타일", 2D) = "black" {}
        [NoScaleOffset] _GridTile ("점 격자 타일", 2D) = "black" {}
        [NoScaleOffset] _ScanClear ("가로 결 보호", 2D) = "black" {}
        [NoScaleOffset] _DotClear ("점 결 보호", 2D) = "black" {}
        [NoScaleOffset] _CellScanMix ("칸 가로 결 구분", 2D) = "black" {}
        _RoomTone ("상담실 1배 톤 보정", Range(0, 1)) = 1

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

            Texture2D _GlassMap, _GlassBevel, _GlassBefore, _GlassInside, _GlassLip;
            Texture2D _ProfileMap, _ProfileBevel, _ProfileBefore, _ProfileInside, _ProfileLip;
            Texture2D _RecordMap, _RecordBevel, _RecordBefore, _RecordInside, _RecordLip;
            Texture2D _NotchTopBefore, _NotchTopInside, _NotchTopLip;
            Texture2D _NotchBottomBefore, _NotchBottomInside, _NotchBottomLip;
            Texture2D _EdgeCore, _NotchTop, _NotchBottom;
            Texture2D _Flow, _FlowChroma, _FlowRoom, _FlowRoomChroma;
            Texture2D _EdgeGlow, _EdgeGlowChroma, _EdgeGlowRoom, _EdgeGlowRoomChroma;
            Texture2D _CloudTile, _GridTile, _ScanClear, _DotClear, _CellScanMix;
            float _RoomTone;

            // 1배 화면에서의 창과 두 칸 (화면 px)
            static const float4 GLASS = float4(552, 96, 1244, 704);
            static const float4 PROFILE = float4(576, 120, 1196, 332);
            static const float4 RECORD = float4(576, 468, 1196, 308);
            static const float PAD = 20;
            static const float2 NOTCH_SIZE = float2(52, 39);

            // 창 크기에 맞춰 칸의 네 변을 창 비율로 옮긴다. 판 안 자리로 돌려준다.
            float4 CellRect(float4 cell, float2 win)
            {
                float l = round(PAD + (cell.x - GLASS.x) * win.x / GLASS.z);
                float t = round(PAD + (cell.y - GLASS.y) * win.y / GLASS.w);
                float r = round(PAD + (cell.x + cell.z - GLASS.x) * win.x / GLASS.z);
                float b = round(PAD + (cell.y + cell.w - GLASS.y) * win.y / GLASS.w);
                return float4(l, t, r - l, b - t);
            }

            // 판 안 자리를 칸의 1배 화면 자리로 바꾼다. 광학 식의 X, Y는 이 자리를 쓴다.
            float2 Design(float2 local, float4 target, float4 reference)
            {
                return reference.xy + (local - target.xy) * reference.zw / target.zw;
            }

            float WindowFlow(float2 p)
            {
                float2 c = float2(1540, 800);
                float2 r = float2(600, 400);
                float floorValue = exp(-0.5 * (HoloSq((GLASS.x - c.x) / r.x) + HoloSq((GLASS.y - c.y) / r.y)));
                float oval = exp(-0.5 * (HoloSq((p.x - c.x) / r.x) + HoloSq((p.y - c.y) / r.y)));
                return -0.08 + 0.20 * saturate((oval - floorValue) / (1 - floorValue));
            }

            float SurfaceMask(int kind, float2 p)
            {
                float busy = 0;
                if (kind == 1)
                {
                    busy = max(
                        HoloEase(p.x, 576, 595) * (1 - HoloEase(p.x, 852, 875)) * HoloEase(p.y, 121, 139) * (1 - HoloEase(p.y, 449, 452)),
                        HoloEase(p.x, 882, 903) * (1 - HoloEase(p.x, 1420, 1443)) * HoloEase(p.y, 150, 173) * (1 - HoloEase(p.y, 385, 409)));
                }
                else if (kind == 2)
                {
                    busy = max(
                        HoloEase(p.x, 607, 636) * (1 - HoloEase(p.x, 1688, 1708)) * HoloEase(p.y, 516, 544) * (1 - HoloEase(p.y, 748, 763)),
                        HoloEase(p.x, 602, 629) * (1 - HoloEase(p.x, 743, 777)) * HoloEase(p.y, 479, 498) * (1 - HoloEase(p.y, 527, 549)));
                }
                return 1 - busy;
            }

            // 칸 빛 결 타일을 (552,96) 기준 1280px 반복으로 읽는다.
            float Cloud(float2 p)
            {
                return HoloTile(_CloudTile, round(p) - float2(552, 96), float2(1280, 1280)).r;
            }

            // 흐린 방 밝기. 위 칸 오른쪽은 가로로, 기록 칸 아래는 세로로 한 번 더 흐린 값으로 바꾼다.
            // 표본 배열은 칸과 둘레 여유이고, 배열 밖은 경계에서 접어 읽는다.
            float Ambient(int kind, float2 local, float2 roomUV, float4 area, float2 p)
            {
                float a = HoloAmbient(roomUV);
                if (kind == 1)
                {
                    float soft = HoloEase(p.x, 1385, 1440) * (1 - HoloEase(p.x, 1700, 1760));
                    if (soft > 0)
                    {
                        float column = floor(local.x) - area.x;
                        float sum = 0;
                        float weights = 0;
                        [loop] for (int k = -48; k <= 48; k++)
                        {
                            float index = HoloReflect(column + k, area.z);
                            float w = exp(-0.5 * k * k / 144.0);
                            sum += w * HoloAmbient(HoloRoomUVAt(float2(area.x + index + 0.5, local.y), local, roomUV));
                            weights += w;
                        }
                        a = a * (1 - 0.93 * soft) + sum / weights * 0.93 * soft;
                    }
                }
                else if (kind == 2)
                {
                    float grain = HoloEase(p.y, 691, 744);
                    if (grain > 0)
                    {
                        float row = floor(local.y) - area.y;
                        float sampleRow = min(row, max(0, row - round(24 * grain)));
                        float sum = 0;
                        float weights = 0;
                        [loop] for (int k = -28; k <= 28; k++)
                        {
                            float index = HoloReflect(sampleRow + k, area.w);
                            float w = exp(-0.5 * k * k / 49.0);
                            sum += w * HoloAmbient(HoloRoomUVAt(float2(local.x, area.y + index + 0.5), local, roomUV));
                            weights += w;
                        }
                        a = a * (1 - grain) + sum / weights * grain;
                    }
                }
                return a;
            }

            // 면의 선형 색. kind 0 유리, 1 위 칸, 2 기록 칸.
            float3 Face(int kind, float amb, float grade, float interior, float2 p)
            {
                float gvalue = min(0.314 + 0.324 * amb + 0.075 * grade + 0.015 * interior, 0.559);
                float gsat = clamp(0.80 - 0.343 * amb, 0.47, 0.80);
                float change = WindowFlow(p);
                float3 glass = HoloL(HoloTone(saturate(gvalue * (1 + change)), gsat));
                if (kind == 0) return glass;

                float raw = 0.225 + 0.155 * amb + 0.053 * grade;
                if (kind == 2)
                {
                    float important = (1 - HoloEase(p.x, 729, 950)) * (1 - HoloEase(p.y, 539, 567));
                    raw -= 0.061 * important;
                    raw -= 0.068 * amb * important;
                }
                else
                {
                    raw -= 0.045 * exp(-HoloSq((p.x - 1100) / 454) - HoloSq((p.y - 189) / 85));
                }
                float sat = clamp(0.985 - 0.262 * amb, 0.745, 0.985);
                float v = raw - 0.88 * max(raw - 0.327, 0) * HoloEase(amb, 0.57, 0.80);
                float spare = SurfaceMask(kind, p);
                float cloud = Cloud(p);
                float lightInside = interior;
                if (kind == 2)
                {
                    float heading = HoloEase(p.x, 606, 636) * (1 - HoloEase(p.x, 749, 806)) * HoloEase(p.y, 482, 498) * (1 - HoloEase(p.y, 540, 557));
                    change -= heading * 0.045;
                    float concentration = HoloEase(p.x, 609, 659) * (1 - HoloEase(p.x, 1664, 1734)) * HoloEase(p.y, 733, 756);
                    lightInside = interior * (1 - 0.76 * concentration);
                }
                v *= 1 + change;
                v *= 1 + spare * (0.09 * lightInside + 0.05 * cloud);
                float3 rgb = HoloTone(saturate(v), sat);
                rgb.b += v * sat * 0.024 * HoloEase(amb, 0.4, 0.78);
                float fade = kind == 1 ? HoloEase(p.x, 1440, 1700) : 0;
                return HoloL(rgb) * (1 - fade) + glass * fade;
            }

            // 홈 낱장이 덮는 곳이면 원래 낱장 값을 홈 낱장 값으로 바꾼다.
            void NotchSwap(float2 q, float2 win, Texture2D top, Texture2D bottom, inout float4 value)
            {
                bool inTop;
                bool inBottom;
                float2 uvTop = HoloPatchUV(q, float2(round(150 * win.x / GLASS.z) - 6, 1), NOTCH_SIZE, inTop);
                float2 uvBottom = HoloPatchUV(q, float2(round(988 * win.x / GLASS.z) - 6, win.y), NOTCH_SIZE, inBottom);
                if (inTop) value = HoloTap(top, uvTop);
                if (inBottom) value = HoloTap(bottom, uvBottom);
            }

            // 한 영역(유리나 칸)의 테 번짐 아래 → 면 → 테 번짐 위 → 심을 얹는다.
            void Region(int kind, float4 target, float4 reference, float border, float2 source, float2 win,
                Texture2D bodyMap, Texture2D bevelMap, Texture2D beforeMap, Texture2D insideMap, Texture2D lipMap,
                float2 local, float2 roomUV, inout float3 c, inout float cover)
            {
                float4 area = float4(target.xy - PAD, target.zw + 2 * PAD);
                float2 q = local - area.xy;
                if (any(q < 0) || any(q >= area.zw)) return;
                float2 uv = HoloNineUV(q, area.zw, source, border);
                float4 body = HoloTap(bodyMap, uv);
                float4 bevel = HoloTap(bevelMap, uv);
                float4 before = HoloTap(beforeMap, uv);
                float4 inside = HoloTap(insideMap, uv);
                float4 lip = HoloTap(lipMap, uv);
                if (kind == 0)
                {
                    NotchSwap(q, win, _NotchTopBefore, _NotchBottomBefore, before);
                    NotchSwap(q, win, _NotchTopInside, _NotchBottomInside, inside);
                    NotchSwap(q, win, _NotchTopLip, _NotchBottomLip, lip);
                }
                // 설계 식의 X, Y는 픽셀 번호(왼쪽 위 모서리)로 센다.
                float2 p = Design(local - 0.5, target, reference);

                c = HoloGammaOver(c, HoloHue(before.r), before.a, cover);
                float amb = Ambient(kind, local, roomUV, area, p);
                float3 face = Face(kind, amb, body.r - 0.5, bevel.r, p);
                c = face * body.a + c * (1 - body.a);
                cover = max(cover, body.a);
                c = HoloGammaOver(c, HoloHue(inside.r), inside.a, cover);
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

                Region(0, glassRect, GLASS, 62, float2(1284, 744), win,
                    _GlassMap, _GlassBevel, _GlassBefore, _GlassInside, _GlassLip, local, roomUV, c, cover);
                Region(1, CellRect(PROFILE, win), PROFILE, 43, float2(1236, 372), win,
                    _ProfileMap, _ProfileBevel, _ProfileBefore, _ProfileInside, _ProfileLip, local, roomUV, c, cover);
                Region(2, CellRect(RECORD, win), RECORD, 43, float2(1236, 348), win,
                    _RecordMap, _RecordBevel, _RecordBefore, _RecordInside, _RecordLip, local, roomUV, c, cover);

                // 빛 흐름은 창 안을 늘여 덮고, 상담실 보정을 더한 뒤 한 번 클램프한다.
                float2 qWin = local - PAD;
                bool inWindow = all(qWin >= 0) && all(qWin < win);
                if (inWindow)
                {
                    float2 uv = HoloStretchUV(qWin, win);
                    float4 flow = HoloTap(_Flow, uv);
                    float4 flowRoom = HoloTap(_FlowRoom, uv);
                    float3 delta = HoloSigned(flow, HoloTap(_FlowChroma, uv)) + _RoomTone * HoloSigned(flowRoom, HoloTap(_FlowRoomChroma, uv));
                    c = HoloAddSigned(c, delta);
                    cover = max(cover, max(flow.a, flowRoom.a * _RoomTone));
                }

                // 바깥 번짐은 판 전체를 62px 9-slice로 덮는다.
                {
                    float2 uv = HoloNineUV(local, i.size, float2(1284, 744), 62);
                    float4 glow = HoloTap(_EdgeGlow, uv);
                    float4 glowRoom = HoloTap(_EdgeGlowRoom, uv);
                    float3 delta = HoloSigned(glow, HoloTap(_EdgeGlowChroma, uv)) + _RoomTone * HoloSigned(glowRoom, HoloTap(_EdgeGlowRoomChroma, uv));
                    c = HoloAddSigned(c, delta);
                    cover = max(cover, max(glow.a, glowRoom.a * _RoomTone));
                }

                // 점 결과 가로 결은 창 안에만 얹는다. 화면 자리는 창 왼쪽 위를 1배 화면의 창 자리에 맞춰 센다.
                if (inWindow)
                {
                    float2 uv = HoloStretchUV(qWin, win);
                    // 점 결과 가로 결은 화면 px 반복이라 창 크기가 바뀌어도 간격을 늘이지 않는다.
                    float2 p = GLASS.xy + floor(local - PAD);
                    float3 signal = HoloS(c) * 255;
                    float dots = HoloTile(_GridTile, p, float2(100, 100)).r;
                    signal = HoloLift(signal, 1.50 * dots * HoloTap(_DotClear, uv).r);
                    if (fmod(p.y, 4) == 0)
                    {
                        float strength = HoloTap(_CellScanMix, uv).r > 0.5 ? 5 : 12;
                        signal = HoloLift(signal, -strength * HoloTap(_ScanClear, uv).r);
                    }
                    c = HoloL(signal / 255);
                }

                // 바깥 심은 선형 알파로 그대로 얹는다. 홈 자리는 홈 낱장으로 바꾼다.
                {
                    float4 core = HoloTap(_EdgeCore, HoloNineUV(local, i.size, float2(1284, 744), 62));
                    NotchSwap(local, win, _NotchTop, _NotchBottom, core);
                    if (core.a > 0)
                    {
                        c = c * (1 - core.a) + HoloL(core.r * HOLO_BRIGHT / 255) * core.a;
                        cover = max(cover, core.a);
                    }
                }

                return HoloOutput(c, room, cover, i);
            }
            ENDCG
        }
    }
}
