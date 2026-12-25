Shader "Investigation/RemovedFile"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sheet of frames",2D)="black"{}
        [NoScaleOffset] _Number ("Case number in its cell",2D)="black"{}
        _Frame ("Frame place on the sheet: left, bottom, width, height",Vector) = (0,0,1,1)
        _Grid ("Dots across and down",Vector) = (480,270,0,0)
        _Ink ("Ink tint over the paper (display values)",Vector) = (0.15,0.17,0.29,0)
        _Strength ("Ink strength",Range(0,1)) = 0.79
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
            #define TAPS 3
            sampler2D _MainTex, _Number;
            float4 _Frame, _Grid, _Ink;
            float4x4 _ToCell;
            float _Strength;
            struct Varyings { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                o.color=v.color;
                return o;
            }
            // 그림의 점 하나가 덮는 넓이에서 번호의 먹이 차지하는 몫을 잰다.
            float ink(float2 corner)
            {
                float sum=0;
                for(int y=0;y<TAPS;y++)
                    for(int x=0;x<TAPS;x++)
                    {
                        float2 at=(corner+(float2(x,y)+0.5)/TAPS)/_Grid.xy;
                        float4 cell=mul(_ToCell,float4(at,0,1));
                        float2 p=cell.xy/cell.w;
                        float inside=all(p>=0)*all(p<=1);
                        sum+=inside*tex2Dlod(_Number,float4(p.x,1-p.y,0,0)).r;
                    }
                return sum/(TAPS*TAPS)*_Strength;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                // 위에서 아래로 센 점의 자리. 번호 칸의 자리도 위쪽이 0이다.
                float2 corner=floor(float2(i.uv.x,1-i.uv.y)*_Grid.xy);
                float2 uv=(corner+0.5)/_Grid.xy;
                float3 paper=tex2Dlod(_MainTex,float4(_Frame.xy+float2(uv.x,1-uv.y)*_Frame.zw,0,0)).rgb;
                float k=ink(corner);
                #ifndef UNITY_COLORSPACE_GAMMA
                paper=LinearToGammaSpace(paper);
                #endif
                paper=paper*lerp(1,_Ink.rgb,k);
                #ifndef UNITY_COLORSPACE_GAMMA
                paper=GammaToLinearSpace(paper);
                #endif
                return fixed4(paper*i.color.rgb,i.color.a);
            }
            ENDCG
        }
    }
}
