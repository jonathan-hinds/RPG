Shader "RPGClone/Mage/Runestone"
{
    Properties { _Field("Turbulence", 3D) = "white" {} _Pulse("Pulse",Float)=1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE3D(_Field);
            SAMPLER(sampler_Field);
            float _Pulse;
            struct Varyings {float4 clipPos:SV_POSITION; float3 p:TEXCOORD0; float3 world:TEXCOORD1;};
            Varyings Vert(float3 p:POSITION)
            {
                Varyings o;
                o.p=p;
                o.world=TransformObjectToWorld(p);
                o.clipPos=TransformWorldToHClip(o.world);
                return o;
            }
            float segment(float2 p, float2 a, float2 b)
            {
                float2 v=b-a;
                return length(p-a-v*saturate(dot(p-a,v)/dot(v,v)));
            }
            float noise(float3 p){return SAMPLE_TEXTURE3D(_Field,sampler_Field,p).r-.5;}
            half4 Frag(Varyings i):SV_Target
            {
                float3 p=i.p;
                float3 n=normalize(cross(ddy(i.world),ddx(i.world)));
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                n*=sign(dot(n,view));
                float grain=noise(p*3.6);
                float rock=noise(p*.18)+.54*noise(p*.54)+.32*noise(p*1.24)+.27*grain;
                float strata=abs(frac(p.y*5+p.z*.7+p.x*1.7+rock*.53)-.5);
                float3 base=lerp(float3(.027,.022,.044),float3(.29,.26,.32),saturate(.48+rock*.98));
                base*=.52+.48*smoothstep(.008,.068,strata);
                float2 q=float2(min(abs(p.x),abs(p.z)),p.y-.54);
                float2 m=abs(q);
                // Mirrored forked seal cut into each of the four broad faces.
                float d=segment(m,float2(0,.147),float2(.095,0));
                d=min(d,segment(m,float2(0,.14),float2(0,.32)));
                d=min(d,segment(m,float2(0,.213),float2(.107,.125)));
                d=min(d,segment(m,float2(.108,.125),float2(.108,.22)));
                d=min(d,segment(m,float2(.144,.035),float2(.144,.085)));
                d=min(d,max(0,m.x+.6*m.y-.026));
                d+=grain*.006;
                float frame=min(abs(m.y-.338),abs(m.x-.192));
                float bronze=saturate(1-abs(frame-.01)*156)*step(m.y,.35)*step(m.x,.20);
                base=lerp(base,float3(.63,.33,.115)*(.85+rock),bronze);
                float light=.46+.69*saturate(dot(n,GetMainLight().direction))+.36*n.y;
                float3 c=base*light*saturate(.43+p.y*2.5)*smoothstep(.012,.023,d);
                float rim=pow(1-saturate(dot(n,view)),3);
                c+=float3(.31,.19,.58)*rim;
                c+=_Pulse*(float3(1.62,.82,3.9)*(1-smoothstep(.006,.014,d))+
                    float3(.46,.07,1.54)*exp2(-d*28));
                return half4(c,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
