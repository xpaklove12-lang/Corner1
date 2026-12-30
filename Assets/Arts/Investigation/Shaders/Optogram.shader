Shader "Investigation/Optogram"
{
    Properties
    {
        [PerRendererData] _MainTex ("Photograph",2D)="black"{}
        [IntRange] _Density ("Pixel columns",Range(64,384)) = 112
        [IntRange] _Steps ("Phosphor levels",Range(3,16)) = 6
        _Dither ("Dithering",Range(0,1)) = 0.82
        _Aspect ("Picture aspect",Range(1,2)) = 1.33
        _View ("View center and size, w enables",Vector) = (0,0,0,0)
        _Lid ("Eyelid",Range(0,1)) = 0
        _Blur ("Defocus",Range(0,0.2)) = 0
        _Glare ("Glare",Range(0,2)) = 0
        _SignalRed ("Preserve signal red",Range(0,1)) = 0
        _Digits ("Digits mode, clock, sink and rest",Vector) = (0,0,0,0)
        _Heat ("Brightness of the spreading edge",Range(0,1)) = 0
        _Slide ("Seconds, strength, first and last lock",Vector) = (0,0,0,0)
        _Snap ("Travel start, settle seconds",Vector) = (0.08,0.12,0,0)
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
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Density, _Steps, _Dither, _Aspect;
            float4 _View;
            float4 _ClipRect;
            float _Lid, _Blur, _Glare, _SignalRed;
            float4 _Digits;
            float _Heat;
            float4 _Slide;
            float4 _Snap;
            // 본 곳마다 xy는 사진에서의 자리, z는 번진 거리, w는 그 둘레의 숫자가 빛나는 정도다.
            float4 _Spots[3];
            struct Varyings { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 scan:COLOR;float2 place:TEXCOORD1; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                o.place=v.vertex.xy;
                o.scan=v.color;
                return o;
            }
            float bayer(float2 p)
            {
                float2 b=fmod(p,2);
                return 2*abs(b.x-b.y)+b.y;
            }
            // 사진 창에서 보이는 구도로 화면의 자리 at(0~1)이 사진의 어디인지 구한다. size에는 보이는 범위를 담는다.
            float2 place(float2 at,float3 frame,out float2 size)
            {
                float ratio=_MainTex_TexelSize.w*_Aspect/_MainTex_TexelSize.z;
                float2 whole=float2(min(1,ratio),min(1,1/ratio));
                size=whole*frame.z;
                return clamp(frame.xy-size*.5,0,1-size)+at*size;
            }
            // 시선을 옮기는 동안에는 그 시선으로, 아니면 사진 창의 구도로 자리를 구한다.
            float2 locate(float2 at,float3 frame,out float2 size)
            {
                float2 uv=place(at,frame,size);
                // 정점 색은 단계가 거칠어 천천히 움직이면 튀므로, 시선을 옮길 때는 따로 받은 값을 쓴다.
                if(_View.w>0)
                {
                    size*=_View.z/frame.z;
                    uv=saturate(_View.xy+(at-.5)*size);
                }
                return uv;
            }
            float noise(float2 p)
            {
                return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);
            }
            // 가로 4, 세로 6인 칸의 점 at에 3x5 글자 0이나 1이 칠해지는지 구한다. at은 왼쪽 아래가 0이다.
            float digit(float2 at,float one)
            {
                float row=5-at.y;
                if(at.x>2.5||row>4.5) return 0;
                float middle=step(abs(at.x-1),.5);
                float foot=step(3.5,row);
                float zero=max(1-middle,max(foot,step(row,.5)));
                float stroke=max(middle,max(foot,step(at.x,.5)*step(abs(row-1),.5)));
                return one>.5?stroke:zero;
            }
            // 흐림 반경 안을 나선으로 훑어 평균을 낸다. radius는 사진 좌표 기준이다.
            float3 defocus(float2 uv,float2 radius,float lod)
            {
                float3 sum=0;
                float total=0;
                for(int n=0;n<24;n++)
                {
                    float r=sqrt((n+.5)/24.0)*2;
                    float a=n*2.39996;
                    float weight=exp(-r*r*.5);
                    sum+=tex2Dlod(_MainTex,float4(saturate(uv+float2(cos(a),sin(a))*r*radius),0,lod)).rgb*weight;
                    total+=weight;
                }
                return sum/total;
            }
            // 감은 정도에 따라 눈꺼풀 사이로 보이는 밝기를 구한다. 위 눈꺼풀이 더 많이 내려온다.
            float eyelid(float2 uv)
            {
                float u=(uv.x-.5)*2*_Aspect;
                float v=(.5-uv.y)*2;
                float rest=saturate(1-u*u);
                float arc=sqrt(rest)*1.03;
                float seam=.56+.13*rest;
                float upper=lerp(-arc,seam,_Lid);
                float lower=lerp(arc,seam,pow(_Lid,1.5));
                float top=saturate((v-upper)/(.05+.34*min(1,_Lid*1.6)));
                float bottom=saturate((lower-v)/(.04+.10*_Lid));
                return lerp(1,pow(top*bottom,.8),saturate(_Lid*20));
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 grid=round(float2(_Density,_Density/_Aspect));
                float2 p=floor(i.uv*grid);
                float slip=0;
                float lit=0;
                if(_Digits.x>1.5)
                {
                    // 글자 한 줄 높이마다 번갈아 옆으로 어긋나 있다가 부드럽게 미끄러져 와서 멈춘다. 위의 줄부터 아래로 차례로 맞물린다.
                    float row=floor(p.y/6);
                    float stop=lerp(_Slide.z,_Slide.w,saturate(1-(row+.5)*6/grid.y));
                    float away=1-smoothstep(_Snap.x,stop,_Slide.x);
                    slip=round((fmod(row,2)*2-1)*(.26+.35*noise(float2(row,3)))*away*_Slide.y*grid.x);
                    // 맞물린 줄은 옅게 밝았다가 가라앉는다.
                    lit=.4*step(stop,_Slide.x)*pow(1-saturate((_Slide.x-stop)/_Snap.y),2)*_Slide.y;
                    // 나머지 계산의 오차로 옆 칸의 획을 읽지 않게 정수로 맞춘다.
                    p.x=round(fmod(p.x+slip+grid.x*4,grid.x));
                    p.x-=grid.x*step(grid.x-.5,p.x);
                }
                float2 sampleUV=(p+0.5)/grid;
                float3 frame=i.scan.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    frame=LinearToGammaSpace(frame);
                #endif
                float2 size;
                float2 uv=locate(sampleUV,frame,size);
                // 같은 셀에서는 같은 밉 레벨을 읽어 미세한 무늬가 흔들리지 않게 한다.
                float lod=max(0,log2(_MainTex_TexelSize.z*size.x/grid.x)-0.75);
                float3 source=tex2Dlod(_MainTex,float4(uv,0,lod)).rgb;
                float3 localMean=tex2Dlod(_MainTex,float4(uv,0,lod+2)).rgb;
                if(_Blur>0)
                {
                    float2 radius=float2(size.y*_MainTex_TexelSize.w/_MainTex_TexelSize.z,size.y)*_Blur;
                    float blurLod=max(lod,log2(max(1,radius.y*_MainTex_TexelSize.w*.7)));
                    source=defocus(uv,radius,blurLod);
                    localMean=lerp(localMean,source,saturate(_Blur*60));
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    source=LinearToGammaSpace(source);
                    localMean=LinearToGammaSpace(localMean);
                #endif
                float threshold=(4*bayer(p)+bayer(floor(p/2))+.5)/16;
                float tone=dot(source+.55*(source-localMean),float3(.27,.61,.12));
                tone=saturate((tone-.4)*1.09+.43);
                float seen=_Lid>0?eyelid(sampleUV):1;
                tone=saturate(tone*(1+_Glare)+_Glare*.1)*seen;
                float intervals=round(_Steps)-1;
                float level=floor(tone*intervals+lerp(.5,threshold,_Dither))/intervals;
                // 광경에서는 본 곳에서 거리가 닿은 칸부터 숫자가 되고, 사진 창에서는 제자리에 가까워진 줄부터 사진이 된다. 숫자의 밝기는 그 칸의 사진을 따른다.
                float data=0;
                float hot=0;
                if(_Digits.x>.5)
                {
                    float2 cell=floor(p/float2(4,6));
                    float turn=noise(cell);
                    float2 range;
                    float2 center=place((cell+.5)*float2(4,6)/grid,frame,range);
                    float front=-9;
                    float glow=0;
                    for(int n=0;n<3;n++)
                    {
                        float away=length((center-_Spots[n].xy)/range*float2(_Aspect,1));
                        front=max(front,_Spots[n].z-away);
                        glow=max(glow,exp(-away*away*44)*(_Spots[n].w-_Digits.w));
                    }
                    front-=turn*.06;
                    data=_Digits.x<1.5?step(0,front):step(.13*_Slide.y*grid.x,abs(slip));
                    if(data>.5)
                    {
                        float3 mean=tex2Dlod(_MainTex,float4(center,0,max(0,log2(_MainTex_TexelSize.z*range.x*4/grid.x)))).rgb;
                        #if !defined(UNITY_COLORSPACE_GAMMA)
                            mean=LinearToGammaSpace(mean);
                        #endif
                        float bright=saturate((dot(mean,float3(.27,.61,.12))-.4)*1.09+.43);
                        float flips=floor(noise(cell+31)*2)+floor(_Digits.y*8*noise(cell+57)+turn);
                        float on=digit(p-cell*float2(4,6),fmod(flips,2));
                        level=on*(.16+.84*bright)*saturate(_Digits.x<1.5?_Digits.w+glow:_Digits.w);
                        hot=_Digits.x<1.5?on*saturate(exp(-abs(front)/.055)*_Heat+glow*.3):0;
                        lit=0;
                        // 눈을 감는 도중에 넘겨도 숫자는 눈꺼풀에 가리지 않는다.
                        seen=1;
                    }
                }
                float3 dark=float3(.023,.052,.094);
                float3 middle=float3(.18,.52,.48);
                float3 light=float3(.95,1,.80);
                float3 col=lerp(dark,middle,saturate(level*2));
                col=lerp(col,light,saturate(level*2-1));
                // 붉은 경고등은 도트의 명암을 유지하면서 식별할 수 있게 한다.
                float signal = smoothstep(.19,.45,source.r-max(source.g,source.b)) * _SignalRed;
                col = lerp(col, float3(.56+.44*level,.035+.24*level,.018+.10*level),signal*(1-data));
                col=lerp(col,float3(.93,1,.88),hot);
                col+=max(0,1.05-col)*lit*.3;
                col*=.975+.025*fmod(p.y,2);
                float pos=1-sampleUV.y;
                float sweep=i.scan.a*1.1;
                col=col*step(pos,sweep)+float3(.38,.95,.79)*saturate(1-abs(pos-sweep)*65);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    col=GammaToLinearSpace(col);
                #endif
                float alpha=step(.004,seen)*(1-_Digits.z);
                // 창 밖으로 밀려 나간 부분은 그리지 않는다.
                #ifdef UNITY_UI_CLIP_RECT
                    alpha*=UnityGet2DClipping(i.place,_ClipRect);
                #endif
                return float4(col,alpha);
            }
            ENDCG
        }
    }
}
