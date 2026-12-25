Shader "RPGClone/Warrior/ProtectiveStance"
{
    Properties { _Field("Turbulence", 3D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-14" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE3D(_Field);
            SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                float4 _Feet;
                float4 _Phase;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
                float2 trim : TEXCOORD3;
            };
            Varyings Vert(float3 vertex:POSITION, float3 normal:NORMAL, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.normal = TransformObjectToWorldNormal(normal);
                o.world = TransformObjectToWorld(vertex);
                o.local = vertex;
                o.pos = TransformWorldToHClip(o.world + (_Phase.y < .5 ? o.normal*.006 + GetWorldSpaceNormalizeViewDir(o.world)*.022 : 0));
                o.trim = uv;
                return o;
            }
            float3 Noise(float3 p) { return SAMPLE_TEXTURE3D_LOD(_Field,sampler_Field,p,0).rgb-.5; }
            half4 Frag(Varyings i):SV_Target
            {
                float t = _Phase.x, impact = _Phase.w;
                bool shield = _Phase.y > .5;
                float3 p = shield ? i.local : (i.world-_Feet.xyz)*_Feet.w;
                float3 drift = float3(0,t*.12,0);
                float3 a = Noise(p*.42-drift);
                float3 b = Noise(p*1.38+a*.064-drift*1.37);
                float flow = a.x+.49*b.r+.19*Noise(3.2*p+.034*b-drift).g;
                float3 n = normalize(i.normal);
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float fresnel = pow(1-saturate(dot(n,view)),2);
                float3 ref = reflect(-view,n);
                float band = pow(saturate(1-abs(ref.y-.39-.12*ref.x)),7);
                float3 ice = float3(.18,1.33,2.62);
                float3 gold = float3(2.67,1.51,.43);
                if (shield)
                {
                    float d = min(t*4.6-.52-p.y+.21*flow, 1.07-_Phase.z*1.37+.26*flow);
                    clip(d+.05);
                    float seam = exp2(-abs(d)*20);
                    float glint = exp2(-abs(p.y+.45*p.x+.86-1.33*t)*14);
                    float metal = i.trim.x;
                    float3 steel = lerp(float3(.014,.051,.135),float3(.3,.43,.6),saturate(metal));
                    float3 base = metal > 1.5 ? float3(.84,.31,.018) : steel;
                    float spec = band+glint*.67+pow(saturate(dot(ref,normalize(float3(-.5,.72,-.3)))),12);
                    float3 c = base*(.44+.52*n.y+.22*ref.x+.13*b.z+spec*1.22);
                    float goldFace = step(1.5,metal);
                    c += (.045+.12*saturate(metal))*spec + ice*(1-goldFace)*(.022+.22*fresnel+.064*flow+seam);
                    c += goldFace * gold * (.035 + .17*glint);
                    c += (metal>1.5 ? gold : ice)*i.trim.y*(.52+.23*a.y+glint);
                    c += impact*gold*.54;
                    return half4(c,smoothstep(-.05,.06,d)*(.85+.15*saturate(metal)));
                }
                float spread = (t-1.22)*5-abs(p.y-.52)+.19*flow;
                float ebb = (2.37-t)*1.24+.28*flow+.18*(p.y-.51);
                float d = min(spread,ebb);
                clip(d+.045);
                float edge = exp2(-abs(d)*16);
                float3 c = ice*(.26+fresnel*1.42+.37*band+.29*flow) + gold*(edge+.61*impact);
                return half4(c,smoothstep(-.045,.11,d)*_Phase.z*(.38+.48*fresnel+.12*impact));
            }
            ENDHLSL
        }
    }
}
