#ifndef EYEMAZE_FX_MASK_COMMON
#define EYEMAZE_FX_MASK_COMMON

// 요소 대상 효과의 가림판. 고른 요소의 실루엣 텍스처나 UI 칸의 사각형으로 효과가 걸릴 곳을 정한다.
TEXTURE2D_X(_FxMaskTex);
// 사각형 가림판의 왼쪽 아래(xy)와 오른쪽 위(zw), 화면 비율
float4 _FxMaskRect;
// x: 0 가림 없음, 1 요소 안, 2 요소 밖 / y: 1이면 사각형 사용 / z: 사각형 가장자리 부드러움
float4 _FxMaskMode;

float FxMaskAt(float2 uv)
{
    if (_FxMaskMode.x < 0.5) return 1.0;
    float m;
    if (_FxMaskMode.y > 0.5)
    {
        float f = max(_FxMaskMode.z, 0.0001);
        float2 inside = smoothstep(_FxMaskRect.xy - f, _FxMaskRect.xy, uv) * (1.0 - smoothstep(_FxMaskRect.zw, _FxMaskRect.zw + f, uv));
        m = inside.x * inside.y;
    }
    else
    {
        m = SAMPLE_TEXTURE2D_X(_FxMaskTex, sampler_LinearClamp, uv).r;
    }
    return _FxMaskMode.x > 1.5 ? 1.0 - m : m;
}

#endif
