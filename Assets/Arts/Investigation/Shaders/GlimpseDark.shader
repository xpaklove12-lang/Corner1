// 광경 뒤의 어둠. 모니터가 드러날 때 사진 칸 자리만 먼저 걷힌다.
Shader "Investigation/GlimpseDark"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused",2D)="white"{}
        _Window ("Photo window center and half size",Vector) = (0,0,0,0)
        _Light ("Room light, window light, edge, aspect",Vector) = (0,0,0.004,1.78)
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
            #include "UnityCG.cginc"
            float4 _Window;
            float4 _Light;
            struct Varyings { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                o.color=v.color;
                return o;
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 away=max(0,abs(i.uv-_Window.xy)-_Window.zw)*float2(_Light.w,1);
                float window=_Light.y*(1-smoothstep(0,_Light.z,length(away)));
                float light=max(_Light.x,window);
                // 밝기가 고르게 바뀌어 보이도록 걷힌 정도를 선형 색 공간에 맞춘다.
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    light=GammaToLinearSpace(light.xxx).x;
                #endif
                return float4(i.color.rgb,i.color.a*(1-light));
            }
            ENDCG
        }
    }
}
