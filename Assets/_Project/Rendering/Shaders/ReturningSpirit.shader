Shader "RPG Clone/Returning Spirit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Appearance", 2D) = "white" {}
        _Healer ("Spirit healer", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Healer;
            CBUFFER_END
            struct Input { float4 vertex: POSITION; float3 n: NORMAL; float2 uv: TEXCOORD0; };
            struct Output { float4 pos: SV_POSITION; float3 world: TEXCOORD0; half3 normal: TEXCOORD1; float2 uv:TEXCOORD2; };
            Output Vert(Input i)
            {
                Output o;
                o.world=TransformObjectToWorld(i.vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.n);
                o.uv=TRANSFORM_TEX(i.uv,_BaseMap);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half4 base = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
                clip(base.a-.35);
                half3 n=normalize(i.normal);
                half rim=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world))),2);
                half wave=pow(.5+.5*sin(i.world.y*5-_Time.y*2+i.world.x*1.8),4);
                half light=.1+.46*sqrt(dot(base.rgb,half3(.28,.48,.24)))+.09*n.y+.06*wave;
                half3 color=lerp(half3(.09,.71,1),half3(.53,.94,1),_Healer)*light;
                color+=half3(.4,.78,1)*rim + .045*_Healer;
                return half4(color,.58+.29*rim+.11*_Healer);
            }
            ENDHLSL
        }
    }
}
