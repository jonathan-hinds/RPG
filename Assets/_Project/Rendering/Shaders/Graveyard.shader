Shader "RPG Clone/Highlands Graveyard"
{
    Properties
    {
        [NoScaleOffset] _Bake ("Local Meshy albedo", 2D) = "white" {}
        [NoScaleOffset] _Paint ("Painted carving and grain", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Bake);
            SAMPLER(sampler_Bake);
            TEXTURE2D(_Paint);
            SAMPLER(sampler_Paint);

            struct Input
            {
                float3 p: POSITION;
                half3 n: NORMAL;
                half4 tint: COLOR;
                float2 paint: TEXCOORD0;
                float2 bake: TEXCOORD1;
            };
            struct Output
            {
                float4 pos: SV_POSITION;
                float3 world: TEXCOORD0;
                float4 uv: TEXCOORD1;
                half3 n: TEXCOORD2;
                half4 tint: COLOR;
                half fog: TEXCOORD3;
                half height: TEXCOORD4;
            };
            Output Vert(Input i)
            {
                Output o;
                o.world=TransformObjectToWorld(i.p);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(i.n);
                o.uv=float4(i.paint,i.bake);
                o.height=i.p.y;
                o.tint=i.tint;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 Frag(Output i, bool front:SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n)*(front?1:-1);
                half3 baked = SAMPLE_TEXTURE2D(_Bake,sampler_Bake,i.uv.zw).rgb;
                half3 paint = SAMPLE_TEXTURE2D(_Paint,sampler_Paint,i.uv.xy).rgb;
                // Keep the chisel lines and wood grain sharp over the softer baked weathering.
                half3 surface = lerp(paint,baked,i.tint.a<.25 ? .42 : .36);
                if (i.tint.a<.25)
                    surface=lerp(surface,Luminance(surface).xxx,.32)*half3(.75,1.03,.88);
                surface *= i.tint.r;
                surface *= lerp(half3(.48,.39,.34),1,saturate(i.height*2.7));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 lit=.55+sun.color*(.25+.65*saturate(dot(n,sun.direction)))*sun.shadowAttenuation;
                half3 c=surface*lit*(.9+.24*n.y);
                if(i.tint.a>.92)
                    c=paint*(lit+.42+.1*sin(_Time.y*2.4));
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
