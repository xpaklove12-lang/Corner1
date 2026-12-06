#ifndef ENVIRONMENT_PARTS_INCLUDED
#define ENVIRONMENT_PARTS_INCLUDED

// 이름에 point와 repeat이 들어간 인라인 샘플러는 Point 필터와 Repeat 랩으로 동작한다.
SamplerState ep_point_repeat_sampler;

/// <summary>
/// UV를 도트 칸의 중심으로 고정한다.
/// uv와 pixelCount를 사용하며, 고정된 UV를 반환한다.
/// </summary>
float2 EP_PixelateUV(float2 uv, float2 pixelCount)
{
    float2 count = max(pixelCount, 1.0);
    return (floor(uv * count) + 0.5) / count;
}

/// <summary>
/// 키워드에 맞는 샘플러로 텍스처를 읽는다.
/// tex, uv, 밉 선택용 미분값 ddxUV, ddyUV를 사용하며, 샘플 색을 반환한다.
/// </summary>
float4 EP_Sample(UnityTexture2D tex, float2 uv, float2 ddxUV, float2 ddyUV)
{
    // 도트화된 UV는 칸 경계에서 미분이 튀므로, 원래 UV의 미분으로 밉을 고른다.
#if defined(_POINT_SAMPLING)
    return SAMPLE_TEXTURE2D_GRAD(tex.tex, ep_point_repeat_sampler, uv, ddxUV, ddyUV);
#else
    return SAMPLE_TEXTURE2D_GRAD(tex.tex, tex.samplerstate, uv, ddxUV, ddyUV);
#endif
}

/// <summary>
/// 환경 머티리얼의 기본 색, 노멀, 발광을 계산한다.
/// 텍스처, 색, 색 보정 값, PixelCount, UV를 사용하며, OutBaseColor, OutNormal, OutEmission을 출력한다.
/// </summary>
void EnvironmentParts_float(
    UnityTexture2D BaseMap, float4 BaseColor,
    UnityTexture2D NormalMap, float NormalStrength,
    UnityTexture2D EmissionMap, float4 EmissionColor,
    float4 GlobalTint, float Saturation, float Brightness,
    float2 PixelCount, float2 UV,
    out float3 OutBaseColor, out float3 OutNormal, out float3 OutEmission)
{
    float2 ddxUV = ddx(UV);
    float2 ddyUV = ddy(UV);
    float2 uv = UV;
#if defined(_PIXELATE)
    uv = EP_PixelateUV(UV, PixelCount);
#endif

    float3 color = EP_Sample(BaseMap, uv, ddxUV, ddyUV).rgb * BaseColor.rgb * GlobalTint.rgb;

    // 채도는 선형 공간 휘도와의 보간으로 조절한다.
    float luma = dot(color, float3(0.2126, 0.7152, 0.0722));
    OutBaseColor = max(lerp(luma.xxx, color, Saturation) * Brightness, 0.0);

    OutNormal = UnpackNormalScale(EP_Sample(NormalMap, uv, ddxUV, ddyUV), NormalStrength);
    OutEmission = EP_Sample(EmissionMap, uv, ddxUV, ddyUV).rgb * EmissionColor.rgb;
}

/// <summary>
/// Half 정밀도 그래프에서 호출될 때 float 버전으로 계산을 넘긴다.
/// 입력과 출력은 EnvironmentParts_float와 같다.
/// </summary>
void EnvironmentParts_half(
    UnityTexture2D BaseMap, half4 BaseColor,
    UnityTexture2D NormalMap, half NormalStrength,
    UnityTexture2D EmissionMap, half4 EmissionColor,
    half4 GlobalTint, half Saturation, half Brightness,
    half2 PixelCount, half2 UV,
    out half3 OutBaseColor, out half3 OutNormal, out half3 OutEmission)
{
    float3 baseColor;
    float3 normal;
    float3 emission;
    EnvironmentParts_float(BaseMap, BaseColor, NormalMap, NormalStrength, EmissionMap, EmissionColor,
        GlobalTint, Saturation, Brightness, PixelCount, UV, baseColor, normal, emission);
    OutBaseColor = baseColor;
    OutNormal = normal;
    OutEmission = emission;
}

#endif
