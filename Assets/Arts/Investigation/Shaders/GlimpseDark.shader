// 광경 뒤의 어둠. 렌즈 안과 테두리, 그 밖의 방을 다른 진하기로 덮는다.
Shader "Investigation/GlimpseDark"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused",2D)="white"{}
        _Lens ("Lens radius in screen heights, edge, darkness of ring and glass",Vector) = (0.39,0.004,1,1)
        _Room ("Ring radius in screen heights, edge, darkness of the room",Vector) = (0.5,0.02,1,0)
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
            float4 _Lens;
            float4 _Room;
            struct Varyings { float4 pos:SV_POSITION;float4 color:COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.color=v.color;
                return o;
            }
            float4 frag(Varyings i):SV_Target
            {
                // 렌즈는 화면의 가운데에 있고 크기가 화면의 높이를 따른다.
                float reach=length(i.pos.xy-_ScreenParams.xy*.5)/_ScreenParams.y;
                float cover=lerp(_Lens.w,_Lens.z,smoothstep(_Lens.x-_Lens.y,_Lens.x+_Lens.y,reach));
                cover=lerp(cover,_Room.z,smoothstep(_Room.x-_Room.y,_Room.x+_Room.y,reach));
                return float4(i.color.rgb,i.color.a*cover);
            }
            ENDCG
        }
    }
}
