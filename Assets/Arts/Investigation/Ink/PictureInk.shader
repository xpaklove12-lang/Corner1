// 그림에 얹는 글자의 잉크. 글자를 종이 그림과 섞어 종이의 결과 구김이 비치게 하고, 결 그림으로 색연필이나 도장처럼 군데군데 비운다.
Shader "EyeMaze/Picture Ink"
{
    Properties
    {
        _Paper ("종이가 비치는 정도", Range(0, 1)) = 0.21
        _Weight ("글자 굵기", Range(-1, 1)) = 0
        _Soft ("가장자리 번짐(픽셀)", Range(0.5, 6)) = 1
        _Grain ("결(밝은 곳에만 잉크가 묻음)", 2D) = "white" {}
        _GrainAmount ("결의 세기", Range(0, 1)) = 0
        [Enum(Dark, 3, Light, 4)] _Overlap ("바탕보다 어두운 글씨(Dark), 밝은 글씨(Light)", Float) = 3
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        BlendOp [_Overlap]
        Blend One One

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex; float4 _MainTex_TexelSize; float _GradientScale;
            sampler2D _Blank; float4x4 _WorldToPicture;
            sampler2D _Grain; float4 _Grain_ST; float _GrainAmount;
            float _Paper, _Weight, _Soft;
            // 볼록한 글자의 옆면과 그늘에 쓰는 색. 투명하면 글자의 색을 쓴다.
            float4 _LayerColor;

            struct Input { float4 position : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float4 color : COLOR; float3 uv : TEXCOORD0; float2 picture : TEXCOORD1; };

            Varying Vertex(Input v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.color = v.color;
                o.uv = v.uv.xyz;
                o.picture = mul(_WorldToPicture, mul(unity_ObjectToWorld, float4(v.position.xyz, 1))).xy;
                return o;
            }

            float4 Fragment(Varying i) : SV_Target
            {
                // 글자 가장자리까지의 거리를 그림의 픽셀 수로 바꿔 덮는 정도를 구한다.
                float2 texel = i.uv.xy * _MainTex_TexelSize.zw;
                float perPixel = max(length(float4(ddx(texel), ddy(texel))) * 0.7071, 1e-4);
                float inside = (tex2D(_MainTex, i.uv.xy).a - 0.5 + (_Weight + i.uv.z) * 0.5) * 2 * _GradientScale / perPixel;
                float grain = tex2D(_Grain, i.picture * _Grain_ST.xy + _Grain_ST.zw).r;
                float cover = saturate(inside / _Soft + 0.5) * i.color.a * lerp(1, grain, _GrainAmount);
                // 글자가 없는 자리는 건드리지 않아야 먼저 칠한 그늘이 획 사이에 남는다.
                clip(cover - 0.002);

                // 눈에 보이는 밝기로 섞어야 그림 도구로 얹은 글자와 같은 진하기가 나온다.
                float3 paper = LinearToGammaSpace(tex2D(_Blank, i.picture).rgb);
                float3 ink = paper * _Paper + lerp(i.color.rgb, _LayerColor.rgb, _LayerColor.a) * (1 - _Paper);
                return float4(GammaToLinearSpace(lerp(paper, ink, cover)), 1);
            }
            ENDHLSL
        }
    }
}
