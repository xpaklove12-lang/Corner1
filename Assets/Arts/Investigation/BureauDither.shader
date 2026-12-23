Shader "Investigation/BureauDither"
{
    Properties
    {
        [PerRendererData] _MainTex("Camera",2D)="black"{}
        _Width("Pixel columns",Range(360,1280))=640
        _Levels("Palette levels",Range(3,16))=6
        _Strength("Dithering",Range(0,1.4))=1.0
        _Exposure("Exposure",Range(0.4,2))=1.04
        _Vignette("Vignette",Range(0,1.6))=1.02
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Width,_Levels,_Strength,_Exposure,_Vignette;
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                return o;
            }
            float bayer(float2 p)
            {
                float2 b=fmod(p,2);
                return 2*abs(b.x-b.y)+b.y;
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 size=_Width*0.5625*float2(_MainTex_TexelSize.z/_MainTex_TexelSize.w,1);
                float2 p=floor(i.uv*size);
                float3 rgb=tex2D(_MainTex,(p+0.5)/size).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb=LinearToGammaSpace(rgb);
                #endif
                float2 d=i.uv-0.5;
                rgb=saturate((rgb-.13)*1.16+.115) * _Exposure * (1.0-dot(d,d)*_Vignette);
                float threshold=(4*bayer(p)+bayer(floor(p/2))+0.5)/16;
                float3 level=floor(rgb*_Levels+lerp(0.5,threshold,_Strength))/_Levels;
                float3 scan=lerp(rgb,level,0.78);
                scan*=.955+.045*fmod(p.y,2);
                scan+=float3(.01,.022,.036);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    scan=GammaToLinearSpace(scan);
                #endif
                return float4(scan,1);
            }
            ENDCG
        }
    }
}
