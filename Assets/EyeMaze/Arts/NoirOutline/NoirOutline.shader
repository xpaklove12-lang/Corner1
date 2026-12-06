Shader "EmotionTree/Fullscreen/NoirOutline"
{
    Properties
    {
        _OutlineColor("Outline Color", Color) = (0, 0, 0, 1)
        _Thickness("Thickness", Range(0.5, 4)) = 1
        _DepthThreshold("Depth Threshold", Range(0, 0.5)) = 0.05
        _NormalThreshold("Normal Threshold", Range(0, 1)) = 0.4
        _MaxDistance("Max Distance", Float) = 100
        [ToggleUI] _InvertInShadow("Invert In Shadow", Float) = 0
        _ShadowOutlineColor("Shadow Outline Color", Color) = (1, 1, 1, 1)
        _ShadowLuminance("Shadow Luminance", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "NoirOutline"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float4 _OutlineColor;
            float _Thickness;
            float _DepthThreshold;
            float _NormalThreshold;
            float _MaxDistance;
            float _InvertInShadow;
            float4 _ShadowOutlineColor;
            float _ShadowLuminance;

            /// <summary>
            /// 화면 UV의 깊이를 카메라 기준 선형 거리로 읽는다.
            /// uv를 사용하며, 선형 깊이를 반환한다.
            /// </summary>
            float EyeDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            /// <summary>
            /// 이웃 4개와 깊이, 노멀 차이를 비교해 경계 여부를 구한다.
            /// 화면 UV와 외곽선 값을 사용하며, 경계면 1, 아니면 0을 반환한다.
            /// 자신과 이웃 모두 노멀이 있으면 hasNormal에 1, 아니면 0을 넣는다.
            /// </summary>
            float DetectEdge(float2 uv, out float hasNormal)
            {
                hasNormal = 0.0;
                // 아무것도 그려지지 않은 하늘은 카메라 클리핑 거리와 상관없이 선 색으로 채워 Scene 뷰와 게임 화면을 같게 한다.
#if UNITY_REVERSED_Z
                if (SampleSceneDepth(uv) <= 0.0) return 1.0;
#else
                if (SampleSceneDepth(uv) >= 1.0) return 1.0;
#endif
                float depth = EyeDepth(uv);
                if (depth > _MaxDistance)
                {
                    return 0.0;
                }

                float3 normal = SampleSceneNormals(uv);
                float2 texel = _ScreenSize.zw * _Thickness;
                float2 offsets[4] = { float2(texel.x, 0), float2(-texel.x, 0), float2(0, texel.y), float2(0, -texel.y) };

                float depthDiff = 0.0;
                float normalDiff = 0.0;
                // 노멀을 쓰지 않는 픽셀(노멀 텍스처 0)이 섞였는지 기록한다. 이런 곳은 선 색을 바꾸지 않는다.
                hasNormal = step(0.01, dot(normal, normal));
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float2 neighborUV = uv + offsets[i];
                    float3 neighborNormal = SampleSceneNormals(neighborUV);
                    hasNormal *= step(0.01, dot(neighborNormal, neighborNormal));
                    depthDiff = max(depthDiff, abs(EyeDepth(neighborUV) - depth));
                    normalDiff = max(normalDiff, 1.0 - dot(normal, neighborNormal));
                }

                // 깊이 기준을 거리에 비례시켜 먼 면이 선으로 뭉개지지 않게 한다.
                float depthEdge = step(_DepthThreshold * depth, depthDiff);
                float normalEdge = step(_NormalThreshold, normalDiff);
                return max(depthEdge, normalEdge);
            }

            /// <summary>
            /// 화면 색에 외곽선 색을 섞는다.
            /// 블릿 입력 UV와 _BlitTexture, 어두운 바탕 선 색 설정을 사용하며, 합성한 색을 반환한다.
            /// </summary>
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, _BlitMipLevel);
                float hasNormal;
                float edge = DetectEdge(uv, hasNormal);

                // 검은 바탕 위에서는 검은 선이 보이지 않으므로 그림자용 선 색으로 바꾼다.
                // 노멀이 없는 하늘 같은 곳의 선은 기존 색으로 남겨 화면을 덮지 않게 한다.
                float luminance = dot(color.rgb, float3(0.2126, 0.7152, 0.0722));
                float useShadowColor = _InvertInShadow * hasNormal * step(luminance, _ShadowLuminance);
                float4 lineColor = lerp(_OutlineColor, _ShadowOutlineColor, useShadowColor);
                return half4(lerp(color.rgb, lineColor.rgb, edge * lineColor.a), color.a);
            }
            ENDHLSL
        }
    }
}
