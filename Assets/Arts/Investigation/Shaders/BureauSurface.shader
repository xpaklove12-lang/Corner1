Shader "Investigation/BureauSurface"
{
    Properties
    {
        [Toggle(_PROP_TEXTURE)] _Textured ("Textured prop", Float) = 0
        [HideInInspector][Toggle(_DEVICE_PIGMENT)] _DevicePigment ("Use stored instrument color", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull mode", Float) = 0
        _MainTex ("Albedo", 2D) = "white" {}
        [HDR] _Tint ("Albedo multiplier", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        [Toggle] _UseNormals ("Use normals", Float) = 1
        _MaskMap ("AO (R) Roughness (G) Metallic (B)", 2D) = "white" {}
        _Roughness ("Roughness amount", Range(0,2)) = 1
        [Toggle] _UseMetal ("Use packed metal", Float) = 1
        _Metal ("Metallic fallback", Range(0,1)) = 0
        _GlowMap ("Emissive", 2D) = "black" {}
        [HDR] _EmissionTint ("Emissive tint", Color) = (1,1,1,1)
        [Toggle] _Glow ("Use emission", Float) = 0
        [HideInInspector] _BaseMap ("Shadow map input", 2D) = "white" {}
        [HideInInspector] _BaseColor ("Shadow color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "RoomForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex RoomVert
            #pragma fragment RoomFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma shader_feature_local _PROP_TEXTURE
            #pragma shader_feature_local _DEVICE_PIGMENT
            #include "../Apartment/RoomLighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _EmissionTint;
                float _UseNormals, _UseMetal, _Metal, _Roughness, _Glow, _Cull, _Textured, _DevicePigment;
            CBUFFER_END

            half4 RoomFrag(RoomVaryings i) : SV_Target
            {
                SurfaceData s = (SurfaceData)0;
                s.alpha = 1;
                half3 n;
                #if defined(_PROP_TEXTURE)
                    half3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv.xy).rgb;
                    half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy));
                    s.normalTS = lerp(half3(0,0,1), bump, _UseNormals);
                    n = RoomNormal(i, s.normalTS);
                    s.albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).rgb * _Tint.rgb;
                    s.occlusion = mask.r;
                    s.smoothness = 1 - saturate(mask.g * _Roughness);
                    s.metallic = lerp(_Metal, mask.b, _UseMetal);
                    s.emission = SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, i.uv.xy).rgb * _EmissionTint.rgb * _Glow;
                #else
                    n = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
                    n *= dot(n, GetWorldSpaceViewDir(i.positionWS)) < 0 ? -1 : 1;
                    half3 pigment = SRGBToLinear(i.uv.rgb);
                    s.albedo = pigment * (1 - saturate(i.uv.w));
                    s.occlusion = 1;
                    s.smoothness = .32;
                    s.emission = pigment * saturate(i.uv.w) * 1.4;
                #endif
                return RoomLight(i, n, s);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
