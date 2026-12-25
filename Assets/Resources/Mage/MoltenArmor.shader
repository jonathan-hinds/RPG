Shader "RPGClone/Mage/MoltenArmor"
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
                float4 _Feet; // world origin and inverse height
                float4 _Forge; // local time and shield flag
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
                float2 trim : TEXCOORD3;
            };
            Varyings Vert(float3 vertex:POSITION, float3 normal:NORMAL, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.normal = TransformObjectToWorldNormal(normal);
                o.world = TransformObjectToWorld(vertex);
                o.local = vertex;
                o.pos = TransformWorldToHClip(o.world + o.normal * .004 + GetWorldSpaceNormalizeViewDir(o.world) * .025);
                o.trim = uv;
                return o;
            }
            float3 Noise(float3 p) { return SAMPLE_TEXTURE3D_LOD(_Field,sampler_Field,p,0).rgb-.5; }
            half4 Frag(Varyings i):SV_Target
            {
                float t = _Forge.x;
                bool shield = _Forge.y > .5;
                float3 p = shield ? i.local*.54 : (i.world-_Feet.xyz)*_Feet.w;
                float3 uv = p*float3(.56,.43,.56);
                float3 drift = float3(0,t*.048,0);
                float3 a = Noise(uv*.62-drift);
                float3 b = Noise(uv*1.7 + a*.069 - drift*.6);
                float3 c = Noise(uv*4.8 + b*.047 - drift*2);
                float erosion = a.x + .54*b.x + .26*c.x;
                float y = max(0,p.y) + .14*erosion;
                // The leading seam floods from below. The returning seam eats
                // through the coolest parts first, leaving separate hot islands.
                float rise = 2.18*t - y + .035;
                float cool = y*.66 + .32*erosion + 1.24 - t*1.45;
                float d = shield ? .81 - t*1.35 + p.y*.54 + .43*erosion : min(rise,cool);
                float opacity = smoothstep(-.045,.048,d);
                clip(opacity-.001);
                float3 n = normalize(i.normal);
                float rim = 1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world)));
                float seam = exp2(-abs(d)*20);
                float crack = abs(a.y + .4*b.g + .13*c.z);
                float flow = exp2(-crack*13);
                float coal = saturate(.49 + a.z + .52*b.r + .26*c.g);
                float heat = .13 + flow*(.65+coal*.72) + coal*coal*.68 + rim*rim*.5;
                float3 crust = float3(.028,.008,.012)*(.81+.46*n.y+.46*c.z);
                if (shield)
                {
                    // Raised flanges, an incandescent double lip and a central firestone.
                    float2 q = abs(i.local.xy - float2(0,.022));
                    float jewel = q.x*1.4 + q.y;
                    float cut = 1-smoothstep(.123,.142,jewel);
                    float inset = exp2(-abs(jewel-.197)*96);
                    float wing = exp2(-abs(q.y-.056+q.x*.23)*82)*smoothstep(.11,.22,q.x);
                    float trim = max(i.trim.x,max(inset,wing));
                    heat = heat*.69 + trim*(.81+.35*coal) + .08*i.trim.y;
                    heat += cut*(1.16+1.16*saturate(1-jewel*8)+.35*sign(i.local.x));
                    crust += float3(.29,.045,.009)*i.trim.y;
                }
                heat += seam*1.48;
                float3 lava = float3(1.52,.095,.006)*heat*heat +
                    float3(1.7,.83,.105)*pow(max(heat-.57,0),2);
                return half4(crust+lava,opacity);
            }
            ENDHLSL
        }
    }
}
