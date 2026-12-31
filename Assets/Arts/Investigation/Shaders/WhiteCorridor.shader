Shader "Investigation/WhiteCorridor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Raw Image", 2D) = "white" {}
        _Encounter ("Encounter", Float) = 0
        _Seconds ("Playback", Float) = 0
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            float _Seconds, _Encounter;
            float4 _ClipRect;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 tint : COLOR;
                float2 place : TEXCOORD1;
            };

            /// <summary>UI 정점을 화면에 투영하고 원래 위치와 UV, 색을 전달한다.</summary>
            Varyings Vert(appdata_full vertex)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(vertex.vertex);
                o.uv = vertex.texcoord.xy;
                o.tint = vertex.color;
                o.place = vertex.vertex.xy;
                return o;
            }

            /// <summary>입력 좌표마다 고정된 필름 입자 값을 반환한다.</summary>
            float Grain(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031, .103, .0973));
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }

            /// <summary>윤곽까지의 부호 있는 거리를 한 화소 폭의 불투명도로 바꾼다.</summary>
            float Ink(float d)
            {
                return saturate(.5 - d);
            }

            /// <summary>중심 기준 위치와 반쪽 크기로 사각형까지의 거리를 반환한다.</summary>
            float Box(float2 p, float2 radius)
            {
                float2 d = abs(p) - radius;
                return max(d.x, d.y);
            }

            /// <summary>양 끝의 위치와 굵기로 선분을 만들고 점에서 그 윤곽까지의 거리를 구한다.</summary>
            float Bone(float2 p, float2 a, float2 b, float r0, float r1)
            {
                float2 axis = b - a;
                float h = saturate(dot(p - a, axis) / dot(axis, axis));
                return length(p - a - h * axis) - lerp(r0, r1, h);
            }

            /// <summary>밝기에 따라 짙은 남색 그림자부터 형광등의 냉백색까지 섞어 반환한다.</summary>
            float3 Cold(float light)
            {
                return lerp(float3(.018, .046, .078), float3(.952, .986, 1), saturate(light))
                    + float3(-.08, .09, .14) * light * saturate(1 - light);
            }

            /// <summary>소실점 기준 시선이 닿는 벽, 천장, 바닥의 밝기를 구한다. depth는 방 끝까지의 거리다.</summary>
            float Hall(float2 ray, float depth)
            {
                float side = abs(ray.x) / 1.33;
                float level = abs(ray.y);
                float z = min(depth, 160 / max(.01, max(side, level)));
                float2 p = ray * (z / 160);
                float bay = frac(z * .39) - .5;
                float glow = exp(-6 * abs(bay));
                float light;

                if (z == depth)
                {
                    float door = Box(p - float2(0, .18), float2(.72, .82));
                    light = .91 - .54 * step(door, 0) + .28 * step(door, -.065);
                    light -= .47 * step(abs(p.x), .025) * step(door, 0);
                    light += .44 * step(abs(p.y + .29), .15) * step(abs(abs(p.x) - .35), .19);
                    light += .32 * step(abs(p.y + .78), .04) * step(abs(p.x), .32);
                }
                else if (side > level)
                {
                    // 같은 칸을 원근에 맞춰 반복하고 문마다 좁은 관찰창을 낸다.
                    float joint = abs(frac(z * 1.17) - .5);
                    float trim = abs(p.y - .35);
                    light = .72 + .34 * glow - .14 * p.y;
                    light -= .14 * step(.486, joint) + .1 * step(.48, abs(frac(p.y * 2) - .5));
                    light -= .29 * step(.89, p.y) + .13 * step(p.y, -.93);
                    light -= .29 * step(trim, .052) - .17 * step(trim, .021);
                    float frame = Box(float2(bay, p.y - .17), float2(.18, .825));
                    light -= .54 * step(frame, 0) - .39 * step(frame, -.02);
                    light -= .19 * step(frame, -.04) * step(.94, frac(z * 1.17));
                    float port = Box(float2(bay, p.y + .245), float2(.089, .167));
                    light -= .6 * step(port, 0) - .18 * step(port, -.018);
                    light += .45 * step(abs(p.y - .25), .015) * step(abs(bay - .1), .044);
                }
                else if (ray.y < 0)
                {
                    float lamp = Box(float2(p.x, bay), float2(.47, .076));
                    light = .66 + .24 * glow - .15 * step(.47, abs(bay));
                    light -= .25 * step(abs(abs(p.x) - 1.06), .06);
                    light -= .32 * step(lamp, .025) - .95 * step(lamp, 0);
                }
                else
                {
                    float2 seam = abs(frac(float2(p.x * 1.55, z * 1.17) + .5) - .5);
                    light = .79 + .19 * glow + .16 * exp(-3 * abs(p.x));
                    light -= .13 * step(.488, max(seam.x, seam.y)) + .25 * pow(abs(p.x) * .75, 5);
                    light -= .29 * step(abs(abs(p.x) - 1.15), .023);
                }
                return lerp(light, 1, .66 * smoothstep(1, 11, z));
            }

            /// <summary>계단 모서리 기준 발의 위치와 움켜쥐는 정도로 정강이와 네 발톱의 거리를 구한다.</summary>
            float Talons(float2 p, float curl)
            {
                float2 ankle = float2(8 + curl * 2, -34);
                float d = Bone(p, ankle, float2(22, -170), 7, 13);
                d = min(d, Bone(p, ankle, float2(4, -22), 11, 7));
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float finger = i - 1.5;
                    float2 toe = float2(21 * finger, -3 - 2 * finger * finger + finger);
                    float2 joint = float2(5 + 12 * finger, -13 - abs(finger));
                    d = min(d, Bone(p, ankle, joint, 5.4, 4.1));
                    d = min(d, Bone(p, joint, toe, 3.9, 5.8));
                    float2 hook = p - toe;
                    hook.x -= finger * .46 * hook.y - (.017 + .009 * curl) * hook.y * hook.y * sign(finger);
                    d = min(d, Bone(hook, 0, float2(0, 25 + 3 * curl - finger * finger), 5.3, .12));
                }
                return d;
            }

            /// <summary>발 윤곽과 정강이 높이로 그림자와 힘줄, 발톱의 반사광을 장면에 더한다.</summary>
            float3 ClawedFoot(float3 color, float2 p, float curl)
            {
                if (abs(p.x) > 57 || p.y > 32) return color;
                float d = Talons(p, curl);
                float rim = .36 * exp(-abs(d + 1.55) * 1.7);
                float tendon = .046 * sin(p.x * 1.15 + p.y * .12);
                float skin = (.07 + tendon + rim) * smoothstep(-128, -31, p.y);
                color *= 1 - .51 * exp(-.21 * abs(d));
                return lerp(color, Cold(skin), Ink(d));
            }

            /// <summary>계단 입구 안에서 시선이 닿는 단과 붉은 난간의 색을 계산한다.</summary>
            float3 Flight(float2 q, float grit)
            {
                float x = abs(q.x);
                float y = q.y;

                // 화면 높이로 단 번호를 역산해 한 단 안에서 앞면과 디딤판을 구분한다.
                float stepIndex = (80 - y) / (11 + y / 12);
                float scale = 1 / (1 + floor(stepIndex) / 12);
                float width = 104 * scale;
                float stair = frac(stepIndex);
                float light = .49 - .28 * smoothstep(17, 103, x) - .09 * step(.485, abs(frac(y * .06) - .5));
                if (x <= width)
                {
                    light = .38 + .21 * stair - .2 * step(.74, stair);
                    light += .35 * step(.83, stair) + .21 * step(.94, stair);
                    light += .18 * exp(-.02 * x) - .25 * pow(x / width, 5);
                }
                light *= smoothstep(-42, 54, y) * (.91 + .14 * grit);
                light *= 1 - .78 * exp(-length((q - float2(-25, 60)) * float2(.025, .19)));

                // 난간과 지주는 디딤판과 같은 깊이 비율로 좁아진다.
                float s = clamp(x / 94, .5, 1);
                float postIndex = round(6 / s - 6);
                float postScale = 6 / (6 + postIndex);
                float post = Box(float2(x - 94 * postScale, y - 177 * postScale + 132),
                    float2(3.7, 35) * postScale);
                float rail = Bone(float2(x, y), float2(94, 10), float2(47, -61), 5, 2.5);
                float edge = min(post, rail);
                float3 paint = float3(.85, .076, .032) * (.5 + .37 * s + .24 * grit);
                paint *= .42 + .58 * Ink(edge + 1.4);
                paint += .54 * Ink(abs(edge + 1.8) - .44) * step(.24, grit);
                return lerp(Cold(light), paint * smoothstep(-75, 3, y), Ink(edge));
            }

            /// <summary>복도 끝 계단에서 뒷발을 한 단 내리고 앞발의 발톱이 바닥에 걸치는 모습을 그린다.</summary>
            float3 Stairs(float2 q, float t, float approach)
            {
                float frame = Box(q, float2(106, 80));
                float grit = Grain(floor(q * .55));
                float curl = .5 - .5 * cos(2.5 * t);
                float3 color;
                if (frame <= 0)
                {
                    color = Flight(q, grit);
                    float lower = smoothstep(1, 4.5, t);
                    float2 backFoot = (q - float2(36, 9 + 18 * lower - 1.4 * curl)) / (.62 + .08 * approach);
                    backFoot.x *= -1;
                    color = ClawedFoot(color, backFoot, 1 - curl);
                }
                else
                {
                    color = Cold(Hall(q, 2)) * (1 - .58 * Ink(abs(frame - 4) - 3));
                    if (q.y > 80)
                    {
                        float falloff = exp(-.024 * (q.y - 80));
                        float reflection = exp(-abs(abs(q.x) - 94 + 5 * grit) * .14);
                        color *= 1 - falloff * (.42 + .29 * exp(-abs(q.x) * .018));
                        color += float3(.56, .025, 0) * reflection * falloff;
                    }
                }
                if (q.y >= -80) color = ClawedFoot(color, q - float2(-26, 64 + curl), curl);
                return color;
            }

            /// <summary>배관 중심에서의 위치에 따라 관의 금속 반사와 연결부, 수면의 그림자를 입힌다.</summary>
            float3 Pipe(float3 color, float2 p, float radius)
            {
                float x = p.x / radius;
                float y = p.y + 4 * x * x;
                float collar = abs(frac((y + 20) / 79) - .5);
                float band = step(.42, collar);
                float d = max(abs(p.x) - radius - band * 3, y);
                float light = .24 + .24 * band + .47 * exp(-4 * abs(x + .42));
                light += .35 * exp(-24 * abs(x - .8)) - .39 * step(.475, collar);
                light -= .19 * step(.19, x) + .18 * step(-5, y);
                color *= 1 - .39 * exp(-.08 * max(0, d));
                return lerp(color, Cold(light), Ink(d));
            }

            /// <summary>발목에서 벌어진 네 발가락의 방향을 따라 막의 가장자리와 젖은 뼈의 색을 구한다.</summary>
            float3 WebbedFoot(float3 color, float2 p, float spread)
            {
                if (Box(p - float2(3, 15), float2(86, 71)) > 0) return color;
                p.x += max(p.y, 0) * .32;
                float angle = p.x / max(1, p.y * spread);
                float gap = frac(angle + .5) - .5;
                float scallop = 58 - 7 * angle * angle - 16 * (1 - 4 * gap * gap);
                float web = Ink(max(abs(p.x) - 1.5 * p.y * spread, p.y - scallop));
                float3 membrane = lerp(float3(.18, .39, .42), float3(.63, .85, .77), abs(gap) * 1.7);
                membrane += .29 * Ink(abs(p.y - scallop + 1) - .75);
                color = lerp(color, membrane, .87 * web);

                float2 heel = float2(-14, -18);
                float d = min(Bone(p, float2(22, -30), heel, 8, 5.2), Bone(p, heel, 0, 7, 9));
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float finger = i - 1.5;
                    float y = 60 - 7 * finger * finger;
                    float2 toe = float2(finger * spread, 1) * y;
                    float2 joint = toe * float2(.39, .54);
                    d = min(d, Bone(p, 0, joint, 6, 4.2));
                    d = min(d, Bone(p, joint, toe, 4.2, 5.6));
                    d = min(d, Bone(p, toe, toe + float2(6 * finger, 14), 3.6, .2));
                }
                float glint = .28 * exp(-abs(d + 2.3)) + .18 * Grain(floor(p));
                float3 skin = float3(.5, .53, .44) + glint - .14 * Ink(d + 4.3);
                skin += .29 * exp(-abs(gap - .042) * 19) * smoothstep(1, 18, p.y);
                skin *= smoothstep(-38, -15, p.y) * (.34 + .66 * Ink(d + 1.2));
                color *= 1 - .64 * exp(-abs(d) * .32);
                return lerp(color, skin, Ink(d));
            }

            /// <summary>낮은 시선의 통로와 수면 반사를 그리고 배관 쪽에서 파문과 발이 가까워지는 색을 구한다.</summary>
            float3 Flood(float2 p, float t, float approach)
            {
                float2 q = p - float2(151, 72);
                float bank = max(15, abs(q.x) * .36);
                float2 source = float2(279, 136);
                float2 delta = (p - source) * float2(1, 2.68);
                float radius = length(delta);
                float ripple = frac(radius * .023 - t * .63);
                float wave = sin(.048 * p.x + 2 * t + 1.6 * sin(p.y * .41));
                wave += sin(p.y * 1.37 + sin(p.x * .05 + t) + .91 * t);
                wave += .75 * (Grain(floor(p * float2(.12, 1))) - .5);
                float distortion = wave + .58 * sin(ripple * 6.283);
                float3 color;
                if (q.y > bank + .58 * wave)
                {
                    float reflection = q.x + 12 * distortion;
                    float gleam = exp(-.037 * abs(reflection)) + .39 * exp(-.044 * abs(reflection - 136));
                    float strength = 1 - smoothstep(158, 291, radius);
                    float crest = (1 - smoothstep(.014, .081, abs(ripple - .44))) * strength;
                    float trough = (1 - smoothstep(.02, .15, abs(ripple - .33))) * strength;
                    color = float3(.053, .17, .2) * (.88 + .19 * distortion);
                    color += float3(.68, .84, .85) * gleam * (.58 + .19 * wave);
                    color += .28 * exp(-.094 * abs(bank - q.y));
                    color *= 1 - .66 * trough;
                    color += float3(.57, .81, .84) * crest * (.72 + .18 * wave);
                }
                else color = Cold(Hall(float2(q.x, q.y * (q.y > 0 ? 2.05 : 1)), 11));
                color = Pipe(color, p - float2(303, 136), 9);
                color = Pipe(color, p - float2(346, 165), 21);
                color = Pipe(color, p - float2(399, 183), 13);

                float2 foot = p - source + float2(21 + 11 * approach, -20 - 8 * approach);
                foot.y += sin(2.6 * t) * 1.6;
                float wet = smoothstep(21, 35, -foot.y);
                foot.x += wet * 1.5 * distortion;
                color *= 1 - .59 * exp(-length((foot - float2(-22, 52)) * float2(.015, .05)));
                float3 skin = WebbedFoot(color, foot, .81 + .06 * sin(1.9 * t));
                return lerp(skin, color, wet * (.68 + .13 * wave));
            }

            /// <summary>렌즈를 기준으로 카메라와 벽 고정대를 그리고 시간이 흘러도 붉은 작동등을 유지한다.</summary>
            float3 Camera(float3 color, float2 p, float t)
            {
                float mount = min(Box(p - float2(19, 59), float2(11, 36)),
                    Bone(p, float2(26, 82), float2(69, 82), 7, 5));
                mount = min(mount, Bone(p, float2(69, 82), float2(76, 55), 9, 6));
                color = lerp(color, Cold(.23 + .34 * Ink(abs(mount + 2) - .8)), Ink(mount));
                float tilt = .33 + .04 * sin(1.3 * t);
                float2 q = p - float2(94, 60);
                q = float2(dot(q, float2(cos(tilt), sin(tilt))), dot(q, float2(-sin(tilt), cos(tilt))));
                float body = Box(q + float2(6, 1), float2(50, 23));
                float hood = Box(q + float2(0, 24), float2(59, 4));
                float metal = .23 + .53 * step(q.y, 13) + .22 * step(q.y, -17);
                metal -= .31 * step(abs(q.x + 30), 13) * step(.55, frac(q.x * .25)) * step(abs(q.y), 8);
                metal -= .29 * Ink(abs(q.x - 1) - .7) + .16 * Ink(abs(q.y + 19) - 1);
                metal += .24 * Ink(abs(q.y - 13) - 1);
                color = lerp(color, Cold(metal * Ink(body + 2)), Ink(body));
                color = lerp(color, Cold(.28 + .66 * step(q.y, -25)), Ink(hood));

                float2 face = q - float2(28, 0);
                float window = Box(face, float2(22, 22));
                color = lerp(color, Cold(.046 + .25 * Ink(abs(window + 2) - .65)), Ink(window));
                float lens = length(face * float2(1.12, 1));
                float glass = .11 + .39 * Ink(abs(lens - 15) - 1.4) - .12 * Ink(lens - 10);
                glass += .13 * Ink(abs(lens - 17) - 1.5) * step(face.y, 0);
                glass += .83 * Ink(length(face + float2(4, 5)) - 3);
                glass += .29 * Ink(abs(lens - 9) - .8) * step(0, face.y);
                color = lerp(color, Cold(glass), Ink(lens - 18));
                float lamp = length(face - float2(16, -15));
                color = lerp(color, float3(1, .031, .014), Ink(lamp - 4.5));
                color += float3(1, .086, .03) * exp(-.102 * lamp) * (.84 + .15 * sin(4 * t));
                return color + .7 * Ink(lamp - 1.7);
            }

            /// <summary>손바닥 기준 위치와 굽힘 값으로 손목부터 다섯 손가락 끝까지의 거리를 반환한다.</summary>
            float ShadowHand(float2 p, float bend)
            {
                float d = Bone(p, float2(67, 80), float2(16, 22), 12, 9);
                d = min(d, Bone(p, float2(12, 16), 0, 13, 19));
                d = min(d, Bone(p, float2(-5, 6), float2(-23, 6), 8, 4.6));
                d = min(d, Bone(p, float2(-23, 6), float2(-44, 17 + bend), 4.6, .4));
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float finger = i - 1.5;
                    float2 joint = float2(17 * finger - 6, -39 + 5 * finger * finger);
                    float2 tip = float2(24 * finger - 16 + bend, -68 + 10 * finger * finger);
                    d = min(d, Bone(p, float2(10 * finger, -5), joint, 5.2, 3.6));
                    d = min(d, Bone(p, joint, tip, 3.8, .42));
                }
                return d;
            }

            /// <summary>감시 영상 좌표와 재생 시간으로 직원의 뒷모습과 목덜미에 다가오는 손 그림자를 그린다.</summary>
            float3 LiveFeed(float2 p, float t, float approach)
            {
                float noise = Grain(float2(floor(p.y), floor(16 * t)));
                p.x += (noise - .5) * 1.5;
                float light = .49 + .45 * Hall(p - float2(-10, -23), 8);

                float2 q = p + float2(28, 0);
                float neck = Box(q, float2(12, 18));
                float2 hair = q + float2(0, 26);
                hair.x *= 1 + .017 * max(0, hair.y - 4);
                float head = length(hair * float2(1, .86)) - 22;
                float ear = length((float2(abs(q.x), q.y) - float2(20, -17)) * float2(1.71, 1)) - 7;
                float collar = Box(float2(q.x, q.y - 15 - .26 * abs(q.x)), float2(22, 6));
                float coat = Bone(float2(abs(q.x), q.y), float2(0, 30), float2(39, 46), 18, 15);
                coat = min(coat, Box(q - float2(0, 70), float2(53 + .14 * (q.y - 46), 24)));
                light = lerp(light, .53, Ink(min(neck, ear)));
                head += (Grain(floor(q * float2(.67, .38))) - .5) * 2;
                light = lerp(light, .07 + .18 * Ink(abs(head + 2) - 1), Ink(head));
                float fabric = .31 - .18 * Ink(abs(abs(q.x) - 39 + .21 * (q.y - 45)) - 1);
                fabric += .14 * Ink(abs(q.y - 40 + abs(q.x) * .17) - 1);
                light = lerp(light, fabric, Ink(coat));
                light = lerp(light, .13 + .39 * Ink(abs(collar + 2) - .8), Ink(collar));

                float2 hand = p - float2(47 - 24 * approach, 27 - 13 * approach + 1.5 * sin(t * 2));
                float d = ShadowHand(hand, 4 * sin(2.3 * t));
                light = lerp(light + .41 * exp(-.43 * abs(d)), .007, Ink(d));
                light *= .84 + .16 * step(.5, frac(p.y * .5));
                light += .071 * (noise - .5) + .13 * exp(-.14 * abs(p.y + 85 - 170 * frac(t * .27)));
                return float3(.011, .05, .06) + float3(.59, 1, .83) * light;
            }

            /// <summary>복도 한쪽에 감시 카메라를 두고 비스듬히 놓인 모니터 안에만 실시간 영상을 비춘다.</summary>
            float3 Surveillance(float2 p, float t, float approach)
            {
                float3 color = Cold(Hall(p - float2(111, 132), 10));
                if (p.x < 164 && p.y < 130) color = Camera(color, p, t);
                float2 q = p - float2(310, 141);
                q.y *= 1 - q.x * .00085;
                q.x -= .042 * q.y;
                float body = Box(q, float2(124, 88));
                color = lerp(color, Cold(.18 + .25 * step(q.x, -15)), Ink(Box(q - float2(0, 102), float2(20, 17))));
                if (body > 0) return color * (1 - .64 * exp(-.069 * body));
                float light = .19 + .41 * Ink(abs(body + 3) - .8) - .13 * Ink(body + 7);
                if (q.x > 98)
                {
                    light += .26 * step(.53, frac(q.y * .21)) * step(abs(q.y + 43), 24);
                    float knob = length(float2(q.x - 111, abs(q.y - 21) - 15));
                    light += .36 * Ink(knob - 9) - .24 * Ink(knob - 7);
                    light += .8 * Ink(Box(q - float2(111, 66), float2(5, 2)));
                }
                float2 screen = q + float2(10, 0);
                screen *= 1 + dot(screen, screen) * .0000035;
                float glass = Box(screen, float2(103, 76));
                if (glass > 0) return Cold(light + .35 * Ink(abs(glass - 3) - 1));
                return LiveFeed(screen, t, approach) * (.53 + .47 * smoothstep(0, 8, -glass));
            }

            /// <summary>선택한 장면의 경과 시간과 UI 정점 정보를 사용해 마스크와 색 공간을 반영한 화소를 반환한다.</summary>
            float4 Frag(Varyings input) : SV_Target
            {
                float t = _Seconds;
                float approach = smoothstep(0, 6, t);
                float2 pixel = float2(input.uv.x, 1 - input.uv.y) * float2(440, 256);
                float2 view = pixel - float2(220, 128);
                float2 p = pixel - view * (.064 * approach + .004 * sin(t * 1.94));
                p += float2(1.3 * sin(t * 1.12), .91 * sin(t * 2.31));

                float3 color;
                [branch] if (_Encounter < .5)
                    color = Stairs(p - float2(220, 116), t, approach);
                else if (_Encounter < 1.5)
                    color = Flood(p, t, approach);
                else
                    color = Surveillance(p, t, approach);

                float2 uv = view / float2(220, 128);
                float vignette = dot(uv, uv);
                color *= 1 - .122 * vignette * vignette;
                color += .065 * (Grain(floor(pixel) + floor(t * 18)) - .5);
                color = saturate(color);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                float4 output = float4(color, 1) * input.tint;
                #ifdef UNITY_UI_CLIP_RECT
                    output.a *= UnityGet2DClipping(input.place, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(output.a - .001);
                #endif
                return output;
            }
            ENDCG
        }
    }
}
