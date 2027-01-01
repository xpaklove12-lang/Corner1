#ifndef IRIS_DIGITS_INCLUDED
#define IRIS_DIGITS_INCLUDED

// 눈을 덮는 숫자와 그 아래에서 드러나는 퍼즐이 같은 칸을 쓰도록 칸 계산을 한곳에 둔다.
// x는 연출 중인지, y는 숫자가 번진 거리, z는 숫자가 걷힌 거리, w는 흐른 초다.
float4 _Turn;
// 렌즈 지름을 나누는 점의 수
float _TurnDots;

float digitNoise(float2 p)
{
    return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
}

// 화면 자리 screen과 렌즈 좌표 lens(-1~1)로 이 픽셀이 속한 점을 구한다. 점 하나는 화면의 정수 픽셀로 맞춘다.
float2 digitDot(float2 screen, float2 lens)
{
    float2 perPixel = float2(ddx(lens.x), ddy(lens.y));
    float size = max(1, round(2 / (_TurnDots * max(1e-6, abs(perPixel.x)))));
    // 픽셀 가운데의 오차로 기준점이 흔들리지 않게 살짝 밀어서 내림한다.
    float2 center = floor(screen - lens / perPixel + .25);
    return floor((screen - center) * sign(perPixel) / size) + round(_TurnDots * .5);
}

// 가로 4, 세로 6인 칸 cell의 가운데를 렌즈 좌표로 바꾼다.
float2 digitPlace(float2 cell)
{
    return ((cell + .5) * float2(4, 6)) / (_TurnDots * .5) - 1;
}

// 거리 reach까지 번졌을 때 칸 cell을 지난 정도를 구한다. 양수면 이미 지났다.
float digitFront(float2 cell, float reach)
{
    return reach - length(digitPlace(cell)) - .13 * digitNoise(cell);
}

// 칸 안의 점 at에 3x5 글자 0이나 1이 칠해지는지 구한다. at은 왼쪽 아래가 0이다.
float digitStroke(float2 at, float one)
{
    float row = 5 - at.y;
    if (at.x > 2.5 || row > 4.5) return 0;
    float middle = step(abs(at.x - 1), .5);
    float foot = step(3.5, row);
    float zero = max(1 - middle, max(foot, step(row, .5)));
    float stroke = max(middle, max(foot, step(at.x, .5) * step(abs(row - 1), .5)));
    return one > .5 ? stroke : zero;
}

#endif
