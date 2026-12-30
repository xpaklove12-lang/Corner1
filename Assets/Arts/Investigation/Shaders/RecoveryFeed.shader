Shader "Investigation/RecoveryFeed"
{
    Properties
    {
        [PerRendererData] _MainTex ("Camera", 2D) = "white" {}
        _Progress ("Scan progress", Range(0,1)) = 0
        _Contact ("Body present", Float) = 0
        _Column ("Column", Float) = 0
        _Row ("Row", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Progress, _Contact, _Column, _Row;
            struct Capture { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float alpha:COLOR; };
            Capture vert(appdata_full vertex)
            {
                Capture o;
                o.position = UnityObjectToClipPos(vertex.vertex);
                o.uv = vertex.texcoord.xy;
                o.alpha = vertex.color.a;
                return o;
            }

            float noiseAt(float2 p)
            {
                float3 n = frac(p.xyx * float3(.1031, .1030, .0973));
                n += dot(n, n.yzx + 33.33);
                return frac((n.x + n.y) * n.z);
            }

            float panel(float2 offset, float2 size)
            {
                float2 d = abs(offset) - size;
                return 1 - smoothstep(0, .007, max(d.x, d.y));
            }

            // 바닥을 비스듬히 가로지르는 열원과 어깨 아래로 늘어진 팔을 거리로 표시한다.
            float heat(float2 p)
            {
                float2 q = float2(dot(p, float2(.82,.57)), dot(p, float2(-.57,.82)));
                float torso = length(float2(q.x - clamp(q.x, -.29,.22), q.y)) - .212;
                float head = length(q - float2(-.60,.025)) - .143;
                float arm = length(float2(q.x - clamp(q.x, -.43,.09), abs(q.y + q.x*.11) - .258)) - .067;
                float leg = length(float2(q.x - clamp(q.x, .21,1.01), abs(q.y) - .06 - q.x*.085)) - .09;
                return min(min(torso, head), min(arm, leg));
            }

            float4 frag(Capture i):SV_Target
            {
                float2 pixel = floor(i.uv * float2(576,324));
                float2 v = (pixel + .5 - float2(288,162)) / 162;
                float t = _Progress;
                float frame = floor(t*70);
                float flicker = noiseAt(float2(frame, pixel.y));
                float seed = _Row*12 + _Column;
                bool power = _Column > 8.5;
                bool control = _Column > 3.5 && !power;
                float travel = smoothstep(0, .85, t);
                float3 eye = float3(.38*sin(t*4 + seed)*(1-travel), 1.1 + .014*sin(t*35), 2.65*travel);
                float3 ray = float3(v.x + .13*sin(seed)*(1-travel), v.y-.28-.27*travel, 1.58);
                float side = (2.75 - sign(ray.x)*eye.x) / max(abs(ray.x), .001);
                float level = (ray.y > 0 ? 3.2-eye.y : eye.y) / max(abs(ray.y), .001);
                float end = (8.5-eye.z)/ray.z;
                float distanceToWall = min(end, min(side, level));
                float3 p = eye + ray * distanceToWall;
                float2 tiles = abs(frac(p.xz) - .5);
                float light = .3;
                float target = 0;
                if (level < min(end,side))
                {
                    light = .24 + .04*noiseAt(floor(p.xz)) - .13*step(.487,max(tiles.x, tiles.y));
                    if (ray.y < 0)
                    {
                        float track = abs(abs(p.x) - 1.14);
                        if (power) light += .32*step(track,.13)*step(.49,frac(p.z*2+p.x*2));
                        else if (!control) light += .34*step(track,.026) - .14*step(track,.09);
                        light += .17*step(abs(p.x),.02)*step(.5,frac(p.z));
                        float d = heat(p.xz - float2(-.16,5.37));
                        light *= 1 - .92*_Contact*(1-smoothstep(0,.16,d));
                        target = _Contact*(1-smoothstep(-.02,.02,d))*smoothstep(.28,.77,t);
                    }
                    else light += 1.45 * panel(float2(p.x,frac(p.z*.4)-.5),float2(.7,.037));
                }
                else if (side < end)
                {
                    float2 bay = float2(frac(p.z*.54 + seed)-.5, p.y-1.47);
                    light = .22 + .045*noiseAt(floor(float2(p.z*2,p.y*4)));
                    light -= .17*panel(bay,float2(.42,.93));
                    if (power)
                    {
                        float2 battery = frac(float2(bay.x*3,bay.y*2))-.5;
                        float cells = panel(bay,float2(.36,.99));
                        light += cells * (.19*panel(battery,float2(.43,.42)) + .63*panel(battery-.26,float2(.065,.05)));
                    }
                    else if (control)
                    {
                        float2 screen = frac(float2(bay.x*2, bay.y*1.5))-.5;
                        float video = .24 + .28*noiseAt(floor(p.zy*8)) + .32*flicker;
                        light += panel(bay,float2(.49,.665))*panel(screen,float2(.45,.42))*video;
                    }
                    else light += .29*panel(bay+float2(.20,-.66),float2(.12,.052));
                    light += .5*step(.98,frac(1.8*p.z))*step(2.65,p.y);
                    light += .20*panel(bay+float2(0,1.1),float2(.5,.055));
                }
                else
                {
                    float2 door = p.xy - float2(0,1.21);
                    light = .37 - .26*panel(door,float2(1.05,1.24));
                    light += .47*panel(door,float2(.014,1.12));
                    light += 1.1*panel(door-float2(0,1.52),float2(.36,.055));
                    light += .27*panel(float2(abs(door.x)-.49,door.y-.51),float2(.27,.25));
                    if (control)
                    {
                        float2 mesh = abs(frac(float2(door.x+door.y,door.x-door.y)*4)-.5);
                        light *= 1 - .78*step(.43,max(mesh.x,mesh.y));
                    }
                }
                float scan = 1 - abs(frac(t * 1.6) * 2 - 1);
                light += .21*exp(-42*abs(p.z - scan*9));
                light *= saturate(1.32 - dot(v,v)*.32) * (.55 + .5*exp(-.1*distanceToWall));
                float grain = noiseAt(pixel+frame);
                light = saturate(light + .075*(grain-.5) + .032*(flicker-.5));
                float3 col = float3(.012,.025,.034) + light * float3(.54,.92,.83);
                col = lerp(col,float3(1,.66,.33) * (.74 + grain*.26),target);
                col *= .88 + .12*frac(pixel.y*.5)*2;

                // 녹화등, 조준선과 스캔 진행 눈금을 같은 카메라 화면에 새긴다.
                float2 corner = abs(abs(v) - float2(.56,.37));
                float bracket = (1-step(.009,min(corner.x,corner.y))) * (1-step(.075,max(corner.x,corner.y)));
                float3 ink = lerp(float3(.62,.91,.8),float3(1,.53,.25),_Contact*step(.77,t));
                col += ink * (bracket + panel(v,float2(.052,.004)) + panel(v,float2(.004,.052)));
                col += ink * panel(v+float2(0,.87),float2(1.54,.012)) * step(v.x, t*3.08-1.54);
                col += ink * panel(v+float2(0,.87),float2(1.54,.025)) * step(.88,frac(v.x*8));
                col += float3(.97,.18,.11) * step(length(v-float2(-1.51,.83)),.029) * step(.25,frac(t*5));
                col += ink * panel(v-float2(1.36,.83),float2(.17,.023)) * step(.2,frac(v.x*32 + seed));
                col = lerp(col,grain*.49,saturate(1-t*12));
                #ifdef UNITY_COLORSPACE_GAMMA
                return float4(col,i.alpha);
                #else
                return float4(GammaToLinearSpace(col),i.alpha);
                #endif
            }
            ENDCG
        }
    }
}
