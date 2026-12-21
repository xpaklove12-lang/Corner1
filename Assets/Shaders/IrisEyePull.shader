Shader "EyeMaze/IrisEyePull"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _EyeArt ("Eye Art", 2D) = "white" {}
        [HideInInspector] _Extent ("Eye Size", Vector) = (1,1,1,1)
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [HideInInspector] _Pull ("Pull", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnitySprites.cginc"

            sampler2D _EyeArt;
            float4 _Pull, _Extent;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 tint : COLOR;
            };

            Varyings vert(appdata_t input)
            {
                Varyings o;
                v2f sprite = SpriteVert(input);
                o.position = sprite.vertex;
                o.uv = sprite.texcoord;
                o.tint = sprite.color;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                // 두 눈 그림 모두 중앙 피벗과 원본 전체 영역을 사용한다.
                float2 p = (i.uv - 0.5) * _Extent.xy;
                float twist = saturate(1.0 - dot(p, p) * 0.029);
                float2 offset = (p * (0.019 + 0.04 * twist)
                    + float2(p.y, -p.x) * (0.10 * twist)) / _Extent.xy;
                float2 uv = i.uv + offset * _Pull.x;
                float2 stepUV = offset * (_Pull.y * 0.1);
                half4 sum = 0;
                [unroll] for (int k = 0; k < 7; k++)
                {
                    half4 c = tex2D(_EyeArt, saturate(uv - k * stepUV)) * i.tint;
                    c.rgb *= c.a;
                    sum += c * ((7.0 - k) / 28.0);
                }
                return sum;
            }
            ENDCG
        }
    }
}
