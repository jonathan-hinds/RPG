Shader "RPG Clone/Water/Shore plants"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V { float4 pos : SV_POSITION; half3 col : COLOR; half fog : TEXCOORD0; float3 world : TEXCOORD1; };
            V Vert(float3 p : POSITION, half4 c : COLOR)
            {
                V o;
                p.x += .055*sin(p.z+_Time.y*1.3)*c.a;
                o.world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.world);
                o.col = c.rgb;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half sun = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                return half4(MixFog(i.col*lerp(.42,1,sun),i.fog),1);
            }
            ENDHLSL
        }
    }
}
