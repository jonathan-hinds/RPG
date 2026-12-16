Shader "RPG Clone/Water/Submerged"
{
    Properties { _Silk ("Ripples", 2D) = "gray" {} _Density ("Density", Float) = .065 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+200" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_Silk); SAMPLER(sampler_Silk);
            CBUFFER_START(UnityPerMaterial)
                float _Density;
            CBUFFER_END
            float4 Vert(float3 p : POSITION) : SV_POSITION
            {
                // Map cameras see every layer. Only cover the nearby perspective camera.
                float3 offset = TransformObjectToWorld(float3(0,0,0)) - _WorldSpaceCameraPos;
                if (unity_OrthoParams.w > .5 || dot(offset,offset) > 4) return float4(2,2,0,1);
                return float4(p.xy*2,0,1);
            }
            half4 Frag(float4 pos : SV_POSITION) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(pos);
                float2 drift = float2(.025,.038)*_Time.y;
                half2 noise = SAMPLE_TEXTURE2D(_Silk,sampler_Silk,uv*1.2+drift).rg-.5;
                float raw = SampleSceneDepth(uv);
                float distance = LinearEyeDepth(raw,_ZBufferParams);
                float3 world = ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
                float2 bedUV = world.xz*.127 + world.y*.04;
                half2 cell = SAMPLE_TEXTURE2D(_Silk,sampler_Silk,bedUV+drift).rg;
                half2 other = SAMPLE_TEXTURE2D(_Silk,sampler_Silk,bedUV.yx*.75-drift).gr;
                half caustic = 1-smoothstep(.005,.073,abs(length(cell-other)-.28));
                half haze = 1-exp2(-distance*_Density);
                half3 scene = SampleSceneColor(uv+noise*.006);
                half shafts = SAMPLE_TEXTURE2D(_Silk,sampler_Silk,uv*float2(.28,.12)+noise*.012-drift*.3).b;
                half3 water = lerp(half3(.008,.047,.056),half3(.085,.206,.182),uv.y*uv.y);
                half3 result = lerp(scene*half3(.29,.75,.81),water,.18+.82*haze);
                result += caustic*half3(.062,.078,.049)*(1-haze)*(.32+cell.r)*saturate(_WorldSpaceCameraPos.y+1-world.y);
                result += shafts*shafts*half3(.078,.099,.066)*uv.y;
                return half4(result,.83);
            }
            ENDHLSL
        }
    }
}

