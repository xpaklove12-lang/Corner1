Shader "EyeMaze/NadiaMazeIdle"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portrait", 2D) = "white" {}
        _BasePortrait ("Portrait Without Fringe", 2D) = "white" {}
        _Lids ("Eyelids", 2D) = "white" {}
        _Fringe ("Front Hair", 2D) = "black" {}
        _Motion ("Nadia Lift Curves", 2D) = "black" {}
        [HideInInspector] _Reflection ("Pupil reflection", Float) = 0
        _FringeStrength ("Front Hair Strength", Range(0,2)) = 1
        [HideInInspector] _Idle ("Idle", Vector) = (0,0,0,0)
        [HideInInspector] _Bow ("Head pitch", Float) = 0
        [HideInInspector] _CoverTint ("Cover portrait", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float4 motion : TEXCOORD4;
                float4 strands : TEXCOORD5;
                float2 eye : TEXCOORD6;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            TEXTURE2D(_Lids);
            SAMPLER(sampler_Lids);
            TEXTURE2D(_Fringe);
            SAMPLER(sampler_Fringe);
            TEXTURE2D(_Motion);
            SAMPLER(sampler_Motion);
            TEXTURE2D(_BasePortrait);
            SAMPLER(sampler_BasePortrait);
            CBUFFER_START(UnityPerMaterial)
                float4 _Idle;
                float _Bow;
                float _Reflection;
                float4 _CoverTint;
                float4 _EntryLine;
                float4x4 _WorldToPortrait;
                float _FringeStrength;
            CBUFFER_END

            static const float2 PortraitSize = float2(1363,2048);

            float2 HairOffset(float2 p, float4 strands)
            {
                float side = p.x - 694;
                float distanceX = abs(side);
                float tip = smoothstep(580,870,p.y);
                float outer = smoothstep(208-48*tip,330-103*tip,distanceX);
                float weight = outer * smoothstep(180,710,p.y) * (1-smoothstep(892,950,p.y));
                float2 curl = side < 0 ? strands.xz : strands.yw;
                return weight * lerp(float2(24,-6)*curl.x, float2(20,3)*curl.y, tip);
            }

            float2 HeadOffset(float2 p)
            {
                // Cubism 고개 들기의 중앙 두 열은 같은 높이로 움직인다.
                float weight = 1-smoothstep(100,420,abs(p.x-669));
                float pitch = smoothstep(163,376,p.y) * lerp(40,43,smoothstep(376,589,p.y));
                return float2(0,_Bow*weight*pitch*(1-smoothstep(589,1015,p.y)));
            }

            Varyings vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                // 30fps 곡선 451개를 두 줄에 저장한다. 알파 채널도 모션 값이다.
                float u = (_Idle.z * 450 + .5) / 451;
                float4 motion = SAMPLE_TEXTURE2D_LOD(_Motion,sampler_Motion,float2(u,.75),0);
                float4 strands = SAMPLE_TEXTURE2D_LOD(_Motion,sampler_Motion,float2(u,.25),0);
                motion.xy *= _Idle.y;
                motion.zw = (motion.zw*255-128) * (_Idle.w/127);
                strands = (strands*255-128) * (_Idle.w/127);
                if (_CoverTint.a > 0)
                {
                    float3 world = TransformObjectToWorld(input.positionOS.xyz);
                    input.uv = mul(_WorldToPortrait, float4(world,1)).xy;
                    Varyings cover = CommonUnlitVertex(input);
                    cover.motion = motion;
                    cover.strands = strands;
                    cover.eye = input.positionOS.xy;
                    cover.color = input.color;
                    return cover;
                }
                // 원화 외곽에 맞춘 메시도 이동해 바깥 잔머리가 잘리지 않게 한다.
                float2 offset = HairOffset(float2(input.uv.x, 1-input.uv.y)*PortraitSize,strands) * float2(1,-1);
                offset += HeadOffset(float2(input.uv.x, 1-input.uv.y)*PortraitSize)*float2(1,-1);
                input.positionOS.xy += offset / 210.0;
                input.uv += offset / PortraitSize;
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.motion = motion;
                output.strands = strands;
                output.color = input.color * unity_SpriteColor;
                return output;
            }

            // 회전한 2x2 격자로 펜선을 읽고 확대 시에는 윤곽을 따르는 방향으로 계단을 다듬는다.
            half4 SampleInk(TEXTURE2D_PARAM(tex, smp), float2 uv, float2 texel, float2 footprint)
            {
                float pixelSize = max(footprint.x,footprint.y);
                float zoom = 1-smoothstep(.45,1.35,pixelSize);
                float2 span = max(footprint, 1.35+.55*zoom) * texel;
                float2 a = float2(.375, .125) * span;
                float2 b = float2(-.125, .375) * span;
                half4 left = SAMPLE_TEXTURE2D_LOD(tex,smp,uv-a,0);
                half4 right = SAMPLE_TEXTURE2D_LOD(tex,smp,uv+a,0);
                half4 bottom = SAMPLE_TEXTURE2D_LOD(tex,smp,uv-b,0);
                half4 top = SAMPLE_TEXTURE2D_LOD(tex,smp,uv+b,0);
                half4 ink = (left + right + bottom + top) * .25;

                // 검은 앞머리의 경계는 알파에, 흰 바탕의 눈매는 명도에 담겨 있다.
                float da = (right.r-left.r) - (right.a-left.a);
                float db = (top.r-bottom.r) - (top.a-bottom.a);
                float2 normal = float2(3*da-db,da+3*db);
                float contrast = dot(normal,normal);
                float2 tangent = float2(-normal.y,normal.x) * rsqrt(contrast + .01) * texel * (1+.25*zoom);
                half4 along = (SAMPLE_TEXTURE2D_LOD(tex,smp,uv+tangent,0)
                             + SAMPLE_TEXTURE2D_LOD(tex,smp,uv-tangent,0)) * .5;
                ink = lerp(ink,along,.36 * saturate(contrast) * saturate(2-pixelSize));
                // 확대할 때만 검은 선의 경사를 되살려 가는 속눈썹이 흐려지지 않게 한다.
                return lerp(ink,smoothstep(.14,.86,ink),.68*zoom);
            }

            half4 ReadLid(float index, float2 patchUV, float2 footprint)
            {
                float2 cell = float2(fmod(index,2),floor(index*.5));
                float2 margin = float2(1.6,1.6)/float2(384,128);
                float2 uv = (cell+clamp(patchUV,margin,1-margin))/float2(2,16);
                return SampleInk(TEXTURE2D_ARGS(_Lids,sampler_Lids),float2(uv.x,1-uv.y),1.0/float2(768,2048),min(footprint,2.8));
            }

            // 원화에서 잰 좌우 눈의 윗선과 연필선만 보정한다. 양 끝은 기존 눈꼬리에 섞는다.
            half3 SmoothUpperLid(half3 ink, float2 p, float closed, float aa)
            {
                bool right = p.x > 700;
                float x = (p.x - (right ? 806 : 595)) / 50;
                if (abs(x) > 1 || p.y < 489 || p.y > 550) return ink;
                float4 basis = float4(1,x,x*x,x*x*x);
                float4 openFold = right ? float4(500.3,-3.5,5.5,-17.7) : float4(504.4,-2.8,11.4,28);
                float4 shutFold = right ? float4(535.9,-7.2,-8.1,-1.3) : float4(538.6,4.9,-18.5,21.3);
                float crease = dot(lerp(openFold,shutFold,closed),basis);
                float foldSpan = right ? smoothstep(758,772,p.x)*(1-smoothstep(819,827,p.x))
                                       : smoothstep(573,583,p.x)*(1-smoothstep(618,631,p.x));
                float dist = abs(p.y-crease);
                float width = right ? 1.56 : 1.95;
                float pencil = lerp(.06,1,smoothstep(width-aa-.45,width+aa+.45,dist));
                ink = lerp(ink,pencil.xxx,.86*foldSpan*(1-smoothstep(3.3,4.6,dist)));

                // 눈을 감으면서 원래의 깜박임 프레임으로 이어지게 한다.
                float4 arc = right ? float4(509.1,-4.2,10,-2.8) : float4(512.1,2.2,21.3,8.5);
                float edge = dot(arc,basis) + (right ? 9.5 : -8.9)*x*x*x*x;
                float halfway = dot(right ? float4(526.5,-7.6,3.2,-1.4) : float4(529.7,6.5,3.8,2.3),basis);
                edge = lerp(edge,halfway,saturate(closed*2));
                float d = p.y-edge;
                float amount = (1-smoothstep(.67,.93,abs(x)))*(1-smoothstep(.05,.42,closed));
                float upper = 1-smoothstep(-aa,aa,d);
                return lerp(ink,upper.xxx,amount*(1-smoothstep(2.5,4.3,abs(d))));
            }

            half4 DrawEntry(float2 eye, half4 background)
            {
                if (_EntryLine.z <= 0) return background;
                float span = _EntryLine.z;
                float opening = _EntryLine.y;
                float x = saturate(abs(eye.x)/span);
                // 원화의 위아래 펜선과 같은 곡선으로 노출 영역을 자른다.
                float arch = saturate(cos(x*1.57079633));
                float height = (1-x*x)*(960-140*x*x) + (eye.y>0 ? 40:24)*pow(arch,.45) + 36*pow(arch,18);
                float d = abs(eye.y) - opening*height*span/1530;
                float tip = abs(eye.x) - span*_EntryLine.x;
                float dist = length(max(float2(tip,d),0)) + min(max(tip,d),0);
                float aa = max(.0001,fwidth(eye.y)*.65);
                float width = _EntryLine.w*.5*(1+.09*sin(eye.x*4)-.22*x);
                float ink = (1-smoothstep(width-aa,width+aa,abs(dist)))*saturate(_EntryLine.x*100);
                half4 result = lerp(background,half4(.89,.82,.68,1),ink);
                result.a *= smoothstep(-width-aa,-width+aa,dist);
                result.a *= 1-smoothstep(.978,1,opening);
                return result;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 원화의 허리는 고정하고 어깨와 머리의 이동 폭을 다르게 둔다.
                float2 size = PortraitSize;
                float2 p = float2(input.uv.x, 1-input.uv.y) * size;
                if (_Bow > 0)
                {
                    float2 target = p;
                    [unroll] for (int j=0;j<5;j++) p = target-HeadOffset(p);
                    if (p.y < 0 && _CoverTint.a <= 0) discard;
                }
                p -= HairOffset(p,input.strands);
                float shoulders = smoothstep(825,1040,p.y)*(1-smoothstep(1195,1820,p.y));
                p.y += 14.5*input.motion.x*shoulders;
                p.x -= (p.x-694)*.011*input.motion.y*shoulders;
                input.uv = float2(p.x/size.x, 1-p.y/size.y);
                float2 footprint = fwidth(p);
                if (_CoverTint.a > 0 && (any(input.uv < 0) || any(input.uv > 1))) return DrawEntry(input.eye,input.color);
                half4 face = SampleInk(TEXTURE2D_ARGS(_BasePortrait,sampler_BasePortrait),input.uv,1.0/size,footprint);
                float2 patchUV = (p-float2(508,472))/float2(384,128);
                float frame = saturate(_Idle.x)*32;
                // 눈 아래 볼과 옆머리는 깜박임 시트로 덮지 않는다.
                if (frame > 0 && p.y < 568 && all(patchUV > .015) && all(patchUV < .985))
                {
                    float index = max(0,frame-1);
                    float first = floor(index);
                    half4 lids = lerp(ReadLid(first,patchUV,footprint),ReadLid(min(31,first+1),patchUV,footprint),frac(index));
                    face = lerp(face,lids,saturate(frame));
                }
                float2 original = p - float2(3, p.x < 700 ? -2 : 2);
                face.rgb = SmoothUpperLid(face.rgb,original,saturate(_Idle.x),max(.65,footprint.y*.68));
                if (_Reflection > 0)
                {
                    float2 delta = p - float2(p.x < 700 ? 601 : 802,526);
                    float radius = length(delta);
                    float glow = 1-smoothstep(1,17,radius);
                    float ring = (1-smoothstep(.2,1.8,abs(radius-9))) * smoothstep(-6,-2,delta.x);
                    float pin = 1-smoothstep(1,3.5,length(delta+float2(5,2)));
                    face.rgb += (1-face.r)*_Reflection*(float3(.4,.65,1)*(.86*glow+.45*ring)+pin);
                }
                // 눈꺼풀을 먼저 그리고 뿌리가 고정된 앞머리를 맨 위에 합성한다.
                float2 local = p - float2(444,264);
                if (all(local > 0) && all(local < float2(512,384)))
                {
                    float2 texel = 1.0/float2(512,384);
                    float2 uv = float2(local.x,384-local.y)*texel;
                    float weight = smoothstep(120,244,local.y)*_FringeStrength;
                    float2 move = input.motion.zw*weight;
                    float2 front = uv - move.x*float2(8,1)*texel;
                    float2 side = uv - move.y*float2(10,-1)*texel;
                    float2 edge = uv - move.y*float2(2,0)*texel*(1-smoothstep(195,248,local.y));
                    half hair = SampleInk(TEXTURE2D_ARGS(_Fringe,sampler_Fringe),front,texel,footprint).r;
                    hair += SampleInk(TEXTURE2D_ARGS(_Fringe,sampler_Fringe),side,texel,footprint).g;
                    hair += SampleInk(TEXTURE2D_ARGS(_Fringe,sampler_Fringe),edge,texel,footprint).b;
                    face.rgb *= 1-saturate(hair);
                }
                if (_CoverTint.a > 0)
                    return DrawEntry(input.eye,half4(lerp(input.color.rgb,face.rgb*_CoverTint.rgb,face.a*_CoverTint.a),input.color.a));
                return face * input.color;
            }
            ENDHLSL
        }
    }
}
