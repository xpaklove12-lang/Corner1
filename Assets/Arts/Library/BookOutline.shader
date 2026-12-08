Shader "EyeMaze/BookOutline"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.65, 0.05, 1)
        _Width ("Width", Float) = 0.025
        _ClipY ("Shelf Height", Float) = -100000
        _ClipTop ("Upper Shelf Height", Float) = 100000
        _FrontX ("Shelf Front X", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4 _Color;
        float4 _Center;
        float _Width;
        float _ClipY;
        float _ClipTop;
        float _FrontX;

        float4 Plain(float4 positionOS : POSITION) : SV_POSITION
        {
            return TransformObjectToHClip(positionOS.xyz);
        }

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
        };

        // 모델 가운데에서 바깥 방향으로 월드 거리만큼 부풀린다.
        Varyings Expanded(float4 positionOS : POSITION)
        {
            float3 side = sign(positionOS.xyz - _Center.xyz);
            float3 positionWS = TransformObjectToWorld(positionOS.xyz);
            float3x3 m = (float3x3)GetObjectToWorldMatrix();
            positionWS += normalize(mul(m, float3(1, 0, 0))) * side.x * _Width;
            positionWS += normalize(mul(m, float3(0, 1, 0))) * side.y * _Width;
            positionWS += normalize(mul(m, float3(0, 0, 1))) * side.z * _Width;
            Varyings output;
            output.positionCS = TransformWorldToHClip(positionWS);
            output.positionWS = positionWS;
            return output;
        }

        half4 Fill() : SV_Target
        {
            return _Color;
        }

        // 위아래 선반에 가린 부분은 칠하지 않는다.
        half4 FillAboveShelf(Varyings input) : SV_Target
        {
            // 카메라에서 이 점을 보는 선이 선반 앞면을 지나는 높이로 가림을 판단한다.
            float3 camera = _WorldSpaceCameraPos;
            float t = (_FrontX - camera.x) / (input.positionWS.x - camera.x);
            float height = camera.y + (input.positionWS.y - camera.y) * t;
            clip(height - _ClipY);
            clip(_ClipTop - height);
            return _Color;
        }
        ENDHLSL

        // 책이 차지한 자리를 표시한다.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite Off
            ZTest Always
            Cull Off
            Stencil { Ref 8 ReadMask 8 WriteMask 8 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex Plain
            #pragma fragment Fill
            ENDHLSL
        }

        // 표시한 자리 바깥만 칠한다.
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Front
            Stencil { Ref 8 ReadMask 8 WriteMask 8 Comp NotEqual }
            HLSLPROGRAM
            #pragma vertex Expanded
            #pragma fragment FillAboveShelf
            ENDHLSL
        }
    }
}
