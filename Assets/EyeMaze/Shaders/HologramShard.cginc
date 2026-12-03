// 홀로그램 창이 세로로 긴 조각으로 맺히고 흩어지는 계산.
// 메시 효과(HologramShardMesh)가 정점마다 조각 자리를 넣고(uv1: 열, 줄, 창 번호, 표시 2), 연출 조절 부품(HologramShards)이 창마다 시간과 단계 값을 전역으로 넘긴다.
#ifndef EYEMAZE_HOLOGRAM_SHARD_INCLUDED
#define EYEMAZE_HOLOGRAM_SHARD_INCLUDED

// 창마다 x 시작부터 지난 시간 (초, 기다리는 동안은 음수), y 움직임, z 줄 수, w 1이면 두 창 사이 움직임을 도중에 되돌리는 중
// 움직임: 1 올라와 맺힘, 2 1을 시간 거꾸로 돌린 내려가 사라짐, 3과 6 출입구로 날아 들어가 비워짐, 4와 5 출입구에서 나와 채워짐
float4 _HoloShardState0;
float4 _HoloShardState1;
// 창마다 x, y 창 뿌리 자리를 캔버스 자리로 바꾸는 배율, z, w 이동 (캔버스 px)
float4 _HoloShardSpace0;
float4 _HoloShardSpace1;
// 창마다 xy 조각 격자의 왼쪽 아래 (창 뿌리 자리)
float4 _HoloShardOrigin0;
float4 _HoloShardOrigin1;
// 창마다 xy 이 창이 차지하는 사각형의 왼쪽 아래, zw 크기 (캔버스 px)
float4 _HoloShardFrom0;
float4 _HoloShardFrom1;
// 창마다 xy 상대 창이 차지하는 사각형의 왼쪽 아래, zw 크기 (캔버스 px)
float4 _HoloShardTo0;
float4 _HoloShardTo1;
// 창마다 xy 출입구(번짐 여백을 뺀 작은 창 뿌리 칸의 왼쪽 위 모서리) (캔버스 px)
float4 _HoloShardDoor0;
float4 _HoloShardDoor1;
// 창마다 x 조각 폭, y 조각 높이, z 움직이는 거리 최소, w 최대 (캔버스 px)
float4 _HoloShardSize0;
float4 _HoloShardSize1;
// 창마다 x 조각 하나의 시간, y 훑는 시간, z 열마다 어긋남 최대, w 조각마다 어긋남 최대 (초)
// 맺힘은 아래 줄에서 위 줄까지 훑는다. 두 창 사이를 오갈 때는 x가 제자리에서 출입구까지, w가 출입구에서 제자리까지 나는 시간이고 z는 조각마다 어긋남이다.
float4 _HoloShardTiming0;
float4 _HoloShardTiming1;

