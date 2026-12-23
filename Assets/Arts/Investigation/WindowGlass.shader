Shader "Investigation/Window Glass"
{
    Properties
    {
        [MainTexture] _ReflectionTex ("Room reflection", 2D) = "black" {}
        _Eye ("Reflected camera position", Vector) = (0,0,0,1)
        _Frame ("Right, bottom, width, height", Vector) = (0,0,1,1)
        _RoomDepth ("Room depth", Range(1,42)) = 19
        _Reflection ("Reflection strength", Range(0,1)) = .24
        _Blur ("Glass roughness", Range(0,4)) = 1.4
        _Absorption ("Glass absorption", Range(0,.5)) = .12
        _Tint ("Edge tint", Color) = (.13,.22,.26,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            Name "WindowGlass"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_ReflectionTex);
            SAMPLER(sampler_ReflectionTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Eye, _Frame, _Tint;
                float _RoomDepth, _Reflection, _Blur, _Absorption;
            CBUFFER_END
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 ray = reflect(-view, float3(0,0,-1));
                float2 room = i.positionWS.xy + ray.xy * (_RoomDepth / max(.05,-ray.z));
                float distanceToGlass = max(.05, _Eye.z - i.positionWS.z);
                float2 projected = lerp(_Eye.xy, room, distanceToGlass / (distanceToGlass + _RoomDepth));
                float2 uv = (projected - _Frame.xy) * float2(-1,1) / _Frame.zw;
                half3 reflected = SAMPLE_TEXTURE2D_LOD(_ReflectionTex, sampler_ReflectionTex, uv, _Blur).rgb;
                float2 border = min(i.uv, 1 - i.uv) * float2(1, 2.16);
                float edge = 1 - smoothstep(.006, .045, min(border.x, border.y));
                float grazing = 1 - saturate(-view.z);
                float strength = _Reflection * (1 + 2 * grazing);
                half3 col = reflected * strength + _Tint.rgb * (.022 + .23 * edge + .15 * grazing);
                return half4(col, saturate(_Absorption + .18 * edge + .24 * grazing));
            }
            ENDHLSL
        }
    }
}
