// 홀로그램 광학 판(큰 창, 작은 창)이 함께 쓰는 계산.
// 방 사본 부품(HologramRoomSample)이 방의 선명한 사본과 흐린 방 밝기 지도, 캔버스 자리를 화면 비율로 바꾸는 값을 전역으로 넘긴다.
// 판 메시 효과(HologramOpticsMesh)가 정점의 uv0.zw에 판 크기를 싣는다.
#ifndef EYEMAZE_HOLOGRAM_OPTICS_INCLUDED
#define EYEMAZE_HOLOGRAM_OPTICS_INCLUDED

#include "UnityCG.cginc"
#include "UnityUI.cginc"
#include "HologramShard.cginc"

// 방의 선명한 사본 (선형 색)
Texture2D _HoloRoomTex;
// 흐린 방의 sRGB 세 채널 평균
Texture2D _HoloRoomA;
// xy 캔버스 1단위가 화면 비율로 얼마인지, zw 캔버스 원점의 화면 비율 자리
float4 _HoloCanvasToUV;

SamplerState sampler_linear_clamp;
SamplerState sampler_point_repeat;

fixed4 _Color;
float4 _ClipRect;

// 그림 도구의 청록 두 색 (sRGB 0~255)
static const float3 HOLO_LIGHT = float3(95, 216, 204);
static const float3 HOLO_BRIGHT = float3(191, 255, 247);

struct HoloAppData
{
    float4 vertex : POSITION;
    float4 color : COLOR;
    float4 texcoord : TEXCOORD0;
    float4 shard : TEXCOORD1;
};

struct HoloV2F
{
    float4 vertex : SV_POSITION;
    fixed4 color : COLOR;
    // 판 왼쪽 위가 원점이고 아래로 커지는 판 안 자리 (캔버스 px)
    float2 local : TEXCOORD0;
    // 움직이기 전 자리의 화면 비율 자리
    float2 roomUV : TEXCOORD1;
    float4 worldPosition : TEXCOORD2;
    // 판 크기 (캔버스 px)
    nointerpolation float2 size : TEXCOORD3;
};

// 조각 연출로 정점을 옮기되, 판 안 자리와 방 표본 자리는 움직이기 전 정점으로 계산한다.
HoloV2F HoloVert(HoloAppData v)
{
    HoloV2F o;
    float4 moved = v.vertex;
    half shardAlpha;
    HoloShardMove(v.shard, moved, shardAlpha);
    o.worldPosition = v.vertex;
    o.vertex = UnityObjectToClipPos(moved);
    o.size = v.texcoord.zw;
    o.local = float2(v.texcoord.x, 1 - v.texcoord.y) * v.texcoord.zw;
    o.roomUV = v.vertex.xy * _HoloCanvasToUV.xy + _HoloCanvasToUV.zw;
    o.color = v.color * _Color;
    o.color.a *= shardAlpha;
    return o;
}

float HoloL1(float v)
{
    return v <= 0.04045 ? v / 12.92 : pow((v + 0.055) / 1.055, 2.4);
}

float HoloS1(float v)
{
    v = saturate(v);
    return v <= 0.0031308 ? 12.92 * v : 1.055 * pow(v, 1 / 2.4) - 0.055;
}

float3 HoloL(float3 c)
{
    return float3(HoloL1(c.r), HoloL1(c.g), HoloL1(c.b));
}

float3 HoloS(float3 c)
{
    return float3(HoloS1(c.r), HoloS1(c.g), HoloS1(c.b));
}

float HoloEase(float x, float a, float b)
{
    return smoothstep(a, b, x);
}

float3 HoloTone(float v, float s)
{
    return float3(v * (1 - s), v, v * (1 - 0.10 * s));
}

float HoloSq(float v)
{
    return v * v;
}

// 9-slice 한 축. 출력 칸 안 자리 q를 원본 자리로 바꾼다. 모서리는 원본 픽셀 그대로, 가운데만 늘인다.
float HoloNineAxis(float q, float dst, float src, float border)
{
    if (q < border) return q;
    if (q > dst - border) return src - (dst - q);
    return border + (q - border) * (src - 2 * border) / (dst - 2 * border);
}

// 출력 칸 안 자리(왼쪽 위 원점)를 원본 낱장의 텍스처 자리로 바꾼다.
float2 HoloNineUV(float2 q, float2 dst, float2 src, float border)
{
    float2 s = float2(HoloNineAxis(q.x, dst.x, src.x, border), HoloNineAxis(q.y, dst.y, src.y, border));
    return float2(s.x / src.x, 1 - s.y / src.y);
}

// 늘이기만 하는 낱장의 텍스처 자리.
float2 HoloStretchUV(float2 q, float2 dst)
{
    return float2(q.x / dst.x, 1 - q.y / dst.y);
}