// 정수 자리를 0~1 사이의 고르게 흩어진 값으로 바꾼다.
float HoloShardHash(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

// 조각 자리(shard)에 맞춰 정점을 옮기고 조각의 투명도를 돌려준다. 조각 자리가 없는 정점은 그대로 둔다.
void HoloShardMove(float4 shard, inout float4 vertex, out half alpha)
{
    alpha = 1;
    // 표시가 2인 정점만 조각이다. 값이 없는 정점의 기본값 0이나 1은 그대로 둔다.
    if (abs(shard.w - 2) > 0.5) return;

    bool big = shard.z > 0.5;
    float4 state = big ? _HoloShardState1 : _HoloShardState0;
    float4 size = big ? _HoloShardSize1 : _HoloShardSize0;
    float4 timing = big ? _HoloShardTiming1 : _HoloShardTiming0;
    float column = shard.x;
    float row = shard.y;

    float total = timing.y + timing.z + timing.w + timing.x;
    float t = state.x;
    float kind = state.y;

    if (kind < 2.5)
    {
        // 내려가 사라짐은 올라와 맺힘을 시간 거꾸로 돌린 것이다.
        if (kind > 1.5) t = total - t;
        // 아래 줄이 먼저 오고, 열과 조각마다 시작이 조금씩 어긋난다.
        float rowT = saturate(row / max(state.z - 1, 1));
        float riseStart = rowT * timing.y + HoloShardHash(float2(column, 7)) * timing.z + HoloShardHash(float2(column, row)) * timing.w;
        float riseU = saturate((t - riseStart) / max(timing.x, 0.0001));
        float riseEased = 1 - (1 - riseU) * (1 - riseU) * (1 - riseU);
        float distance = lerp(size.z, size.w, HoloShardHash(float2(row, column) + 19));
        vertex.y -= distance * (1 - riseEased);
        alpha = saturate(riseU * 2);
        return;
    }

    // 조각 가운데를 캔버스 자리로 구한다.
    float4 space = big ? _HoloShardSpace1 : _HoloShardSpace0;
    float4 origin = big ? _HoloShardOrigin1 : _HoloShardOrigin0;
    float4 from = big ? _HoloShardFrom1 : _HoloShardFrom0;
    float2 center = (origin.xy + (float2(column, row) + 0.5) * size.xy) * space.xy + space.zw;

    // 작은 창의 왼쪽 위 모서리 한 점이 두 창 사이의 출입구다. 조각은 제자리와 출입구 사이만 날고, 크기는 두 창이 같아 그대로다.
    float2 door = (big ? _HoloShardDoor1 : _HoloShardDoor0).xy;
    // 차례는 기준점에서 먼 정도(0~1)다. 기준점은 출입구이고, 펼칠 때 채워지는 큰 창만 큰 창 왼쪽 위 모서리부터 찬다.
    // 펼칠 때 작은 창과 접을 때 큰 창은 출입구 자리부터 빠진다.
    float2 corner = abs(kind - 5) < 0.5 ? from.xy + float2(0, from.w) : door;
    float farthest = max(max(length(from.xy - corner), length(from.xy + float2(0, from.w) - corner)),
                         max(length(from.xy + float2(from.z, 0) - corner), length(from.xy + from.zw - corner)));
    float order = saturate(length(center - corner) / max(farthest, 0.0001));
    // 접을 때 채워지는 작은 창은 출입구에서 먼 오른쪽 아래부터 찬다.
    if (abs(kind - 4) < 0.5) order = 1 - order;
    float jitter = HoloShardHash(float2(column, row) + 31) * timing.z;
    // 도중에 되돌릴 때는 지금 움직임을 시간 거꾸로 돌린다.
    if (state.w > 0.5) t = total - t;

    // 3은 펼칠 때 작은 창, 6은 접을 때 큰 창이 비워진다. 4는 접을 때 작은 창, 5는 펼칠 때 큰 창이 채워진다.
    if (abs(kind - 3) < 0.5 || abs(kind - 6) < 0.5)
    {
        // 비워지는 창은 정한 차례대로 출입구로 날아 들어간다. 출입구에 가까워질수록 빨라지고 닿으며 사라진다.
        float leave = saturate((t - (order * timing.y + jitter)) / max(timing.x, 0.0001));
        vertex.xy += (door - center) * (leave * leave * leave);
        alpha = 1 - smoothstep(0.8, 1, leave);
        return;
    }
    // 채워지는 창은 출입구를 지난 조각이 곧장 제자리에 멈춰 왼쪽 위 모서리부터 찬다. 출입구에서 빠르게 나와 제자리에서 느려진다.
    // 첫 조각은 비워지는 창의 첫 조각이 출입구에 닿을 때 나온다.
    float arrive = saturate((t - (timing.x + order * timing.y + jitter)) / max(timing.w, 0.0001));
    float eased = 1 - (1 - arrive) * (1 - arrive) * (1 - arrive);
    vertex.xy += (door - center) * (1 - eased);
    alpha = smoothstep(0, 0.2, arrive);
}

#endif
