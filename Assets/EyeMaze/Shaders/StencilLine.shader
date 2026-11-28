// 정점 색만 그리는 투명 선 셰이더. 스텐실 설정을 재질 값으로 열어 둔다.
// 흰자 재질은 스텐실에 표시를 쓰고, 홍채와 미로 재질은 표시가 있는 픽셀에만 그려 흰자 밖으로 넘친 부분을 잘라 낸다.
// 홍채 창 재질은 읽기 마스크로 흰자 표시(1)가 있는 곳에만 그리며 3을 쓰고, 창 안 미로 재질은 3인 곳에만 그린다.
Shader "EyeMaze/StencilLine"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [IntRange] _StencilRef ("Stencil Ref", Range(0, 255)) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comparison", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Stencil Pass", Float) = 0
        [IntRange] _StencilReadMask ("Stencil Read Mask", Range(0, 255)) = 255
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Stencil
        {
            Ref [_StencilRef]
            Comp [_StencilComp]
            Pass [_StencilPass]
            ReadMask [_StencilReadMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
            };

            fixed4 _Color;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return i.color;
            }
            ENDCG
        }
    }
}
