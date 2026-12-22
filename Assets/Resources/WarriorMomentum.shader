Shader "RPGClone/Warrior/Momentum"
{
    Properties { _Field("Turbulence",3D)="white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-15" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual Blend One One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE3D(_Field);
            SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                float4 _Pulse; // age, attack, intensity
                float4 _BasePoint;
            CBUFFER_END
            struct Varyings { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
            Varyings Vert(float3 vertex:POSITION,float3 normal:NORMAL)
            {
                Varyings o;
                o.normal=TransformObjectToWorldNormal(normal);
                o.world=TransformObjectToWorld(vertex)+o.normal*.003;
                o.pos=TransformWorldToHClip(o.world);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 p=i.world-_BasePoint.xyz;
                float t=_Pulse.x;
                float3 uv=p*float3(.168,.084,.168)-float3(0,t*.109,0);
                float3 n=SAMPLE_TEXTURE3D(_Field,sampler_Field,uv).xyz-.5;
                float detail=SAMPLE_TEXTURE3D(_Field,sampler_Field,uv*2.9+n*.064).g-.5;
                float f=n.x+.47*detail;
                float facing=abs(dot(normalize(i.normal),GetWorldSpaceNormalizeViewDir(i.world)));
                float rim=pow(1-saturate(facing),2);
                float dawn=exp2(-3.8*abs(p.y-3.87*t+.28*f));
                float wave=abs(frac(p.y*.41-t*.82+f*.081)-.5);
                float flicker=exp2(-wave*20);
                float vein=exp2(-abs(f)*27);
                float energy=.18+.62*dawn+.31*flicker+.47*_Pulse.y;
                float gold=(.13+1.29*rim+vein*.48+.44*f)*energy;
                float3 tint=float3(1.94,.61,.06)*max(0,gold);
                tint+=float3(1.14,1.37,.82)*(rim+vein*.34)*(flicker+dawn+_Pulse.y*.53);
                return half4(tint*_Pulse.z,0);
            }
            ENDHLSL
        }
    }
}
