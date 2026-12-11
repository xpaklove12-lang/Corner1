Shader "UI/DialogueChoiceGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _GlowColor ("Glow Color", Color) = (0.74, 0.78, 0.82, 1)
        _GlowStrength ("Glow Strength", Range(0, 1)) = 0.55
        _FlowSpeed ("Flow Speed", Range(0, 4)) = 0.85
        _GlowWidth ("Glow Width", Range(0.2, 1.5)) = 1
        _GlowHeight ("Glow Height", Range(0.2, 1.5)) = 1
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _TextureSampleAdd;
            fixed4 _GlowColor;
            float _GlowStrength;
            float _FlowSpeed;
            float _GlowWidth;
            float _GlowHeight;
            float4 _ClipRect;

            float Hash(float2 cell)
            {
                float3 coordinates = frac(float3(cell.xyx) * 0.1031);
                coordinates += dot(coordinates, coordinates.yzx + 33.33);
                return frac((coordinates.x + coordinates.y) * coordinates.z);
            }

            float Noise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition);
                float2 blend = frac(samplePosition);
                blend = blend * blend * (3.0 - 2.0 * blend);
                float a = lerp(Hash(cell), Hash(cell + float2(1.0, 0.0)), blend.x);
                float b = lerp(Hash(cell + float2(0.0, 1.0)), Hash(cell + 1.0), blend.x);
                return lerp(a, b, blend.y);
            }

            Interpolators vert(Vertex input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.position);
                output.localPosition = input.position.xy;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            fixed4 frag(Interpolators input) : SV_Target
            {
                fixed4 color = (tex2D(_MainTex, input.uv) + _TextureSampleAdd) * input.color;
                float2 glowUV = (input.uv - 0.5) / max(float2(_GlowWidth, _GlowHeight), 0.01) + 0.5;
                float flow = _Time.y * _FlowSpeed;
                float body = Noise(glowUV * float2(8.0, 3.0) - float2(flow, 0.0));
                float detail = Noise(glowUV * float2(23.0, 8.0) - float2(flow * 1.8, -flow * 0.15));
                float y = glowUV.y - 0.5 + (body - 0.5) * 0.21;
                float ribbon = 1.0 - smoothstep(0.07, 0.40, abs(y) + detail * 0.07);
                float ends = smoothstep(0.01, 0.18, glowUV.x) * (1.0 - smoothstep(0.72, 0.99, glowUV.x));
                float2 rowMargin = min(input.uv, 1.0 - input.uv);
                float rowFade = smoothstep(0.0, 0.045, rowMargin.x) * smoothstep(0.0, 0.045, rowMargin.y);
                float wisps = smoothstep(0.21, 0.76, body * 0.68 + detail * 0.32);
                float glow = ribbon * ends * rowFade * (0.14 + wisps * 0.77) * _GlowStrength;
                color.rgb = _GlowColor.rgb;
                color.a *= glow * _GlowColor.a;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.localPosition, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
