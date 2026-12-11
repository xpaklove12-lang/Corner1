Shader "UI/DialogueFrameBrighten"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FillColor ("Fill Color", Color) = (0, 0, 0, 1)
        _FillOpacity ("Fill Opacity", Range(0, 1)) = 1
        _LineColor ("Line Color", Color) = (1, 1, 1, 1)
        _LineStrength ("Line Strength", Range(0, 1)) = 0.9
        _LineExpansion ("Line Expansion (pixels)", Range(0, 2)) = 0
        _CornerOvershoot ("Corner Overshoot", Range(0, 1)) = 0.5
        [HideInInspector] _CornerTrim ("Corner Trim (left, top, right, bottom)", Vector) = (0, 1, 1, 0)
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
            #pragma target 3.0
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
            fixed4 _FillColor;
            float _FillOpacity;
            fixed4 _LineColor;
            float _LineStrength;
            float _LineExpansion;
            float _CornerOvershoot;
            float4 _CornerTrim;
            float4 _ClipRect;

            Interpolators vert(Vertex input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.position);
                output.localPosition = input.position.xy;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float LineMask(fixed4 sprite)
            {
                float luminance = dot(sprite.rgb, float3(0.2126, 0.7152, 0.0722));
                #ifndef UNITY_COLORSPACE_GAMMA
                luminance = LinearToGammaSpaceExact(luminance);
                #endif
                return smoothstep(0.07, 0.27, luminance) * step(0.01, sprite.a);
            }

            float KeepCorner(float2 uv)
            {
                float4 trim = lerp(_CornerTrim, float4(0.0, 1.0, 1.0, 0.0), _CornerOvershoot);
                float upperLeft = step(uv.x, 0.16) * step(0.76, uv.y);
                float lowerRight = step(0.82, uv.x) * step(uv.y, 0.25);
                float leftTrim = max(1.0 - smoothstep(trim.x - 0.003, trim.x, uv.x),
                    smoothstep(trim.y, trim.y + 0.009, uv.y));
                float rightTrim = max(smoothstep(trim.z, trim.z + 0.003, uv.x),
                    1.0 - smoothstep(trim.w - 0.009, trim.w, uv.y));
                return 1.0 - max(upperLeft * leftTrim, lowerRight * rightTrim);
            }

            fixed4 frag(Interpolators input) : SV_Target
            {
                fixed4 sprite = tex2D(_MainTex, input.uv);
                float originalMask = LineMask(sprite);
                float expandedMask = originalMask;
                if (_LineExpansion > 0.0)
                {
                    float2 horizontal = ddx(input.uv) * _LineExpansion;
                    float2 vertical = ddy(input.uv) * _LineExpansion;
                    float adjacent = max(LineMask(tex2D(_MainTex, input.uv + horizontal)), LineMask(tex2D(_MainTex, input.uv - horizontal)));
                    adjacent = max(adjacent, max(LineMask(tex2D(_MainTex, input.uv + vertical)), LineMask(tex2D(_MainTex, input.uv - vertical))));
                    expandedMask = max(originalMask, adjacent * 0.94);
                }
                float lineMask = expandedMask * _LineStrength * _LineColor.a;
                fixed3 fill = sprite.rgb + (1.0 - sprite.rgb) * _FillColor.rgb;
                sprite.rgb = lerp(fill, _LineColor.rgb, lineMask);
                sprite.a += (1.0 - sprite.a) * sprite.a * lineMask;
                sprite.a = max(sprite.a, lineMask);
                sprite.a *= lerp(_FillOpacity, 1.0, smoothstep(0.0, 0.4, lineMask));
                sprite *= input.color;
                sprite.a *= KeepCorner(input.uv);
                #ifdef UNITY_UI_CLIP_RECT
                sprite.a *= UnityGet2DClipping(input.localPosition, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(sprite.a - 0.001);
                #endif
                return sprite;
            }
            ENDCG
        }
    }
}
