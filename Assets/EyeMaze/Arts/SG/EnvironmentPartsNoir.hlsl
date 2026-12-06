#ifndef ENVIRONMENT_PARTS_NOIR_INCLUDED
#define ENVIRONMENT_PARTS_NOIR_INCLUDED

#include "EnvironmentParts.hlsl"

/// <summary>
/// 선형 공간 색의 휘도를 구한다.
/// color를 사용하며, 휘도를 반환한다.
/// </summary>
float EPN_Luma(float3 color)
{
    return dot(color, float3(0.2126, 0.7152, 0.0722));
}

#if !defined(SHADERGRAPH_PREVIEW)
/// <summary>
/// 라이트 하나가 표면에 주는 빛 값을 구하고 그 라이트의 색을 colorSum에 더한다.
/// light와 normalWS를 사용하며, 각도, 감쇠, 그림자, 라이트 색 휘도를 곱한 값을 반환한다. 물체와 Rendering Layer가 겹치지 않는 라이트는 0을 반환한다.
/// </summary>
float EPN_LightTerm(Light light, float3 normalWS, inout float3 colorSum)
{
    // 특정 물체(예: 창밖 우주선)만 비추는 라이트가 방을 밝히지 않도록 Rendering Layer가 맞는 라이트만 더한다.
    if (!IsMatchingLightLayer(light.layerMask, GetMeshRenderingLayer())) return 0.0;
    float weight = saturate(dot(normalWS, light.direction)) * light.distanceAttenuation * light.shadowAttenuation;
    colorSum += weight * light.color;
    return weight * EPN_Luma(light.color);
}
#endif

/// <summary>
/// 메인 라이트, 추가 라이트, 라이트맵의 빛 값을 모두 더한다.
/// positionWS, normalWS, 화면 UV screenUV, 라이트맵 UV lightmapUV, bakedStrength를 사용하며, 합산한 빛 값을 반환하고 같은 가중치로 더한 색을 colorSum에 출력한다.
/// </summary>
float EPN_LightAmount(float3 positionWS, float3 normalWS, float2 screenUV, float2 lightmapUV, float bakedStrength, out float3 colorSum)
{
    colorSum = float3(0.0, 0.0, 0.0);
#if defined(SHADERGRAPH_PREVIEW)
    // 미리보기에는 라이트 정보가 없으므로 고정된 흰 방향광 하나로 계산한다.
    float previewLight = saturate(dot(normalWS, normalize(float3(0.5, 0.7, -0.5))));
    colorSum = previewLight.xxx;
    return previewLight;
#else
    half4 shadowMask = half4(1, 1, 1, 1);
#if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    float4 shadowCoord = float4(screenUV, 0, 1);
#else
    float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
#endif
    float amount = EPN_LightTerm(GetMainLight(shadowCoord, positionWS, shadowMask), normalWS, colorSum);

#if defined(_ADDITIONAL_LIGHTS)
    // LIGHT_LOOP_BEGIN은 Forward+에서 inputData의 화면 UV와 위치로 클러스터를 찾는다.
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = screenUV;
    uint pixelLightCount = GetAdditionalLightsCount();

#if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
        amount += EPN_LightTerm(GetAdditionalLight(lightIndex, positionWS, shadowMask), normalWS, colorSum);
    }
#endif

    LIGHT_LOOP_BEGIN(pixelLightCount)
        amount += EPN_LightTerm(GetAdditionalLight(lightIndex, positionWS, shadowMask), normalWS, colorSum);
    LIGHT_LOOP_END
#endif

#if defined(LIGHTMAP_ON)
    // 라이트맵에는 Baked 라이트만 들어가므로 실시간 라이트와 겹치지 않는다.
    float2 staticLightmapUV = lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
    float3 bakedColor = SampleLightmap(staticLightmapUV, normalWS);
    amount += EPN_Luma(bakedColor) * bakedStrength;
    colorSum += bakedColor * bakedStrength;
#endif

    return amount;
#endif
}

/// <summary>
/// Reflection Probe에 비친 주변 색을 구한다.
/// positionWS, normalWS, 화면 UV screenUV, perceptualRoughness를 사용하며, 반사 색을 반환한다.
/// </summary>
float3 EPN_ReflectionColor(float3 positionWS, float3 normalWS, float2 screenUV, float perceptualRoughness)
{
#if defined(SHADERGRAPH_PREVIEW)
    // 미리보기에는 Reflection Probe가 없다.
    return float3(0.0, 0.0, 0.0);
#else
    float3 reflectVector = reflect(-GetWorldSpaceNormalizeViewDir(positionWS), normalWS);
    return GlossyEnvironmentReflection(reflectVector, positionWS, perceptualRoughness, 1.0, screenUV);
#endif
}

/// <summary>
/// 색에서 밝기를 빼고 색만 남긴다.
/// color를 사용하며, 가장 큰 채널이 1이 되도록 나눈 색을 반환한다. 색이 0이면 흰색을 반환한다.
/// </summary>
float3 EPN_Hue(float3 color)
{
    float peak = max(max(color.r, color.g), color.b);
    return peak > 0.0001 ? color / peak : float3(1.0, 1.0, 1.0);
}

