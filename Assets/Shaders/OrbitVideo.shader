Shader "EyeMaze/OrbitVideo"
{
    Properties
    {
        [HideInInspector] _MainTex ("Video", 2D) = "black" {}
        [HideInInspector] _Opacity ("Opacity", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One One, Zero One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Opacity;

            float4 frag(v2f_img input) : SV_Target
            {
                float3 rgb = tex2D(_MainTex, input.uv).rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                rgb *= _Opacity;
                #else
                // 시안과 동일하게 화면 밝기 기준으로 불투명도를 적용한다.
                rgb = float3(GammaToLinearSpaceExact(LinearToGammaSpaceExact(rgb.r) * _Opacity),
                             GammaToLinearSpaceExact(LinearToGammaSpaceExact(rgb.g) * _Opacity),
                             GammaToLinearSpaceExact(LinearToGammaSpaceExact(rgb.b) * _Opacity));
                #endif
                return float4(rgb, 0);
            }
            ENDCG
        }
    }
}
