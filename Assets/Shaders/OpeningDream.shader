Shader "EyeMaze/OpeningDream"
{
    Properties
    {
        [PerRendererData] _MainTex ("Morning", 2D) = "white" {}
        _Motion ("Seconds, brightness, dolly, player blink", Vector) = (0,1,0,0)
        _Overlay ("Choices, caption", Vector) = (0,0,0,0)
        _Blink ("Blink", Range(0,1)) = 0
        _Swing ("Chime swing", Range(0,0.08)) = 0.046
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Motion, _Overlay;
            float _Blink, _Swing;
            static const float2 SHEET = float2(1672,941);

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Interpolator
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Interpolator vert(Vertex v)
            {
                Interpolator o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = float2(v.uv.x, 1-v.uv.y);
                o.color = v.color;
                return o;
            }

            // 매듭 아래 풍경과 종이만 회전한다. 종이는 한 박자 늦게 흔들린다.
            float2 Chime(float2 p, float t)
            {
                float2 d = p - float2(284,113);
                float swing = sin(3.04*t+0.95) * (0.70+0.30*cos(0.85*t));
                float a = _Swing * swing;
                float2 q = float2(d.x*cos(a)-d.y*sin(a), d.y*cos(a)+d.x*sin(a));
                q.x += _Swing * 1.45 * max(0, d.y-141) * sin(t*3.04+0.37);
                float local = smoothstep(0,32,d.y) * (1-smoothstep(251,270,d.y));
                local *= smoothstep(170,196,p.x) * (1-smoothstep(321,346,p.x));
                return p + (q-d)*local;
            }

            // 원화 양쪽 눈의 윗선과 아래 속눈썹을 각각 따라 그린 곡선이다.
            float Eyelid(float2 p, float ink)
            {
                bool left = p.x < 850;
                float x = left ? (p.x-700)/118 : (p.x-938)/112;
                if (x <= 0 || x >= 1) return ink;
                float4 powers = float4(x*x*x,x*x,x,1);
                float top = dot(powers, left ? float4(14.1,49.63,-68.72,456.54) : float4(-72,215.32,-200.64,407.98));
                float bottom = dot(powers, left ? float4(105.23,-241,115.19,473.05) : float4(-120.34,102.82,-37.17,409.55));
                if (p.y < top-5 || p.y > bottom+6) return ink;
                float outside = left ? 1-x : x;
                float lid = lerp(top + 4, bottom + 2.4, _Blink);
                float weight = (1.2+4.4*outside)*smoothstep(0,.17,outside);
                float cover = smoothstep(top-5,top-2,p.y) * (1-smoothstep(lid,lid+1,p.y));
                float paper = lerp(ink,1,cover);
                paper *= smoothstep(weight-.6,weight+.65,abs(p.y-lid));
                // 앞머리 가닥이 눈꺼풀보다 앞에 놓인다.
                float strand = left ? abs(p.x-(737-.36*(p.y-437))) : abs(p.x-(985+1.8*(p.y-355)));
                float hair = (1-smoothstep(.6,2.2,strand))*smoothstep(top-3,top+1,p.y);
                paper *= 1-hair;
                float mask = smoothstep(0,.075,x)*(1-smoothstep(.93,1,x));
                return lerp(ink,paper,mask*smoothstep(0,.14,_Blink));
            }

            // 창에 뜬 먼지가 바람을 타고 서로 다른 속도로 흐른다.
            float Motes(float2 p, float t)
            {
                p += float2(-9*t, 5*t);
                float2 id = floor(p/104);
                float seed = frac(sin(dot(id,float2(41.7,73.1)))*2571.5);
                float2 center = 52 + 31*float2(sin(seed*47+t*.48), cos(seed*25+t*.32));
                float r = length(frac(p/104)*104-center);
                return (1-smoothstep(.4,1.9+seed,r))*(.5+.5*sin(t*1.7+seed*35));
            }

            float Ink(float2 p)
            {
                float2 uv = p/SHEET;
                return tex2D(_MainTex,float2(uv.x,1-uv.y)).r;
            }

            fixed4 frag(Interpolator i) : SV_Target
            {
                float t = _Motion.x;
                float2 uv = i.uv;
                float2 pivot = float2(.522,.442);
                float2 p = (pivot + (uv-pivot)/(1.012+_Motion.z))*SHEET;
                p += float2(2.6*sin(.86*t),3.6*sin(1.44*t-.6));
                p = Chime(p,t);
                float paper = Ink(p);
                if (_Blink > 0 && p.y>335 && p.y<500) paper = Eyelid(p,paper);
                float focus = max(1-_Motion.y, _Motion.w);
                if (focus > .001)
                {
                    float blur = focus * 2.8;
                    float2 d = float2(blur,0);
                    float soft = 4*paper + 2*(Ink(p+d)+Ink(p-d)+Ink(p+d.yx)+Ink(p-d.yx));
                    soft += Ink(p+d+d.yx)+Ink(p-d-d.yx)+Ink(p+d-d.yx)+Ink(p-d+d.yx);
                    paper = lerp(paper,soft/16, smoothstep(0,.28,focus));
                }

                float light = (1-smoothstep(.16,.64,uv.x));
                paper = lerp(paper,1,light*(.045+.025*sin(t*1.7)+.59*Motes(p,t)));
                float2 edge = (uv-.5)*2;
                paper *= 1-.045*dot(edge,edge);
                // 선택지 뒤의 창가 선을 흰 여백 속에 녹인다.
                float margin = .202 + .078*smoothstep(.52,.68,uv.y);
                float wash = (1-smoothstep(margin,margin+.043,uv.x))*smoothstep(.36,.49,uv.y)*(1-smoothstep(.69,.78,uv.y));
                paper = lerp(paper,1,.975*wash*_Overlay.x);
                float shade = smoothstep(.695,.89,uv.y) * (1-.48*smoothstep(.23,.55,abs(uv.x-.5)));
                paper *= 1-.975*shade*smoothstep(0,.68,_Overlay.y);

                float lidDistance = abs(edge.y+.045) + edge.x*edge.x*.30;
                float aperture = lerp(1.55,-.22,_Motion.w);
                float visible = 1-smoothstep(aperture-.18,aperture+.18,lidDistance);
                return float4(paper.xxx * visible * _Motion.y,1) * i.color;
            }
            ENDCG
        }
    }
}
