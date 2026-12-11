// 링 미로 힌트의 빛의 길을 판 하나에 한 번에 그리는 셰이더.
// 점마다 길에서 가장 가까운 구간까지의 거리로 빛을 정하고, 여러 구간 가운데 가장 밝은 값만 쓰므로 길이 꺾이거나 겹쳐도 진하게 뭉치지 않는다.
// 길의 점들은 RingMazeHint가 _Points(x, y, 길 처음부터의 거리, 진하기)와 _Runs(줄 처음 거리, 줄 끝 거리, 끝 옅어짐 길이)로 넘긴다.
// 진하기가 -1보다 작은 점은 앞 점과 잇지 않는 줄의 처음이며, 진하기는 -값-1이다.
Shader "EyeMaze/RingHintPath"
{
    Properties
    {
        _Color ("Color", Color) = (0.75, 0.9, 1, 0.18)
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
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            #define MAX_POINTS 512

            struct appdata_t
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 local : TEXCOORD0;
            };

            fixed4 _Color;
            float4 _Points[MAX_POINTS];
            float4 _Runs[MAX_POINTS];
            float _PointCount;
            float _HalfWidth;
            float _FlowCenter;
            float _FlowHalf;
            float _FlowBoost;
            float _Alpha;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.local;
                float best = 0;
                int count = (int)_PointCount;
                [loop]
                for (int k = 1; k < MAX_POINTS; k++)
                {
                    if (k >= count) break;
                    float4 b = _Points[k];
                    // 줄의 처음 점은 앞 점과 잇지 않는다.
                    if (b.w < -0.5) continue;
                    float4 a = _Points[k - 1];
                    float aw = a.w < -0.5 ? -a.w - 1 : a.w;

                    float2 ab = b.xy - a.xy;
                    float t = saturate(dot(p - a.xy, ab) / max(dot(ab, ab), 1e-6));
                    float d = length(p - (a.xy + ab * t));
                    if (d >= _HalfWidth) continue;

                    float s = lerp(a.z, b.z, t);
                    float4 run = _Runs[k];
                    float fade = run.z > 0 ? saturate((s - run.x) / run.z) * saturate((run.y - s) / run.z) : 1;
                    float flow = _FlowHalf > 0 ? saturate(1 - abs(s - _FlowCenter) / _FlowHalf) : 0;
                    float band = 1 - smoothstep(0, _HalfWidth, d);
                    best = max(best, band * lerp(aw, b.w, t) * fade * (1 + _FlowBoost * flow));
                }
                return fixed4(_Color.rgb, saturate(_Color.a * _Alpha * best));
            }
            ENDCG
        }
    }
}
