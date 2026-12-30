Shader "EyeMaze/Title/Threshold"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Seconds ("Playback", Float) = 0
        _Hold ("Skip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            float _Seconds, _Hold;

            float Hash(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031, .103, .0973));
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }

            float Noise(float2 p)
            {
                float2 a = floor(p), b = frac(p);
                b *= b * (3 - 2 * b);
                return lerp(lerp(Hash(a), Hash(a + float2(1,0)), b.x),
                            lerp(Hash(a + float2(0,1)), Hash(a + 1), b.x), b.y);
            }

            float Box(float2 p, float2 radius)
            {
                float2 edge = abs(p) - radius;
                return max(edge.x, edge.y);
            }

            float Limb(float2 p, float2 a, float2 b, float r0, float r1)
            {
                float2 axis = b - a;
                float h = saturate(dot(p - a, axis) / dot(axis, axis));
                return length(p - a - h * axis) - lerp(r0, r1, h);
            }

            // 어깨와 골반은 반대쪽으로 돌고 앞으로 나온 다리의 무릎이 올라온다.
            float Runner(float2 p, float t)
            {
                float stride = t * 10.472 - 2.41;
                float swing = sin(stride);
                float lift = .038 * swing * swing;
                float2 waist = float2(.043 * swing, .938 + lift);
                float2 chest = float2(-.028 * swing, 1.376 + lift);
                float2 head = chest + float2(-.034 + .014 * cos(stride), .278);
                float d = Limb(p, waist, chest, .135, .185);
                d = min(d, Limb(p, chest, head, .103, .065));
                d = min(d, length((p - head) * float2(1.19, .87)) - .119);
                [unroll] for (int side = -1; side <= 1; side += 2)
                {
                    float reach = side * swing;
                    float2 hip = waist + float2(side*.088, 0);
                    float2 knee = float2(side * (.104 - .04 * reach), .506 + .164 * reach);
                    float2 heel = float2(side * .086 + .044*swing, .085 + .342 * saturate(side * cos(stride)));
                    d = min(d, Limb(p, hip, knee, .094, .068));
                    d = min(d, Limb(p, knee, heel, .067, .036));
                    d = min(d, Limb(p, heel, heel + float2(.041 * side, -.046), .044, .047));

                    float2 shoulder = chest + float2(side * .173, -.044 - reach*.03);
                    float2 elbow = shoulder + float2(side * (.126 + reach*.06), -.302 + .042*reach);
                    float2 hand = elbow + float2(-side * (.04 - reach*.15), -.128 - reach*.258);
                    d = min(d, Limb(p, chest, shoulder, .163, .099));
                    d = min(d, Limb(p, shoulder, elbow, .082, .054));
                    d = min(d, Limb(p, elbow, hand, .057, .031));
                    d = min(d, Limb(p, hand, hand + float2(.019 * side, -.092), .046, .029));
                }
                return d;
            }

            // 인물의 발 아래에서만 검은 물이 번진다.
            float Chase(float2 p, float t, float grain)
            {
                float light = .974;
                float2 water = p * float2(1, 5.8);
                float pool = length(water) + .087 * grain;
                light -= .36 * exp(-pool * 2.1);
                light -= .14 * (1 - smoothstep(.21, 1.05, pool)) * sin(61 * pool - 21 * t);
                if (abs(p.x) > .83 || abs(p.y) > 1.93) return light;
                float2 body = float2(p.x, abs(p.y));
                float smear = Noise(float2(p.y * 76, floor(t * 23)));
                body.x += (.5 - smear) * (.032 + .12 * step(p.y, 0));
                float edge = Runner(body, t) + .018 * grain;
                float ink = 1 - smoothstep(-.007, .018, edge);
                float shadow = .31 * exp(-max(0, edge) * 19);
                float opacity = p.y > 0 ? 1 : .39 * saturate(1 + p.y);
                return lerp(light, .018, saturate(ink + shadow) * opacity);
            }

            // 문의 좌표는 폭 96cm, 높이 210cm다. 손잡이는 손잡이 축을 중심으로 아래로 꺾인다.
            float Leaf(float2 p, float t)
            {
                float2 wood = p * float2(89, 5);
                wood.x += 1.3 * Noise(wood * float2(.11, .37));
                float grain = Noise(wood) + .52 * Noise(wood * 3.4);
                float value = .224 + .087 * grain + .031 * p.y;
                float2 panel = float2(abs(p.x) - .175, p.y - (p.y > .96 ? 1.48 : .46));
                float bevel = Box(panel, float2(.14, p.y > .96 ? .425 : .325));
                value += .051 * step(bevel, -.021);
                value -= .18 * step(abs(bevel), .01);
                value += .127 * step(abs(bevel - .015), .003);
                value -= .093 * step(.45, abs(p.x));

                float2 lock = p - float2(.385, 1.007);
                float radius = length(lock);
                if (radius < .049) value = radius < .043 ? .56 + lock.y * 5 : .09;
                float turn = .6 * smoothstep(6.68, 6.93, t) * (1 - smoothstep(7.13, 7.4, t));
                float2 arm = float2(-cos(turn), -sin(turn));
                float2 metal = float2(dot(lock, arm), dot(lock, float2(arm.y, -arm.x)));
                if (Box(metal - float2(.068, -.016), float2(.086, .021)) < 0) value *= .4;
                if (Box(metal - float2(.068, 0), float2(.081, .014)) < 0)
                    value = .39 + .55 * smoothstep(-.007, .009, metal.y);
                return value;
            }

            // 1인칭 시선과 경첩을 중심으로 도는 문짝의 교점을 문틀에 맞춰 가린다.
            float Door(float2 ray, float t, float grain)
            {
                bool inside = t > 7.83;
                float approach = saturate((6.64 - t) / 2.4);
                float enter = smoothstep(7.17, 7.82, t);
                float distanceToDoor = inside ? 2.55 - .125 * (t - 8) : 1.06 + 7.45 * approach - .975 * enter;
                float angle = 1.516 * smoothstep(6.97, 7.55, t) * (1 - smoothstep(8.11, 8.5, t));
                float lookDown = smoothstep(6.05, 6.75, t) * (1 - enter);
                float2 aim = float2(.179 * lookDown + .61 * approach, 1.097 - .067 * lookDown + .17 * approach);
                if (inside) aim = float2(.054, 1.066);
                else aim.x -= 12 * (1 - smoothstep(4.07, 4.6, t));
                ray.x *= inside ? -1 : 1;
                float2 p = aim + ray * distanceToDoor;
                float edge = Box(p - float2(0, 1.05), float2(.48, 1.05));
                float light = inside ? .025 : .977;
                if (!inside)
                {
                    light -= .34 * exp(-length(p * float2(.76, 9)));
                    light -= .11 * exp(-length(p * float2(.6, 1.14)));
                }
                if (edge > .068 || p.y < 0) return light;
                if (edge > 0) return (abs(edge - .047) < .004 ? .44 : .133) * (inside ? .27 : 1);

                float depth = sin(angle) * (inside ? -1 : 1);
                float denom = cos(angle) - ray.x * depth;
                float u = (p.x + .48) / max(.001, denom);
                float2 local = float2(u - .48, p.y + ray.y * u * depth);
                if (u > .96 || local.y < 0 || local.y > 2.1)
                {
                    if (!inside) return .013;
                    float2 runner = p + ray * (1.88 - (t - 7.83) * 2.11);
                    return Chase(runner - float2(.062, .14), t, grain);
                }
                float value = Leaf(local, t);
                if (!inside) return value * (.96 - .414 * sin(angle));
                float leak = exp(123 * edge);
                float under = 1 - smoothstep(.002, .018, p.y);
                return value * .294 + .38 * leak + .45 * under;
            }

            float Impact(float t)
            {
                return t < 0 ? 0 : sin(68 * t) * exp(-21 * t);
            }

            // 기존 전환 그림의 오른쪽 위에 ESC와 누른 시간을 표시한다.
            float Skip(float2 p, float light)
            {
                float r = length(p);
                if (r > 1) return light;
                if (r > .84 && r < .937)
                {
                    float angle = atan2(p.x, p.y) * .159155;
                    return frac(angle) <= _Hold ? 1 : .47;
                }
                float2 cell = float2(floor(p.x * 10.3 + 6.5), floor(p.y * 10.3 + 2.5));
                if (abs(cell.y - 2) > 2 || abs(cell.x - 6) > 6) return .073;
                float x = fmod(cell.x, 5);
                bool bar = x < 3 && (cell.y == 0 || cell.y == 4 || (cell.y == 2 && cell.x < 9));
                bool stem = cell.x == 0 || cell.x == 10 || (cell.x == 5 && cell.y == 3) || (cell.x == 7 && cell.y == 1);
                return bar || stem ? .95 : .073;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Seconds;
                float2 uv = (input.uv - .5) * float2(1.77778, 1);
                float grain = Hash(floor(uv * 839) + floor(t * 24)) - .5;
                float turn = smoothstep(3.86, 4.32, t);
                float run = 1 - smoothstep(6.15, 6.74, t);
                float shake = .066 * Impact(t - 8.5) + .023 * (Impact(t - 9.48) + Impact(t - 10.06));
                float roll = .024 * sin(t * 10.67) * run - .139 * sin(3.14159 * turn) + shake;
                float2 ray = uv * 1.12;
                ray += float2(-ray.y, ray.x) * roll;
                ray += float2(.019 * sin(10.7*t), .023 * cos(21.4*t)) * run;
                ray.y += shake + .012 * sin(4.7*t);
                float light;
                if (t < 4.2)
                {
                    float reach = saturate((4.04 - t) / 2.58);
                    float distanceToRunner = 1.58 + reach * 5.75;
                    float2 p = ray * distanceToRunner + float2(turn * 6.8 - .15 * reach, 1.16);
                    p.x += 9.6 * (1 - smoothstep(.83, 1.89, t));
                    light = Chase(p, t, grain);
                    light = lerp(.97, light, smoothstep(.98, 1.84, t));
                }
                else light = Door(ray, t, grain);

                float vignette = dot(uv, uv);
                light *= 1 - .28 * vignette * vignette;
                light += (.043 + .036 * light) * grain;
                light *= smoothstep(.08, .71, t) * (1 - smoothstep(10.42, 11.46, t));
                light *= smoothstep(0, .165, abs(t - 7.83));
                if (_Hold > 0 || (t > .68 && t < 3.15))
                    light = Skip((uv - float2(.814, .425)) * 22, light);
                float3 rgb = saturate(float3(.962, .984, 1) * light);
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = SRGBToLinear(rgb);
                #endif
                return half4(rgb, 1);
            }
            ENDHLSL
        }
    }
}
