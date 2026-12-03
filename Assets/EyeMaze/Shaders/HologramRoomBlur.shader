// 홀로그램 비침에 쓰는 흐린 방 밝기 지도를 만든다.
// 0번 패스는 방 사본의 sRGB 세 채널 평균을 구하고, 1번과 2번 패스는 그 값을 가로와 세로로 가우스 흐림한다.
Shader "Hidden/EyeMaze/Hologram Room Blur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        // 흐림 표준편차 (텍스처 px)
        float _BlurSigma;

        float4 fragAverage (v2f_img i) : SV_Target
        {
            float3 c = tex2D(_MainTex, i.uv).rgb;
            float3 s = float3(LinearToGammaSpaceExact(saturate(c.r)), LinearToGammaSpaceExact(saturate(c.g)), LinearToGammaSpaceExact(saturate(c.b)));
            return (s.r + s.g + s.b) / 3;
        }

        // 한 방향으로 가우스 흐림한다. 반경은 표준편차의 3배다.
        float4 Blur (float2 uv, float2 step)
        {
            int radius = (int)ceil(3 * _BlurSigma);
            float sum = 0;
            float weights = 0;
            [loop] for (int k = -radius; k <= radius; k++)
            {
                float w = exp(-0.5 * k * k / max(_BlurSigma * _BlurSigma, 0.0001));
                sum += w * tex2Dlod(_MainTex, float4(uv + step * k, 0, 0)).r;
                weights += w;
            }
            return sum / weights;
        }

        float4 fragBlurX (v2f_img i) : SV_Target
        {
            return Blur(i.uv, float2(_MainTex_TexelSize.x, 0));
        }

        float4 fragBlurY (v2f_img i) : SV_Target
        {
            return Blur(i.uv, float2(0, _MainTex_TexelSize.y));
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragAverage
            #pragma target 3.0
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlurX
            #pragma target 3.0
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlurY
            #pragma target 3.0
            ENDCG
        }
    }
}
