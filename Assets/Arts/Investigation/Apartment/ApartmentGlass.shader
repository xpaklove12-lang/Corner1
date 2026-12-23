Shader "Investigation/ApartmentGlass"
{
    Properties
    {
        _MainTex ("Custom albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _MaskMap ("Disc roughness (R)", 2D) = "white" {}
        _MicroMap ("Micro roughness (G)", 2D) = "white" {}
        _Cube ("Reflection", Cube) = "" {}
        [HDR] _Tint ("Glass color", Color) = (1,1,1,1)
        _ReflectTint ("Reflection tint", Color) = (1,1,1,0)
        [Toggle] _CustomColor ("Use custom albedo", Float) = 0
        [Toggle] _CustomRough ("Use custom roughness", Float) = 0
        [Toggle] _AddMicro ("Add micro roughness", Float) = 0
        _Roughness ("Roughness multiplier", Float) = 1
        _Tiling ("Roughness UV scale", Float) = 2
        _Metal ("Reflectivity", Float) = 1
        _Opacity ("Opacity offset", Float) = 0
        _ReflectionBlur ("Reflection blur", Float) = 3
        _BlurMix ("Reflection blend", Float) = 3
        _Brightness ("Reflection brightness", Float) = .2
        _Desaturation ("Desaturation", Float) = .5
        _Fresnel ("Emission exponent", Float) = 1
        _Emission ("Emission multiplier", Float) = .1
        _ReflectionGlow ("Reflection emission", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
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
            #include "RoomLighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_MicroMap); SAMPLER(sampler_MicroMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURECUBE(_Cube); SAMPLER(sampler_Cube);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _ReflectTint;
                float _CustomColor, _CustomRough, _AddMicro, _Roughness, _Tiling;
                float _Metal, _Opacity, _ReflectionBlur, _BlurMix, _Brightness;
                float _Desaturation, _Fresnel, _Emission, _ReflectionGlow;
            CBUFFER_END

            half4 RoomFrag(RoomVaryings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 uv = i.uv.xy;
                half4 paint = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half micro = SAMPLE_TEXTURE2D(_MicroMap, sampler_MicroMap, uv * _Tiling).g;
                half custom = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv * _Tiling).r;
                half rough = saturate(lerp(micro, custom + _AddMicro * micro, _CustomRough) * _Roughness);
                half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv));
                half3 n = RoomNormal(i, normalTS) * IS_FRONT_VFACE(face, 1, -1);
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 r = reflect(-v, n);
                half3 env = SAMPLE_TEXTURECUBE(_Cube, sampler_Cube, r).rgb;
                half3 blurred = SAMPLE_TEXTURECUBE_BIAS(_Cube, sampler_Cube, r, _ReflectionBlur).rgb;
                env = lerp(env, blurred, saturate(_BlurMix));
                env = lerp(env, dot(env, half3(.3,.59,.11)).xxx, saturate(_Desaturation));
                half rim = 1 - saturate(dot(v,n));
                SurfaceData s = (SurfaceData)0;
                s.normalTS = normalTS;
                s.albedo = lerp(1, paint.rgb, _CustomColor) * _Tint.rgb + env * _ReflectTint.rgb * _Brightness * (1-rough);
                s.smoothness = 1 - rough;
                s.metallic = saturate((1-rough) * _Metal);
                s.occlusion = 1;
                s.emission = (_ReflectionGlow * env + .04 + .96 * pow(rim, _Fresnel)) * _Emission;
                s.alpha = saturate(_CustomColor * paint.a + _Opacity + .3 * (.04 + .96 * pow(rim, 5)));
                half4 lit = RoomLight(i, n, s);
                return half4(lit.rgb, s.alpha);
            }
            ENDHLSL
        }
    }
}
