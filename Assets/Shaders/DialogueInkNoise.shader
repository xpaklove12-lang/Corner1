Shader "UI/DialogueInkNoise"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _InkColor ("Ink Color", Color) = (0.05, 0.049, 0.047, 0.99)
        _NoiseScale ("Noise Scale", Float) = 18
        _NoiseSpeed ("Noise Speed", Float) = 0.25
        _EdgeDisplacement ("Edge Displacement", Float) = 0.11
        _EdgeFeather ("Edge Feather", Float) = 0.012
        _WashVariation ("Wash Variation", Float) = 0.23
        _CornerRadius ("Corner Radius", Float) = 0.14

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
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            fixed4 _InkColor;
            float _NoiseScale;
            float _NoiseSpeed;
            float _EdgeDisplacement;
            float _EdgeFeather;
            float _WashVariation;
            float _CornerRadius;
            float4 _ClipRect;

            float Hash(float2 samplePosition)
            {
                samplePosition = frac(samplePosition * float2(123.34, 456.21));
                samplePosition += dot(samplePosition, samplePosition + 45.32);
                return frac(samplePosition.x * samplePosition.y);
            }

            float Noise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition);
                float2 blend = frac(samplePosition);
                blend = blend * blend * (3.0 - 2.0 * blend);

                float lower = lerp(Hash(cell), Hash(cell + float2(1.0, 0.0)), blend.x);
                float upper = lerp(Hash(cell + float2(0.0, 1.0)), Hash(cell + 1.0), blend.x);
                return lerp(lower, upper, blend.y);
            }

            float FractalNoise(float2 samplePosition)
            {
                float value = 0.0;
                float amplitude = 0.5;

                [unroll]
                for (int octave = 0; octave < 3; octave++)
                {
                    value += Noise(samplePosition) * amplitude;
                    samplePosition = samplePosition * 2.03 + 17.17;
                    amplitude *= 0.5;
                }

                return value;
            }

            v2f vert(appdata_t input)
            {
                v2f output;
                output.worldPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 uvGradient = max(fwidth(input.uv), 0.00001);
                float aspect = clamp(uvGradient.y / uvGradient.x, 0.1, 32.0);
                float2 samplePosition = (input.uv - 0.5) * float2(aspect, 1.0);
                float2 panelSize = float2(aspect, 1.0);
                float inset = _EdgeDisplacement * 1.12 + _EdgeFeather;
                float2 halfSize = max(panelSize * 0.5 - inset, 0.01);
                float radius = min(_CornerRadius, min(halfSize.x, halfSize.y));
                float2 box = halfSize - radius;
                float2 outside = abs(samplePosition) - box;
                float distanceToEdge = length(max(outside, 0.0)) + min(max(outside.x, outside.y), 0.0) - radius;

                float2 flow = float2(_Time.y * _NoiseSpeed, -_Time.y * _NoiseSpeed * 0.71);
                float noise = FractalNoise(samplePosition * _NoiseScale + flow);
                float broadNoise = Noise(samplePosition * (_NoiseScale * 0.43) - flow * 0.6);
                float edgeNoise = (noise - 0.5) * 0.8 + (broadNoise - 0.5) * 0.55;
                float displacedEdge = distanceToEdge - edgeNoise * _EdgeDisplacement;
                float inkAlpha = (1.0 - smoothstep(-_EdgeFeather, _EdgeFeather, displacedEdge)) * _InkColor.a;
                float clouds = FractalNoise(samplePosition * float2(16.0, 11.0) - flow * 0.83);
                float smokeWidth = lerp(0.066, 0.165, broadNoise);
                float tendril = (clouds - 0.43) * 0.13;
                float smoke = 1.0 - smoothstep(-0.018, smokeWidth, displacedEdge - tendril);
                smoke *= lerp(0.16, 0.57, saturate(clouds * 1.65));
                smoke *= smoothstep(0.0, 0.046, min(halfSize.x + inset - abs(samplePosition.x), halfSize.y + inset - abs(samplePosition.y)));
                smoke *= 1.0 - inkAlpha;
                float alpha = inkAlpha + smoke;

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                float wash = FractalNoise(samplePosition * (_NoiseScale * 0.24) + flow * 0.35);
                float grain = Noise(samplePosition * 145.0);
                float stain = smoothstep(0.18, 0.66, wash) * 0.75 + grain * 0.25;
                float pooledEdge = smoothstep(-0.12, -0.035, displacedEdge);
                fixed3 ink = _InkColor.rgb * (0.23 + stain * _WashVariation * 2.1);
                ink += pooledEdge * smoothstep(0.2, 0.7, clouds) * 0.085;
                fixed3 smokeColor = fixed3(0.34, 0.34, 0.35);
                fixed3 color = lerp(ink, smokeColor, smoke / max(inkAlpha + smoke, 0.001));
                return fixed4(color * input.color.rgb, alpha * input.color.a);
            }
            ENDCG
        }
    }
}
