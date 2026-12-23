Shader "Investigation/BulletinPrint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Photograph", 2D) = "white" {}
        [Enum(Television,0,Print,1,Paper,2,Glass,3)] _Mode ("Surface", Float) = 0
        _Columns ("Columns", Range(90,720)) = 360
        _Aspect ("Frame ratio", Range(.5,3)) = 1.5
        _Levels ("Tones", Range(2,14)) = 6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Cull Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct ScreenVertex { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Mode, _Columns, _Levels, _Aspect;
            ScreenVertex vert(appdata_full v)
            {
                ScreenVertex o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.tint = v.color;
                return o;
            }
            float grain(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898,78.233))) * 43758.54);
            }
            float bayer(float2 p)
            {
                float2 m = fmod(p,2);
                return abs(m.x-m.y)*2 + m.y;
            }
            float4 frag(ScreenVertex i):SV_Target
            {
                float2 grid = float2(_Columns, _Columns / _Aspect);
                float2 p = floor(i.uv * grid);
                float pattern = (4*bayer(p) + bayer(floor(p*.5)) + .5)/16;
                float edge = saturate(dot(i.uv-.5,i.uv-.5)*1.6);
                float3 col;
                float alpha = 1;
                if (_Mode > 2.5)
                {
                    float y = frac(i.uv.y + _Time.y*.23);
                    float flicker = grain(p+floor(_Time.y*18));
                    col = y < .06 ? float3(.55,.89,.94) : float3(.025,.035,.055);
                    alpha = .13*fmod(p.y,2) + flicker*.1 + .13*edge + .05*pattern;
                }
                else if (_Mode > 1.5)
                {
                    float fiber = .07*grain(p) + .042*pattern + .027*grain(floor(p*.12));
                    col = float3(.956,.926,.832) - fiber - edge*.068;
                    col -= .075 * exp(-abs(i.uv.x-.495)*230);
                }
                else
                {
                    float2 uv = (p+.5)/grid;
                    float ratio = _Aspect * _MainTex_TexelSize.w / _MainTex_TexelSize.z;
                    uv = .5+(uv-.5)*float2(min(1,ratio),min(1,1/ratio));
                    if (_Mode < .5) uv.x += (grain(float2(floor(p.y/4),floor(_Time.y*16)))-.5)*.0022;
                    float3 src = tex2D(_MainTex,uv).rgb;
                    #if !defined(UNITY_COLORSPACE_GAMMA)
                        src = LinearToGammaSpace(src);
                    #endif
                    float lum = saturate((dot(src,float3(.28,.61,.11))-.38)*1.16+.47);
                    float tone = floor(lum*(_Levels-1)+pattern)/(_Levels-1);
                    if (_Mode < .5)
                        col = lerp(float3(.022,.04,.095),float3(.88,.93,.94),tone)*.60 + src*.45;
                    else
                        col = lerp(float3(.055,.055,.047),float3(.915,.879,.76),tone);
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    col = GammaToLinearSpace(col);
                #endif
                return float4(col,alpha)*i.tint;
            }
            ENDCG
        }
    }
}
