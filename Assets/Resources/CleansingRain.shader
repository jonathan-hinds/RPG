Shader "RPGClone/Shaman/CleansingRain"
{
    Properties { _Field("Turbulence", 3D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-14" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE3D(_Field);
            SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                float4 _Feet;
                float _Age;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };
            Varyings Vert(float3 vertex:POSITION, float3 normal:NORMAL)
            {
                Varyings o;
                o.normal = TransformObjectToWorldNormal(normal);
                o.world = TransformObjectToWorld(vertex);
                float swell = smoothstep(.09,.29,_Age)*(1-smoothstep(.33,.64,_Age));
                float3 offset = o.normal*(.004+.026*swell) + .008*GetWorldSpaceNormalizeViewDir(o.world);
                o.pos = TransformWorldToHClip(o.world + offset);
                return o;
            }
            float3 Noise(float3 p) { return SAMPLE_TEXTURE3D_LOD(_Field,sampler_Field,p,0).rgb-.5; }
            half4 Frag(Varyings i):SV_Target
            {
                float3 p = (i.world-_Feet.xyz)*_Feet.w;
                float3 heart = p - float3(0,.64,0);
                float d = length(heart);
                float t = _Age;
                // First cover the actual model in thin rivulets. Reverse their
                // flow toward the heart, then let the remaining film run off.
                float pull = smoothstep(.27,.65,t);
                float3 q = (heart*(1+.81*pull)+float3(0,.39*t+.92*max(0,t-.75),0))*float3(.56,.32,.56);
                float3 a = Noise(q);
                float3 b = Noise(q*2.33+.084*a);
                float ripple = a.x+.43*b.y;
                float fill = p.y - 1.15 + (t-.05)*4.1 + .21*ripple;
                float drain = 1.19 - (t-.73)*2.57 - p.y + .36*ripple;
                float film = smoothstep(-.055,.08,min(fill,drain));
                clip(film-.002);

                float3 n = normalize(i.normal + .42*a + .17*b);
                float3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                float rim = pow(1-saturate(dot(n,eye)),2);
                float glint = pow(saturate(dot(reflect(-eye,n),float3(-.47,.78,.41))),22);
                float lace = exp2(-abs(ripple+.18*b.z)*24);
                float lip = exp2(-abs(min(fill,drain))*24);
                // A bright moving seam collapses from the limbs into one small,
                // warm flash. Keep the valleys dark so armor detail survives.
                float front = .71 - 1.92*(t-.33);
                float crest = exp2(-abs(d-front+.072*ripple)*30);
                float spark = exp2(-abs(t-.64)*16) * (1-smoothstep(.066,.15,d));
                float3 sea = lerp(float3(.003,.085,.26),float3(.018,.75,.76),saturate(.39+ripple+.57*rim));
                sea += float3(.14,1.27,1.58)*(.48*lace+rim) + float3(.66,1.92,2.04)*(lip+glint);
                sea += float3(.21,1.45,.85)*crest + float3(.89,1.26,.39)*spark;
                float alpha = .18+.48*rim+.22*lace+.41*lip+.26*crest+.32*spark;
                return half4(sea,film*saturate(alpha));
            }
            ENDHLSL
        }
    }
}
