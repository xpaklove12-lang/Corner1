#ifndef ENVIRONMENT_WIND_INCLUDED
#define ENVIRONMENT_WIND_INCLUDED

// EnvironmentWindSettings가 매 프레임 넣는 전역 값이다. 씬에 컴포넌트가 없으면 0이라 흔들리지 않는다.
float4 _EnvironmentWindDirection;
float4 _EnvironmentWindGust;
float4 _EnvironmentWindFade;

#define EW_TWO_PI 6.2831853

/// <summary>
/// 바람에 흔들린 오브젝트 공간 꼭짓점 위치를 구한다.
/// 오브젝트 공간 위치와 노멀, 꼭짓점 색(R Sway, G Flutter, B 위상), 머티리얼 흔들림 값, 전역 바람 값을 사용하며, 흔들린 위치를 Out에 출력한다.
/// </summary>
void EnvironmentWind_float(
    float3 PositionOS, float3 NormalOS, float4 VertexColor,
    float SwayStrength, float SwaySpeed, float FlutterStrength, float FlutterSpeed,
    float WindHeight, float VertexColorMask,
    out float3 Out)
{
    float3 positionWS = TransformObjectToWorld(PositionOS);
    float3 originWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
    float3 normalWS = TransformObjectToWorldNormal(NormalOS);
    float3 windDirection = _EnvironmentWindDirection.xyz;

    // 카메라에서 멀어질수록 흔들림을 줄여 먼 곳의 잔떨림을 없앤다.
    float fadeRange = max(_EnvironmentWindFade.y - _EnvironmentWindFade.x, 0.0001);
    float fade = saturate((_EnvironmentWindFade.y - distance(originWS, _WorldSpaceCameraPos.xyz)) / fadeRange);
    float strength = _EnvironmentWindDirection.w * fade;

    // 고정부는 높이 마스크로, 세부 가중치는 꼭짓점 색으로 정한다.
    float heightMask = WindHeight != 0.0 ? saturate(PositionOS.y / WindHeight) : 1.0;
    float4 mask = lerp(float4(1.0, 1.0, 0.0, 1.0), VertexColor, VertexColorMask);
    float swayWeight = mask.r * heightMask;
    float flutterWeight = mask.g * heightMask;
    float phase = mask.b * EW_TWO_PI;

    // 같은 메시를 여러 개 놓아도 오브젝트 위치마다 박자가 달라진다.
    float objectPhase = dot(originWS, float3(0.731, 0.0, 1.379));
    float time = _TimeParameters.x;

    // 돌풍은 바람 방향을 따라 지나가며 Sway를 키운다.
    float gustWave = 0.5 + 0.5 * sin(time * _EnvironmentWindGust.y * EW_TWO_PI - dot(originWS, windDirection) * 0.3);
    float gust = 1.0 + _EnvironmentWindGust.x * gustWave;

    float sway = 0.5 + 0.5 * sin(time * SwaySpeed + objectPhase + phase);
    float3 swayOffset = windDirection * (SwayStrength * swayWeight * sway * gust);

    float flutter = sin(time * FlutterSpeed + dot(positionWS, float3(1.7, 1.3, 2.1)) + phase);
    float3 flutterOffset = normalWS * (FlutterStrength * flutterWeight * flutter);

    float3 offsetWS = (swayOffset + flutterOffset) * strength;
    Out = PositionOS + mul((float3x3)GetWorldToObjectMatrix(), offsetWS);
}

/// <summary>
/// Half 정밀도 그래프에서 호출될 때 float 버전으로 계산을 넘긴다.
/// 입력과 출력은 EnvironmentWind_float와 같다.
/// </summary>
void EnvironmentWind_half(
    half3 PositionOS, half3 NormalOS, half4 VertexColor,
    half SwayStrength, half SwaySpeed, half FlutterStrength, half FlutterSpeed,
    half WindHeight, half VertexColorMask,
    out half3 Out)
{
    float3 result;
    EnvironmentWind_float(PositionOS, NormalOS, VertexColor, SwayStrength, SwaySpeed, FlutterStrength, FlutterSpeed,
        WindHeight, VertexColorMask, result);
    Out = result;
}

#endif
