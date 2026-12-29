Shader "Hidden/RPG Clone/Spirit Veil"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half3 Scene(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord, d = uv - .5;
                float r = dot(d,d);
                float edge = smoothstep(.04,.49,r);
                // Keep the path and character sharp. Let bright silhouettes trail at the edges.
                float2 drift = d * (.003 + edge * .032) * (.87 + .13*sin(_Time.y*1.4));
                half3 color = Scene(uv);
                half3 blur = (Scene(uv-drift)+Scene(uv+drift)+Scene(uv-2*drift))/3;
                half l = dot(lerp(color, blur, .12+edge*.6),half3(.37,.51,.12));
                half mist = saturate(sqrt(l) * 1.16);
                half3 realm = lerp(half3(.008,.018,.065),half3(.32,.55,.8),mist*mist);
                realm += smoothstep(.62,1,mist)*half3(.46,.43,.34);
                realm += saturate(color.g-color.r)*half3(.02,.28,.38);
                realm += half3(.04,.10,.19)*smoothstep(.16,.75,l);
                realm *= 1 - .66*edge;
                return half4(realm,1);
            }
            ENDHLSL
        }
    }
}