// 고정 크기 낱장 안의 텍스처 자리. 범위 밖이면 inside가 false다.
float2 HoloPatchUV(float2 q, float2 origin, float2 size, out bool inside)
{
    float2 p = q - origin;
    inside = all(p >= 0) && all(p < size);
    return float2(p.x / size.x, 1 - p.y / size.y);
}

float4 HoloTap(Texture2D t, float2 uv)
{
    return t.SampleLevel(sampler_linear_clamp, uv, 0);
}

// 화면 px 자리의 반복 타일을 픽셀 그대로 읽는다.
float4 HoloTile(Texture2D t, float2 pixel, float2 tileSize)
{
    float2 p = fmod(fmod(floor(pixel), tileSize) + tileSize, tileSize) + 0.5;
    return t.SampleLevel(sampler_point_repeat, float2(p.x / tileSize.x, 1 - p.y / tileSize.y), 0);
}

// 판 안 자리를 다른 판 안 자리로 옮긴 만큼 방 표본 자리도 옮긴다. 판 안 자리는 아래로 커지고 화면 비율은 위로 커진다.
float2 HoloRoomUVAt(float2 target, float2 local, float2 roomUV)
{
    return roomUV + (target - local) * float2(1, -1) * _HoloCanvasToUV.xy;
}

float HoloAmbient(float2 roomUV)
{
    return _HoloRoomA.SampleLevel(sampler_linear_clamp, roomUV, 0).r;
}

// 판 바깥 쪽 인덱스를 경계에서 접어 돌려 배열 안으로 넣는다 (반사 경계).
float HoloReflect(float i, float n)
{
    i = i < 0 ? -i - 1 : i;
    return i >= n ? 2 * n - i - 1 : i;
}

// sRGB 색 col을 알파 a로 그림 도구(감마 섞기)와 같은 밝기가 되게 선형 색 위에 얹는다. 얹은 실제 알파를 cover에 모은다.
float3 HoloGammaOver(float3 dst, float3 col, float a, inout float cover)
{
    float p = max(col.r, max(col.g, col.b));
    float eff = a;
    if (p > 0.0001 && a < 0.999) eff = HoloL1(a * p) / HoloL1(p);
    cover = max(cover, eff);
    return HoloL(col) * eff + dst * (1 - eff);
}

// 회색 값을 두 청록 사이 색으로 바꾼다. 그림 도구처럼 0~255 정수로 맞춘다.
float3 HoloHue(float g)
{
    return round(lerp(HOLO_LIGHT, HOLO_BRIGHT, g)) / 255;
}

// 회색 바이트에서 128을 뺀 공통 증감과 채널별 나머지를 합쳐 적용 범위 알파를 곱한다 (0~255 단위).
float3 HoloSigned(float4 gray, float4 chroma)
{
    return (gray.r * 255 - 128 + chroma.rgb * 255 - 128) * gray.a;
}

// 부호 있는 증감을 sRGB 0~255에 더하고 선형으로 돌린다.
float3 HoloAddSigned(float3 lin, float3 delta)
{
    return HoloL(saturate((HoloS(lin) * 255 + delta) / 255));
}

// 0~255 sRGB 색을 밝힐 때는 청록 쪽으로, 어둡게 할 때는 채널 비율을 지키며 바꾼다.
float3 HoloLift(float3 base, float delta)
{
    float3 steer = delta >= 0 ? float3(0.33, 1.39, 1.28) : base / max((base.r + base.g + base.b) / 3, 1);
    return clamp(base + delta * steer, 0, 255);
}

// 1배 화면이면 판 안 자리를 픽셀 가운데로 맞춰 낱장을 흐리지 않고 읽는다. 방 표본 자리도 같은 만큼 옮긴다.
void HoloSnap(inout float2 local, inout float2 roomUV)
{
    float2 fw = fwidth(local);
    if (abs(fw.x - 1) < 0.02 && abs(fw.y - 1) < 0.02)
    {
        float2 snapped = floor(local) + 0.5;
        roomUV = HoloRoomUVAt(snapped, local, roomUV);
        local = snapped;
    }
}

// 계산한 색을 내보낸다. 낱장이 하나라도 닿은 곳만 불투명하게 그리고, 정점 색(버튼 눌림, 묶음 투명도, 조각 투명도)을 곱한다.
// 판 전체 투명도(대화 중 흐림, 조각 연출)는 그림 도구처럼 sRGB 값끼리 섞은 색이 나오게 한다.
// 리니어로 섞으면 밝은 방 위에서 판이 밝게 뜨므로, 방 사본 위에서 그 색이 되는 알파와 색을 구해 내보낸다.
fixed4 HoloOutput(float3 c, float3 room, float cover, HoloV2F i)
{
    float3 lit = c * i.color.rgb;
    float a = i.color.a;
    float3 target = HoloL(lerp(HoloS(room), HoloS(lit), a));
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

#endif
