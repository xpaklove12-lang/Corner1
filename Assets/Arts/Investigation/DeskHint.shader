Shader "Investigation/DeskHint"
{
    Properties
    {
        _MainTex ("Silhouette", 2D) = "white" {}
        _Tint ("Outline", Color) = (1,1,1,1)
        _GlintColor ("Glint", Color) = (1,.9955913,.9593466,1)
        _Sweep ("Sweep", Float) = 0
        _Edge ("Edge", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        ZTest LEqual
        Offset -1, -1
        Cull Back
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Edge;
            float _Sweep;
            fixed4 _Tint;
            fixed4 _GlintColor;
            struct Output { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; };

            Output vert(appdata_base v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag(Output i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float2 delta = _Edge.xy;
                float inside = tex2D(_MainTex, uv).a;
                float inner = min(min(tex2D(_MainTex, uv + delta * float2(1,0)).a,
                                      tex2D(_MainTex, uv - delta * float2(1,0)).a),
                                  min(tex2D(_MainTex, uv + delta * float2(0,1)).a,
                                      tex2D(_MainTex, uv - delta * float2(0,1)).a));
                float rim = saturate(inside - inner);
                if (_Sweep < -1) return fixed4(_Tint.rgb, rim * _Tint.a);
                float stripe = abs(uv.x - uv.y * .28 - _Sweep) / _Edge.z;
                float light = 1 - smoothstep(0, .7, stripe);
                return fixed4(_GlintColor.rgb, _GlintColor.a * light * _Edge.w * (inside * .01 + rim * .03));
            }
            ENDCG
        }
    }
}