/// <summary>
/// 빛 값, AO, 반사, 텍스처 밝기, 잉크, 발광으로 픽셀을 흰색 또는 검은색으로 판정한다.
/// 텍스처(AO, 러프니스 맵 포함), 판정 기준값, Smoothness, AO 세기, 반사 세기, 텍스처 밝기 반영 정도, 조명 색 반영 정도, PixelCount, UV, 라이트맵 UV, 월드 위치와 노멀, 탄젠트, 바이탄젠트, 화면 UV를 사용하며, 흑백 판정 결과에 조명 색을 입힌 색을 Out에 출력한다.
/// </summary>
void EnvironmentPartsNoir_float(
    UnityTexture2D BaseMap, float4 BaseColor,
    UnityTexture2D NormalMap, float NormalStrength,
    UnityTexture2D EmissionMap, float4 EmissionColor,
    UnityTexture2D InkMap, UnityTexture2D OcclusionMap, UnityTexture2D RoughnessMap,
    float LightThreshold, float LightSoftness, float BakedLightStrength,
    float Smoothness, float OcclusionStrength, float ReflectionStrength, float AlbedoInfluence, float LightColorInfluence,
    float2 PixelCount, float2 UV, float2 LightmapUV,
    float3 PositionWS, float3 NormalWS, float3 TangentWS, float3 BitangentWS, float4 ScreenPosition,
    out float3 Out)
{
    float2 ddxUV = ddx(UV);
    float2 ddyUV = ddy(UV);
    float2 uv = UV;
#if defined(_PIXELATE)
    uv = EP_PixelateUV(UV, PixelCount);
#endif

    // 노멀 맵이 빛을 등지게 만든 홈과 모서리가 검은 선으로 남는다.
    float3 normalTS = UnpackNormalScale(EP_Sample(NormalMap, uv, ddxUV, ddyUV), NormalStrength);
    float3 normalWS = normalize(normalTS.x * TangentWS + normalTS.y * BitangentWS + normalTS.z * NormalWS);

    // AO가 어두운 홈과 틈은 빛 값이 줄어 기준값 아래로 떨어지면 검은 윤곽선이 된다.
    // Occlusion Strength가 0이면 AO 없음, 1이면 맵 그대로, 1보다 크면 더 진하다.
    float occlusion = saturate(1.0 - (1.0 - EP_Sample(OcclusionMap, uv, ddxUV, ddyUV).r) * OcclusionStrength);
    float3 lightColor;
    float light = EPN_LightAmount(PositionWS, normalWS, ScreenPosition.xy, LightmapUV, BakedLightStrength, lightColor) * occlusion;

    // 주변이 비친 밝기를 빛 값에 더해, 바닥에 비친 밝은 물체가 흰색으로 남는다.
    if (ReflectionStrength > 0.0)
    {
        float smoothness = (1.0 - EP_Sample(RoughnessMap, uv, ddxUV, ddyUV).r) * Smoothness;
        float3 reflectionColor = EPN_ReflectionColor(PositionWS, normalWS, ScreenPosition.xy, 1.0 - smoothness);
        light += EPN_Luma(reflectionColor) * ReflectionStrength * occlusion;
        lightColor += reflectionColor * ReflectionStrength * occlusion;
    }

    // 텍스처 밝기를 빛에 곱하면 빛이 약한 곳부터 어두운 무늬가 검게 남는다. sRGB 밝기로 바꿔 중간 회색이 약 0.5가 되게 한다.
    float baseLuma = EPN_Luma(EP_Sample(BaseMap, uv, ddxUV, ddyUV).rgb * BaseColor.rgb);
    light *= lerp(1.0, LinearToSRGB(saturate(baseLuma)), AlbedoInfluence);

    float lit = LightSoftness > 0.0
        ? smoothstep(LightThreshold - LightSoftness, LightThreshold + LightSoftness, light)
        : step(LightThreshold, light);

    float ink = step(0.5, EP_Sample(InkMap, uv, ddxUV, ddyUV).r);
    float result = lit * (1.0 - ink);

    // 흰 영역은 받은 조명의 색만 가져와 Light Color Influence만큼 물든다.
    float3 tint = EPN_Hue(lightColor);

    // 발광은 빛과 상관없이 흰색으로 남기고, 발광 색으로 물든다.
    float3 emissionColor = EP_Sample(EmissionMap, uv, ddxUV, ddyUV).rgb * EmissionColor.rgb;
    float emission = EPN_Luma(emissionColor);
    if (emission > 0.0 && emission >= LightThreshold)
    {
        result = 1.0;
        tint = EPN_Hue(emissionColor);
    }

    Out = result * lerp(float3(1.0, 1.0, 1.0), tint, LightColorInfluence);
}

/// <summary>
/// Half 정밀도 그래프에서 호출될 때 float 버전으로 계산을 넘긴다.
/// 입력과 출력은 EnvironmentPartsNoir_float와 같다.
/// </summary>
void EnvironmentPartsNoir_half(
    UnityTexture2D BaseMap, half4 BaseColor,
    UnityTexture2D NormalMap, half NormalStrength,
    UnityTexture2D EmissionMap, half4 EmissionColor,
    UnityTexture2D InkMap, UnityTexture2D OcclusionMap, UnityTexture2D RoughnessMap,
    half LightThreshold, half LightSoftness, half BakedLightStrength,
    half Smoothness, half OcclusionStrength, half ReflectionStrength, half AlbedoInfluence, half LightColorInfluence,
    half2 PixelCount, half2 UV, half2 LightmapUV,
    half3 PositionWS, half3 NormalWS, half3 TangentWS, half3 BitangentWS, half4 ScreenPosition,
    out half3 Out)
{
    float3 result;
    EnvironmentPartsNoir_float(BaseMap, BaseColor, NormalMap, NormalStrength, EmissionMap, EmissionColor, InkMap, OcclusionMap, RoughnessMap,
        LightThreshold, LightSoftness, BakedLightStrength, Smoothness, OcclusionStrength, ReflectionStrength, AlbedoInfluence, LightColorInfluence, PixelCount, UV, LightmapUV,
        PositionWS, NormalWS, TangentWS, BitangentWS, ScreenPosition, result);
    Out = result;
}

#endif
