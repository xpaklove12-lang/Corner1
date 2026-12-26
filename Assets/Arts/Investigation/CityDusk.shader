Shader "Investigation/CityDusk"
{
    Properties
    {
        [PerRendererData] _MainTex ("City data: tone, lamp, glow, sky",2D)="black"{}
        _Grid ("Dots across and down",Vector) = (397,280,0,0)
        [IntRange] _Steps ("Phosphor levels",Range(3,16)) = 8
        _Dither ("Dithering",Range(0,1)) = 0.82
        _Cloud ("Cloud speed, contrast, bands across and down",Vector) = (0.035,0.10,2.6,7.5)
        _Steam ("Steam strength, rise speed, height and lean",Vector) = (1,0.8,0.17,0.055)
        _Stack0 ("Chimney 1 place",Vector) = (0.1,0.3,0,0)
        _Stack1 ("Chimney 2 place",Vector) = (0.4,0.3,0,0)
        _Stack2 ("Chimney 3 place",Vector) = (0.6,0.3,0,0)
        _Stack3 ("Chimney 4 place",Vector) = (0.8,0.3,0,0)
        _Plane ("Aircraft every seconds, crossing seconds, height and climb",Vector) = (55,26,0.86,0.05)
        _PlaneLight ("Aircraft first after seconds, flash every seconds, steady brightness",Vector) = (8,1.3,0.4,0)
        _Beacon0 ("Warning light 1: dot across, dot up, seconds per pulse, delay",Vector) = (227,150,2.6,0)
        _Beacon1 ("Warning light 2: dot across, dot up, seconds per pulse, delay",Vector) = (115,139,3.1,0.4)
        _Beacon2 ("Warning light 3: dot across, dot up, seconds per pulse, delay",Vector) = (307,133,2.2,0.7)
        _BeaconColor ("Warning light",Color) = (0.92,0.24,0.20,1)
        _Edge ("Glass edge reach across and down, shade",Vector) = (1.0276,1.0319,0.4,0)
        _Warm ("Warm lamp",Color) = (1,0.86,0.56,1)
        _Cool ("Cool lamp",Color) = (0.78,0.93,0.90,1)
        _StencilComp ("Stencil Comparison",Float) = 8
        _Stencil ("Stencil ID",Float) = 0
        _StencilOp ("Stencil Operation",Float) = 0
        _StencilWriteMask ("Stencil Write Mask",Float) = 255
        _StencilReadMask ("Stencil Read Mask",Float) = 255
        _ColorMask ("Color Mask",Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Grid, _Cloud, _Steam, _Plane, _PlaneLight, _Edge;
            float4 _Beacon0, _Beacon1, _Beacon2, _BeaconColor;
            float4 _Stack0, _Stack1, _Stack2, _Stack3;
            float4 _Warm, _Cool;
            float _Steps, _Dither;
            struct Varyings { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float light:TEXCOORD1; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                // 창문 불을 그리는 쪽만 둘째 좌표에 그 창문의 밝기를 담아 보낸다.
                o.light=v.texcoord1.x;
                return o;
            }
            float bayer(float2 p)
            {
                float2 b=fmod(p,2);
                return 2*abs(b.x-b.y)+b.y;
            }
            float hash(float2 p)
            {
                return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);
            }
            float noise(float2 p)
            {
                float2 i=floor(p);
                float2 f=p-i;
                float2 u=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+float2(1,1)),u.x),u.y);
            }
            float fbm(float2 p)
            {
                return noise(p)*.5+noise(p*2.03+float2(17.1,9.2))*.3+noise(p*4.1+float2(3.7,31.4))*.2;
            }
            // 굴뚝 place에서 피어올라 바람에 눕는 김의 짙기를 구한다. order는 굴뚝마다 모양과 빠르기를 다르게 한다.
            float steam(float2 uv,float2 place,float order,float t)
            {
                float rise=(uv.y-place.y)/_Steam.z;
                float up=saturate(rise);
                float center=place.x+_Steam.w*pow(up,1.3)*(1+.3*sin(t*.45+order*2.1));
                float thick=saturate(1-abs(uv.x-center)/(.012+.03*up));
                float puff=fbm(float2((uv.x-center)*46+order*7.3,up*5.5-t*_Steam.y*(1+.2*order)));
                return step(0,rise)*step(rise,1)*thick*thick*pow(1-up,1.1)*saturate((puff-.28)/.4);
            }
            // 점 p가 경고등 place의 자리일 때, 천천히 밝아졌다 꺼지는 그 등의 지금 밝기를 구한다.
            float beacon(float2 p,float4 place,float t)
            {
                float here=step(abs(p.x-place.x),.5)*step(abs(p.y-place.y),.5);
                return here*smoothstep(.1,.75,sin((t/place.z+place.w)*6.2832));
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 p=floor(i.uv*_Grid.xy);
                float2 uv=(p+.5)/_Grid.xy;
                float4 data=tex2D(_MainTex,uv);
                float t=_Time.y;
                float tone=data.r;
                // 하늘에만 구름을 흘린다. 두 겹이 다른 빠르기로 지나가 모양이 조금씩 바뀐다.
                float2 band=uv*_Cloud.zw;
                float cloud=fbm(band+float2(t*_Cloud.x,0))*.62+fbm(band*2.3+float2(t*_Cloud.x*1.7,t*_Cloud.x*.12+5))*.38;
                tone+=data.a*_Cloud.y*(saturate((cloud-.36)/.34)-.42)*(.55+.9*(1-uv.y));
                tone+=_Steam.x*.3*(steam(uv,_Stack0.xy,0,t)+steam(uv,_Stack1.xy,1,t)+steam(uv,_Stack2.xy,2,t)+steam(uv,_Stack3.xy,3,t));
                // 켜진 창은 밝기만큼 둘레의 벽을 밝히고, 창 안은 밝기가 점무늬 문턱을 넘은 점부터 켜진다.
                float threshold=(4*bayer(p)+bayer(floor(p/2))+.5)/16;
                tone=saturate(tone+data.b*.55*i.light);
                float level=saturate(floor(tone*_Steps+lerp(.5,threshold,_Dither))/_Steps);
                float3 dark=float3(.023,.052,.094);
                float3 middle=float3(.18,.52,.48);
                float3 light=float3(.95,1,.80);
                float3 col=lerp(dark,middle,saturate(level*2));
                col=lerp(col,light,saturate(level*2-1));
                float cool=step(.5,data.g);
                float glass=saturate(lerp(data.g/.49,(data.g-.51)/.49,cool));
                float3 lamp=lerp(float3(.10,.17,.15),lerp(_Warm.rgb,_Cool.rgb,cool),floor(glass*4+threshold)/4);
                col=lerp(col,lamp,step(.002,data.g)*step(threshold*.94+.03,i.light));
                // 가끔 비행기 불빛 한 점이 하늘을 가로지른다. 옅게 켜진 채 짧게 번쩍이고, 건물 뒤로는 가려진다.
                float flight=fmod(t+_Plane.x-_PlaneLight.x,_Plane.x)/_Plane.y;
                float2 craft=floor(float2(1.06-1.12*flight,_Plane.z+_Plane.w*flight)*_Grid.xy);
                float seen=step(flight,1)*step(abs(p.x-craft.x),.5)*step(abs(p.y-craft.y),.5)*step(.5,data.a);
                col=lerp(col,light,seen*lerp(_PlaneLight.z,1,step(frac(t/_PlaneLight.y),.1)));
                // 높은 건물의 안테나 끝에서 붉은 경고등이 저마다의 박자로 켜졌다 꺼진다.
                col=lerp(col,_BeaconColor.rgb,max(beacon(p,_Beacon0,t),max(beacon(p,_Beacon1,t),beacon(p,_Beacon2,t))));
                float2 edge=(uv*2-1)*_Edge.xy;
                edge*=edge;
                col*=(1-_Edge.z*saturate(dot(edge,edge)*.65))*(1-.055*fmod(p.y,2));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    col=GammaToLinearSpace(col);
                #endif
                return float4(col,1);
            }
            ENDCG
        }
    }
}
