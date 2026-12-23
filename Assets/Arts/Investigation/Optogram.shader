Shader "Investigation/Optogram"
{
    Properties
    {
        [PerRendererData] _MainTex ("Photograph",2D)="black"{}
        [IntRange] _Density ("Pixel columns",Range(64,384)) = 112
        [IntRange] _Steps ("Phosphor levels",Range(3,16)) = 6
        _Dither ("Dithering",Range(0,1)) = 0.82
        _Aspect ("Picture aspect",Range(1,2)) = 1.33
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
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Density, _Steps, _Dither, _Aspect;
            struct Varyings { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 scan:COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                o.scan=v.color;
                return o;
            }
            float bayer(float2 p)
            {
                float2 b=fmod(p,2);
                return 2*abs(b.x-b.y)+b.y;
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 grid=round(float2(_Density,_Density/_Aspect));
                float2 p=floor(i.uv*grid);
                float2 sampleUV=(p+0.5)/grid;
                float ratio=_MainTex_TexelSize.w*_Aspect/_MainTex_TexelSize.z;
                float3 frame=i.scan.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    frame=LinearToGammaSpace(frame);
                #endif
                float2 size=float2(min(1,ratio),min(1,1/ratio))*frame.z;
                float2 uv=clamp(frame.xy-size*.5,0,1-size)+(sampleUV*size);
                // 같은 셀에서는 같은 밉 레벨을 읽어 미세한 무늬가 흔들리지 않게 한다.
                float lod=max(0,log2(_MainTex_TexelSize.z*size.x/grid.x)-0.75);
                float3 source=tex2Dlod(_MainTex,float4(uv,0,lod)).rgb;
                float3 localMean=tex2Dlod(_MainTex,float4(uv,0,lod+2)).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    source=LinearToGammaSpace(source);
                    localMean=LinearToGammaSpace(localMean);
                #endif
                float threshold=(4*bayer(p)+bayer(floor(p/2))+.5)/16;
                float tone=dot(source+.55*(source-localMean),float3(.27,.61,.12));
                tone=saturate((tone-.4)*1.09+.43);
                float intervals=round(_Steps)-1;
                float level=floor(tone*intervals+lerp(.5,threshold,_Dither))/intervals;
                float3 dark=float3(.023,.052,.094);
                float3 middle=float3(.18,.52,.48);
                float3 light=float3(.95,1,.80);
                float3 col=lerp(dark,middle,saturate(level*2));
                col=lerp(col,light,saturate(level*2-1));
                col*=.975+.025*fmod(p.y,2);
                float pos=1-sampleUV.y;
                float sweep=i.scan.a*1.1;
                col=col*step(pos,sweep)+float3(.38,.95,.79)*saturate(1-abs(pos-sweep)*65);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    col=GammaToLinearSpace(col);
                #endif
                return float4(col,1);
            }
            ENDCG
        }
    }
}
