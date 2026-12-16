Shader "RPG Clone/Water/Spray"
{
    Properties { _MainTex ("Mist and rings", 2D) = "white" {} _Ring ("Ripple", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Ring;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            V Vert(float3 p : POSITION, half4 c : COLOR, float2 uv : TEXCOORD0)
            {
                V o;
                o.pos = TransformObjectToHClip(p);
                o.color = c;
                o.uv = uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half2 m = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rg;
                return half4(i.color.rgb,i.color.a*lerp(m.r,m.g,_Ring));
            }
            ENDHLSL
        }
    }
}
