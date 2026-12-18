Shader "EyeMaze/TalkInkTrace"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Phase, _Strength;
            float _Afterglow;
            struct Interpolator { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float light : TEXCOORD1; };

            Interpolator vert(appdata_base input)
            {
                Interpolator o;
                o.position = UnityObjectToClipPos(float4(0,0,0,1));
                float2 p = input.vertex.xy;
                o.light = input.vertex.z;
                o.position.xy = p * float2(2, 2 * _ProjectionParams.x) * o.position.w;
                o.uv = input.texcoord.xy;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p), t = smoothstep(0,1,frac(p));
                return lerp(lerp(hash(i),hash(i+float2(1,0)),t.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),t.x),t.y);
            }

            float bell(float x) { return exp(-x*x); }

            float4 frag(Interpolator input) : SV_Target
            {
                float level;
                if (input.light >= 0)
                {
                    float2 p = input.uv*2-1;
                    p.x *= _ScreenParams.x/_ScreenParams.y;
                    float r = dot(p,p);
                    level = (exp(-r*18)+.17*exp(-r*4))*input.light*.8;
                }
                else
                {
                    // 잔광은 화면에 고정하고 미세한 결만 천천히 흐르게 한다.
                    bool trail = input.light < -1.5;
                    float x = input.uv.x;
                    float y = input.uv.y*2-1;
                    float envelope = trail ? _Afterglow
                                           : smoothstep(0,.72,x)*(1-smoothstep(.73,1,x));
                    float2 p = float2(trail ? x*18-_Time.y*.18 : x*13-_Phase*3,y*4);
                    float v = y + (noise2(p)-.5)*.12 + (noise2(p*3)-.5)*.04;
                    float wash = bell(v/.31)*(.4+.6*noise2(p*2));
                    float dry = noise2(float2(x*(trail ? 58 : 42),v*57));
                    float threads = bell(v/.16)*smoothstep(.48,.82,dry);
                    float core = (trail ? bell(v/.045)*(.45+.4*dry) : bell(y/.028))
                               + .42*bell((v-.056)/.019)+.28*bell((v+.06)/.024);
                    level = envelope*(.12*wash + .16*threads + .36*core*(.73+.27*dry));
                }
                float intensity = saturate(level*_Strength);
                float3 rgb = intensity*float3(1,.97,.9);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return float4(rgb,intensity);
            }
            ENDCG
        }
    }
}
