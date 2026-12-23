#ifndef INVESTIGATION_LIGHTING_INCLUDED
#define INVESTIGATION_LIGHTING_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct RoomVertex
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
    float2 extra : TEXCOORD1;
    #if defined(_DEVICE_PIGMENT) && !defined(_PROP_TEXTURE)
        float4 pigment : TEXCOORD2;
    #endif
};

struct RoomVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    half4 tangentWS : TEXCOORD2;
    float4 uv : TEXCOORD3;
};

RoomVaryings RoomVert(RoomVertex v)
{
    RoomVaryings o;
    VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
    VertexNormalInputs basis = GetVertexNormalInputs(v.normalOS, v.tangentOS);
    o.positionCS = pos.positionCS;
    o.positionWS = pos.positionWS;
    o.normalWS = basis.normalWS;
    o.tangentWS = half4(basis.tangentWS, v.tangentOS.w * GetOddNegativeScale());
    #if defined(_DEVICE_PIGMENT) && !defined(_PROP_TEXTURE)
        o.uv = v.pigment;
    #else
        o.uv = float4(v.uv, v.extra);
    #endif
    return o;
}

half3 RoomNormal(RoomVaryings i, half3 normalTS)
{
    half3 bitangent = i.tangentWS.w * cross(i.normalWS, i.tangentWS.xyz);
    half3x3 basis = half3x3(i.tangentWS.xyz, bitangent, i.normalWS);
    return NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, basis));
}

half4 RoomLight(RoomVaryings i, half3 normalWS, SurfaceData surface)
{
    InputData d = (InputData)0;
    d.positionWS = i.positionWS;
    d.positionCS = i.positionCS;
    d.normalWS = normalWS;
    d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    d.bakedGI = SampleSH(normalWS) * half3(0.16, 0.21, 0.26);
    d.shadowMask = 1;
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        d.shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
    #else
        d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    #endif
    #if defined(_ADDITIONAL_LIGHTS_VERTEX)
        d.vertexLighting = VertexLighting(i.positionWS, normalWS);
    #endif
    return UniversalFragmentPBR(d, surface);
}
#endif
