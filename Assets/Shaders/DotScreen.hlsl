// 그림을 고른 도트로 나누고, 밝기를 몇 단계의 회색으로 바꾸는 함수들.
// 도트는 화면이 아니라 그림에 붙어 있다. 그림이 커지거나 움직여도 도트의 밝기가 바뀌지 않아 깜빡이지 않는다.
#ifndef EYEMAZE_DOT_SCREEN_INCLUDED
#define EYEMAZE_DOT_SCREEN_INCLUDED

// 이 자리가 든 도트의 가운데에서 읽을 uv. 그림 가운데가 도트의 경계다.
float2 DotUV(float2 uv, float cells)
{
    return (floor((uv - 0.5) * cells) + 0.5) / cells + 0.5;
}

// 0~1의 값을 levels단계로 나눈다.
float DotLevel(float value, float levels)
{
    return floor(saturate(value) * levels + 0.5) / levels;
}

// 선형 색의 눈에 보이는 밝기
float DotLight(float3 color)
{
    return sqrt(saturate(max(color.r, max(color.g, color.b))));
}

// 눈에 보이는 밝기를 선형 밝기로 되돌린다.
float DotLinear(float light)
{
    return light * light;
}
#endif
