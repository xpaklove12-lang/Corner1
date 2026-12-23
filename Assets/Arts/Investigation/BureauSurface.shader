Shader "Investigation/BureauSurface"
{
    Properties
    {
        _Ambient ("Fill", Range(0,1)) = 0.22
        _Desk ("Desk lamp", Range(0,2)) = 1.05
        _Neon ("Neon", Range(0,2)) = 0.92
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Vertex { float4 vertex: POSITION; float2 tint: TEXCOORD0; float2 glow:TEXCOORD1; };
            struct Varyings { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float4 pigment:TEXCOORD1; };
            float _Ambient, _Desk, _Neon;

            Varyings vert(Vertex v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pigment = float4(v.tint,v.glow);
                return o;
            }

            float3 lamp(float3 p, float3 n, float3 view, float3 from, float3 tint, float falloff)
            {
                float3 delta = from - p;
                float3 lightDir = normalize(delta);
                float shine = pow(saturate(dot(n,normalize(lightDir+view))), 26);
                float diffuse = saturate(dot(n,lightDir));
                return tint * (0.11 + 0.86*diffuse + shine) / (1+dot(delta,delta)*falloff);
            }

            float4 frag(Varyings i):SV_Target
            {
                float3 p = i.world;
                float3 view = normalize(_WorldSpaceCameraPos.xyz-p);
                float3 n = normalize(cross(ddy(p),ddx(p)));
                n *= dot(n,view)<0 ? -1:1;
                float3 base = i.pigment.rgb;
                float3 c = _Ambient * float3(0.57,0.76,0.91);
                c += lamp(p,n,view,float3(8,3.3,1.0),float3(1.85,1.03,0.41),0.028) * _Desk;
                c += lamp(p,n,view,float3(-8,6,-3),float3(0.28,1.1,1.26),0.018) * _Neon;
                c += lamp(p,n,view,float3(-3,8,3),float3(0.44,0.41,0.28),0.024);
                c += lamp(p,n,view,float3(2,1,-6),float3(0.26,0.23,0.18),0.018);
                float slats = smoothstep(.19,.25,abs(frac((p.y-p.x*.12+p.z*.42)*1.69)-.5));
                c += slats * lamp(p,n,view,float3(-9,5,14),float3(.16,.68,.78),.016);
                c += lamp(p,n,view,float3(7,6,13),float3(.61,.34,.15),.064);
                float3 lit = base * c;
                float rim = pow(saturate(1-dot(n,view)),3);
                lit += rim * float3(.06,.12,.14) * saturate(length(base));
                float occlusion = smoothstep(-.55,.15,p.z) * smoothstep(-7,-5,p.x) * (1-smoothstep(5,7,p.x)) * (1-smoothstep(-3.65,-3.24,p.y));
                lit *= 1-0.7*occlusion;
                lit = lerp(lit,base*1.2,i.pigment.a);
                float3 color = lerp(lit,float3(.015,.047,.078),smoothstep(13,45,length(p-_WorldSpaceCameraPos.xyz))*.38);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color=GammaToLinearSpace(color);
                #endif
                return float4(color,1);
            }
            ENDCG
        }
    }
}
