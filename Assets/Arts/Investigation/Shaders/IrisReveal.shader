Shader "Investigation/IrisReveal"
{
    // 눈을 덮은 숫자가 걷히는 칸부터 그 위의 고리와 빛을 드러낸다. 드러난 곳의 색은 기본 UI 재질과 같다.
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        _Turn ("Digits on, spread, cleared and seconds", Vector) = (0,0,0,0)
        _TurnDots ("Digit dots across the lens", Range(96,360)) = 180
        _Lens ("Lens center and radius", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "IrisDigits.cginc"
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 lens : TEXCOORD1; float4 color : COLOR; };
            sampler2D _MainTex;
            float4 _TextureSampleAdd;
            float4 _Lens;
            int _UIVertexColorAlwaysGammaSpace;

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.lens = (v.vertex.xy - _Lens.xy) / _Lens.z;
                o.color = v.color;
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace()) o.color.rgb = UIGammaToLinear(o.color.rgb);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 cell = floor(digitDot(i.pos.xy, i.lens) / float2(4, 6));
                clip(digitFront(cell, _Turn.z));
                float4 color = i.color * (tex2D(_MainTex, i.uv) + _TextureSampleAdd);
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
