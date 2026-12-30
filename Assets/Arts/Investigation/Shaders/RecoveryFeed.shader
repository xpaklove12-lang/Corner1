Shader "Investigation/RecoveryFeed"
{
    Properties
    {
        [PerRendererData] _MainTex ("Camera", 2D) = "white" {}
        _Progress ("Scan progress", Range(0,1)) = 0
        _Contact ("Body present", Float) = 0
        _Column ("Column", Float) = 0
        _Row ("Row", Float) = 0
        _Observation ("Window, seats, rails, water", Vector) = (0,0,0,0)
        _Power ("Battery, lever, red lamp, emergency light", Vector) = (0,0,0,0)
        _Security ("Monitor bank, single monitor, reading room, live", Vector) = (0,0,0,0)
        _Barrier ("Mesh, glass, cold storage, generator", Vector) = (0,0,0,0)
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
            float4 _Observation, _Power, _Security, _Barrier;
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

            // 관찰창 안쪽에 고정석 세 개, 운전석 하나 또는 검체 냉장고를 둔다.
            float observationWindow(float2 p)
            {
                float2 pane = p - float2(0, 1.38);
                float light = .35 - .28*panel(pane,float2(2.22,1.08));
                if (abs(pane.x) > 2.12 || abs(pane.y) > .99) return light;
                float2 wall = abs(frac(p*2)-.5);
                light = .63 - .18*step(.47,max(wall.x,wall.y));
                float2 seat = float2(p.x - 1.15*clamp(round(p.x/1.15),-1,1),p.y-1.08);
                if (_Barrier.z > .5)
                {
                    light -= .46*panel(seat,float2(.54,1.16));
                    light += .25*panel(seat,float2(.49,1.08));
                    light += .45*panel(seat-float2(.35,.23),float2(.04,.27));
                }
                else if (_Observation.y > .5 || abs(p.x) < .56)
                {
                    light -= .47*panel(seat-float2(0,.22),float2(.386,.295));
                    light -= .51*panel(seat+float2(0,.155),float2(.46,.065));
                    light -= .46*panel(float2(abs(seat.x)-.31,seat.y+.44),float2(.04,.265));
                    light += .24*panel(seat-float2(0,.47),float2(.34,.022));
                }
                return light + .13*step(.94,frac(p.x*.57-p.y*.41));
            }

            // 당김식 레버에는 손잡이와 세로 홈이 있다. 충전 단추와 자동 전환반에는 홈이 없다.
            float switchboard(float2 p)
            {
                float2 q = p - float2(0,1.42);
                float light = .25 - .18*panel(q,float2(1.14,1.24)) + .32*panel(q,float2(1.04,1.14));
                if (_Power.y > .5)
                {
                    float handleY = .45 - .90*_Contact;
                    light -= .31*panel(q,float2(.28,.56));
                    light += .42*panel(q-float2(.08,handleY*.4),float2(.055,.31));
                    light -= .32*panel(q-float2(.08,handleY),float2(.46,.115));
                    light += .55*panel(q-float2(.08,handleY+.07),float2(.4,.025));
                }
                else if (_Power.z > .5)
                {
                    float button = length(q);
                    light -= .34*step(button,.25);
                    light += .52*step(button,.17);
                }
                else
                {
                    light -= .28*panel(q,float2(.84,.57));
                    light += .43*panel(q,float2(.83,.55))*step(.25,frac(q.x*3))*step(.24,frac(q.y*3));
                }
                return light;
            }

            // 제2판독실 복도는 화면 중심이 희게 번진다. 녹화분에는 정지 표식을 남기고 영상의 움직임을 멈춘다.
            float cameraScreen(float2 uv, float t, float readingRoom, float channel)
            {
                float live = _Security.w;
                float pulse = sin(t*21)*live;
                float2 q = uv - float2(.09*pulse,0);
                // 카메라별로 출구와 계단, 기계실의 형상이 달라진다.
                float light = .14 + .04*pulse;
                float view = fmod(channel,3);
                if (view < 1)
                {
                    float edge = .27 + abs(uv.y)*.69;
                    light += .24*step(abs(uv.x),edge) + .37*step(abs(abs(uv.x)-edge),.045);
                    light += .51*panel(uv-float2(0,.57),float2(.36,.07));
                    light -= .20*panel(uv,float2(.18,.30));
                }
                else if (view < 2)
                {
                    float stair = abs(uv.x)-(.56-.32*uv.y);
                    light += .46*step(stair,0)*step(.38,frac(uv.y*3.6));
                    light += .6*step(abs(stair-.12),.06);
                }
                else
                {
                    light += .22*panel(uv,float2(.72,.52));
                    light += .52*panel(float2(abs(uv.x)-.53,uv.y),float2(.08,.63));
                    light += .36*panel(uv-float2(0,.33),float2(.62,.04));
                }
                if (readingRoom > .5)
                {
                    light = .95 + .10*pulse - .42*step(.40+abs(uv.y)*.47,abs(uv.x));
                    light += .35*panel(uv-float2(0,.65),float2(.36,.085));
                    float figure = max(step(length(q-float2(0,.42)),.13),panel(q,float2(.17,.32)));
                    figure += panel(float2(abs(q.x)-.10,q.y+.51),float2(.05,.27));
                    light *= 1-.95*live*saturate(figure);
                }
                if (live < .5)
                    light -= .87*panel(float2(abs(uv.x-.65)-.10,uv.y-.59),float2(.05,.22));
                return saturate(light)*panel(uv,float2(.91,.87));
            }

            // 카메라 광선에서 두 관절 사이까지의 거리를 구한다.
            float limb(float3 eye, float3 ray, float3 a, float3 b, float radius)
            {
                float3 offset = a-eye;
                float3 axis = b-a;
                float3 across = axis-ray*dot(ray,axis);
                float u = saturate(-dot(offset,across)/max(.0001,dot(across,across)));
                float3 delta = offset + u*axis;
                return length(delta-ray*dot(delta,ray))-radius;
            }

            // 마지막 동작에 맞춰 벽의 손잡이나 스위치에 한 손을 남긴다.
            float heat(float3 eye, float3 ray, float2 grip, float facing)
            {
                float3 hand = float3(grip,8.39);
                float3 elbow = float3(grip.x+.11*facing,.65,8.21);
                float3 shoulder = float3(grip.x+.39*facing,.57,8.13);
                float3 hip = shoulder + float3(.22*facing,-.39,-.24);
                float3 neck = shoulder + float3(.06*facing,.08,-.17);
                float d = limb(eye,ray,hip,shoulder,.185);
                d = min(d,limb(eye,ray,neck,neck+float3(.04*facing,.09,-.07),.128));
                d = min(d,limb(eye,ray,shoulder,elbow,.082));
                d = min(d,limb(eye,ray,elbow,hand,.064));
                d = min(d,limb(eye,ray,shoulder,hip+float3(.17*facing,-.08,-.28),.068));
                [unroll] for (int i=0;i<2;i++)
                {
                    float3 knee = hip+float3((.16+.18*i)*facing,.13-.15*i,-.38+.16*i);
                    float3 foot = knee+float3((.13+.24*i)*facing,-knee.y+.08,-.36+.16*i);
                    d = min(d,limb(eye,ray,hip,knee,.11));
                    d = min(d,limb(eye,ray,knee,foot,.08));
                }
                return d;
            }

            float4 frag(Capture i):SV_Target
            {
                float2 pixel = floor(i.uv * float2(576,324));
                float2 v = (pixel + .5 - float2(288,162)) / 162;
                float t = _Progress;
                float frame = floor(t*70);
                float flicker = noiseAt(float2(frame, pixel.y));
                float seed = _Row*12 + _Column;
                bool power = _Power.x + _Power.y + _Power.z > .5;
                bool control = _Security.x + _Security.y > .5;
                float2 grip = power ? float2(.08,.97) : (control ? float2(1.4,.93) : float2(-.71,.64));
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
                float3 emission = 0;
                if (level < min(end,side))
                {
                    light = .24 + .04*noiseAt(floor(p.xz)) - .13*step(.487,max(tiles.x, tiles.y));
                    if (ray.y < 0)
                    {
                        float track = abs(abs(p.x) - 1.14);
                        if (_Observation.z > .5) light += .52*step(track,.04) - .18*step(track,.115);
                        if (power) light += .32*step(abs(abs(p.x)-2.22),.13)*step(.49,frac(p.z*2+p.x*2));
                        light += .17*step(abs(p.x),.02)*step(.5,frac(p.z));
                    }
                    else light += 1.45 * panel(float2(p.x,frac(p.z*.4)-.5),float2(.7,.037));
                }
                else if (side < end)
                {
                    float2 bay = float2(frac(p.z*.54 + seed*.13)-.5, p.y-1.47);
                    light = .22 + .045*noiseAt(floor(float2(p.z*2,p.y*4)));
                    light -= .17*panel(bay,float2(.42,.93));
                    if (_Power.x > .5)
                    {
                        float2 battery = frac(float2(bay.x*3,bay.y*2))-.5;
                        float cells = panel(bay,float2(.36,.99));
                        float posts = panel(float2(abs(battery.x)-.26,battery.y-.33),float2(.07,.09));
                        light += cells * (.31*panel(battery,float2(.43,.35)) + .59*posts);
                        light += .52*cells*panel(float2(battery.x,battery.y-.295),float2(.14,.055));
                    }
                    else if (_Barrier.w > .5 && p.x > 0)
                    {
                        // 발전기 몸체의 검은 통풍구와 천장으로 이어지는 배기관.
                        float2 engine = p.zy - float2(6.63,.98);
                        light += .34*panel(engine-float2(.87,1.35),float2(.11,.84));
                        light = lerp(light,.095,panel(engine,float2(1.49,.85)));
                        light += .29*panel(engine,float2(1.42,.77));
                        float2 vent = engine+float2(.46,0);
                        light -= panel(vent,float2(.78,.56))*(.12+.25*step(.29,frac(vent.y*7)));
                        light -= .26*panel(engine-float2(.89,0),float2(.34,.61));
                        light += .58*step(length(engine-float2(.89,.21)),.17);
                        light += .29*panel(engine+float2(0,.89),float2(1.61,.08));
                    }
                    else if (_Security.x > .5)
                    {
                        float2 screen = float2(2*bay.x,2*frac(bay.y)-1);
                        float channel = floor(p.z*.54 + seed*.13) + floor(bay.y) + 4 + step(0,p.x);
                        float bezel = panel(screen,float2(.99,.97));
                        float screens = panel(bay,float2(.48,1));
                        light = lerp(light,.04 + 1.05*cameraScreen(screen,t,0,channel*_Security.z),screens*bezel);
                        emission.g += screens*.45*panel(screen-float2(.74,-.94),float2(.06,.025));
                    }
                    else if (_Observation.w > .5)
                    {
                        float pipe = min(abs(p.y-1.24),abs(p.z-6.75));
                        light += .42*step(pipe,.11) - .27*step(pipe,.17) + .38*step(pipe,.04);
                        light += .36*panel(float2(frac(p.z)-.5,p.y-1.24),float2(.06,.19));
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
                    if (_Observation.x > .5) light = observationWindow(p.xy);
                    if (_Observation.x*_Observation.y*_Observation.z > .5)
                    {
                        float2 latch = p.xy-grip;
                        light -= .48*panel(latch,float2(.36,.12));
                        light += .76*panel(latch,float2(.28,.04));
                    }
                    if (power) light = switchboard(p.xy);
                    if (control)
                    {
                        if (_Barrier.x + _Barrier.y < .5) light = .3;
                        float2 monitor = (p.xy - float2(-1.9,1.47))/float2(.72,.55);
                        light -= .32*panel(monitor,float2(1,1));
                        light += cameraScreen(monitor,t,_Security.z,0);
                        if (_Barrier.x + _Barrier.y > .5)
                        {
                            float stripe = panel(float2(door.x,abs(door.y)-.66),float2(1,.11));
                            light += stripe*(.15 + .52*step(.5,frac((door.x-door.y)*3)));
                            light += .32*panel(float2(abs(door.x)-1,abs(door.y)-.39),float2(.13,.07));
                            float2 guard = eye.xy + ray.xy*((7.9-eye.z)/ray.z) - float2(0,1.19);
                            float guardFace = panel(guard,float2(1.08,1.20));
                            if (_Barrier.x > .5)
                            {
                                float2 mesh = abs(frac(float2(guard.x+guard.y,guard.x-guard.y)*2.35)-.5);
                                light *= 1-.91*guardFace*step(.415,max(mesh.x,mesh.y));
                            }
                            else light += guardFace*(.13 + .20*step(.83,frac(guard.x-guard.y*.6)));
                            light -= .27*panel(p.xy-grip,float2(.16,.25));
                            light += .68*step(length(p.xy-grip),.1);
                        }
                    }
                    if (_Power.w > .5 || _Power.y + _Power.z > .5)
                    {
                        bool red = _Power.z + _Power.w > .5;
                        float lampY = _Power.w > .5 ? 2.65 : (red ? 2.29 : .57);
                        float2 lamp = p.xy - float2(0,lampY);
                        light *= 1-.91*panel(lamp,float2(.30,.22));
                        float glow = .45*exp(-6*dot(lamp,lamp)) + panel(lamp,float2(.21,.14));
                        emission = (red ? float3(1,.08,.02) : float3(.06,1,.17))*glow;
                    }
                }
                if (_Contact > .5)
                {
                    float d = heat(eye,normalize(ray),grip,control ? -1 : 1);
                    light *= 1 - .92*(1-smoothstep(0,.12,d));
                    target = (1-smoothstep(-.015,.015,d))*smoothstep(.28,.77,t);
                }
                float scan = 1 - abs(frac(t * 1.6) * 2 - 1);
                light += .21*exp(-42*abs(p.z - scan*9));
                light *= saturate(1.32 - dot(v,v)*.32) * (.55 + .5*exp(-.1*distanceToWall));
                float grain = noiseAt(pixel+frame);
                light = saturate(light + .075*(grain-.5) + .032*(flicker-.5));
                float3 col = float3(.012,.025,.034) + light * float3(.54,.92,.83) + emission;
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
