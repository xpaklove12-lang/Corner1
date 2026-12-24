Shader "Investigation/OptographerAperture"
{
    Properties
    {
        [PerRendererData] _Opening ("Opening", Range(0,1)) = 0
        _Leaves ("Blade count", Range(6,16)) = 10
        _Steel ("Blued steel", Color) = (.145,.174,.185,1)
        _Edge ("Honed edge", Color) = (.43,.49,.50,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Steel, _Edge;
                float _Opening, _Leaves;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 discUV : TEXCOORD0;
            };

            Varyings Vert(float3 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(vertex);
                o.discUV = uv * 2.0 - 1.0;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.discUV;
                float r = max(length(p), .00001);
                float pixel = max(fwidth(r), .0001);
                float rim = 1.0 - smoothstep(.996 - pixel, .996, r);
                if (rim <= 0) return 0;

                // 각 날의 안쪽 접선이 만드는 다각형이 중심에서 바깥쪽으로 열린다.
                float sector = TWO_PI / round(_Leaves);
                float angle = atan2(p.y, p.x + .000001) - .48 * _Opening;
                float phase = (frac(angle / sector + .5) - .5) * sector;
                float stop = lerp(-.004, 1.003, _Opening);
                float gap = r * lerp(cos(phase), 1.0, .32) - stop;
                float cover = smoothstep(-pixel * .6, pixel * .6, gap);
                if (cover <= 0) return 0;

                // 열린 구멍의 꼭짓점에서 시작하는 접선을 따라 이웃 날의 그림자를 낸다.
                float corner = max(0,stop) / lerp(cos(sector * .5), 1.0, .32);
                float arc = acos(saturate(corner / r)) * .73;
                float seamAngle = angle + sector * .5 - arc + .23 * (r - corner);
                float blade = frac(seamAngle / sector);
                float seam = blade * r * sector;
                float direction = floor(seamAngle / sector) * sector;
                float light = .5 + .5 * cos(direction + 1.1);
                float glint = pow(saturate(.5 + .5 * cos(2.0 * direction + .9)), 10.0);
                float reflection = .26 + .51 * light + .54 * glint;
                float shade = lerp(.42, 1.0, smoothstep(.0, .16, blade));
                shade *= 1.0 - .68 * smoothstep(.78, 1.0, r);
                shade *= .58 + .42 * smoothstep(0.0, .32, r);
                float bevel = 1.0 - smoothstep(.0006, .0016 + pixel, abs(seam - .004));
                float lip = 1.0 - smoothstep(.0005, .004 + pixel, gap);
                float3 metal = _Steel.rgb * reflection * shade;
                metal += _Edge.rgb * (bevel * .29 * shade + lip * .58) * (.34 + light);
                return half4(metal, rim * cover);
            }
            ENDHLSL
        }
    }
}
