// 날아가는 영혼의 꼬리를 빛줄기처럼 그리는 셰이더.
// 띠의 가로(uv.y) 가운데가 가장 밝고 가장자리로 갈수록 부드럽게 사라지며, 아래 그림에 밝기를 더해(additive) 빛처럼 보인다.
// 색은 TrailRenderer의 정점 색이고, _Intensity로 1보다 밝게 올려 빛 번짐이 있는 씬에서 번지게 한다.
Shader "EyeMaze/SoulTrailGlow"
{
    Properties
    {
        _Intensity ("Intensity", Float) = 1.6
        _Softness ("Edge Softness", Range(0.3, 6)) = 1.8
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

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            float _Intensity;
            float _Softness;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // 띠 가운데에서 0, 양 가장자리에서 1이 되는 거리로 밝기를 줄인다.
                float edge = abs(i.uv.y * 2.0 - 1.0);
                float falloff = pow(saturate(1.0 - edge), _Softness);
                return float4(i.color.rgb * _Intensity, i.color.a * falloff);
            }
            ENDCG
        }
    }
}
