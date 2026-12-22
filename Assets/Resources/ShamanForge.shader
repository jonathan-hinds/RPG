Shader "RPGClone/Shaman/Forge"
{
    Properties { _Field("Turbulence", 3D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-12" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE3D(_Field);
            SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                float4 _Pulse;
                float4 _Grip;
            CBUFFER_END
            struct Varyings { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float3 local:TEXCOORD2; };
            Varyings Vert(float3 pos:POSITION,float3 norm:NORMAL)
            {
                Varyings o;
                o.n=TransformObjectToWorldNormal(norm);
                o.world=TransformObjectToWorld(pos)+o.n*.003;
                o.clip=TransformWorldToHClip(o.world);
                o.local=pos*float3(length(TransformObjectToWorldDir(float3(1,0,0),false)),
                    length(TransformObjectToWorldDir(float3(0,1,0),false)),length(TransformObjectToWorldDir(float3(0,0,1),false)));
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float t=_Pulse.x;
                float reach=length(i.world-_Grip.xyz);
                float rim=pow(1-saturate(abs(dot(normalize(i.n),GetWorldSpaceNormalizeViewDir(i.world)))),2);
                float3 q=i.local*.42;
                float3 n=SAMPLE_TEXTURE3D(_Field,sampler_Field,q).xyz-.5;
                float3 a=SAMPLE_TEXTURE3D(_Field,sampler_Field,q*1.92+n*.033).xyz-.5;
                float rift=exp2(-abs(n.x+.52*a.z)*17);
                float pulse=exp2(-abs(frac(reach*.81-t*.71)-.5)*12);
                float heat=(.12+rift*.89+rim*.31+.39*pulse+_Pulse.y*.82)*smoothstep(.01,.19,reach);
                float3 col=float3(.96,.13,.008)*heat+float3(1.87,.87,.066)*heat*heat;
                return half4(col,saturate(.12+rift*.44))*_Pulse.z;
            }
            ENDHLSL
        }
    }
}
