Shader "Investigation/RecoveryFeed"
{
    Properties
    {
        [PerRendererData] _MainTex ("Camera", 2D) = "white" {}
        _Progress ("Scan progress", Range(0,1)) = 0
        _Contact ("Body present", Float) = 0
        _Column ("Column", Float) = 0
        _Row ("Row", Float) = 0
        _Observation ("Window, seats, opposite stairs, water supply", Vector) = (0,0,0,0)
        _Reservoir ("Pool, bridge, submerged steps, emergency light", Vector) = (0,0,0,0)
        _Security ("Monitor bank, single monitor, reading room, live", Vector) = (0,0,0,0)
        _Barrier ("Mesh, glass, cold storage, tanks", Vector) = (0,0,0,0)
        _Archive ("Archive, three stacks, freight lift, exit sign", Vector) = (0,0,0,0)
        _Placement ("Blocked bridge, right tanks, left exit, closed stairs", Vector) = (0,0,0,0)
        _StairPipe ("Stairwell water supply", Float) = 0
        _ThirdFloor ("Third floor landing", Float) = 0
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
            float _StairPipe, _ThirdFloor;
            float4 _Observation, _Reservoir, _Security, _Barrier, _Archive, _Placement;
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

            // 원통의 둥근 어깨와 이음매, 수위계가 보이는 탱크실이다.
            float tanks(float2 p)
            {
                float2 q = float2(frac(p.x/1.65+.5)-.5,p.y-1.46);
                float light = .13 + .47*panel(q-float2(0,1.28),float2(.055,.46));
                float curve = sqrt(saturate(1-q.x*q.x*6.4));
                float rim = q.y+.095*curve;
                float metal = .24 + .30*curve + .26*exp(-170*(q.x+.19)*(q.x+.19));
                metal -= .21*step(.94,frac(rim*1.14));
                metal += .39*panel(q-float2(.22,-.05),float2(.025,.5));
                return lerp(light,metal,step(.001,curve)*step(abs(rim),.94+.22*curve));
            }

            // 몸의 평면 윤곽을 수면과 얇은 필름에 투영한다.
            float stroke(float2 p, float2 a, float2 b, float radius)
            {
                float2 axis = b-a;
                float2 delta = p-a-axis*saturate(dot(p-a,axis)/dot(axis,axis));
                return 1-smoothstep(radius-.009,radius+.009,length(delta));
            }

            float silhouette(float2 p)
            {
                float body = stroke(p,float2(0,.70),float2(.01,.78),.116);
                body += stroke(p,float2(0,.47),float2(0,.65),.074);
                body += stroke(p,float2(0,.41),float2(0,.02),.166);
                body += stroke(p,float2(-.14,.45),float2(-.36,.23),.072);
                body += stroke(p,float2(-.36,.23),float2(-.5,.39),.054);
                body += stroke(p,float2(.14,.45),float2(.32,.16),.072);
                body += stroke(p,float2(.32,.16),float2(.40,-.10),.054);
                body += stroke(p,float2(-.08,0),float2(-.24,-.40),.093);
                body += stroke(p,float2(-.24,-.40),float2(-.20,-.81),.068);
                body += stroke(p,float2(.08,0),float2(.12,-.38),.093);
                body += stroke(p,float2(.12,-.38),float2(.24,-.84),.068);
                return saturate(body);
            }

            // 물결과 반사광 아래로 계단이 점차 사라진다. 계단이 없는 방에는 사다리만 남긴다.
            float reservoirFloor(float2 p, float t, inout float3 emission, inout float target)
            {
                float wave = sin(34*p.y + 3*sin(4*p.x+5*t) + 13*t) + .6*sin(51*p.y - 9*p.x - t*24);
                float glint = exp(-3*abs(p.x+.33*wave));
                float water = .16 + .042*wave + glint*(.2 + .5*step(.54,wave));
                emission.b += .13+.065*wave;
                if (_Contact > .5)
                {
                    float2 body = p-float2(.67,5.35);
                    body.y += .032*wave;
                    target = silhouette(float2(body.y,-body.x))*smoothstep(.28,.77,t)*(.84+.10*wave);
                }
                if (_Reservoir.y > .5 && abs(p.y-6.44)<.54)
                {
                    float2 tread = abs(frac(p*float2(7,11))-.5);
                    return .1+.26*step(.26,max(tread.x,tread.y))+.29*step(.45,abs(p.y-6.44));
                }
                if (_Reservoir.z > .5 && abs(p.x+.92)<.65)
                {
                    float depth = saturate((p.y-3.71)*.56);
                    float edge = frac((p.y+.025*depth*wave)*4.6);
                    water = lerp(.46+.28*step(.79,edge)-.21*step(edge,.23),water,depth);
                }
                else if (_Reservoir.z < .5 && abs(p.x+.92)<.35)
                {
                    float ladder = max(step(.30,abs(p.x+.92)),step(.81,frac(4*p.y)));
                    water += .58*ladder*saturate(5.0-p.y);
                }
                if (abs(p.x)>2.23 || p.y<3.71 || p.y>8.02)
                {
                    emission.b = 0;
                    return .39+.06*noiseAt(floor(p*18))-.22*step(.95,frac(p.x*2));
                }
                return water;
            }

            // 교량을 비스듬히 가로막는 두 철문을 그린다. 문 뒤쪽 난간은 가리되 앞쪽 난간은 남긴다.
            void bridgeGate(float3 eye, float3 ray, inout float3 pointOnWall, inout float light, inout float3 emission)
            {
                float facing = ray.x-1.1*ray.z;
                if (abs(facing)<.001) return;
                float distanceToGate = (1.1*(eye.z-6.44)-eye.x)/facing;
                float3 hit = eye+ray*distanceToGate;
                float2 gate = float2(hit.z-6.44,hit.y-1.04);
                if (distanceToGate<=0 || hit.z>=pointOnWall.z || abs(gate.x)>.51 || abs(gate.y)>1.04) return;
                pointOnWall = hit;
                float panelEdge = abs(abs(gate.x)-.24);
                light = .09+.29*panel(float2(panelEdge,gate.y),float2(.21,.96));
                light -= .19*step(.87,frac(gate.y*5));
                light += .35*panel(float2(panelEdge,gate.y-.52),float2(.16,.17))*step(.54,frac(gate.x*21));
                float stripe = panel(gate,float2(.47,.12));
                light *= 1-stripe;
                emission = float3(.99,.56,.03)*stripe*step(.5,frac((gate.x-gate.y*.5)*6));
                emission.r += panel(gate-float2(0,.86),float2(.09,.06));
            }

            // 보행교 양옆과 계단의 경사진 난간은 광선이 각 난간 면을 지나는 자리에서 그린다.
            float handrails(float3 eye, float3 ray, float wall)
            {
                float mask = 0;
                if (_Reservoir.y > .5)
                {
                    [unroll] for (int k=0;k<2;k++)
                    {
                        float z = 5.93+k*1.02;
                        float2 q = eye.xy+ray.xy*((z-eye.z)/ray.z);
                        float bar = min(abs(q.y-.81),abs(q.y-.42));
                        float post = abs(frac(q.x*1.2+.5)-.5);
                        if (z<wall && q.y>0 && q.y<.845) mask = max(mask,step(min(bar,post),.026));
                    }
                }
                if (_Reservoir.z > .5 && abs(ray.x)>.001)
                {
                    [unroll] for (int j=0;j<2;j++)
                    {
                        float hit = (-1.57+j*1.3-eye.x)/ray.x;
                        float2 q = eye.zy+hit*ray.zy;
                        float bar = abs(q.y-.78+.53*max(0,q.x-3.71));
                        float post = min(abs(q.x-3.46),abs(q.x-4.44));
                        if (hit>0 && q.x<wall && q.x>3.43 && q.y>0 && q.y<.815)
                            mask = max(mask,step(bar,.032)+step(post,.026)*step(q.y,.78-.53*max(0,q.x-3.71)));
                    }
                }
                return saturate(mask);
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

            // 인계실 손잡이를 쥔 채 쓰러진 사람의 윤곽을 구한다.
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

            // 서가 끝의 철제 프레임 안에 층별로 제본된 기록철과 흰색 분류표를 넣는다.
            float stacks(float2 p)
            {
                float2 cell = float2(frac(p.x)-.5,frac(p.y*2.4)-.5);
                float light = .09+.16*panel(cell,float2(.42,.44));
                float label = noiseAt(floor(p*float2(7,2.4)));
                float spine = frac(p.x*7)-.5;
                float file = panel(float2(spine,cell.y+.07),float2(.42,.31+.10*label))*step(abs(cell.x),.41);
                light += file*(.12+.27*label+.37*panel(float2(spine,cell.y-.07),float2(.32,.09)));
                light += .55*step(.46,abs(cell.y))*step(abs(cell.x),.45);
                return light;
            }

            // 유도등의 화살표는 출구를 향한 채 고정된다.
            float3 exitSign(float2 p)
            {
                float tip = stroke(float2(p.x,abs(p.y)),float2(.03,.16),float2(.19,0),.044);
                float stem = panel(p+float2(.03,0),float2(.20,.044));
                return float3(.01,.85,.30)*(panel(p,float2(.285,.285))+.27*exp(-5*dot(p,p))) + max(stem,tip);
            }

            // 열린 문 너머에는 승강기 격자문이 보인다.
            float archiveWall(float2 p, inout float3 emission)
            {
                float2 door = p-float2(1.07,1.2);
                float light = .37-.28*panel(door,float2(.99,1.24));
                if ((abs(door.x)<.85) && abs(door.y)<1.16)
                {
                    light = .22+.14*step(.5,frac(door.x*5));
                    if (_Archive.z>.5)
                    {
                        float brace = abs(abs(door.x)-abs(door.y)*.74);
                        light += .56*step(brace,.07)-.2*step(brace,.10);
                        light += .25*step(abs(door.x),.028);
                    }
                }
                float2 shelf = (p-float2(-2.55,.15))*float2(1.5,1);
                if (shelf.x>0 && shelf.x<2+_Archive.y && shelf.y>0 && shelf.y<2.5)
                    light = stacks(shelf);
                if (_Archive.w>.5 || _Placement.z>.5)
                {
                    float2 signPos = door-float2(_Placement.z>.5? -1.33:1.33,1.02);
                    light *= 1-panel(signPos,float2(.33,.34));
                    emission = exitSign(signPos);
                }
                return light;
            }

            // 계단참 벽에 등을 기댄 채 고개를 떨구고 한쪽 무릎을 세운 직원의 윤곽이다.
            float seatedWorker(float3 eye, float3 ray, inout float light)
            {
                float3 hip = float3(-.40,.16,5.47);
                float3 shoulder = float3(-.51,.62,5.30);
                float3 elbow = float3(-.33,.46,5.06);
                float3 knee = float3(-.02,.42,5.12);
                float d = limb(eye,ray,hip,shoulder,.153);
                d = min(d,limb(eye,ray,shoulder,float3(-.30,.71,5.17),.065));
                d = min(d,limb(eye,ray,float3(-.26,.73,5.13),float3(-.19,.65,5.09),.115));
                d = min(d,limb(eye,ray,hip,float3(.08,.15,5.48),.106));
                d = min(d,limb(eye,ray,float3(.08,.15,5.48),float3(.52,.08,5.39),.078));
                d = min(d,limb(eye,ray,float3(.52,.08,5.39),float3(.63,.18,5.38),.067));
                d = min(d,limb(eye,ray,hip,knee,.103));
                d = min(d,limb(eye,ray,knee,float3(.21,.08,4.86),.077));
                d = min(d,limb(eye,ray,float3(.21,.08,4.86),float3(.37,.06,4.84),.060));
                d = min(d,limb(eye,ray,shoulder,float3(-.70,.36,5.35),.074));
                d = min(d,limb(eye,ray,float3(-.70,.36,5.35),float3(-.72,.06,5.21),.057));
                float arm = min(limb(eye,ray,shoulder,elbow,.072),limb(eye,ray,elbow,float3(-.16,.13,4.94),.055));
                d = min(d,arm);
                light *= 1-.95*(1-smoothstep(0,.08,d));
                return (1-smoothstep(-.012,.012,d))*(.72+.28*smoothstep(-.01,.018,arm));
            }

            // 방화문과 잠금 표시, 층수 표지와 닷새씩 긁은 빗금을 계단참 벽에 새긴다.
            float landingWall(float2 p, float light, inout float3 emission)
            {
                float2 door = p-float2(1.10,1.10);
                light *= 1-.88*panel(door,float2(.76,1.16));
                float steel = panel(door,float2(.69,1.08));
                light += steel*(.28+.08*door.y+.04*noiseAt(floor(p*32)));
                light -= .14*panel(door,float2(.57,.95));
                light += .10*panel(door,float2(.54,.92));
                light += .42*panel(float2(door.x-.69,abs(door.y)-.76),float2(.036,.108));
                light -= .26*panel(door+float2(0,.12),float2(.64,.102));
                light += .57*panel(door+float2(0,.10),float2(.54,.038));
                float2 lockPos = door-float2(-.54,.12);
                light *= 1-panel(lockPos,float2(.088,.136));
                float shackle = step(abs(length(lockPos-float2(0,.023))-.035),.013)*step(.018,lockPos.y);
                emission += float3(.78,.73,.64)
                    * max(shackle,panel(lockPos+float2(0,.021),float2(.054,.046)));
                float2 signPos = (door-float2(0,1.43))*1.55;
                light *= 1-panel(signPos,float2(.34,.34));
                emission += exitSign(signPos.yx);

                float2 plate = p-float2(-.29,1.93);
                light *= 1-.93*panel(plate,float2(.42,.30));
                float three = max(panel(plate+float2(.06,0),float2(.026,.205)),
                    panel(float2(plate.x+.17,abs(abs(plate.y)-.09)-.09),float2(.13,.026)));
                float letter = max(panel(plate-float2(.085,0),float2(.026,.205)),
                    panel(float2(plate.x-.19,abs(plate.y-.09)-.09),float2(.13,.026)));
                light += .98*_ThirdFloor*max(three,letter);

                float2 marks = (p-float2(-.29,1.29))/float2(.35,.242);
                if (_Contact > .5 && abs(marks.x)<1.5 && abs(marks.y)<1)
                {
                    float2 group = frac(marks+float2(.5,0))-.5;
                    float cut = abs(frac((group.x-.12*group.y)*5)-.5);
                    float days = step(cut,.13)*step(abs(group.x),.39)*step(abs(group.y),.34);
                    light += .58*max(days,stroke(group,float2(-.39,-.24),float2(.39,.25),.04));
                }
                // 배관의 이음매에서 물방울이 떨어진다.
                if (_StairPipe < .5) return light;
                float2 pipe = p-float2(2.01,.75);
                if (pipe.y>0)
                {
                    light = lerp(light,.12+.47*exp(-33*abs(pipe.x+.034)),step(abs(pipe.x),.097));
                    light += .30*panel(float2(pipe.x,frac(pipe.y)-.061),float2(.13,.046));
                }
                else light += .68*panel(pipe+float2(0,.75*frac(_Progress*5)),float2(.015,.032));
                return light;
            }

            // 바닥에 나뒹구는 물병과 뜯긴 포장지, 손 옆의 열쇠와 직인함이다.
            float landingFloor(float2 p, float light, inout float3 emission)
            {
                if (_Contact < .5) return light;
                float2 shadow = (p-float2(-.21,5.38))*float2(1.12,2.14);
                light *= .18+.82*smoothstep(.48,1.16,length(shadow));
                float puddle = length(p-float2(2.01,5.64));
                light += .33*(1-smoothstep(.014,.039,abs(puddle-.23*frac(_Progress*5))));
                float2 bottle = p-float2(.79,4.76);
                bottle = mul(float2x2(.94,.34,-.34,.94),bottle);
                float glass = stroke(bottle,float2(-.135,0),float2(.08,0),.067);
                light += .62*glass-.46*stroke(bottle,float2(-.135,0),float2(.08,0),.046);
                light += .45*panel(bottle-float2(.171,0),float2(.044,.032));
                emission.b += .54*panel(bottle,float2(.052,.060));
                float2 wrap = p-float2(-.17,4.70);
                wrap.x += .37*wrap.y;
                wrap.y += .014*abs(frac(wrap.x*32)-.5);
                light += panel(wrap,float2(.126,.12))*(.49+.19*noiseAt(floor(wrap*38)));
                light -= .42*panel(wrap,float2(.086,.064));
                float2 box = p-float2(-.73,4.78);
                emission += float3(.84,.48,.08)*(panel(box,float2(.11,.096))-.56*panel(box,float2(.086,.065)));
                emission += float3(.46,.23,.04)*panel(box+float2(0,.133),float2(.11,.032));
                light += .78*panel(box+float2(0,.104),float2(.023,.03));
                float2 key = p-float2(-.61,5.02);
                emission += float3(.07,.46,1)*step(abs(key.x),.65*(.09-key.y))*step(-.075,key.y);
                light += .66*panel(key-float2(.11,-.053),float2(.079,.018));
                return light;
            }

            // 왼쪽 계단의 앞면, 디딤판과 옆면 중 광선이 처음 닿는 면을 찾는다.
            float stairFlight(float3 eye, float3 ray, inout float3 p, float light, inout float3 emission)
            {
                if (p.x>-.89) return light;
                float side = (-.89-eye.x)/ray.x;
                [loop] for (int k=0;k<8;k++)
                {
                    float height = .18*(k+1);
                    float frontZ = 3.83+.24*k;
                    float front = (frontZ-eye.z)/ray.z;
                    float top = ray.y<0 ? (height-eye.y)/ray.y : 0;
                    float3 hit = eye+ray*max(side,max(front,top));
                    if (hit.z>=min(p.z,frontZ+.24) || hit.y>height+.001) continue;
                    p = hit;
                    light = top>front ? .41 : .16;
                    if (side>max(top,front)) light = .095;
                    else light += .43*step(height-.028,hit.y)*step(top,front);
                    emission = 0;
                    break;
                }
                float2 rail = eye.zy+ray.zy*side;
                float rise = .75*(rail.x-3.83);
                float post = abs(frac((rail.x-3.83)/.84+.5)-.5);
                if (rail.x>=3.83 && rail.y<rise+1.04 && rail.y>rise)
                {
                    float bar = min(abs(rail.y-rise-1),abs(rail.y-rise-.56));
                    float mask = step(min(post,bar),.032);
                    light *= 1-mask;
                    emission = lerp(emission,float3(.79,.54,.12),mask);
                }
                return light;
            }

            float4 frag(Capture i):SV_Target
            {
                float2 pixel = floor(i.uv * float2(576,324));
                float2 v = (pixel + .5 - float2(288,162)) / 162;
                float t = _Progress;
                float frame = floor(t*70);
                float flicker = noiseAt(float2(frame, pixel.y));
                float seed = _Row*12 + _Column;
                bool pool = _Reservoir.x > .5;
                bool control = _Security.x + _Security.y > .5;
                bool archive = _Archive.x > .5;
                bool stairs = _Placement.w > .5;
                float2 grip = control ? float2(1.4,.93) : float2(-.71,.64);
                float travel = smoothstep(0, .85, t);
                float3 eye = float3(.38*sin(t*4 + seed)*(1-travel), 1.1 + .014*sin(t*35), 2.65*travel);
                float3 ray = float3(v.x + .13*sin(seed)*(1-travel), v.y-.28-.27*travel, 1.58);
                if (pool)
                {
                    eye.y += .38;
                    eye.z *= .80;
                    ray.y -= .15;
                }
                if (stairs)
                {
                    eye.y += .31*(1-travel);
                    ray.y = v.y-.10-.025*travel;
                }
                else if (archive)
                {
                    eye.y += .35;
                    ray.y = v.y-.06;
                }
                float side = ((stairs ? 2.25 : 2.75) - sign(ray.x)*eye.x) / max(abs(ray.x), .001);
                float level = (ray.y > 0 ? 3.2-eye.y : eye.y) / max(abs(ray.y), .001);
                float end = ((stairs ? 5.75 : 8.5)-eye.z)/ray.z;
                float distanceToWall = min(end, min(side, level));
                float3 p = eye + ray * distanceToWall;
                float2 tiles = abs(frac(p.xz) - .5);
                float light = .3;
                float target = 0;
                float3 emission = 0;
                if (stairs)
                {
                    float2 concrete = side<end ? p.zy : p.xy;
                    if (level < min(side,end)) concrete = p.xz;
                    float2 joints = abs(frac(concrete*float2(.8,1.5))-.5);
                    light = .28+.075*noiseAt(floor(concrete*36))-.09*step(.492,max(joints.x,joints.y));
                    if (level < min(side,end) && ray.y<0)
                        light = landingFloor(p.xz,.68*light,emission);
                    else if (end < min(side,level))
                        light = landingWall(p.xy,light,emission);
                    else light *= .58;
                    light = stairFlight(eye,ray,p,light,emission);
                    distanceToWall = (p.z-eye.z)/ray.z;
                    if (_Contact > .5)
                        target = seatedWorker(eye,normalize(ray),light)*smoothstep(.28,.77,t);
                }
                else if (level < min(end,side))
                {
                    light = .24 + .04*noiseAt(floor(p.xz)) - .13*step(.487,max(tiles.x, tiles.y));
                    if (ray.y < 0)
                    {
                        if (pool) light = reservoirFloor(p.xz,t,emission,target);
                        else light += .17*step(abs(p.x),.02)*step(.5,frac(p.z));
                    }
                    else light += 1.45 * panel(float2(p.x,frac(p.z*.4)-.5),float2(.7,.037));
                }
                else if (side < end)
                {
                    float2 bay = float2(frac(p.z*.54 + seed*.13)-.5, p.y-1.47);
                    light = .22 + .045*noiseAt(floor(float2(p.z*2,p.y*4)));
                    light -= .17*panel(bay,float2(.42,.93));
                    if (_Observation.z > .5 && p.x<0)
                    {
                        float2 opening = p.zy-float2(5.84,1.25);
                        float doorFrame = panel(opening,float2(1.21,1.25));
                        float stair = abs(opening.x)-(.88-.25*opening.y);
                        float steps = .22+.40*step(.63,frac(p.y*5.5));
                        light = lerp(light,.10+steps*step(stair,0)*step(p.y,1.7),doorFrame);
                        emission.r += .95*step(abs(stair-.035),.065)*doorFrame;
                    }
                    else if (_Placement.y > .5 ? p.x>0 : _Barrier.w>.5 && p.x<0)
                    {
                        float2 port = p.zy-float2(5.9,1.52);
                        light = lerp(light,.04,panel(port,float2(1.91,1.31)));
                        light = lerp(light,tanks(p.zy)+.17*step(.93,frac(port.x-port.y*.4)),
                            panel(port,float2(1.81,1.21)));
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
                    if (archive) light = archiveWall(p.xy,emission);
                    if (_Observation.x > .5) light = observationWindow(p.xy);
                    if (_Observation.x*_Observation.y*_Observation.z > .5)
                    {
                        float2 latch = p.xy-grip;
                        light -= .48*panel(latch,float2(.36,.12));
                        light += .76*panel(latch,float2(.28,.04));
                    }
                    if (!control && _Barrier.w>.5) light = tanks(p.xy);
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
                    if (_Reservoir.w > .5)
                    {
                        float2 lamp = p.xy - float2(0,2.65);
                        light *= 1-.91*panel(lamp,float2(.30,.22));
                        float glow = .45*exp(-6*dot(lamp,lamp)) + panel(lamp,float2(.21,.14));
                        emission = float3(1,.08,.02)*glow;
                    }
                    if (control && _Contact > .5)
                    {
                        float2 film = p.xy-float2(1.96,1.38);
                        float strip = panel(film,float2(.68,1.09));
                        float holes = step(.56,abs(film.x))*step(.37,frac(6*film.y));
                        target = silhouette(film)*smoothstep(.28,.77,t);
                        light = lerp(light,.58-.44*holes-.46*silhouette(film),strip);
                    }
                }
                if (pool)
                {
                    if (_Reservoir.y>.5 && _Placement.x>.5) bridgeGate(eye,ray,p,light,emission);
                    float bars = handrails(eye,ray,p.z);
                    light *= 1-bars;
                    emission = lerp(emission,float3(.98,.72,.10),bars);
                    target *= 1-bars;
                }
                else if (_Contact > .5 && !control && !archive && !stairs)
                {
                    float d = heat(eye,normalize(ray),grip,1);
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
