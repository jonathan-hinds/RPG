Shader "RPG Clone/Ancestral Wood"
{
    Properties
    {
        _Wood("Local Meshy cedar", 2D) = "white" {}
        _Paint("Carved relief", 2D) = "white" {}
        _Phase("Wood line, presence, clock, pulse", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-12" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Wood); SAMPLER(sampler_Wood);
            TEXTURE2D(_Paint); SAMPLER(sampler_Paint);
            TEXTURE3D(_Field); SAMPLER(sampler_Field);
            float4 _Phase;
            float _Wolf;
            struct Input { float4 vertex:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float2 art:TEXCOORD1; };
            struct Output { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float4 uv:TEXCOORD2; float3 local:TEXCOORD3; };
            Output Vert(Input i)
            {
                Output o;
                o.world=TransformObjectToWorld(i.vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(i.n);
                o.uv=float4(i.uv,i.art);
                o.local=i.vertex.xyz;
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                float3 n=normalize(i.n);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                half rim=pow(1-saturate(dot(n,v)),2);
                float3 p=i.local;
                half3 base=SAMPLE_TEXTURE2D(_Wood,sampler_Wood,i.uv.xy).rgb;
                half3 carved=SAMPLE_TEXTURE2D(_Paint,sampler_Paint,i.uv.zw).rgb;
                half mask=smoothstep(-.02,.11,p.z)*(1-smoothstep(.48,.84,min(carved.r,min(carved.g,carved.b))));
                half3 oak=lerp(base,carved,.89*mask);
                Light sun=GetMainLight();
                half diffuse=saturate(.4+.6*dot(sun.direction,n));
                half3 lit=oak*(.62+diffuse*.72+half3(.17,.12,.09)*n.y+.18*sun.color*diffuse);
                float3 coord=p*float3(.42,.20,.42)-float3(.01,.15,0)*_Phase.z;
                half turbulence=SAMPLE_TEXTURE3D(_Field,sampler_Field,coord).r*.65+
                    SAMPLE_TEXTURE3D(_Field,sampler_Field,coord*2.17).g*.35;
                half y=p.y+.24*(turbulence-.5);
                half boundary=lerp(-.19,1.19,saturate(_Phase.x))-y;
                half material=smoothstep(-.035,.035,boundary);
                half edge=1-smoothstep(0,.075,abs(boundary));
                half wave=pow(.5+.5*sin(i.world.y*6-_Phase.z*3+turbulence*2),4);
                half value=dot(oak,half3(.28,.48,.24));
                half3 spirit=half3(.075,.60,1)*(.038+1.16*sqrt(value)+.085*n.y+.055*wave);
                spirit+=half3(.26,.67,1)*rim*(.63+turbulence);
                half3 fire=half3(.23,1.58,2.95)*(edge+_Phase.w*(.18+.72*rim));
                half visible=smoothstep(-.06,.02,_Phase.y*1.25-y);
                clip(visible-.02);
                float x=abs(i.uv.z-.5);
                float dy=p.y-(.56+.56*x);
                half glint=_Wolf*mask*saturate(1-abs(x-.12)*15)*saturate(1-abs(dy)*55);
                half3 eyes=lerp(half3(.28,1.6,2.2),half3(.07,.62,.38),material)*glint;
                return half4(lerp(spirit,lit,material)+fire+eyes,visible*lerp(.76+.19*rim,1,material));
            }
            ENDHLSL
        }
    }
}
